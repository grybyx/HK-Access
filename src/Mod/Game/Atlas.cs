using System;
using System.Collections.Generic;
using UnityEngine;
using GlobalEnums;

namespace HKAccess
{
    /// <summary>
    /// Raumkarte des ganzen Spiels (HKAccess_Raumkarte.txt, aus den Daten von RandomizerMod erzeugt, LGPL-2.1) und der Hauptweg:
    /// eine Liste von Story-Zielen in der üblichen Reihenfolge. Das erste noch offene Ziel, das mit den aktuellen
    /// Fähigkeiten zu Fuß erreichbar ist, bestimmt den Ausgang, den der Navigator zuerst anbietet ("Hauptweg").
    /// Vereinfachung: keine Tricks, keine Hirschkäfer und Bänke, Zustände nur, soweit sie im Spielstand stehen.
    /// </summary>
    public static class Atlas
    {
        class Node
        {
            public char K; // 'o' oder, 'a' und, 't' Begriff
            public string S;
            public Node[] Kids;
        }

        class Door
        {
            public string Scene, Name, ToScene, ToDoor;
            public char Sides;
            public Node Cond;
        }

        public class Goal
        {
            public string Scene;
            public Func<bool> Done;
            public string[] Keys; // "Blatt:Schlüssel" für den Namen aus dem Spiel
            public string De, En; // Ersatz, wenn das Spiel keinen Namen liefert
            public string HereDe, HereEn; // Hinweis im Zielraum
            public bool Item;

            public string Name
            {
                get
                {
                    if (Keys != null)
                        foreach (string k in Keys)
                        {
                            int c = k.IndexOf(':');
                            string s = GameText(k.Substring(c + 1), k.Substring(0, c));
                            if (s != "") return s;
                        }
                    return Loc.T(De, En);
                }
            }
        }

        public class Plan
        {
            public Goal Goal;
            /// <summary>Tür im aktuellen Raum, durch die der Hauptweg führt (leer, wenn das Ziel hier ist).</summary>
            public string Door = "";
            public int Rooms;
            public bool Here;
            public string NextScene = "";
        }

        static Dictionary<string, Dictionary<string, Door>> rooms;
        static Dictionary<string, string[]> zones;
        static List<Goal> goals;
        static readonly Dictionary<string, int> pdCache = new Dictionary<string, int>();

        /// <summary>Raumkarte aus HKAccess_Raumkarte.txt im Mod-Ordner (LGPL-2.1, aus RandomizerMod erzeugt).</summary>
        static void Load()
        {
            if (rooms != null) return;
            rooms = new Dictionary<string, Dictionary<string, Door>>();
            zones = new Dictionary<string, string[]>();
            BuildGoals();
            int bad = 0, doors = 0;
            string file = System.IO.Path.Combine(Mod.Dir ?? "", "HKAccess_Raumkarte.txt");
            string[] lines;
            try { lines = System.IO.File.ReadAllLines(file, System.Text.Encoding.UTF8); }
            catch (Exception e) { Log.Err("Raumkarte fehlt (" + file + "): " + e.Message + ". Ohne sie gibt es keinen Hauptweg."); return; }
            foreach (string raw in lines)
            {
                string l = raw.Trim();
                if (l.Length < 3 || l[0] == '#') continue;
                try
                {
                    if (l.StartsWith("R|"))
                    {
                        string[] z = l.Substring(2).Split('=');
                        if (z.Length == 3) zones[z[0]] = new[] { z[1], z[2] };
                        continue;
                    }
                    if (!l.StartsWith("D|")) continue;
                    string[] p = l.Substring(2).Split(new[] { '|' }, 6);
                    Door d = new Door();
                    d.Scene = p[0]; d.Name = p[1]; d.ToScene = p[2]; d.ToDoor = p[3]; d.Sides = p[4].Length > 0 ? p[4][0] : 'B';
                    d.Cond = Parse(p[5]);
                    Dictionary<string, Door> r;
                    if (!rooms.TryGetValue(d.Scene, out r)) { r = new Dictionary<string, Door>(); rooms[d.Scene] = r; }
                    r[d.Name] = d;
                    doors++;
                }
                catch { bad++; }
            }
            Log.Info("Raumkarte: " + rooms.Count + " Räume, " + doors + " Türen" + (bad > 0 ? ", " + bad + " fehlerhaft" : ""));
        }

