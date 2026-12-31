using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Rettungs-Teleport (Notausgang, kein Ersatz für die Wegbeschreibung):
    /// Strg+F8 oder L3 halten + R3: über die Wand vor dir, sonst zum Navigator-Ziel. Erst ansagen, beim zweiten Drücken ausführen.
    /// Strg+Umschalt+F8: zurück zur letzten sicheren Stelle.
    /// Jeder Landeplatz wird geprüft: Boden darunter, Platz für die Figur, keine Falle in 1,8 m, kein Abgrund in 4 m Laufrichtung.
    /// </summary>
    public class Teleport : GameModule
    {
        public static bool Busy;
        static int lastWallDir;
        static float lastWallTime = -100f;
        static Vector2 lastWallFeet;

        bool pending, comboWait;
        Vector2 pendingFeet;
        float pendingUntil;
        string pendingWhat = "", pendingAfter = "";
        bool pendingAir;

        class Safe { public float T; public Vector2 P; public string Scene; }
        readonly List<Safe> safe = new List<Safe>();
        float nextSafe;

        /// <summary>Vom Wand-Hinweis: hier steht eine Wand in Richtung dir.</summary>
        public static void NoteWall(int dir)
        {
            lastWallDir = dir;
            lastWallTime = Time.realtimeSinceStartup;
            lastWallFeet = G.Feet;
        }

        public override void OnScene(string scene)
        {
            pending = false;
            lastWallTime = -100f;
        }

        public override void Update()
        {
            float now = G.Now;
            Busy = false;
            if (pending && now > pendingUntil) pending = false;
            RecordSafe(now);
            bool gameMenus = G.GM == null || G.GM.isPaused || G.GM.gameState != GlobalEnums.GameState.PLAYING;
            if (gameMenus) return;
            if (Keys.WithCtrl(Keys.F8)) Request();
            else if (Keys.WithCtrlShift(Keys.F8)) BackToSafe();
            if (Settings.TeleportCombo.Value == 0 && Keys.PadDown(Keys.PAD_LS) && Keys.PadPressed(Keys.PAD_RS))
            {
                // Beide Sticks sind auch der Anfang der Szenenbeschreibung: dann erst beim Loslassen entscheiden
                if (SceneAI.ChordInUse) comboWait = true; else Request();
            }
            if (comboWait && SceneAI.ChordBusy && Keys.PadDown(Keys.PAD_LB | Keys.PAD_RB | Keys.PAD_LT | Keys.PAD_RT)) comboWait = false;
            if (comboWait && !Keys.PadDown(Keys.PAD_RS)) { comboWait = false; Request(); }
        }

        // ---------- Landeplätze ----------

        static readonly List<Bounds> gates = new List<Bounds>();
        static float gatesTime = -100f;
        static string gatesScene = "";

        /// <summary>Begrenzungen aller Ausgangs-Auslöser im Raum (jede Sekunde neu). Türen zählen nicht, die öffnet erst "nach oben drücken".</summary>
        static List<Bounds> Gates()
        {
            if (gatesScene != Mod.CurrentScene || G.Now - gatesTime > 1f)
            {
                gatesScene = Mod.CurrentScene;
                gatesTime = G.Now;
                gates.Clear();
                foreach (TransitionPoint tp in G.Find<TransitionPoint>())
                {
                    if (tp == null || !tp.isActiveAndEnabled || tp.isADoor) continue;
                    foreach (Collider2D c in tp.GetComponents<Collider2D>()) if (c != null && c.enabled) gates.Add(c.bounds);
                }
            }
            return gates;
        }

        public override void Init() { Landing.Gates = Gates; }

        static float FloorAt(float x, float yFrom, float maxDown) { return Landing.FloorAt(x, yFrom, maxDown); }
        static bool LandingOk(Vector2 feet, int dir, out string why) { return Landing.Ok(feet, dir, out why); }

        /// <summary>Landeplatz oben auf der Wand in Richtung dir, oder null.</summary>
        static bool OverWall(int dir, out Vector2 landing)
        {
            landing = Vector2.zero;
            bool ceiling;
            float h = ObstacleHints.WallHeight(dir, out ceiling);
            if (h < 0) return false;
            RaycastHit2D wall;
            float wallX = G.Ray(new Vector2(G.Center.x, G.Feet.y + 0.2f), new Vector2(dir, 0), 3f, out wall) ? wall.point.x : G.Center.x + dir * (G.HalfW + 0.3f);
            float top = G.Feet.y + h;
            for (float x = G.HalfW + 0.4f; x <= 3.5f; x += 0.3f)
            {
                float px = wallX + dir * x;
                float f = FloorAt(px, top + 1.2f, 2.5f);
                if (float.IsNaN(f)) continue;
                Vector2 p = new Vector2(px, f);
                // muss von oben frei erreichbar sein (gleicher Raum wie die Lücke über der Wand)
                if (!G.LineOfSight(new Vector2(G.Center.x, top + G.HalfH * 2f), p + new Vector2(0, G.HalfH))) continue;
                string why;
                if (LandingOk(p, dir, out why)) { landing = p; return true; }
                Log.V("Teleport über Wand: " + p + " abgelehnt, " + why);
            }
            return false;
        }

        public static bool CanOverWall(int dir)
        {
            if (!Settings.On(Settings.Teleport)) return false;
            Vector2 l;
            try { return OverWall(dir, out l); } catch { return false; }
        }

        /// <summary>Teleport in die Luft über einem Ausgang unten (ohne Boden-Prüfung, nur Platz).</summary>
        void ExecuteAir(Vector2 feet, string what)
        {
            HeroController h = G.Hero;
            if (h == null) return;
            Busy = true;
            Vector3 pos = h.transform.position;
            float offY = pos.y - G.Feet.y;
            Vector3 np = new Vector3(feet.x, feet.y + offY + 0.05f, pos.z);
            try
            {
                Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                h.transform.position = np;
                if (rb != null) rb.position = new Vector2(np.x, np.y);
            }
            catch (Exception e) { Log.Err("Teleport: " + e.Message); }
            Log.Info("Teleport (Fall in Ausgang) von " + G.Feet + " nach " + feet + " (" + what + ")");
            Log.Proto("teleport_" + Log.DateTag() + ".txt", Mod.CurrentScene + ": " + G.Feet + " -> " + feet + " " + what);
            Sfx.Teleported();
            Speech.Say(Loc.T("Teleportiert, direkt in den Ausgang.", "Teleported, straight into the exit."));
            pendingAfter = "";
        }

        // ---------- Ablauf ----------

        void Request()
        {
            if (!Settings.On(Settings.Teleport)) { Speech.Say(Loc.T("Rettungs-Teleport ist im Mod-Menü ausgeschaltet.", "Rescue teleport is turned off in the mod menu.")); return; }
            if (G.Quiet || !G.HasHero) { Speech.Say(Loc.T("Teleport jetzt nicht möglich.", "Teleport not possible right now.")); return; }
            float now = G.Now;
            if (pending && now <= pendingUntil)
            {
                pending = false;
                if (pendingAir) ExecuteAir(pendingFeet, pendingWhat);
                else Execute(pendingFeet, pendingWhat);
                return;
            }
            Vector2 landing;
            string what, after = "";
            int dir = G.MoveDir != 0 ? G.MoveDir : lastWallDir;
            bool wallNear = now - lastWallTime < 15f && Vector2.Distance(G.Feet, lastWallFeet) < 2f;
            if (dir == 0 && G.Hero != null) dir = G.Hero.cState.facingRight ? 1 : -1;
            // Ist im Navigator ein Ziel gewählt, geht der Teleport immer direkt dorthin (Wunsch des Spielers 08.11.2026:
            // bei Sprüngen, die nicht klappen, gleich zum gewählten Ziel). Über die Wand nur ohne gewähltes Ziel.
            Navigator.Target chosen = Mod.Nav != null ? Mod.Nav.Current : null;
            // 0.5.1: nicht vor ein Tor teleportieren (Crossroads_33: dreimal vor der Schiebewand gelandet)
            if (chosen != null && chosen.Blocked)
            {
                Speech.Say(Loc.T("Kein Teleport: " + chosen.Name + ". Ein Tor oder eine Wand steht davor, es öffnet sich erst später oder von der anderen Seite. Wähle mit Umschalt plus F8 einen anderen Ausgang; Strg plus F6 sagt den Hauptweg.",
                    "No teleport: " + chosen.Name + ". A gate or wall stands in front of it; it opens later or from the other side. Choose another exit with Shift plus F8; Control plus F6 tells the main path."));
                return;
            }
            if (chosen == null && (wallNear || G.Ray(G.Center, new Vector2(dir, 0), G.HalfW + 0.5f)) && OverWall(wallNear ? lastWallDir : dir, out landing))
            {
                what = Loc.T("über die Wand nach ", "over the wall to the ") + Fmt.Side(landing.x - G.Feet.x) + ", " + Fmt.Meters(landing.y - G.Feet.y) + Loc.T(" hinauf", " up");
            }
            else
            {
                // Ziel: Navigator-Ziel, sonst der nächste Ausgang, durch den du nicht hereingekommen bist
                Navigator.Target t = chosen ?? (Mod.Nav != null ? Mod.Nav.TeleportTarget() : null);
                if (t == null)
                {
                    Speech.Say(Loc.T("Kein Teleportziel in diesem Raum. Lauf gegen die Wand, über die du willst.",
                        "No teleport target in this room. Walk into the wall you want to cross."));
                    return;
                }
                bool relaxed = false;
                bool dropIn = false;
                landing = Vector2.zero;
                Bounds? area = t.Exit ? t.Area : null;
                bool vertical = t.Kind == "exitbottom" || t.Kind == "exittop";
                // Schacht nach oben oder unten: direkt in den Ausgang, wenn du ihn vom Landeplatz aus nicht einfach erreichst
                bool airOk = vertical && area.HasValue && Landing.InAir(area.Value, t.Kind == "exitbottom", out landing);
                Vector2 air = airOk ? landing : Vector2.zero;
                if (!Landing.Near(t.Point, area, true, out landing) || (airOk && t.Kind == "exittop" && t.Point.y - landing.y > 4.5f))
                {
                    if (airOk) { landing = air; dropIn = true; }
                    else if (!Landing.Near(t.Point, area, false, out landing))
                    {
                        Speech.Say(Loc.T("Kein sicherer Landeplatz bei " + t.Name + " gefunden.", "No safe landing spot found near " + t.Name + "."));
                        return;
                    }
                    relaxed = true;
                }
                what = (chosen != null ? Loc.T("zum gewählten Ziel: ", "to the chosen target: ") : Loc.T("zum nächsten Ausgang: ", "to the nearest exit: "))
                    + t.Name + ", " + Fmt.DirectionDetailed(G.Feet, landing);
                if (dropIn) what += Loc.T(", direkt in den Ausgang", ", straight into the exit");
                // nach der Landung sagen, was am Ziel zu tun ist (in 0.4.1 lief der Spieler nach dem Teleport zum Ausgang zurück in den Raum)
                string todo = Navigator.ExitHint(t.Kind);
                if (todo == "") todo = Navigator.ActionHint(t.Kind);
                float rest = Vector2.Distance(landing, t.Point);
                if (todo != "") after = t.Name + (rest >= 1f ? ", " + Fmt.DirectionDetailed(landing, t.Point) : "") + ": " + todo + ".";
                else if (rest >= 1.5f) after = t.Name + ", " + Fmt.DirectionDetailed(landing, t.Point) + ".";
                if (relaxed) what += Loc.T(", Achtung, dort ist ein Abgrund in der Nähe", ", careful, there is a pit nearby");
                // Gibt es einen Weg dorthin? Dann sagen (Teleport ist Notausgang, kein Ersatz für den Weg)
                if (Route.FreshFor(G.Feet) && Route.Current.Reachable(landing, 2f))
                {
                    List<Route.Step> rr = Route.Current.PathTo(landing, 2f);
                    if (rr != null && rr.Count > 0)
                        what += Loc.T(". Es gäbe auch einen Weg, zuerst: ", ". There is also a path, first: ") + Route.Describe(rr[0]);
                }
            }
            pending = true;
            pendingAir = what.IndexOf(Loc.T("direkt in den Ausgang", "straight into the exit")) >= 0;
            pendingFeet = landing;
            pendingWhat = what;
            pendingAfter = after;
            pendingUntil = now + 5f;
            Sfx.TeleportPossible();
            string again = Settings.TeleportCombo.Value == 0 ? Loc.T("Nochmal Strg plus F8 oder R3 zum Bestätigen.", "Press Control plus F8 or R3 again to confirm.")
                : Loc.T("Nochmal Strg plus F8 zum Bestätigen.", "Press Control plus F8 again to confirm.");
            Speech.Say(Loc.T("Teleport ", "Teleport ") + what + ". " + again);
        }

        void Execute(Vector2 feet, string what) { Execute(feet, what, false); }

        /// <summary>lenient: nur Platz und Boden prüfen (Absprungstelle neben Säure ist gewollt).</summary>
        void Execute(Vector2 feet, string what, bool lenient)
        {
            HeroController h = G.Hero;
            if (h == null) return;
            string why;
            bool ok = LandingOk(feet, 0, out why);
            if (lenient && (why == "kein Platz" || why == "kein Boden")) ok = false;
            else if (lenient) ok = true;
            if (!ok && why != "" && !why.StartsWith("Abgrund"))
            {
                Speech.Say(Loc.T("Landeplatz ist nicht mehr sicher, Teleport abgebrochen.", "Landing spot is no longer safe, teleport cancelled."));
                Log.Info("Teleport abgebrochen: " + why);
                return;
            }
            Busy = true;
            Vector3 pos = h.transform.position;
            float offY = pos.y - G.Feet.y; // Abstand Transform zu Füßen
            Vector3 np = new Vector3(feet.x, feet.y + offY + 0.05f, pos.z);
            try
            {
                Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                h.transform.position = np;
                if (rb != null) rb.position = new Vector2(np.x, np.y);
            }
            catch (Exception e) { Log.Err("Teleport: " + e.Message); }
            Log.Info("Teleport von " + G.Feet + " nach " + feet + " (" + what + ")");
            Log.Proto("teleport_" + Log.DateTag() + ".txt", Mod.CurrentScene + ": " + G.Feet + " -> " + feet + " " + what);
            Sfx.Teleported();
            Speech.Say(Loc.T("Teleportiert. ", "Teleported. ") + pendingAfter);
            pendingAfter = "";
        }

        /// <summary>Von außen (Erleichterung nach Falle): Figur sofort an diesen Fußpunkt setzen.</summary>
        public void PlaceAt(Vector2 feet, string what, string after)
        {
            pending = false;
            pendingAfter = after;
            Execute(feet, what, true);
        }

        /// <summary>Bodenhöhe unter x (öffentlich für andere Module), oder NaN.</summary>
        public static float Floor(float x, float yFrom, float maxDown) { return FloorAt(x, yFrom, maxDown); }

        void RecordSafe(float now)
        {
            if (now < nextSafe) return;
            nextSafe = now + 1f;
            HeroController h = G.Hero;
            if (G.Quiet || h == null || !h.cState.onGround) return;
            if (Mod.Status != null && now - Mod.Status.LastDamageTime < 3f) return;
            if (Mod.Haz != null && Mod.Haz.HazardAt(G.Feet + new Vector2(0, 0.5f), 1.8f) != null) return;
            Safe s = new Safe(); s.T = now; s.P = G.Feet; s.Scene = Mod.CurrentScene;
            safe.Add(s);
            if (safe.Count > 60) safe.RemoveAt(0);
        }

        void BackToSafe()
        {
            if (!Settings.On(Settings.Teleport)) { Speech.Say(Loc.T("Rettungs-Teleport ist im Mod-Menü ausgeschaltet.", "Rescue teleport is turned off in the mod menu.")); return; }
            if (G.Quiet || !G.HasHero) { Speech.Say(Loc.T("Jetzt nicht möglich.", "Not possible right now.")); return; }
            float now = G.Now;
            for (int i = safe.Count - 1; i >= 0; i--)
            {
                Safe s = safe[i];
                if (s.Scene != Mod.CurrentScene) continue;
                if (now - s.T < 3f || Vector2.Distance(s.P, G.Feet) < 3f) continue;
                string why;
                if (!LandingOk(s.P, 0, out why) && !why.StartsWith("Abgrund")) continue;
                Execute(s.P, Loc.T("zur sicheren Stelle", "to the safe spot"));
                return;
            }
            Speech.Say(Loc.T("Keine sichere Stelle in diesem Raum gemerkt.", "No safe spot remembered in this room."));
        }
    }
}
