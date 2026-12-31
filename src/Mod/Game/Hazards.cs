using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Fallen (Stacheln, Säure, Dornen, Sägen) warnen, mit Lage und Tipp.
    /// Ursache von Schaden und Zurücksetzen ansagen (über einen Haken an HeroController.TakeDamage).
    /// </summary>
    public class Hazards : GameModule
    {
        class Haz
        {
            public DamageHero D;
            public Collider2D C;
            public int Type, Id;
            public string GoName;
            public string Name { get { return HazardName(Type, GoName); } }
        }

        /// <summary>Bekannte Absturzstellen (Szene, Fußpunkt vor dem Sturz), aus Protokolle/absturzstellen.txt.</summary>
        public class FallSpot { public string Scene; public Vector2 P; }
        public static readonly List<FallSpot> FallSpots = new List<FallSpot>();
        Vector2 lastSafeGround;
        bool haveSafeGround;

        readonly List<Haz> list = new List<Haz>();
        readonly Dictionary<int, float> warned = new Dictionary<int, float>();
        readonly Dictionary<string, float> causeSaid = new Dictionary<string, float>();
        float nextIndex, lastAnyWarn, lastBelowWarn;
        bool wasRespawning;
        string respawnCause = "";

        // vom Haken gesetzt
        static GameObject lastDmgGo;
        static int lastDmgHazard;
        static float lastDmgTime = -100f, lastDmgLog = -100f;
        static int lastDmgSide;

        public override void Init()
        {
            LoadFallSpots();
            try
            {
                Harmony harmony = new Harmony("de.hkaccess.mod");
                MethodInfo orig = AccessTools.Method(typeof(HeroController), "TakeDamage");
                MethodInfo pre = typeof(Hazards).GetMethod("TakeDamagePrefix", BindingFlags.Public | BindingFlags.Static);
                MethodInfo post = typeof(Hazards).GetMethod("TakeDamagePostfix", BindingFlags.Public | BindingFlags.Static);
                canTakeDamage = AccessTools.Method(typeof(HeroController), "CanTakeDamage");
                if (orig != null && pre != null)
                {
                    harmony.Patch(orig, new HarmonyMethod(pre), new HarmonyMethod(post));
                    Log.Info("Haken an HeroController.TakeDamage gesetzt.");
                }
                else Log.Err("HeroController.TakeDamage nicht gefunden, Schadensursache wird nicht erkannt.");
            }
            catch (Exception e) { Log.Err("Harmony: " + e); }
        }

        static MethodInfo canTakeDamage;

        /// <summary>
        /// Vor HeroController.TakeDamage: Ursache merken. Erleichterungen: Gegnertreffer ganz überspringen (kein Schaden,
        /// kein Rückstoß); bei Fallen die Maske vorher gutschreiben, damit das Zurücksetzen bleibt, aber nichts kostet.
        /// </summary>
        public static bool TakeDamagePrefix(HeroController __instance, GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType, out int __state)
        {
            __state = -1;
            try
            {
                float t = Time.realtimeSinceStartup;
                // das Spiel ruft TakeDamage bei Berührung jedes Bild auf: nur einmal pro Sekunde und Verursacher protokollieren
                bool logIt = go != lastDmgGo || t - lastDmgLog > 1f;
                if (logIt) lastDmgLog = t;
                lastDmgGo = go;
                lastDmgHazard = hazardType;
                lastDmgTime = t;
                lastDmgSide = (int)damageSide;
                if (logIt) Log.V("TakeDamage: " + (go != null ? G.Path(go.transform) : "?") + " Typ " + hazardType + " Menge " + damageAmount + " Seite " + damageSide);
                if (hazardType <= 1 && Settings.On(Settings.ProtectEnemies))
                {
                    if (logIt) Log.V("Erleichterung: Gegnertreffer abgefangen");
                    return false;
                }
                if (hazardType >= 2 && damageAmount > 0 && Settings.On(Settings.ProtectTraps))
                {
                    // Fallen treffen auch während der Unverwundbarkeit (0.4.2: "Schaden durch Stacheln" trotz Erleichterung).
                    // Darum immer gutschreiben; hat das Spiel nichts abgezogen, nimmt der Postfix die Gutschrift zurück.
                    PlayerData pd = __instance.playerData;
                    if (pd != null)
                    {
                        __state = pd.health * 1000 + pd.healthBlue;
                        if (pd.healthBlue > 0) pd.healthBlue += damageAmount; else pd.health += damageAmount;
                        if (logIt) Log.V("Erleichterung: Fallenschaden gutgeschrieben");
                    }
                }
            }
            catch { }
            return true;
        }

        /// <summary>Hat das Spiel den Schaden doch nicht verbucht, die Gutschrift wieder abziehen.</summary>
        public static void TakeDamagePostfix(HeroController __instance, int __state)
        {
            if (__state < 0) return;
            try
            {
                PlayerData pd = __instance.playerData;
                int h = __state / 1000, b = __state % 1000;
                if (pd.health > h) pd.health = h;
                if (pd.healthBlue > b) pd.healthBlue = b;
            }
            catch { }
        }

        public override void OnScene(string scene)
        {
            list.Clear();
            warned.Clear();
            nextIndex = 0;
        }

        public static string HazardName(int type, string goName)
        {
            string n = (goName ?? "").ToLowerInvariant();
            if (n.Contains("saw")) return Loc.T("Säge", "Saw");
            if (n.Contains("thorn") || n.Contains("vine") || n.Contains("bramble")) return Loc.T("Dornen", "Thorns");
            switch (type)
            {
                case 2: return Loc.T("Stacheln", "Spikes");
                case 3: return Loc.T("Säure", "Acid");
                case 4: return Loc.T("Lava", "Lava");
                case 5: return Loc.T("Abgrund", "Pit");
                default: return Loc.T("Falle", "Trap");
            }
        }

        void Index()
        {
            list.Clear();
            foreach (DamageHero d in G.Find<DamageHero>())
            {
                if (d == null || d.hazardType < 2 || !d.isActiveAndEnabled) continue;
                Collider2D c = d.GetComponent<Collider2D>();
                if (c == null) continue;
                Haz h = new Haz();
                h.D = d; h.C = c; h.Type = d.hazardType; h.Id = d.GetInstanceID();
                h.GoName = d.name;
                list.Add(h);
            }
        }

        public List<string> Nearby(float radius)
        {
            List<string> r = new List<string>();
            foreach (Haz h in list)
            {
                if (h.C == null || !h.C.enabled) continue;
                Vector2 p = h.C.bounds.ClosestPoint(G.Center);
                if (Vector2.Distance(p, G.Center) > radius) continue;
                string s = h.Name + " " + Fmt.Direction(G.Center, p);
                if (!r.Contains(s)) r.Add(s);
                if (r.Count >= 3) break;
            }
            return r;
        }

        /// <summary>Alle Fallen, deren Kasten diesen Bereich berührt (für die Sprungberechnung).</summary>
        public void Collect(Vector2 a, Vector2 b, List<Collider2D> r)
        {
            PlayerData pd = G.PD;
            bool acidOk = pd != null && pd.hasAcidArmour;
            foreach (Haz h in list)
            {
                if (h.C == null || !h.C.enabled || !h.C.gameObject.activeInHierarchy || (h.Type == 3 && acidOk)) continue;
                Bounds q = h.C.bounds;
                if (q.max.x >= a.x && q.min.x <= b.x && q.max.y >= a.y && q.min.y <= b.y) r.Add(h.C);
            }
        }

        /// <summary>Für das Wegfeld: Zellen, in denen die Figur eine Falle berühren würde (echte Form des Kolliders, nicht nur sein Kasten).</summary>
        public void MarkCells(bool[] cells, int cols, int rows, float x0, float y0, float cell)
        {
            PlayerData pd = G.PD;
            bool acidOk = pd != null && pd.hasAcidArmour;
            if (list.Count == 0) { Index(); nextIndex = G.Now + 2f; }
            foreach (Haz h in list)
            {
                if (h.C == null || !h.C.enabled || !h.C.gameObject.activeInHierarchy) continue;
                if (h.Type == 3 && acidOk) continue;
                Bounds b = h.C.bounds;
                if (b.size.x > 400f || b.size.y > 400f) continue;
                float m = 0.3f; // halbe Figurbreite und etwas Reserve
                int c0 = Mathf.Max(0, (int)((b.min.x - m - x0) / cell)), c1 = Mathf.Min(cols - 1, (int)((b.max.x + m - x0) / cell));
                int r0 = Mathf.Max(0, (int)((b.min.y - m - y0) / cell)), r1 = Mathf.Min(rows - 1, (int)((b.max.y + m - y0) / cell));
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        if (cells[r * cols + c]) continue;
                        Vector2 p = new Vector2(x0 + (c + 0.5f) * cell, y0 + (r + 0.5f) * cell);
                        if (h.C.OverlapPoint(p) || Vector2.Distance(h.C.ClosestPoint(p), p) <= m) cells[r * cols + c] = true;
                    }
            }
        }

        /// <summary>Liegt eine Falle an diesem Punkt (für Kanten- und Abgrund-Hinweise)?</summary>
        public string HazardAt(Vector2 p, float radius)
        {
            foreach (Haz h in list)
            {
                if (h.C == null || !h.C.enabled) continue;
                if (Vector2.Distance(h.C.bounds.ClosestPoint(p), p) <= radius) return h.Name;
            }
            return null;
        }

        public override void Update()
        {
            float now = G.Now;
            if (now >= nextIndex) { nextIndex = now + 2f; Index(); }
            HeroController hero = G.Hero;
            if (hero == null) return;

            // letzter sicherer Boden (für Absturzstellen)
            if (!G.Quiet && hero.cState.onGround && HazardAt(G.Feet + new Vector2(0, 0.3f), 0.6f) == null)
            {
                lastSafeGround = G.Feet;
                haveSafeGround = true;
            }

            // Zurücksetzen nach einer Falle
            bool resp = hero.cState.hazardRespawning;
            if (resp && !wasRespawning)
            {
                respawnCause = now - lastDmgTime < 3f ? CauseName() : "";
                Log.Info("Zurückgesetzt, Ursache: " + (respawnCause.Length > 0 ? respawnCause : "unbekannt") + ", Szene " + Mod.CurrentScene + ", Position " + G.Center);
                Log.Proto("tode_" + Log.DateTag() + ".txt", "Zurückgesetzt in " + Mod.CurrentScene + " bei " + G.Center + ", Ursache: " + (respawnCause.Length > 0 ? respawnCause : "unbekannt"));
                if (haveSafeGround && lastDmgHazard >= 2) AddFallSpot(Mod.CurrentScene, lastSafeGround);
                resumeAt = haveSafeGround && lastDmgHazard >= 2 && respawnCause.Length > 0 ? lastSafeGround : new Vector2(float.NaN, 0);
                resumeHazardX = G.Center.x;
                resumeScene = Mod.CurrentScene;
                resumeWait = -1f;
            }
            if (!resp && wasRespawning && Settings.On(Settings.HazardWarnings))
            {
                string cause = respawnCause.Length > 0 ? Loc.T(" nach ", " after ") + respawnCause : Loc.T(", Ursache nicht erkannt", ", cause not recognized");
                string free = Settings.On(Settings.ProtectTraps) ? Loc.T(" Dank Erleichterung ohne Maskenverlust.", " No mask lost thanks to the assist.") : "";
                if (Settings.ExplainedReset.Value == 0)
                {
                    Speech.Say(Loc.T("Zurückgesetzt" + cause + ". Du stehst wieder an der letzten sicheren Stelle und hast eine Maske verloren.",
                        "Reset" + cause + ". You are back at the last safe spot and lost a mask.") + free);
                    Settings.ExplainedReset.Value = 1;
                    Settings.Save();
                }
                else Speech.Say(Loc.T("Wieder zurückgesetzt", "Reset again") + cause + "." + free);
            }
            if (!resp && wasRespawning)
            {
                resumeWait = now;
                if (Mod.Nav != null) Mod.Nav.OnTrap();
            }
            wasRespawning = resp;
            ResumeAfterTrap(now, hero);

            if (G.Quiet || !Settings.On(Settings.HazardWarnings)) return;
            WarnAhead(now);
        }

        // ---------- Erleichterung: nach einer Falle am Absprung weiter ----------
        Vector2 resumeAt = new Vector2(float.NaN, 0);
        float resumeHazardX, resumeWait = -1f;
        string resumeScene = "";

        void ResumeAfterTrap(float now, HeroController hero)
        {
            if (resumeWait < 0 || float.IsNaN(resumeAt.x)) return;
            if (!Settings.On(Settings.ResumeAtTakeoff) || !Settings.On(Settings.Teleport) || resumeScene != Mod.CurrentScene) { resumeWait = -1f; return; }
            // warten, bis die Figur nach dem Zurücksetzen wieder steht und steuerbar ist
            if (now - resumeWait > 6f) { resumeWait = -1f; return; }
            if (now - resumeWait < 0.4f || !hero.cState.onGround || !hero.acceptingInput) return;
            resumeWait = -1f;
            Vector2 p = resumeAt;
            if (Vector2.Distance(p, G.Feet) < 3f) return;
            // nicht genau an die Kante setzen, von der du gefallen bist: ein Stück zurück, wenn dort Boden ist
            float away = resumeHazardX > p.x ? -1f : 1f;
            for (float back = 0.8f; back >= 0.2f; back -= 0.3f)
            {
                float f = Teleport.Floor(p.x + away * back, p.y + 0.4f, 0.8f);
                if (!float.IsNaN(f) && Mathf.Abs(f - p.y) < 0.3f && HazardAt(new Vector2(p.x + away * back, f + 0.3f), 0.5f) == null)
                {
                    p = new Vector2(p.x + away * back, f);
                    break;
                }
            }
            if (Mod.Tele != null)
            {
                Log.Info("Erleichterung: zurück zum Absprung " + p);
                Mod.Tele.PlaceAt(p, Loc.T("zurück zum Absprung", "back to the take-off"), Loc.T("Zurück an der Absprungstelle.", "Back at the take-off spot."));
            }
        }

        void WarnAhead(float now)
        {
            PlayerData pd = G.PD;
            bool acidOk = pd != null && pd.hasAcidArmour;
            int dir = G.MoveDir;
            float top = G.Feet.y + 2f * G.HalfH;
            HeroController hero = G.Hero;
            bool airborne = hero != null && !hero.cState.onGround;
            foreach (Haz h in list)
            {
                if (h.C == null || !h.C.enabled || !h.D.isActiveAndEnabled) continue;
                if (h.Type == 3 && acidOk) continue;
                Bounds b = h.C.bounds;

                // Falle direkt unter dir in der Luft
                if (airborne && b.max.y < G.Feet.y && G.Feet.y - b.max.y < 7f && b.min.x - 0.3f < G.Center.x && b.max.x + 0.3f > G.Center.x)
                {
                    if (now - lastBelowWarn > 6f && G.LineOfSight(G.Center, new Vector2(G.Center.x, b.max.y + 0.1f)))
                    {
                        lastBelowWarn = now;
                        Sfx.Danger(0);
                        Speech.Say(h.Name + Loc.T(" unter dir", " below you"));
                    }
                    continue;
                }

                if (dir == 0) continue;
                float dx = dir > 0 ? b.min.x - (G.Center.x + G.HalfW) : (G.Center.x - G.HalfW) - b.max.x;
                if (dx < -0.1f || dx > 4.5f) continue;
                if (b.max.y < G.Feet.y - 2.5f || b.min.y > top + 3f) continue;
                float last;
                if (warned.TryGetValue(h.Id, out last) && now - last < 10f) continue;
                if (now - lastAnyWarn < 2.5f) continue;
                Vector2 cp = b.ClosestPoint(G.Center);
                Vector2 toward = (G.Center - cp).normalized * 0.25f;
                if (!G.LineOfSight(G.Center, cp + toward)) continue;

                // Nachbarteile derselben Falle gleich mit als gewarnt markieren
                foreach (Haz o in list)
                    if (o.C != null && Vector2.Distance(o.C.bounds.center, b.center) < 6f) warned[o.Id] = now;
                lastAnyWarn = now;

                string where;
                if (b.max.y <= G.Feet.y + 0.6f) where = Loc.T("am Boden: darüber springen", "on the ground: jump over it") + KeyHint(ButtonNames.Jump);
                else if (b.min.y >= top + 0.2f) where = Loc.T("oben: nicht zu hoch springen", "above: do not jump too high");
                else where = Loc.T("in Körperhöhe: nicht berühren", "at body height: do not touch");
                Sfx.Danger(dir);
                Speech.Say(h.Name + " " + Fmt.Side(dir) + ", " + Fmt.Meters(Mathf.Max(dx, 0.1f)) + ", " + where);
            }
        }

        static string KeyHint(string key) { return string.IsNullOrEmpty(key) ? "" : Loc.T(" mit ", " with ") + key; }

        string CauseName()
        {
            if (lastDmgGo == null) return lastDmgHazard >= 2 ? HazardName(lastDmgHazard, "") : "";
            if (lastDmgHazard >= 2) return HazardName(lastDmgHazard, lastDmgGo.name);
            string n = EnemyRadar.NameOf(lastDmgGo);
            return n.Length > 0 ? n : Loc.T("Gegner", "enemy");
        }

        /// <summary>Vom StatusModule aufgerufen, wenn Masken verloren gehen.</summary>
        public void OnDamaged(int amount)
        {
            float now = G.Now;
            bool known = now - lastDmgTime < 0.6f;
            string cause = known ? CauseName() : "";
            Log.Info("Schaden " + amount + ", Ursache: " + (cause.Length > 0 ? cause : "nicht erkannt") + (known && lastDmgGo != null ? " [" + G.Path(lastDmgGo.transform) + "]" : ""));
            if (!Settings.On(Settings.HazardWarnings)) return;
            if (!known) return;
            // Treffer im Kampf nicht kommentieren, der Ton reicht. Ohne sichtbaren Gegner die Ursache nennen.
            if (lastDmgHazard < 2 && Mod.Radar != null && Mod.Radar.InCombat) return;
            float last;
            if (causeSaid.TryGetValue(cause, out last) && now - last < 8f) return;
            causeSaid[cause] = now;
            Speech.Say(Loc.T("Schaden durch ", "Damage from ") + cause);
        }

        public string LastCause()
        {
            return Time.realtimeSinceStartup - lastDmgTime < 3f ? CauseName() : "";
        }

        // ---------- Absturzstellen ----------

        static string FallFile { get { return System.IO.Path.Combine(Log.ProtoDir, "absturzstellen.txt"); } }

        public static void LoadFallSpots()
        {
            FallSpots.Clear();
            try
            {
                if (!System.IO.File.Exists(FallFile)) return;
                foreach (string line in System.IO.File.ReadAllLines(FallFile))
                {
                    string[] p = line.Split(new char[] { ';' });
                    if (p.Length < 3) continue;
                    float x, y;
                    if (!float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) continue;
                    if (!float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) continue;
                    FallSpot f = new FallSpot(); f.Scene = p[0]; f.P = new Vector2(x, y);
                    FallSpots.Add(f);
                }
                Log.Info("Absturzstellen geladen: " + FallSpots.Count);
            }
            catch (Exception e) { Log.Err("Absturzstellen: " + e.Message); }
        }

        static void AddFallSpot(string scene, Vector2 p)
        {
            foreach (FallSpot f in FallSpots) if (f.Scene == scene && Vector2.Distance(f.P, p) < 2f) return;
            FallSpot n = new FallSpot(); n.Scene = scene; n.P = p;
            FallSpots.Add(n);
            try
            {
                System.IO.File.AppendAllText(FallFile, scene + ";" + p.x.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";" +
                    p.y.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\r\n");
            }
            catch { }
            Log.Info("Neue Absturzstelle: " + scene + " " + p);
        }

        /// <summary>Bekannte Absturzstelle in der Nähe dieses Punkts (aktuelle Szene)?</summary>
        public static bool NearFallSpot(Vector2 p, float radius)
        {
            foreach (FallSpot f in FallSpots) if (f.Scene == Mod.CurrentScene && Vector2.Distance(f.P, p) < radius) return true;
            return false;
        }

        public static string LastCauseForUi()
        {
            return Time.realtimeSinceStartup - lastDmgTime < 6f && lastDmgGo != null ? lastDmgGo.name : "";
        }

        public static float LastDamageTime { get { return lastDmgTime; } }
        public static int LastDamageSide { get { return lastDmgSide; } }
    }
}