        // ---------- Bedingungen ----------

        static Node Parse(string s)
        {
            int i = 0;
            Node n = ParseOr(s, ref i);
            return n;
        }

        static Node ParseOr(string s, ref int i)
        {
            List<Node> k = new List<Node>();
            k.Add(ParseAnd(s, ref i));
            while (i < s.Length && s[i] == '|') { i++; k.Add(ParseAnd(s, ref i)); }
            if (k.Count == 1) return k[0];
            Node n = new Node(); n.K = 'o'; n.Kids = k.ToArray(); return n;
        }

        static Node ParseAnd(string s, ref int i)
        {
            List<Node> k = new List<Node>();
            k.Add(ParseAtom(s, ref i));
            while (i < s.Length && s[i] == '+') { i++; k.Add(ParseAtom(s, ref i)); }
            if (k.Count == 1) return k[0];
            Node n = new Node(); n.K = 'a'; n.Kids = k.ToArray(); return n;
        }

        static Node ParseAtom(string s, ref int i)
        {
            if (i < s.Length && s[i] == '(')
            {
                i++;
                Node inner = ParseOr(s, ref i);
                if (i < s.Length && s[i] == ')') i++;
                return inner;
            }
            int st = i;
            while (i < s.Length && s[i] != '|' && s[i] != '+' && s[i] != ')') i++;
            Node n = new Node(); n.K = 't'; n.S = s.Substring(st, i - st);
            return n;
        }

        static bool Eval(Node n, HashSet<string> reached)
        {
            if (n.K == 'o') { foreach (Node k in n.Kids) if (Eval(k, reached)) return true; return false; }
            if (n.K == 'a') { foreach (Node k in n.Kids) if (!Eval(k, reached)) return false; return true; }
            return Term(n.S, reached);
        }

        static bool Term(string t, HashSet<string> reached)
        {
            if (t == "1") return true;
            if (t == "0" || t.Length == 0) return false;
            if (t == "@*") return reached.Count > 0;
            if (t[0] == '@') return reached.Contains(t.Substring(1));
            if (t.StartsWith("b:")) return PdBool(t.Substring(2));
            if (t.StartsWith("i:"))
            {
                int gt = t.IndexOf('>');
                if (gt < 0) return PdInt(t.Substring(2)) > 0;
                int v; int.TryParse(t.Substring(gt + 1), out v);
                return PdInt(t.Substring(2, gt - 2)) > v;
            }
            if (t == "SP") return PdInt("fireballLevel") > 0 || PdInt("screamLevel") > 0 || PdInt("quakeLevel") > 0;
            if (t == "D1") return Dreamers() >= 1;
            if (t == "D3") return Dreamers() >= 3;
            return false;
        }

        static int Dreamers()
        {
            return (PdBool("lurienDefeated") ? 1 : 0) + (PdBool("monomonDefeated") ? 1 : 0) + (PdBool("hegemolDefeated") ? 1 : 0);
        }

        static bool PdBool(string name)
        {
            int v;
            if (pdCache.TryGetValue(name, out v)) return v != 0;
            v = 0;
            try { PlayerData pd = G.PD; if (pd != null && pd.GetBool(name)) v = 1; } catch { }
            pdCache[name] = v;
            return v != 0;
        }

        static int PdInt(string name)
        {
            int v;
            string k = "#" + name;
            if (pdCache.TryGetValue(k, out v)) return v;
            v = 0;
            try { PlayerData pd = G.PD; if (pd != null) v = pd.GetInt(name); } catch { }
            pdCache[k] = v;
            return v;
        }

        // ---------- Räume ----------

        public static bool Known(string scene)
        {
            Load();
            return scene != null && rooms.ContainsKey(scene);
        }

