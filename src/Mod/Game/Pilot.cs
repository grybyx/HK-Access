using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Führt die Figur: "Hinführen" (Strg+F7 oder rechten Stick zur Seite halten) läuft und springt den ganzen Weg zum Navigator-Ziel,
    /// und die Sprunghilfe der Stufe "ganzer Sprung" übernimmt einen Sprung, sobald der Spieler ihn beginnt.
    /// Jede eigene Eingabe beendet es sofort. Gelenkt wird im Physiktakt des Spiels (vor HeroController.FixedUpdate),
    /// gesprungen mit den eigenen Methoden des Spiels; die Bahn kommt aus JumpPlan.
    /// </summary>
    public class Pilot : GameModule
    {
        /// <summary>Hinführen läuft (oder wartet auf den Weg).</summary>
        public static bool Auto;
        /// <summary>Ein vorausberechneter Sprung wird gerade ausgeführt.</summary>
        public static bool Flying { get { return plan != null; } }

        static JumpPlan plan;
        static int tick;
        static bool cut;
        static MethodInfo mHeroJump, mCancelJump, mCanJump, mCanDouble, mDouble, mCanDash, mDash, mCanAttack, mAttack;
        static Rigidbody2D body;
        static HeroController bodyOwner;
        static bool patched;

        static float autoSince, waitSince, progressAt, bestDist, landedAt;
        static int stepSeen, attacks, hops, shifts, recalcs;
        static float shiftX;
        static Vector2 lastRecalcFeet;
        static string pendingStop;

        public override void Init()
        {
            Type t = typeof(HeroController);
            mHeroJump = AccessTools.Method(t, "HeroJump"); mCancelJump = AccessTools.Method(t, "CancelJump"); mCanJump = AccessTools.Method(t, "CanJump");
            mCanDouble = AccessTools.Method(t, "CanDoubleJump"); mDouble = AccessTools.Method(t, "DoDoubleJump");
            mCanDash = AccessTools.Method(t, "CanDash"); mDash = AccessTools.Method(t, "HeroDash");
            mCanAttack = AccessTools.Method(t, "CanAttack"); mAttack = AccessTools.Method(t, "DoAttack");
            try
            {
                Harmony h = new Harmony("de.hkaccess.mod.pilot");
                h.Patch(AccessTools.Method(t, "FixedUpdate"), new HarmonyMethod(typeof(Pilot).GetMethod("FixedPrefix")));
                h.Patch(AccessTools.Method(t, "JumpReleased"), new HarmonyMethod(typeof(Pilot).GetMethod("ReleasePrefix")));
                h.Patch(mHeroJump, new HarmonyMethod(typeof(Pilot).GetMethod("HeroJumpPrefix")));
                patched = mCancelJump != null && mCanJump != null;
                foreach (string n in new string[] { "CanCast", "CanFocus", "CanQuickMap" })
                    h.Patch(AccessTools.Method(t, n), new HarmonyMethod(typeof(Pilot).GetMethod("ChordPrefix")));
                Log.Info("Haken für Hinführen und Sprunghilfe gesetzt.");
            }
            catch (Exception e) { Log.Err("Harmony Pilot: " + e); }
        }

        public override void OnScene(string scene)
        {
            if (Auto) Log.Info("Hinführen: Raumwechsel nach " + scene);
            Auto = false; plan = null; pendingStop = null;
        }

        static bool Can(MethodInfo m, HeroController h) { return m != null && (bool)m.Invoke(h, null); }

        // ---------- Haken ----------

        /// <summary>Beide Sticks gedrückt (Szenenbeschreibung): LB und RB sollen im Spiel nichts auslösen.</summary>
        public static bool ChordPrefix(ref bool __result)
        {
            if (!SceneAI.ChordBusy) return true;
            __result = false;
            return false;
        }

        public static bool ReleasePrefix() { return plan == null; }

        static bool ownJump;

        /// <summary>Der Spieler springt selbst: mit der Stufe "ganzer Sprung" den Sprung übernehmen, wenn er zum Wegschritt passt.</summary>
        public static void HeroJumpPrefix(HeroController __instance)
        {
            if (ownJump || Auto || !patched || Settings.JumpAssist.Value < 2 || Mod.Nav == null) return;
            try
            {
                Route.Step st = Mod.Nav.JumpStepHere();
                if (st == null) return;
                JumpPlan p = JumpPlan.Make(st, G.FeetNow, Mod.Nav.ExitArea());
                if (p == null) { Log.V("Sprunghilfe: kein sicherer Sprung von hier"); return; }
                Begin(p, st, "Sprunghilfe");
            }
            catch (Exception e) { Mod.Error("Sprunghilfe", e); }
        }

        static void Begin(JumpPlan p, Route.Step st, string who)
        {
            plan = p; tick = 0; cut = false; landedAt = -1f;
            Log.V(who + ": " + st.K + " von " + G.FeetNow + " nach " + p.Land + ", Taste " + p.Hold + " Schritte, Flug " + p.Path.Count + ", Versuche " + p.Sims);
        }

        public static void FixedPrefix(HeroController __instance)
        {
            try
            {
                if (plan == null && !Auto && float.IsNaN(Navigator.AssistNow)) return;
                HeroController h = __instance;
                if (bodyOwner != h) { bodyOwner = h; body = h.GetComponent<Rigidbody2D>(); }
                if (Busy(h)) { if (plan != null && (h.cState.hazardRespawning || h.cState.dead || h.cState.transitioning)) plan = null; return; }
                if (plan != null) { Fly(h); return; }
                if (Auto) { Walk(h); return; }
                h.move_input = Navigator.AssistNow;
            }
            catch (Exception e) { plan = null; Auto = false; Mod.Error("Hinführen", e); }
        }

        static bool Busy(HeroController h)
        {
            GameManager gm = G.GM;
            return gm == null || gm.isPaused || gm.gameState != GlobalEnums.GameState.PLAYING || !h.acceptingInput || h.controlReqlinquished
                || h.cState.transitioning || h.cState.hazardRespawning || h.cState.dead;
        }

        static void Steer(HeroController h, float x)
        {
            h.move_input = Mathf.Clamp((x - G.FeetNow.x) / (JumpPlan.Run * JumpPlan.Dt), -1f, 1f);
        }

        // ---------- Sprung ausführen ----------

        static void Fly(HeroController h)
        {
            int k = tick++;
            if (k >= JumpPlan.JumpSteps && h.cState.jumping && plan.Hold > 0) mCancelJump.Invoke(h, null);
            if (!cut && plan.Hold > 0 && plan.Hold < JumpPlan.FullHold && k >= plan.Hold && plan.DoubleAt < 0)
            {
                cut = true;
                if (body != null && body.linearVelocity.y > 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
                mCancelJump.Invoke(h, null);
            }
            Steer(h, k < plan.Path.Count ? plan.Path[k].x : plan.Land.x);
            if (plan.DashAt >= 0 && k >= plan.DashAt && k < plan.DashAt + 6 && !h.cState.dashing && Can(mCanDash, h) && !h.cState.onGround)
            {
                if (plan.DashDir > 0) h.FaceRight(); else h.FaceLeft();
                mDash.Invoke(h, null);
                plan.DashAt = -1;
            }
            if (plan.DoubleAt >= 0 && k >= plan.DoubleAt && k < plan.DoubleAt + 6 && Can(mCanDouble, h)) { mDouble.Invoke(h, null); plan.DoubleAt = -2; }
            bool done = h.cState.onGround && !h.cState.jumping && k > 5 && (k >= plan.Path.Count - 2 || plan.Hold > 0);
            // Fallschritte beginnen auf dem Boden: erst zählen, wenn die Figur unten ist
            if (done && plan.Hold == 0 && k < plan.Path.Count && G.FeetNow.y > plan.Land.y + 0.5f) done = false;
            if (done || k > plan.Path.Count + 60)
            {
                float miss = Vector2.Distance(G.FeetNow, plan.Land);
                Log.V("Sprung fertig bei " + G.FeetNow + ", geplant " + plan.Land + ", Abweichung " + miss.ToString("0.0"));
                plan = null;
                landedAt = Time.realtimeSinceStartup;
                h.move_input = 0f;
                progressAt = landedAt;
                bestDist = float.MaxValue;
            }
        }

        // ---------- Laufen ----------

        static void Walk(HeroController h)
        {
            Route.Step st = Mod.Nav != null ? Mod.Nav.AutoStep() : null;
            if (st == null || pendingStop != null) { h.move_input = 0f; return; }
            float now = Time.realtimeSinceStartup;
            int id = Mod.Nav.StepIndex;
            if (id != stepSeen) { stepSeen = id; progressAt = now; bestDist = float.MaxValue; attacks = 0; hops = 0; shifts = 0; shiftX = 0f; }
            if (!h.cState.onGround) { Steer(h, G.FeetNow.x); progressAt = now; return; }
            if (st.Block == 2) { Stop(Route.GateText()); return; }
            if (st.Block == 3) { Stop(Route.Describe(st)); return; }
            if (st.K == Route.Kind.WallJump) { Stop(Loc.T("Hier brauchst du Wandsprünge, die musst du selbst machen: ", "Wall jumps are needed here, you have to do them yourself: ") + Route.Describe(st)); return; }
            Vector2 feet = G.FeetNow;
            float goal = st.K == Route.Kind.Walk ? st.To.x + (id == Mod.Nav.StepCount - 1 ? st.Dir * 0.6f : 0f) : st.TakeOff.x + shiftX;
            float dist = Mathf.Abs(goal - feet.x);
            if (st.K != Route.Kind.Walk && dist < 0.06f && Mathf.Abs(feet.y - st.TakeOff.y) < 1f)
            {
                // Absprungstelle erreicht: stehen, rechnen, springen
                h.move_input = 0f;
                if (st.K != Route.Kind.Drop && !Can(mCanJump, h)) { if (now - progressAt > 3f) Stop(Loc.T("Springen geht hier gerade nicht", "Jumping is not possible here right now")); return; }
                JumpPlan p = JumpPlan.Make(st, feet, Mod.Nav.ExitArea());
                if (p == null)
                {
                    // eine Handbreit daneben noch einmal versuchen
                    float[] sh = { 0.25f, -0.25f, 0.5f, -0.5f };
                    while (shifts < sh.Length)
                    {
                        shiftX = sh[shifts++];
                        if (JumpPlan.OnFloor(new Vector2(st.TakeOff.x + shiftX, feet.y))) { progressAt = now; return; }
                    }
                    Stop(Loc.T("Diesen Sprung kann ich nicht sicher ausführen: ", "I cannot do this jump safely: ") + Route.Describe(st) + Loc.T(". Versuch ihn selbst, oder zweimal Strg plus F8 teleportiert dich zum Ziel", ". Try it yourself, or Control plus F8 twice teleports you to the target"));
                    return;
                }
                Begin(p, st, "Hinführen");
                if (p.Hold > 0) { ownJump = true; try { mHeroJump.Invoke(h, null); } finally { ownJump = false; } }
                Fly(h);
                return;
            }
            Steer(h, goal);
            if (dist < bestDist - 0.05f) { bestDist = dist; progressAt = now; return; }
            float still = now - progressAt;
            if (still < 0.35f) return;
            // hängt fest: Zerbrechliches zerschlagen, sonst ein kleiner Hüpfer über eine Stufe
            int dir = goal > feet.x ? 1 : -1;
            RaycastHit2D hit;
            bool wall = G.Ray(feet + new Vector2(0, G.HalfH), new Vector2(dir, 0), G.HalfW + 0.6f, out hit) || G.Ray(feet + new Vector2(0, 0.2f), new Vector2(dir, 0), G.HalfW + 0.6f, out hit);
            if ((st.Block == 1 || (wall && G.BreakableKind(hit.collider) != null)) && attacks < 14)
            {
                if (Can(mCanAttack, h)) { attacks++; mAttack.Invoke(h, null); }
                return;
            }
            if (hops < 2 && Can(mCanJump, h))
            {
                hops++; progressAt = now;
                ownJump = true;
                try { mHeroJump.Invoke(h, null); } finally { ownJump = false; }
                return;
            }
            if (still > 1.2f) Stop(Loc.T("Ich komme hier nicht weiter", "I cannot get any further here"));
        }

        // ---------- Start und Ende ----------

        public static void Start()
        {
            if (!patched) { Speech.Say(Loc.T("Hinführen ist nicht verfügbar. Bitte die Daten schicken.", "Guiding is not available. Please send the data.")); return; }
            Auto = true; plan = null; pendingStop = null;
            autoSince = waitSince = progressAt = Time.realtimeSinceStartup;
            stepSeen = -1; recalcs = 0; bestDist = float.MaxValue; lastRecalcFeet = G.Feet;
            Log.Info("Hinführen an, Ziel " + (Mod.Nav.Current != null ? Mod.Nav.Current.Raw : "?") + " bei " + G.Feet);
        }

        static void Stop(string why)
        {
            // aus dem Physiktakt: erst im nächsten Bild sprechen
            pendingStop = why;
        }

        public static void Cancel(string say)
        {
            if (!Auto && plan == null) return;
            Auto = false; plan = null; pendingStop = null;
            Log.Info("Hinführen aus: " + say);
            if (!string.IsNullOrEmpty(say)) Speech.Say(say);
        }

        public override void Update()
        {
            float now = G.Now;
            HeroController h = G.Hero;
            // eigene Eingabe übernimmt sofort (auch mitten im Sprung)
            bool own = G.MoveDir != 0 || now - G.LastAttackPress < 0.05f;
            if (Auto && now - autoSince > 0.3f && (own || now - G.LastJumpPress < 0.05f))
            {
                Cancel(Loc.T("Hinführen beendet, du steuerst.", "Guiding ended, you are in control."));
                return;
            }
            if (!Auto)
            {
                // Sprunghilfe: Gegenlenken beendet sie für diesen Sprung
                if (plan != null && G.MoveDir != 0 && plan.Path.Count > 0 && tick > 8 && Mathf.Abs(plan.Land.x - G.Feet.x) > 0.7f && Mathf.Sign(plan.Land.x - G.Feet.x) != G.MoveDir
                    && Mathf.Sign(plan.Path[Mathf.Min(tick, plan.Path.Count - 1)].x - G.Feet.x) != G.MoveDir) { Log.V("Sprunghilfe: Spieler lenkt dagegen"); plan = null; }
                return;
            }
            if (h == null) { Cancel(""); return; }
            if (h.cState.hazardRespawning || h.cState.hazardDeath) { Cancel(Loc.T("Hinführen beendet: du hast eine Falle berührt.", "Guiding ended: you touched a trap.")); return; }
            if (pendingStop != null) { string s = pendingStop; Cancel(Loc.T("Hinführen angehalten. ", "Guiding stopped. ") + s + "."); return; }
            if (!Settings.On(Settings.ProtectEnemies) && Mod.Radar != null && plan == null)
            {
                string foe = Mod.Radar.Ahead(5f);
                if (foe != null) { Cancel(Loc.T("Hinführen angehalten, Gegner: ", "Guiding stopped, enemy: ") + foe + "."); return; }
            }
            if (Mod.Nav.AutoStep() != null || plan != null) waitSince = now;
            else if (now - waitSince > 12f || (now - waitSince > 0.5f && !Mod.Nav.Waiting)) Cancel(""); // der Navigator hat schon gesagt, warum
        }

        /// <summary>Vom Navigator: Figur ist vom Weg abgekommen. false = zu oft, aufgeben.</summary>
        public static bool AllowRecalc()
        {
            if (Vector2.Distance(G.Feet, lastRecalcFeet) > 3f) recalcs = 0;
            lastRecalcFeet = G.Feet;
            if (++recalcs <= 4) return true;
            Cancel(Loc.T("Hinführen angehalten. Der Sprung klappt hier nicht wie berechnet. Zweimal Strg plus F8 teleportiert dich zum Ziel.", "Guiding stopped. The jump does not work as calculated here. Control plus F8 twice teleports you to the target."));
            return false;
        }

        public static float LandedAt { get { return landedAt; } }
    }
}
