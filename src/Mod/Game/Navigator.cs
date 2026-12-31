using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Peilton zu Ausgängen, Bänken, Figuren, Gegenständen und anderen Zielen im aktuellen Raum.
    /// Stereo = Seite (stark zur Seite gezogen), Tonhöhe = oben oder unten, Tempo = Entfernung (bis 60 Meter).
    /// Dreieck = Ausgang, Sinus = Rest. Zielpunkt ist der Interaktionsbereich (nächster Punkt des Kolliders), nicht die Objektmitte.
    /// Wegfinder (Strg+F5, rechter Stick zur Seite) führt Schritt für Schritt.
    /// </summary>
    public class Navigator : GameModule
    {
        public class Target
        {
            public GameObject Go;
            public string Kind, Extra, Raw;
            public bool Exit, Door, Entry, Unvisited, Locked;
            /// <summary>Ausgang des Hauptwegs (Raumkarte, Atlas.cs).</summary>
            public bool Main;
            /// <summary>Ein Tor oder eine Wand versperrt den Ausgang (z. B. sliding_wall in Crossroads_33).</summary>
            public bool Blocked;
            /// <summary>Laut Raumkarte von hier aus (noch) nicht passierbar, z. B. weil eine Fähigkeit fehlt.</summary>
            public bool LogicClosed;
            public string MainGoal = "", Zone = "", Blocker = "";
            /// <summary>Ausgang wird angeboten, obwohl das Wegfeld keinen Weg kennt (Sackgasse).</summary>
            public bool NoPath;
            /// <summary>Der Weg dorthin führt durch ein geschlossenes Tor.</summary>
            public bool BehindGate;
            /// <summary>Zielraum; bei Türen, die das Spiel selbst schaltet, aus der Raumkarte.</summary>
            public string To = "";
            public TransitionPoint Gate;
            Collider2D col;
            bool colLooked;

            public string Name
            {
                get
                {
                    string n = KindName(Kind);
                    if (!string.IsNullOrEmpty(Extra)) n += " " + Extra;
                    if (Locked) n += Loc.T(", verschlossen", ", locked");
                    if (Blocked) n += Loc.T(", versperrt", ", blocked");
                    if (Main) n += Loc.T(", Hauptweg", ", main path") + (MainGoal != "" ? Loc.T(" zu ", " to ") + MainGoal : "");
                    if (Zone != "") n += Loc.T(", führt nach ", ", leads to ") + Zone;
                    if (Entry) n += Loc.T(", hier hereingekommen", ", where you came in");
                    else if (Unvisited) n += Loc.T(", noch nicht besucht", ", not visited yet");
                    if (BehindGate && !Blocked) n += Loc.T(", hinter einem geschlossenen Tor", ", behind a closed gate");
                    if (NoPath) n += Loc.T(", kein Weg bekannt, Teleport hilft", ", no known path, teleport helps");
                    return n;
                }
            }

            public bool Breakable { get { return Kind != null && Kind.StartsWith("break"); } }

            void Look()
            {
                if (colLooked) return;
                colLooked = true;
                foreach (Collider2D c in Go.GetComponents<Collider2D>())
                {
                    if (c == null) continue;
                    if (col == null || (c.isTrigger && !col.isTrigger)) col = c;
                }
            }

            /// <summary>Bereich, den die Figur berühren muss (Auslöser des Ausgangs), oder null.</summary>
            public Bounds? Area
            {
                get
                {
                    if (Go == null) return null;
                    Look();
                    if (col == null) return null;
                    return G.AreaOf(col);
                }
            }

            /// <summary>Interaktionsbereich: nächster Punkt des Kolliders zur Figur (Auslöser bevorzugt).</summary>
            public Vector2 Point
            {
                get
                {
                    if (Go == null) return Vector2.zero;
                    Look();
                    if (col != null && col.enabled) return col.bounds.ClosestPoint(G.Center);
                    return Go.transform.position;
                }
            }
        }

        readonly List<Target> targets = new List<Target>();
        Target current;
        bool on, arrived;
        float nextRefresh, nextBeep;
        bool hintedSelect;
        // Wegführung
        List<Route.Step> route;
        int routeIdx;
        GameObject routeGo;
        float lastRouteCalc = -100f, offSince = -1f;

        public Target Current { get { return on ? current : null; } }

        // Spielobjekte nach Namen von PlayMaker-Abläufen und Objekten erkennen (beides kleingeschrieben) -> Art
        static readonly string[][] fsmRules = {
            new[] { "bench control", "bench" },
            new[] { "npc_control", "npc" },
            new[] { "npc control", "npc" },
            new[] { "conversation control", "npc" },
            new[] { "shiny control", "item" },
            new[] { "inspect_region", "tablet" },
            new[] { "stag control", "stag" },
            new[] { "shop region", "shop" },
            new[] { "toll machine", "toll" },
            new[] { "geo rock", "georock" },
            new[] { "chest control", "chest" },
            new[] { "lever control", "lever" },
            new[] { "switch control", "switch" },
        };
        static readonly string[][] nameRules = {
            new[] { "hollow shade", "shade" },
            new[] { "restbench", "bench" },
            new[] { "shiny item", "item" },
            new[] { "grub bottle", "grub" },
            new[] { "geo rock", "georock" },
            new[] { "lore tablet", "tablet" },
            new[] { "inspect region", "tablet" },
            new[] { "station bell", "bell" },
            new[] { "toll gate machine", "toll" },
            new[] { "lever", "lever" },
            new[] { "chest", "chest" },
            new[] { "tute door", "breakdoor" },
            new[] { "breakable", "breakwall" },
            new[] { "plank", "breakboard" },
        };

        public static string KindName(string k)
        {
            switch (k)
            {
                case "exitleft": return Loc.T("Ausgang links", "Exit left");
                case "exitright": return Loc.T("Ausgang rechts", "Exit right");
                case "exittop": return Loc.T("Ausgang oben", "Exit up");
                case "exitbottom": return Loc.T("Ausgang unten", "Exit down");
                case "door": return Loc.T("Tür", "Door");
                case "passage": return Loc.T("Durchgang", "Passage");
                case "bench": return Loc.T("Bank", "Bench");
                case "npc": return Loc.T("Figur", "Character");
                case "item": return Loc.T("Gegenstand", "Item");
                case "tablet": return Loc.T("Schrifttafel", "Lore tablet");
                case "stag": return Loc.T("Hirschkäfer-Station", "Stag station");
                case "shop": return Loc.T("Laden", "Shop");
                case "toll": return Loc.T("Mautautomat", "Toll machine");
                case "georock": return Loc.T("Geo-Gestein", "Geo deposit");
                case "chest": return Loc.T("Truhe", "Chest");
                case "lever": return Loc.T("Hebel", "Lever");
                case "switch": return Loc.T("Schalter", "Switch");
                case "shade": return Loc.T("Schatten", "Shade");
                case "grub": return Loc.T("Larvenglas", "Grub jar");
                case "bell": return Loc.T("Hirschkäfer-Glocke", "Stag bell");
                case "breakdoor": return Loc.T("Zerbrechliche Tür", "Breakable door");
                case "breakwall": return Loc.T("Zerbrechliche Wand", "Breakable wall");
                case "breakboard": return Loc.T("Zerbrechliches Brett", "Breakable board");
                default: return Loc.T("Ziel", "Target");
            }
        }

        public override void OnScene(string scene)
        {
            try { NoteScene(scene); } catch (Exception e) { Log.Err("NoteScene: " + e.Message); }
            targets.Clear();
            current = null;
            nextRefresh = 0;
            route = null;
            arrived = false;
            pendingAction = 0;
            Route.Invalidate();
            Atlas.Invalidate();
            mainHintAt = G.Now + 3f;
        }

        static string ExitKind(string gate)
        {
            string g = gate.ToLowerInvariant();
            if (g.StartsWith("left")) return "exitleft";
            if (g.StartsWith("right")) return "exitright";
            if (g.StartsWith("top")) return "exittop";
            if (g.StartsWith("bot")) return "exitbottom";
            if (g.StartsWith("door")) return "door";
            return "passage";
        }

        void Refresh()
        {
            GameObject keep = current != null ? current.Go : null;
            targets.Clear();
            HeroController hero = G.Hero;
            TransitionPoint entry = null;
            try { if (hero != null) entry = hero.sceneEntryGate; } catch { }
            List<string> visited = null;
            try { PlayerData pd = G.PD; if (pd != null) visited = pd.scenesVisited; } catch { }
            string scene = Mod.CurrentScene;
            string entryName = entry != null ? entry.name : "";
            Atlas.Plan plan = Settings.On(Settings.MainPath) ? Atlas.Current(scene, entryName) : null;
            string zoneHere = Atlas.ZoneKey(scene);
            foreach (TransitionPoint tp in G.Find<TransitionPoint>())
            {
                if (tp == null || !tp.isActiveAndEnabled) continue;
                // Punkte ohne Zielraum sind meist Rückkehrpunkte (door_dreamReturn). Manche Türen schaltet das Spiel aber selbst
                // (Schamanenhügel in Crossroads_06, Tempel, Laden, Hirschkäfer-Station): deren Ziel kennt die Raumkarte.
                string to = TargetScene(scene, tp);
                if (to == "") continue;
                Target t = new Target();
                t.Go = tp.gameObject; t.Gate = tp; t.Exit = true; t.Door = tp.isADoor;
                t.To = to;
                t.Raw = tp.name + " -> " + to;
                t.Kind = ExitKind(tp.name);
                t.Entry = tp == entry;
                t.Unvisited = !Seen(to) && (visited == null || !visited.Contains(to));
                if (plan != null && !plan.Here && plan.Door == tp.name) { t.Main = true; t.MainGoal = Atlas.GoalText(plan); }
                string zt = Atlas.ZoneKey(to);
                if (zoneHere != "" && zt != "" && zt != zoneHere) t.Zone = Atlas.ZoneName(to);
                bool? open = Atlas.Open(scene, entryName, tp.name);
                t.LogicClosed = open.HasValue && !open.Value;
                t.Blocker = BlockerOf(tp);
                t.Blocked = t.Blocker != "";
                targets.Add(t);
            }
            HashSet<GameObject> used = new HashSet<GameObject>();
            foreach (PlayMakerFSM fsm in G.Find<PlayMakerFSM>())
            {
                if (fsm == null || !fsm.isActiveAndEnabled) continue;
                string fn = (fsm.FsmName ?? "").ToLowerInvariant();
                foreach (string[] r in fsmRules)
                {
                    if (!fn.Contains(r[0])) continue;
                    AddObject(fsm.gameObject, r[1], used);
                    break;
                }
            }
            foreach (Collider2D col in G.Find<Collider2D>())
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                string n = col.gameObject.name.ToLowerInvariant();
                foreach (string[] r in nameRules)
                {
                    if (!n.Contains(r[0])) continue;
                    if (r[1].StartsWith("break") && col.isTrigger) continue;
                    AddObject(col.gameObject, r[1], used);
                    break;
                }
            }
            MarkLocked();
            // Ziel im neuen Verzeichnis wiederfinden (gleiches Spielobjekt)
            current = null;
            if (keep != null && keep.activeInHierarchy)
                foreach (Target t in targets) if (t.Go == keep) { current = t; break; }
        }

        /// <summary>Zielraum eines Ausgangs; "" = kein Ausgang.</summary>
        public static string TargetScene(string scene, TransitionPoint tp)
        {
            if (!string.IsNullOrEmpty(tp.targetScene)) return tp.targetScene;
            if (!tp.isADoor || tp.name.IndexOf("dream", StringComparison.OrdinalIgnoreCase) >= 0) return "";
            string t = Atlas.Target(scene, tp.name);
            if (string.IsNullOrEmpty(t)) return "";
            int i = t.IndexOf('|');
            return i > 0 ? t.Substring(0, i) : t;
        }

        static readonly HashSet<string> blockLogged = new HashSet<string>();

        /// <summary>
        /// Versperrter Seitenausgang: Strahlen vom Ausgang in den Raum treffen in allen Höhen auf Gelände, und mindestens
        /// einer auf ein Spielobjekt statt der Kacheln (Tor, Schiebewand). 0.5.0: In Crossroads_33 stand "_Props/sliding_wall"
        /// vor dem Ausgang rechts; Navigator und Teleport führten dreimal davor ("Ziel erreicht").
        /// Gibt den Namen des Hindernisses zurück oder leer. Zerbrechliche Wände zählen nicht (die zerschlägt man).
        /// </summary>
        static string BlockerOf(TransitionPoint tp)
        {
            try
            {
                string k = ExitKind(tp.name);
                int dirIn = k == "exitleft" ? 1 : k == "exitright" ? -1 : 0;
                if (dirIn == 0) return "";
                Collider2D gc = tp.GetComponent<Collider2D>();
                if (gc == null) return "";
                Bounds b = gc.bounds;
                float x0 = (dirIn > 0 ? b.max.x : b.min.x) - dirIn * 0.3f;
                float y0 = b.min.y + 0.3f, y1 = Mathf.Min(b.max.y - 0.3f, b.min.y + 12f);
                if (y1 < y0) y1 = y0;
                int free = 0;
                Collider2D blocker = null;
                for (int i = 0; i < 8; i++)
                {
                    float y = Mathf.Lerp(y0, y1, i / 7f);
                    RaycastHit2D h;
                    if (!G.Ray(new Vector2(x0, y), new Vector2(dirIn, 0), 8f, out h)) { free++; continue; }
                    string kind = G.BreakableKind(h.collider);
                    if (kind == null) continue;
                    if (!kind.StartsWith("?")) return ""; // zerbrechlich: kein Tor
                    if (h.collider.GetComponentInParent<HealthManager>() != null) continue; // Gegner
                    blocker = h.collider;
                }
                if (free > 0 || blocker == null) return "";
                string name = G.Path(blocker.transform);
                string key = Mod.CurrentScene + "|" + tp.name;
                if (!blockLogged.Contains(key)) { blockLogged.Add(key); Log.Info("Ausgang versperrt: " + tp.name + " -> " + tp.targetScene + " durch " + name); }
                return name;
            }
            catch { return ""; }
        }

        /// <summary>
        /// Verschlossene Türen: ein betrachtbares Objekt mit "Door" im Namen direkt an einer Tür (z. B. "Jiji Door" in Mistmund,
        /// "Eine Steintür mit einem einfachen Schloss"). Die Tür wird als verschlossen markiert, das Objekt verschwindet aus der Liste.
        /// </summary>
        void MarkLocked()
        {
            List<Target> remove = new List<Target>();
            foreach (Target d in targets)
            {
                if (!d.Exit || d.Kind != "door") continue;
                Vector2 dp = G.PosOf(d.Go);
                foreach (Target o in targets)
                {
                    if (o.Exit || o.Go == null || remove.Contains(o) || o.Kind.StartsWith("break")) continue;
                    if (o.Go.name.IndexOf("door", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (Vector2.Distance(G.PosOf(o.Go), dp) > 4f) continue;
                    d.Locked = true;
                    remove.Add(o);
                }
            }
            foreach (Target o in remove) targets.Remove(o);
        }

        // ---------- besuchte Räume (eigene Liste je Spielstand; PlayerData.scenesVisited ist am Anfang lückenhaft) ----------

        static readonly Dictionary<string, bool> seen = new Dictionary<string, bool>();
        static int seenProfile = -1;
        static string lastScene = "";

        static string SeenFile(int prof) { return System.IO.Path.Combine(Log.Dir, "besucht_spielstand" + prof + ".txt"); }

        static void LoadSeen(int prof)
        {
            if (prof == seenProfile) return;
            seenProfile = prof;
            seen.Clear();
            try
            {
                string f = SeenFile(prof);
                if (System.IO.File.Exists(f))
                    foreach (string l in System.IO.File.ReadAllLines(f)) if (l.Trim().Length > 0) seen[l.Trim()] = true;
            }
            catch (Exception e) { Log.Err("besucht lesen: " + e.Message); }
        }

        public static bool Seen(string scene)
        {
            GameManager gm = G.GM;
            if (gm == null) return false;
            LoadSeen(gm.profileID);
            return seen.ContainsKey(scene);
        }

        static void NoteScene(string scene)
        {
            string prev = lastScene;
            lastScene = scene;
            GameManager gm = G.GM;
            if (gm == null || gm.profileID <= 0) return;
            if (scene == "Menu_Title" || scene == "Pre_Menu_Intro" || scene == "Opening_Sequence" || scene == "Quit_To_Menu" || scene.StartsWith("Cinematic")) return;
            LoadSeen(gm.profileID);
            try
            {
                // neues Spiel in einem alten Speicherplatz: alte Liste verwerfen
                if (scene == "Tutorial_01" && prev == "Opening_Sequence")
                {
                    seen.Clear();
                    System.IO.File.WriteAllText(SeenFile(gm.profileID), "");
                }
                if (seen.ContainsKey(scene)) return;
                seen[scene] = true;
                System.IO.File.AppendAllText(SeenFile(gm.profileID), scene + "\r\n");
            }
            catch (Exception e) { Log.Err("besucht schreiben: " + e.Message); }
        }

        void AddObject(GameObject go, string kind, HashSet<GameObject> used)
        {
            if (used.Contains(go)) return;
            Vector2 p = G.PosOf(go);
            foreach (Target o in targets)
            {
                if (o.Go == null || o.Exit) continue;
                if (o.Kind == kind && Vector2.Distance(G.PosOf(o.Go), p) < 1.5f) return;
            }
            used.Add(go);
            Target t = new Target();
            t.Go = go;
            t.Kind = kind;
            t.Raw = G.Path(go.transform);
            string extra = kind == "npc" ? Fmt.CleanName(go.name) : "";
            if (extra.ToLowerInvariant().Contains("npc")) extra = "";
            t.Extra = extra;
            targets.Add(t);
        }

        // ---------- Erreichbarkeit ----------

        /// <summary>So nah muss ein Stehplatz an einem Ziel ohne eigenen Ausgangsbereich liegen.</summary>
        const float ObjectRadius = 3f;

        static List<Route.Step> PathFor(Target t)
        {
            Route.Field f = Route.Current;
            if (f == null) return null;
            Bounds? a = t.Exit ? t.Area : null;
            if (!a.HasValue) return f.PathTo(t.Point, ObjectRadius);
            // Türen: davor stehen; andere Ausgänge: berühren genügt (auch im Sprung oder Fall)
            if (t.Door) { List<Route.Step> d = f.PathTo(new Vector2(a.Value.center.x, a.Value.min.y), 1.5f); if (d != null) return d; }
            return f.PathTo(a.Value);
        }

        /// <summary>Ist das Ziel von hier erreichbar (laut Wegfeld)? null = noch unbekannt.</summary>
        bool? IsReachable(Target t)
        {
            t.BehindGate = false;
            if (!Route.UsableFor(G.Feet)) return null;
            Route.Field f = Route.Current;
            Bounds? a = t.Exit ? t.Area : null;
            int b = a.HasValue ? f.BlockTo(a.Value) : f.BlockTo(t.Point, ObjectRadius);
            t.BehindGate = b == 2;
            return b >= 0;
        }

        bool OnlyReachable { get { return Settings.On(Settings.OnlyReachable) && !Route.FailedFor(G.Feet); } }

        /// <summary>Ziele nach Entfernung; mit "Nur erreichbare Ziele" ohne die, die von hier aus nicht erreichbar sind.</summary>
        List<Target> Sorted()
        {
            List<Target> l = new List<Target>();
            List<Target> droppedExits = new List<Target>();
            bool anyExit = false;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Go.activeInHierarchy) continue;
                t.NoPath = false;
                if (OnlyReachable)
                {
                    bool? r = IsReachable(t);
                    if (r.HasValue && !r.Value) { if (t.Exit) droppedExits.Add(t); continue; }
                }
                if (t.Exit) anyExit = true;
                l.Add(t);
            }
            // Nie ohne Ausgang dastehen: findet das Wegfeld keinen, trotzdem alle Ausgänge anbieten (mit Hinweis)
            if (!anyExit)
                foreach (Target t in droppedExits) { t.NoPath = true; l.Add(t); }
            Vector2 c = G.Center;
            l.Sort(delegate (Target a, Target b) { return Vector2.Distance(a.Point, c).CompareTo(Vector2.Distance(b.Point, c)); });
            return l;
        }

        int HiddenCount()
        {
            int n = 0;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Go.activeInHierarchy) continue;
                bool? r = IsReachable(t);
                if (r.HasValue && !r.Value) n++;
            }
            return n;
        }

        string Describe(Target t, List<Target> sorted)
        {
            int idx = sorted.IndexOf(t);
            return t.Name + ", " + Fmt.DirectionDetailed(G.Center, t.Point) + ". " + (idx + 1) + Loc.T(" von ", " of ") + sorted.Count;
        }

        // Wartet auf das Wegfeld: 0 = nichts, 1 = Ziel wechseln (pendingDir), 2 = Navigator einschalten, 3 = Weg für Ziel, 4 = Weg ganz ansagen
        int pendingAction;
        int pendingDir;
        float pendingSince;

        void WaitForField(int action, int dir)
        {
            pendingAction = action;
            pendingDir = dir;
            pendingSince = G.Now;
            Route.Request(G.Feet);
        }

        void Toggle()
        {
            if (!Settings.On(Settings.Navigator)) { Speech.Say(Loc.T("Navigator ist im Mod-Menü ausgeschaltet.", "Navigator is turned off in the mod menu.")); return; }
            if (!G.HasHero) { Speech.Say(Loc.T("Kein Spiel geladen.", "No game loaded.")); return; }
            if (on) { on = false; route = null; pendingAction = 0; Speech.Say(Loc.T("Navigator aus", "Navigator off")); return; }
            if (OnlyReachable && !Route.UsableFor(G.Feet))
            {
                Speech.Say(Loc.T("Navigator an, suche erreichbare Ziele.", "Navigator on, looking for reachable targets."));
                WaitForField(2, 0);
                return;
            }
            DoToggleOn();
        }

        void DoToggleOn()
        {
            on = true;
            Refresh();
            List<Target> s = Sorted();
            if (current == null || !s.Contains(current)) current = DefaultTarget(s);
            if (current == null) { Speech.Say(NoTargetText()); return; }
            nextBeep = 0;
            arrived = false;
            Log.Info("Navigator an, Ziel " + current.Raw + " bei " + current.Point + ", Figur " + G.Center + (DeadEnd() ? ", Sackgasse" : ""));
            StartGuidance(Loc.T("Navigator an: ", "Navigator on: ") + Describe(current, s) + "." + DeadEndText(), false);
        }

        /// <summary>Raum hat Ausgänge, aber alle sind der Eingang: Sackgasse.</summary>
        public bool DeadEnd()
        {
            int exits = 0, entries = 0;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Exit || !t.Go.activeInHierarchy) continue;
                exits++;
                if (t.Entry) entries++;
            }
            return exits > 0 && exits == entries;
        }

        Target EntryExit()
        {
            foreach (Target t in targets) if (t.Exit && t.Entry && t.Go != null && t.Go.activeInHierarchy) return t;
            return null;
        }

        string DeadEndText()
        {
            return DeadEnd() ? Loc.T(" Dieser Raum ist eine Sackgasse: der einzige Ausgang ist der, durch den du gekommen bist.",
                " This room is a dead end: the only exit is the one you came in through.") : "";
        }

        string NoTargetText()
        {
            int hidden = HiddenCount();
            if (hidden > 0)
                return Loc.T("Von hier aus ist kein Ziel erreichbar. " + hidden + " weitere Ziele liegen in anderen Abschnitten. Vielleicht muss eine Tür zerschlagen werden; sonst hilft der Teleport mit Strg plus F8.",
                    "No target is reachable from here. " + hidden + " more targets are in other sections. Maybe a door has to be broken; otherwise the teleport with Control plus F8 helps.");
            return Loc.T("Kein Ziel in diesem Raum gefunden.", "No target found in this room.");
        }

        /// <summary>
        /// Nächster erreichbarer Ausgang in einen noch nicht besuchten Raum; sonst der nächste Ausgang, durch den du nicht
        /// hereingekommen bist; sonst der Eingang (Sackgasse); sonst das nächste Ziel weiter als 2 Meter.
        /// </summary>
        public Target DefaultTarget(List<Target> s)
        {
            // 0.5.1: zuerst der Hauptweg (vorher führte "noch nicht besucht" in Nebengebiete wie die Klippen oder die Nebelschlucht)
            foreach (Target t in s)
                if (t.Main && !t.Locked && !t.Blocked && !t.BehindGate && Vector2.Distance(t.Point, G.Center) > 2f) return t;
            // Hauptweg hinter einem Tor: zuerst zum nächsten Hebel oder Schalter, der ohne Tor erreichbar ist
            foreach (Target t in s)
                if (t.Main && t.BehindGate)
                    foreach (Target l in s)
                        if ((l.Kind == "lever" || l.Kind == "switch" || l.Kind == "toll") && !l.BehindGate && Vector2.Distance(l.Point, G.Center) > 2f) return l;
            Target goalItem = GoalItem(s);
            if (goalItem != null) return goalItem;
            foreach (Target t in s)
                if (t.Exit && !t.Entry && !t.Locked && !t.Blocked && !t.LogicClosed && t.Unvisited && !t.NoPath && !t.BehindGate && Vector2.Distance(t.Point, G.Center) > 2f) return t;
            foreach (Target t in s)
                if (t.Exit && !t.Entry && !t.Locked && !t.Blocked && !t.NoPath && !t.BehindGate && Vector2.Distance(t.Point, G.Center) > 2f) return t;
            foreach (Target t in s)
                if (t.Exit && !t.Blocked && Vector2.Distance(t.Point, G.Center) > 2f) return t;
            foreach (Target t in s)
                if (Vector2.Distance(t.Point, G.Center) > 2f) return t;
            return s.Count > 0 ? s[0] : null;
        }

        /// <summary>Ist das Ziel des Hauptwegs ein Gegenstand in diesem Raum: der nächste Gegenstand.</summary>
        Target GoalItem(List<Target> s)
        {
            Atlas.Plan p = Settings.On(Settings.MainPath) ? CurrentPlan() : null;
            if (p == null || !p.Here || !p.Goal.Item) return null;
            foreach (Target t in s) if (t.Kind == "item") return t;
            return null;
        }

        Atlas.Plan CurrentPlan()
        {
            string entry = "";
            try { HeroController h = G.Hero; if (h != null && h.sceneEntryGate != null) entry = h.sceneEntryGate.name; } catch { }
            return Atlas.Current(Mod.CurrentScene, entry);
        }

        // ---------- Hauptweg ansagen ----------

        float mainHintAt = -1f;
        string lastGoalSaid = "";

        /// <summary>Hauptweg ansagen: auf Wunsch (Strg+F6) ausführlich, beim Betreten eines Raums kurz.</summary>
        void SayMainPath(bool asked)
        {
            if (!Settings.On(Settings.MainPath) && !asked) return;
            Atlas.Plan p = CurrentPlan();
            if (p == null)
            {
                if (!asked) return;
                Speech.Say(Atlas.Known(Mod.CurrentScene)
                    ? Loc.T("Von hier aus erreiche ich kein Ziel des Hauptwegs. Vielleicht fehlt noch eine Fähigkeit, oder ein Tor öffnet sich erst von der anderen Seite. Probier Ausgänge, die noch nicht besucht sind.",
                        "I cannot reach a main path goal from here. Maybe an ability is still missing, or a gate opens only from the other side. Try exits you have not visited yet.")
                    : Loc.T("Diesen Raum kenne ich in der Raumkarte nicht. Geh zurück durch den Ausgang, durch den du gekommen bist; danach kann ich dir den Hauptweg sagen.",
                        "This room is not in my room map. Go back through the exit you came in; then I can tell you the main path."));
                return;
            }
            string goal = Atlas.GoalText(p);
            bool newGoal = goal != lastGoalSaid;
            lastGoalSaid = goal;
            if (p.Here)
            {
                string here = Loc.T(p.Goal.HereDe, p.Goal.HereEn);
                Speech.Queue(Loc.T("Hauptweg: " + goal + " ist in diesem Raum. ", "Main path: " + goal + " is in this room. ") + here);
                return;
            }
            Target exit = null;
            foreach (Target t in targets) if (t.Main && t.Go != null) { exit = t; break; }
            string where = exit != null ? KindName(exit.Kind) + ", " + Fmt.Direction(G.Center, exit.Point) : Loc.T("Ausgang " + p.Door, "exit " + p.Door);
            string rooms = p.Rooms == 1 ? Loc.T("im nächsten Raum", "in the next room") : Loc.T("noch " + p.Rooms + " Räume", p.Rooms + " rooms to go");
            string text;
            if (asked || newGoal)
                text = Loc.T((newGoal && !asked ? "Neues Ziel. " : "") + "Hauptweg zu " + goal + ", " + rooms + ": " + where + ".",
                    (newGoal && !asked ? "New goal. " : "") + "Main path to " + goal + ", " + rooms + ": " + where + ".");
            else text = Loc.T("Hauptweg: ", "Main path: ") + where + ", " + rooms + ".";
            if (exit != null && exit.Blocked) text += Loc.T(" Dieser Ausgang ist aber versperrt.", " But this exit is blocked.");
            if (exit != null && exit.Zone != "") text += Loc.T(" Er führt nach ", " It leads to ") + exit.Zone + ".";
            if (asked) Speech.Say(text + (on ? "" : Loc.T(" F8 schaltet den Navigator dorthin ein.", " F8 turns on the navigator to it.")));
            else Speech.Queue(text);
            Log.Info("Hauptweg: " + Mod.CurrentScene + " " + p.Door + " -> " + p.NextScene + ", Ziel " + p.Goal.Scene + ", " + p.Rooms + " Räume");
        }

        /// <summary>
        /// Für den Teleport: aktuelles Ziel, sonst der nächste Ausgang, durch den du nicht hereingekommen bist;
        /// gibt es keinen (Sackgasse), der Eingang (ohne Erreichbarkeitsfilter).
        /// </summary>
        public Target TeleportTarget()
        {
            if (on && current != null && current.Go != null) return current;
            if (targets.Count == 0) Refresh();
            Target best = null, entry = null;
            float bd = float.MaxValue;
            foreach (Target t in targets)
                if (t.Main && !t.Locked && !t.Blocked && t.Go != null && t.Go.activeInHierarchy) return t;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Exit || !t.Go.activeInHierarchy) continue;
                if (t.Locked || t.Blocked) continue;
                if (t.Entry) { entry = t; continue; }
                float d = Vector2.Distance(t.Point, G.Center) - (t.Unvisited ? 1000f : 0f);
                if (d < bd) { bd = d; best = t; }
            }
            return best ?? entry;
        }

        void Next(int d)
        {
            if (!G.HasHero) return;
            if (OnlyReachable && !Route.UsableFor(G.Feet))
            {
                Speech.Say(Loc.T("Suche erreichbare Ziele.", "Looking for reachable targets."));
                WaitForField(1, d);
                return;
            }
            DoNext(d);
        }

        void DoNext(int d)
        {
            route = null;
            Refresh();
            List<Target> s = Sorted();
            if (s.Count == 0) { Speech.Say(NoTargetText()); return; }
            int idx = current != null ? s.IndexOf(current) : -1;
            idx = idx < 0 ? 0 : (idx + d + s.Count) % s.Count;
            current = s[idx];
            if (!on && Settings.On(Settings.Navigator)) on = true;
            arrived = false;
            nextBeep = G.Now + 0.8f;
            Sfx.MenuClick();
            Log.Info("Navigator-Ziel " + current.Raw + " bei " + current.Point);
            StartGuidance(Describe(current, s), false);
        }

        /// <summary>Weg zum aktuellen Ziel aus dem Feld holen und den ersten Schritt (oder alle) ansagen.</summary>
        void StartGuidance(string intro, bool all)
        {
            if (current == null) { Speech.Say(intro); return; }
            if (Route.FailedFor(G.Feet))
            {
                route = null;
                on = true;
                arrived = false;
                Speech.Say(intro + ". " + Loc.T("Hier kann ich keinen Weg berechnen, der Peilton zeigt nur die Richtung.", "I cannot calculate a path here, the beacon only shows the direction."));
                return;
            }
            if (!Route.FreshFor(G.Feet))
            {
                Speech.Say(intro + (all ? "" : Loc.T(". Weg wird berechnet.", ". Calculating path.")));
                WaitForField(all ? 4 : 3, 0);
                return;
            }
            List<Route.Step> r = PathFor(current);
            lastRouteCalc = G.Now;
            offSince = -1f;
            Log.Info("Weg zu " + current.Raw + ": " + (r == null ? "keiner" : r.Count + " Schritte") + " (" + Route.LastInfo + ")");
            if (r == null)
            {
                Route.Current.WriteMap(current.Point, "kein Weg zu " + current.Raw);
                route = null;
                string msg = intro + ". " + Loc.T("Kein Weg gefunden, der Peilton zeigt nur die Richtung.", "No path found, the beacon only shows the direction.");
                if (current.NoPath || current.Exit) msg += Loc.T(" Strg plus F8 zweimal teleportiert dich dorthin.", " Control plus F8 twice teleports you there.");
                Target br = NearestBreakable(15f);
                if (br != null) msg += Loc.T(" Vielleicht muss " + br.Name + " " + Fmt.Direction(G.Center, br.Point) + " zerschlagen werden.",
                    " Maybe the " + br.Name + " " + Fmt.Direction(G.Center, br.Point) + " has to be broken.");
                Speech.Say(msg);
                return;
            }
            string gate = GateNote(r);
            stepAt = G.Now;
            route = r;
            routeIdx = 0;
            routeGo = current.Go;
            on = true;
            arrived = false;
            nextBeep = G.Now + 1f;
            if (Pilot.Auto) { if (r.Count > 0) lastStepText = Route.Describe(r[0]); return; } // Hinführen läuft: nicht jeden Schritt ansagen
            if (r.Count == 0) { Speech.Say(intro + ". " + Loc.T("Du bist schon dort.", "You are already there.")); return; }
            // Neuberechnung unterwegs: ist der erste Schritt derselbe wie zuletzt angesagt, nicht wieder "Neuer Weg" sagen
            string first = Route.Describe(r[0]);
            if (quietIfSame && first == lastStepText) { Log.V("Weg neu berechnet, gleicher Schritt"); return; }
            lastStepText = first;
            if (all)
            {
                List<string> parts = new List<string>();
                for (int i = 0; i < r.Count && i < 8; i++) parts.Add(Route.Describe(r[i]));
                string tail = r.Count > 8 ? Loc.T(". Danach weiter mit Strg plus F5.", ". After that, continue with Control plus F5.")
                    : Loc.T(". Der Peilton führt dich zu jedem Punkt.", ". The beacon leads you to each point.");
                Speech.Say(intro + ", " + r.Count + (r.Count == 1 ? Loc.T(" Schritt", " step") : Loc.T(" Schritte", " steps")) + ". " + string.Join(". ", parts.ToArray()) + gate + tail + GuideHint());
            }
            else Speech.Say(intro + ". " + DetourNote(r) + Loc.T("Zuerst: ", "First: ") + first + JumpHint(r[0]) + gate);
        }

        /// <summary>Führt der Weg durch ein Tor: sagen, und den nächsten erreichbaren Hebel nennen.</summary>
        string GateNote(List<Route.Step> r)
        {
            bool gate = false;
            foreach (Route.Step st in r) if (st.Block == 2) gate = true;
            if (!gate) return "";
            Target best = null;
            float bd = float.MaxValue;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Go.activeInHierarchy || (t.Kind != "lever" && t.Kind != "switch" && t.Kind != "toll")) continue;
                bool? ok = IsReachable(t);
                if (!ok.HasValue || !ok.Value || t.BehindGate) continue;
                float d = Vector2.Distance(t.Point, G.Center);
                if (d < bd) { bd = d; best = t; }
            }
            string s = Loc.T(". Unterwegs ist ein geschlossenes Tor", ". There is a closed gate on the way");
            if (best != null) return s + Loc.T(". Erreichbar ist: ", ". Within reach: ") + best.Name + ", " + Fmt.DirectionDetailed(G.Center, best.Point);
            return s + Loc.T(", einen Hebel dafür finde ich hier nicht", ", I find no lever for it here");
        }

        static string GuideHint()
        {
            if (!Settings.On(Settings.AutoGuide) || Settings.ExplainedGuide.Value >= 3) return "";
            Settings.ExplainedGuide.Value++;
            Settings.Save();
            return Loc.T(" Rechten Stick zur Seite gehalten oder Strg plus F7: Ich führe dich hin.", " Hold the right stick sideways or press Control plus F7: I will take you there.");
        }

        /// <summary>
        /// Führt der Weg zuerst in die Gegenrichtung des Ziels, das ausdrücklich sagen: der Peilton folgt dem Weg, nicht dem Ziel.
        /// (0.4.3: "Ziel rechts, aber es piept links" in Crossroads_14, wo der Weg über Plattformen erst nach links führt.)
        /// </summary>
        string DetourNote(List<Route.Step> r)
        {
            if (current == null || r.Count == 0) return "";
            float tdx = current.Point.x - G.Center.x;
            float sdx = r[0].To.x - r[0].From.x;
            if (Mathf.Abs(tdx) < 2f || Mathf.Abs(sdx) < 0.75f || Mathf.Sign(tdx) == Mathf.Sign(sdx)) return "";
            string away = sdx < 0 ? Loc.T("links", "left") : Loc.T("rechts", "right");
            return Loc.T("Der Weg führt zuerst nach " + away + ", weg vom Ziel; der Peilton folgt dem Weg. ",
                "The path first leads " + away + ", away from the target; the beacon follows the path. ");
        }

        string lastStepText = "";
        bool quietIfSame;

        void ProcessPending()
        {
            if (pendingAction == 0) return;
            if (G.Now - pendingSince > 15f) { pendingAction = 0; Speech.Say(Loc.T("Wegberechnung dauert zu lange, abgebrochen.", "Path calculation took too long, cancelled.")); return; }
            bool failed = Route.FailedFor(G.Feet) && !Route.Computing;
            if (!Route.FreshFor(G.Feet) && !failed)
            {
                if (!Route.Computing) Route.Request(G.Feet);
                return;
            }
            if (failed) Log.Info("Wegfeld hier nicht berechenbar, zeige alle Ziele ohne Weg");
            int a = pendingAction;
            pendingAction = 0;
            switch (a)
            {
                case 1: DoNext(pendingDir); break;
                case 2: DoToggleOn(); break;
                case 3: StartGuidance(Loc.T("Weg zu ", "Path to ") + (current != null ? current.Name : ""), false); break;
                case 4: StartGuidance(Loc.T("Weg zu ", "Path to ") + (current != null ? current.Name : ""), true); break;
                case 5: quietIfSame = true; StartGuidance(Loc.T("Neuer Weg", "New path"), false); quietIfSame = false; break;
            }
        }

        // ---------- Hinführen (Pilot.cs) ----------

        public int StepIndex { get { return routeIdx; } }
        public int StepCount { get { return route != null ? route.Count : 0; } }
        public bool Waiting { get { return pendingAction != 0; } }

        /// <summary>Aktueller Wegschritt für das Hinführen oder null (Weg wird gerechnet oder ist zu Ende).</summary>
        public Route.Step AutoStep()
        {
            return route != null && routeIdx < route.Count && pendingAction == 0 ? route[routeIdx] : null;
        }

        /// <summary>Bereich des Ausgangs, wenn das Ziel ein Ausgang ist.</summary>
        public Bounds? ExitArea() { return current != null && current.Exit ? current.Area : null; }

        /// <summary>Sprungschritt, den ein Sprung von hier aus meint, oder null.</summary>
        public Route.Step JumpStepHere()
        {
            if (!on || route == null || routeIdx >= route.Count) return null;
            Vector2 f = G.FeetNow;
            for (int j = routeIdx; j < route.Count && j <= routeIdx + 1; j++)
            {
                Route.Step st = route[j];
                if (st.K != Route.Kind.Jump && st.K != Route.Kind.DoubleJump) continue;
                if (Mathf.Abs(f.y - st.TakeOff.y) > 0.8f || Mathf.Abs(f.x - st.TakeOff.x) > 1.6f) return null;
                if (st.Dir != 0 && G.MoveDir == -st.Dir && Mathf.Abs(st.Around) < 0.9f) return null;
                if (j != routeIdx) { routeIdx = j; lastStepText = Route.Describe(st); }
                return st;
            }
            return null;
        }

        float sideHeld = -1f;
        bool toggleWait;
        float stepAt;

        void GuideInput(float now)
        {
            bool key = Keys.WithCtrl(Keys.F7);
            if (Settings.On(Settings.RouteRightStick) && (Keys.PadDown(Keys.RS_LEFT) || Keys.PadDown(Keys.RS_RIGHT)))
            {
                if (sideHeld < 0f) sideHeld = now;
                if (sideHeld > 0f && now - sideHeld > 0.8f && sideHeld < now + 1000f) { sideHeld = now + 100000f; key = true; }
            }
            else sideHeld = -1f;
            if (!key) return;
            if (Pilot.Auto) { Pilot.Cancel(Loc.T("Hinführen beendet.", "Guiding ended.")); return; }
            StartAuto();
        }

        void StartAuto()
        {
            if (!Settings.On(Settings.AutoGuide)) { Speech.Say(Loc.T("Hinführen ist im Mod-Menü ausgeschaltet.", "Guiding is turned off in the mod menu.")); return; }
            if (!G.HasHero || G.Quiet) { Speech.Say(Loc.T("Jetzt nicht möglich.", "Not possible right now.")); return; }
            if (!Settings.On(Settings.Navigator)) { Speech.Say(Loc.T("Navigator ist im Mod-Menü ausgeschaltet.", "Navigator is turned off in the mod menu.")); return; }
            Refresh();
            on = true;
            if (current == null) current = DefaultTarget(Sorted());
            if (current == null) { Speech.Say(NoTargetText()); return; }
            if (current.Blocked) { Speech.Say(current.Name); return; }
            Speech.Say(Loc.T("Ich führe dich: " + current.Name + ". Eigene Eingabe beendet es.", "Guiding you: " + current.Name + ". Any input of yours ends it."));
            route = null;
            arrived = false;
            Pilot.Start();
            WaitForField(3, 0);
        }

        // ---------- Sprungbegleitung (Landeton, Sprunghilfe) ----------

        /// <summary>Von der Sprunghilfe erzwungene Laufrichtung (-1..1) oder NaN; gilt nur kurz (assistUntil).</summary>
        public static float AssistMove = float.NaN;
        static float assistUntil;
        int airStep = -1;
        bool airTone, airAssist;
        Vector2 airStart;
        float airSince;

        /// <summary>Lenkung der Sprunghilfe (Stufe "lenken") in diesem Moment oder NaN; angewendet in Pilot.FixedPrefix.</summary>
        public static float AssistNow { get { return !float.IsNaN(AssistMove) && Time.realtimeSinceStartup < assistUntil ? AssistMove : float.NaN; } }

        /// <summary>
        /// In der Luft während eines Sprung- oder Fallschritts: einmal ein Landeton, sobald du über dem Landepunkt bist
        /// ("Richtung jetzt loslassen"). Mit der Sprunghilfe lenkt der Mod selbst zum Landepunkt und bremst dort.
        /// </summary>
        void AirGuide(Route.Step st, bool grounded)
        {
            AssistMove = float.NaN;
            if (Pilot.Auto || Pilot.Flying) { airStep = routeIdx; airTone = true; airAssist = false; return; }
            bool jumpy = st.K != Route.Kind.Walk && st.K != Route.Kind.WallJump;
            if (!jumpy || grounded)
            {
                if (grounded) airStep = -1;
                return;
            }
            float landX = st.Width > 0.01f ? st.LandX : st.To.x;
            if (airStep != routeIdx)
            {
                // neuer Sprung: nur begleiten, wenn er in der Nähe des Absprungs beginnt und nicht gegen die Richtung geht
                airStep = routeIdx;
                airTone = false;
                airStart = G.Feet;
                airSince = G.Now;
                Vector2 off = st.RunUp > 0.01f ? st.TakeOff : st.From;
                airAssist = (Vector2.Distance(G.Feet, off) < 2.5f || Vector2.Distance(G.Feet, st.From) < 1.5f) && (st.Dir == 0 || G.MoveDir != -st.Dir);
            }
            float ddx = landX - G.Feet.x;
            bool above = G.Feet.y > st.To.y - 0.2f;
            if (!airTone && above && (Mathf.Abs(ddx) < 0.4f || (st.Dir != 0 && st.Dir * ddx < 0)))
            {
                airTone = true;
                Sfx.LandNow();
            }
            if (!airAssist || !Settings.On(Settings.JumpAssist)) return;
            if (st.Dir != 0 && G.MoveDir == -st.Dir) { airAssist = false; return; } // Spieler lenkt bewusst dagegen
            // Um eine Kante herum oder unter der Landehöhe: der Flugbahn des Wegfinders folgen
            if (st.Arc != null && st.Arc.Count > 2 && Mathf.Abs(st.Around) > 0.9f)
            {
                float want = JumpPlan.Want(st, G.Now - airSince, G.Feet.y, G.Hero != null && G.Hero.cState.falling);
                float wd = want - G.Feet.x;
                AssistMove = Mathf.Abs(wd) < 0.1f ? 0f : Mathf.Sign(wd) * Mathf.Clamp(Mathf.Abs(wd) / 0.5f, 0.3f, 1f);
                assistUntil = Time.realtimeSinceStartup + 0.15f;
                return;
            }
            // Beim Hochspringen erst lenken, wenn die Füße über der Landehöhe sind (sonst an der Kante hängenbleiben)
            if (G.Feet.y < st.To.y + 0.15f && st.To.y > airStart.y + 0.4f) return;
            if (G.Feet.y < st.To.y - 0.6f) return; // schon zu tief, nichts mehr zu retten
            float a = Mathf.Abs(ddx);
            AssistMove = a < 0.1f ? 0f : Mathf.Sign(ddx) * Mathf.Clamp(a / 0.5f, 0.25f, 1f);
            assistUntil = Time.realtimeSinceStartup + 0.15f;
        }

        public override void Update()
        {
            float now = G.Now;
            AssistMove = float.NaN;
            bool gameMenus = G.GM == null || G.GM.isPaused || G.GM.gameState != GlobalEnums.GameState.PLAYING;
            if (!gameMenus)
            {
                if (Keys.WithCtrl(Keys.F5)) FindRoute(true);
                if (Settings.On(Settings.RouteRightStick) && (Keys.PadPressed(Keys.RS_LEFT) || Keys.PadPressed(Keys.RS_RIGHT))) FindRoute(true);
                GuideInput(now);
                if (Keys.WithCtrl(Keys.F6)) { Refresh(); SayMainPath(true); }
                if (Keys.Plain(Keys.F8)) Toggle();
                else if (Keys.WithShift(Keys.F8)) Next(1);
                // R3 schaltet nicht um, solange L3 gehalten wird (das ist die Teleport-Kombination)
                if (Settings.NavButton.Value == 0 && Keys.PadPressed(Keys.PAD_RS) && !Keys.PadDown(Keys.PAD_LS))
                {
                    // R3 kann der Anfang der Szenenbeschreibung sein (beide Sticks): dann erst beim Loslassen umschalten
                    if (SceneAI.ChordInUse) toggleWait = true; else Toggle();
                }
                if (toggleWait && Keys.PadDown(Keys.PAD_LS)) toggleWait = false;
                if (toggleWait && !Keys.PadDown(Keys.PAD_RS)) { toggleWait = false; Toggle(); }
                if (Settings.On(Settings.NavRightStick))
                {
                    if (Keys.PadPressed(Keys.RS_DOWN)) Next(1);
                    else if (Keys.PadPressed(Keys.RS_UP)) Next(-1);
                }
            }
            // Wegfeld im Hintergrund: selbstständig nur, solange der Navigator an ist
            Route.Update(on && Settings.On(Settings.Navigator));
            if (!G.HasHero) return;
            ProcessPending();
            if (now >= nextRefresh && !G.Quiet) { nextRefresh = now + 1.5f; Refresh(); }
            if (mainHintAt > 0 && now >= mainHintAt && !G.Quiet && !gameMenus)
            {
                mainHintAt = -1f;
                Refresh();
                SayMainPath(false);
            }
            if (!on || !Settings.On(Settings.Navigator) || G.Quiet) return;
            if (current == null || current.Go == null || !current.Go.activeInHierarchy)
            {
                if (current != null || routeGo != null)
                {
                    current = null;
                    route = null;
                    routeGo = null;
                    Speech.Say(Loc.T("Navigator-Ziel ist verschwunden.", "The navigator target is gone."));
                }
                else if (!hintedSelect) { hintedSelect = true; Speech.Queue(Loc.T("Navigator: Ziel wählen mit Umschalt plus F8 oder rechtem Stick.", "Navigator: choose a target with Shift plus F8 or the right stick.")); }
                return;
            }
            if (route != null && routeGo == current.Go) { FollowRoute(now); return; }
            if (pendingAction != 0) return; // Weg wird gerade berechnet
            Vector2 tp = current.Point;
            float dx = tp.x - G.Center.x, dy = tp.y - G.Center.y;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float reach = current.Exit ? 1.2f : 1.5f;
            if (arrived)
            {
                // Ankunft nur einmal sagen; Peilton erst wieder, wenn du dich entfernst
                if (dist > reach + 2.5f) arrived = false;
                return;
            }
            if (dist < reach)
            {
                Arrive();
                return;
            }
            if (now >= nextBeep)
            {
                Sfx.Beacon(Fmt.Pan(dx, 10f), dy, current.Exit);
                nextBeep = now + Mathf.Lerp(0.12f, 1.2f, Mathf.Clamp01(dist / 60f));
            }
        }

        void Arrive()
        {
            if (Pilot.Auto) Pilot.Cancel("");
            arrived = true;
            route = null;
            Sfx.TargetReached();
            string s = Loc.T("Ziel erreicht, ", "Target reached, ") + current.Name;
            string hint = current.Blocked ? Loc.T("Dieser Ausgang ist versperrt, ein Tor oder eine Wand steht davor. Sie öffnet sich erst später oder von der anderen Seite. Nimm einen anderen Ausgang; Strg plus F6 sagt den Hauptweg",
                "This exit is blocked, a gate or wall stands in front of it. It opens later or from the other side. Take another exit; Control plus F6 tells the main path")
                : current.Locked ? Loc.T("Diese Tür ist verschlossen. Das Spiel öffnet sie erst später, nimm einen anderen Ausgang. Nach oben drücken liest vor, was fehlt",
                "This door is locked. The game opens it later, take another exit. Press up to hear what is missing") : ExitHint(current.Kind);
            if (hint == "") hint = ActionHint(current.Kind);
            if (hint != "") s += ". " + hint;
            if (!current.Exit && DeadEnd())
            {
                Target e = EntryExit();
                if (e != null) s += Loc.T(". Hier geht es nicht weiter; danach zurück zum " + e.Name + ", " + Fmt.Direction(G.Center, e.Point),
                    ". This is a dead end; afterwards go back to the " + e.Name + ", " + Fmt.Direction(G.Center, e.Point));
            }
            Speech.Say(s);
        }

        /// <summary>Was an Zielen ohne eigene Taste zu tun ist (Glas, Felsen, Truhe, zerbrechliche Teile).</summary>
        public static string ActionHint(string kind)
        {
            switch (kind)
            {
                case "grub": return Loc.T("Darin ist eine gefangene Larve, die um Hilfe ruft. Zerschlag das Glas mit dem Nagel, dann ist sie frei",
                    "A trapped grub inside calls for help. Break the jar with your nail to free it");
                case "georock": return Loc.T("Mehrmals mit dem Nagel schlagen, dann fällt Geo heraus", "Hit it several times with your nail for geo");
                case "chest": return Loc.T("Mit dem Nagel schlagen zum Öffnen", "Hit it with your nail to open it");
                case "lever": return Loc.T("Mit dem Nagel schlagen, um den Hebel umzulegen", "Hit it with your nail to pull the lever");
                case "breakdoor":
                case "breakwall":
                case "breakboard": return Loc.T("Mit dem Nagel zerschlagen", "Break it with your nail");
            }
            return "";
        }

        /// <summary>Was an einem Ausgang zu tun ist (leer bei anderen Zielen).</summary>
        public static string ExitHint(string kind)
        {
            switch (kind)
            {
                case "door": return Loc.T("Nach oben drücken zum Betreten", "Press up to enter");
                case "exitleft": return Loc.T("Weiter nach links gehen", "Keep walking left");
                case "exitright": return Loc.T("Weiter nach rechts gehen", "Keep walking right");
                case "exittop": return Loc.T("Nach oben springen", "Jump upwards");
                case "exitbottom": return Loc.T("Hinunterfallen lassen", "Drop down");
            }
            return "";
        }

        // ---------- Wegfinder ----------

        /// <summary>Strg+F5 / rechter Stick zur Seite: ganzen Weg zum Ziel ansagen und führen.</summary>
        public void FindRoute(bool manual)
        {
            if (!G.HasHero) { Speech.Say(Loc.T("Kein Spiel geladen.", "No game loaded.")); return; }
            if (G.Quiet) { Speech.Say(Loc.T("Jetzt nicht möglich.", "Not possible right now.")); return; }
            if (!Settings.On(Settings.Navigator)) { Speech.Say(Loc.T("Navigator ist im Mod-Menü ausgeschaltet.", "Navigator is turned off in the mod menu.")); return; }
            on = true;
            if (!Route.UsableFor(G.Feet) || !Route.FreshFor(G.Feet))
            {
                Speech.Say(Loc.T("Suche Weg.", "Looking for a path."));
                if (current == null) { Refresh(); current = DefaultTarget(Sorted()); }
                WaitForField(current == null ? 2 : 4, 0);
                return;
            }
            Refresh();
            if (current == null) current = DefaultTarget(Sorted());
            if (current == null) { Speech.Say(NoTargetText()); return; }
            StartGuidance(Loc.T("Weg zu ", "Path to ") + current.Name, true);
        }

        Target NearestBreakable(float radius)
        {
            Target best = null;
            float bd = radius;
            foreach (Target t in targets)
            {
                if (t.Go == null || !t.Breakable) continue;
                float d = Vector2.Distance(t.Point, G.Center);
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        /// <summary>Erster Schritt des Wegs zum nächsten erreichbaren Ausgang (für den Wand-Hinweis), oder leer.</summary>
        public string NextStepHint()
        {
            if (!Route.FreshFor(G.Feet)) return "";
            List<Target> s = Sorted();
            Target t = (on && current != null) ? current : DefaultTarget(s);
            if (t == null) return "";
            List<Route.Step> r = PathFor(t);
            if (r == null || r.Count == 0) return "";
            return Loc.T("Weg zu " + t.Name + ", zuerst: ", "Path to " + t.Name + ", first: ") + Route.Describe(r[0]);
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        void Advance(int idx, float now)
        {
            routeIdx = idx;
            stepAt = now;
            offSince = -1f;
            Sfx.MenuClick();
            if (routeIdx < route.Count)
            {
                lastStepText = Route.Describe(route[routeIdx]);
                if (!Pilot.Auto) Speech.Say(lastStepText + JumpHint(route[routeIdx]));
            }
            nextBeep = now + 0.4f;
        }

        /// <summary>Zusatz bei Sprüngen: ohne Sprunghilfe auf den Landeton hinweisen (nur bei schmaler Fläche oder Falle).</summary>
        static string JumpHint(Route.Step st)
        {
            if (st.K == Route.Kind.Walk || st.K == Route.Kind.WallJump) return "";
            if (Settings.JumpAssist.Value == 2) return Loc.T(". Nur springen, den Rest macht die Sprunghilfe", ". Just jump, jump help does the rest");
            if (Settings.JumpAssist.Value == 1) return Loc.T(". Sprunghilfe lenkt", ". Jump help steers");
            bool tricky = (st.Width > 0.01f && st.Width < 3f) || !string.IsNullOrEmpty(st.Risk);
            if (!tricky || st.Dir == 0) return "";
            return Loc.T(". Richtung loslassen beim hohen Doppelton", ". Release the direction at the high double tone");
        }

        /// <summary>Nach einer Falle während eines Sprungschritts: einmal auf die Sprunghilfe hinweisen.</summary>
        int missedJumps;
        GameObject jumpOfferFor;

        /// <summary>Sprungschritt verfehlt: beim ersten Mal je Ziel den Teleport zum Ziel anbieten, beim zweiten Mal die Sprunghilfe.</summary>
        void JumpMissed()
        {
            missedJumps++;
            if (current != null && current.Go != jumpOfferFor && Settings.On(Settings.Teleport))
            {
                jumpOfferFor = current.Go;
                Speech.Queue(Loc.T("Sprung verfehlt. Zweimal Strg plus F8 teleportiert dich direkt zum Ziel " + current.Name + ".",
                    "Jump missed. Control plus F8 twice teleports you straight to the target " + current.Name + "."));
                return;
            }
            if (missedJumps >= 2) OnTrapReset();
        }

        /// <summary>Falle während der Wegführung (Säure, Stacheln): wie ein verfehlter Sprung behandeln.</summary>
        public void OnTrap()
        {
            if (route != null && on) JumpMissed();
        }

        public void OnTrapReset()
        {
            if (route == null || Settings.On(Settings.JumpAssist) || Settings.ExplainedJumpAssist.Value != 0) return;
            Settings.ExplainedJumpAssist.Value = 1;
            Settings.Save();
            Speech.Queue(Loc.T("Tipp: Wenn Sprünge nicht klappen: Im Mod-Menü gibt es die Erleichterung Sprunghilfe. Sie lenkt dich in der Luft genau zum Landepunkt oder übernimmt den ganzen Sprung. Und nach einer Falle bringt dich Strg plus Umschalt plus F8 zurück zur letzten sicheren Stelle.",
                "Tip: if jumps keep failing, the mod menu has the assist jump help. It steers you in the air exactly to the landing spot or does the whole jump. After a trap, Control plus Shift plus F8 takes you back to the last safe spot."));
        }

        void FollowRoute(float now)
        {
            if (routeIdx >= route.Count)
            {
                Arrive();
                return;
            }
            Route.Step st = route[routeIdx];
            if (Pilot.Flying) return; // Sprung läuft: erst nach der Landung weiterzählen
            HeroController h = G.Hero;
            bool grounded = h != null && h.cState.onGround;
            AirGuide(st, grounded);
            float dx = st.To.x - G.Feet.x, dy = st.To.y - G.Feet.y;
            bool reached;
            if (st.K == Route.Kind.Walk && st.Dir != 0) reached = Mathf.Abs(dy) < 1.0f && st.Dir * (G.Feet.x - st.To.x) >= -0.3f;
            else
            {
                // Sprung/Fall: angekommen, wenn du auf Zielhöhe stehst und am Zielpunkt vorbei bist oder nah dran
                // (0.4.1 verlangte 1 m genau; wer weiter sprang, galt als "vom Weg abgekommen")
                reached = Mathf.Abs(dx) < 1.0f && Mathf.Abs(dy) < 0.8f;
                if (!reached && st.Dir != 0) reached = Mathf.Abs(dy) < 1.0f && st.Dir * (G.Feet.x - st.To.x) >= -1.0f;
            }
            if (grounded && reached)
            {
                Advance(routeIdx + 1, now);
                return;
            }
            // schon auf einem späteren Abschnitt? Dann dorthin springen statt neu zu rechnen
            if (grounded)
                for (int j = routeIdx + 1; j < route.Count && j <= routeIdx + 3; j++)
                {
                    Route.Step sj = route[j];
                    if (Mathf.Abs(G.Feet.y - sj.From.y) < 1.0f && DistToSegment(G.Feet, sj.From, sj.To) < 0.8f)
                    {
                        Advance(j, now);
                        return;
                    }
                }
            // vom Weg abgekommen: im Hintergrund neu berechnen, dann "Neuer Weg" mit erstem Schritt
            float off = DistToSegment(G.Feet, st.From, st.To);
            if (Pilot.Auto)
            {
                // Hinführen: neben dem Weg gelandet, sofort neu rechnen
                bool missed = st.K != Route.Kind.Walk && Pilot.LandedAt > stepAt;
                if (grounded && (off > 1.2f || missed))
                {
                    if (offSince < 0) offSince = now;
                    if (now - offSince > 0.4f && pendingAction == 0 && Pilot.AllowRecalc())
                    {
                        Log.Info("Hinführen: neben dem Weg gelandet (" + off.ToString("0.0") + " m), rechne neu");
                        route = null;
                        Route.Invalidate();
                        WaitForField(5, 0);
                    }
                }
                else offSince = -1f;
                return;
            }
            if (grounded && off > 4f)
            {
                if (offSince < 0) offSince = now;
                if (now - offSince > 2.5f && now - lastRouteCalc > 5f && pendingAction == 0)
                {
                    lastRouteCalc = now;
                    Log.Info("Vom Weg abgekommen, rechne neu");
                    if (st.K != Route.Kind.Walk) JumpMissed();
                    WaitForField(5, 0);
                    route = null;
                    return;
                }
            }
            else offSince = -1f;
            if (now >= nextBeep)
            {
                Vector2 wp = st.To + new Vector2(0, 0.6f);
                float bdx = wp.x - G.Center.x, bdy = wp.y - G.Center.y;
                float dist = Mathf.Sqrt(bdx * bdx + bdy * bdy);
                Sfx.Beacon(Fmt.Pan(bdx, 6f), bdy, false);
                nextBeep = now + Mathf.Lerp(0.15f, 1.0f, Mathf.Clamp01(dist / 20f));
            }
        }

        public bool HasExitBelow(float x, float y)
        {
            foreach (Target t in targets)
            {
                if (!t.Exit || t.Go == null || t.Kind != "exitbottom") continue;
                Vector2 p = G.PosOf(t.Go);
                if (p.y < y && Mathf.Abs(p.x - x) < 6f) return true;
            }
            return false;
        }

        /// <summary>Die nächsten Ziele als kurze Sätze (für Umschalt+F5).</summary>
        public List<string> Nearest(int n)
        {
            if (targets.Count == 0) Refresh();
            List<string> r = new List<string>();
            List<Target> s = Sorted();
            for (int i = 0; i < s.Count && r.Count < n; i++)
                r.Add(s[i].Name + " " + Fmt.Direction(G.Center, s[i].Point));
            return r;
        }

        public List<Target> All { get { return targets; } }
    }
}