        /// <summary>Türen, die von der Eingangstür aus laut Spiellogik erreichbar sind (ohne Eingang: vom Raum allgemein).</summary>
        static HashSet<string> Closure(string scene, string entry)
        {
            HashSet<string> r = new HashSet<string>();
            Dictionary<string, Door> room;
            if (!rooms.TryGetValue(scene, out room)) return r;
            if (!string.IsNullOrEmpty(entry) && room.ContainsKey(entry)) r.Add(entry);
            else r.Add("*");
            bool changed = true;
            int guard = 0;
            while (changed && guard++ < 50)
            {
                changed = false;
                foreach (Door d in room.Values)
                {
                    if (r.Contains(d.Name)) continue;
                    if (Eval(d.Cond, r)) { r.Add(d.Name); changed = true; }
                }
            }
            r.Remove("*");
            return r;
        }

        /// <summary>Ist diese Tür von der Eingangstür aus laut Spiellogik passierbar? null = Raum unbekannt.</summary>
        public static bool? Open(string scene, string entry, string door)
        {
            Load();
            if (!Known(scene) || !rooms[scene].ContainsKey(door)) return null;
            pdCache.Clear();
            return Closure(scene, entry).Contains(door);
        }

        /// <summary>Wohin eine Tür führt: "Raum|Tür", oder leer.</summary>
        public static string Target(string scene, string door)
        {
            Load();
            if (!Known(scene) || !rooms[scene].ContainsKey(door)) return "";
            Door d = rooms[scene][door];
            return d.ToScene + "|" + d.ToDoor;
        }

        /// <summary>Name des Gebiets (wie im Spiel), oder leer.</summary>
        public static string ZoneName(string scene)
        {
            Load();
            string[] z;
            if (scene == null || !zones.TryGetValue(scene, out z)) return "";
            try
            {
                MapZone mz = (MapZone)Enum.Parse(typeof(MapZone), z[0], true);
                string s = G.GM != null ? G.GM.GetFormattedMapZoneString(mz) : null;
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("#")) return G.Clean(s);
            }
            catch { }
            return z[1];
        }

        public static string ZoneKey(string scene)
        {
            Load();
            string[] z;
            return scene != null && zones.TryGetValue(scene, out z) ? z[0] : "";
        }

        // ---------- Hauptweg ----------

        static string cacheKey = "";
        static float cacheAt = -100f;
        static Plan cachePlan;

        /// <summary>Hauptweg vom aktuellen Raum (höchstens alle 3 Sekunden neu berechnet).</summary>
        public static Plan Current(string scene, string entry)
        {
            Load();
            string key = scene + "|" + entry;
            if (key == cacheKey && G.Now - cacheAt < 3f) return cachePlan;
            cacheKey = key; cacheAt = G.Now;
            try { cachePlan = Compute(scene, entry); }
            catch (Exception e) { Log.Err("Hauptweg: " + e.Message); cachePlan = null; }
            return cachePlan;
        }

        public static void Invalidate() { cacheAt = -100f; }

        static Plan Compute(string scene, string entry)
        {
            pdCache.Clear();
            if (!Known(scene)) return null;
            List<Goal> open = new List<Goal>();
            foreach (Goal g in goals)
            {
                bool done = false;
                try { done = g.Done(); } catch { }
                if (!done) open.Add(g);
            }
            if (open.Count == 0) return null;
            foreach (Goal g in open)
                if (g.Scene == scene) { Plan h = new Plan(); h.Goal = g; h.Here = true; return h; }
            // Breitensuche über (Raum, Eingangstür); Kosten = Anzahl Raumwechsel
            string start = scene + "|" + (entry ?? "");
            Dictionary<string, string> prev = new Dictionary<string, string>();
            Dictionary<string, string> viaDoor = new Dictionary<string, string>();
            Dictionary<string, int> dist = new Dictionary<string, int>();
            Dictionary<string, string> firstIn = new Dictionary<string, string>(); // Raum -> erster erreichter Zustand
            Queue<string> q = new Queue<string>();
            prev[start] = null; dist[start] = 0; q.Enqueue(start);
            int guard = 0;
            while (q.Count > 0 && guard++ < 20000)
            {
                string st = q.Dequeue();
                int bar = st.IndexOf('|');
                string s = st.Substring(0, bar), e = st.Substring(bar + 1);
                if (!firstIn.ContainsKey(s)) firstIn[s] = st;
                Dictionary<string, Door> room = rooms[s];
                foreach (string dn in Closure(s, e))
                {
                    Door d = room[dn];
                    if (string.IsNullOrEmpty(d.ToScene) || d.Sides == 'I') continue;
                    Dictionary<string, Door> tr;
                    Door td;
                    if (!rooms.TryGetValue(d.ToScene, out tr) || !tr.TryGetValue(d.ToDoor, out td) || td.Sides == 'O') continue;
                    string ns = d.ToScene + "|" + d.ToDoor;
                    if (prev.ContainsKey(ns)) continue;
                    prev[ns] = st; viaDoor[ns] = dn; dist[ns] = dist[st] + 1;
                    q.Enqueue(ns);
                }
            }
            foreach (Goal g in open)
            {
                string reached;
                if (!firstIn.TryGetValue(g.Scene, out reached)) continue;
                string cur = reached, first = null, next = null;
                while (prev[cur] != null && prev[cur] != start) cur = prev[cur];
                if (prev[cur] == start) { first = viaDoor[cur]; next = cur.Substring(0, cur.IndexOf('|')); }
                if (first == null) continue;
                Plan p = new Plan();
                p.Goal = g; p.Door = first; p.Rooms = dist[reached]; p.NextScene = next;
                return p;
            }
            return null;
        }

        static string GameText(string key, string sheet)
        {
            try
            {
                string s = TeamCherry.Localization.Language.Get(key, sheet);
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("#") && !s.StartsWith("!") && s != key) return G.Clean(s);
            }
            catch { }
            return "";
        }

        static Goal Add(string scene, Func<bool> done, string[] keys, string de, string en, string hereDe, string hereEn, bool item)
        {
            Goal g = new Goal();
            g.Scene = scene; g.Done = done; g.Keys = keys; g.De = de; g.En = en; g.HereDe = hereDe; g.HereEn = hereEn; g.Item = item;
            goals.Add(g);
            return g;
        }

        static bool Visited(string scene)
        {
            if (Mod.CurrentScene == scene) return true;
            if (Navigator.Seen(scene)) return true;
            try { PlayerData pd = G.PD; return pd != null && pd.scenesVisited != null && pd.scenesVisited.Contains(scene); } catch { return false; }
        }

        /// <summary>Story-Ziele in der üblichen Reihenfolge eines ersten Durchgangs.</summary>
        static void BuildGoals()
        {
            goals = new List<Goal>();
            const string itemHereDe = "Der Gegenstand liegt in diesem Raum. Der Navigator führt dich als Gegenstand hin.";
            const string itemHereEn = "The item is in this room. The navigator leads you to it as an item.";
            Add("Town", delegate { return Visited("Town"); }, null, "die Stadt an der Oberfläche", "the town on the surface",
                "", "", false);
            Add("Crossroads_10", delegate { return PdBool("falseKnightDefeated"); }, new[] { "Journal:NAME_FALSE_KNIGHT" },
                "den ersten großen Boss, einen gepanzerten Ritter", "False Knight",
                "Hier wartet der Boss. Er springt auf dich zu und schlägt mit der Keule auf den Boden; die Welle am Boden überspringst du. Fällt er um, schlag auf seinen Kopf.",
                "The boss waits here. He leaps at you and slams his mace into the ground; jump over the shockwave. When he falls over, hit his head.", false);
            Add("Crossroads_ShamanTemple", delegate { return PdInt("fireballLevel") > 0; }, new[] { "UI:INV_NAME_SPELL_FIREBALL1" },
                "den ersten Zauber beim Schnecken-Schamanen", "Vengeful Spirit",
                "Der Zauber liegt in diesem Raum, beim Schnecken-Schamanen. Sprich mit ihm und heb den Gegenstand auf.",
                "The spell is in this room, with the snail shaman. Talk to him and pick up the item.", true);
            Add("Fungus1_04", delegate { return PdBool("hasDash"); }, new[] { "UI:INV_NAME_DASH" },
                "den Umhang zum Sprinten", "Mothwing Cloak",
                "Hier kämpfst du gegen Hornet; danach liegt der Umhang zum Sprinten im Raum.",
                "You fight Hornet here; afterwards the cloak for dashing lies in this room.", true);
            Add("Fungus2_14", delegate { return PdBool("hasWalljump"); }, new[] { "UI:INV_NAME_WALLJUMP" },
                "die Klaue für Wandsprünge", "Mantis Claw", itemHereDe, itemHereEn, true);
            Add("Ruins1_24", delegate { return PdInt("quakeLevel") > 0; }, new[] { "UI:INV_NAME_SPELL_QUAKE1" },
                "den Sturzangriff nach unten, beim Seelenmeister", "Desolate Dive",
                "Hier wartet der Seelenmeister. Danach liegt der Zauber im Raum.", "The Soul Master waits here. Afterwards the spell lies in this room.", true);
            Add("Town", delegate { return PdBool("hasLantern") || PdInt("geo") < 1800; }, new[] { "UI:INV_NAME_LANTERN" },
                "die Laterne aus dem Laden in der Stadt, 1800 Geo", "Lumafly Lantern",
                "Die Laterne kaufst du im Laden in dieser Stadt, für 1800 Geo.", "Buy the lantern in the shop in this town, for 1800 geo.", false);
            Add("Mines_31", delegate { return PdBool("hasSuperDash"); }, new[] { "UI:INV_NAME_SUPERDASH" },
                "das Kristallherz", "Crystal Heart", itemHereDe, itemHereEn, true);
            Add("Waterways_13", delegate { return PdBool("hasAcidArmour"); }, new[] { "UI:INV_NAME_ACIDARMOUR" },
                "den Schutz gegen Säure", "Isma's Tear", itemHereDe, itemHereEn, true);
            Add("Abyss_21", delegate { return PdBool("hasDoubleJump"); }, new[] { "UI:INV_NAME_DOUBLEJUMP" },
                "die Flügel für den Doppelsprung", "Monarch Wings", itemHereDe, itemHereEn, true);
            Add("RestingGrounds_04", delegate { return PdBool("hasDreamNail"); }, new[] { "UI:INV_NAME_DREAMNAIL_A" },
                "den Traumnagel", "Dream Nail", itemHereDe, itemHereEn, true);
            Add("Ruins2_Watcher_Room", delegate { return PdBool("lurienDefeated"); }, null, "den Träumer Lurien", "the dreamer Lurien",
                "Der Träumer schläft in diesem Raum. Schlag ihn mit dem Traumnagel.", "The dreamer sleeps in this room. Strike him with the Dream Nail.", false);
            Add("Fungus3_archive_02", delegate { return PdBool("monomonDefeated"); }, null, "die Träumerin Monomon", "the dreamer Monomon",
                "Die Träumerin schläft in diesem Raum. Schlag sie mit dem Traumnagel.", "The dreamer sleeps in this room. Strike her with the Dream Nail.", false);
            Add("Deepnest_Spider_Town", delegate { return PdBool("hegemolDefeated"); }, null, "die Träumerin Herrah", "the dreamer Herrah",
                "Die Träumerin schläft in diesem Raum. Schlag sie mit dem Traumnagel.", "The dreamer sleeps in this room. Strike her with the Dream Nail.", false);
            Add("Room_temple", delegate { return PdBool("killedHollowKnight"); }, null, "den Tempel des Schwarzen Eis", "the Black Egg Temple",
                "Die Tür zum letzten Kampf öffnet sich, wenn alle drei Träumer besiegt sind.", "The door to the final fight opens once all three dreamers are defeated.", false);
        }

        /// <summary>Kurzer Text: Ziel des Hauptwegs.</summary>
        public static string GoalText(Plan p)
        {
            if (p == null || p.Goal == null) return "";
            return p.Goal.Name;
        }
    }
}
