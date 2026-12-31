using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Wegfinder: Raster (0,5 Meter) über den ganzen Raum, volle Erkundung mit Laufen, Fallen, Springen, Doppelsprung, Sprint in der Luft
    /// und (mit Mantis-Klaue) Wandsprung, mit den Bewegungswerten des Spiels. Zerbrechliche Wände und Tore kennt er als solche.
    /// Das Ergebnis ("Feld") sagt für jedes Ziel, ob es von hier erreichbar ist, und liefert den Weg dorthin.
    /// Gerechnet wird im Hintergrund in Zeitscheiben (wenige Millisekunden pro Bild), damit das Spiel nicht ruckelt.
    /// Bewegliche Plattformen, Aufzüge und Pogo-Sprünge kennt er nicht.
    /// </summary>
    public static class Route
    {
        public enum Kind { Walk, Drop, Jump, DoubleJump, WallJump }

        public class Step
        {
            public Kind K;
            public Vector2 From, To; // Fußpunkte
            public int Dir;
            /// <summary>Sprung/Fall: Breite der Landefläche in Metern, Mitte der sicheren Landung (x), Falle daneben ("" = keine).</summary>
            public float Width, LandX;
            /// <summary>Kurzes Laufstück vor dem Sprung, in den Sprung übernommen (Meter); TakeOff = eigentlicher Absprung.</summary>
            public float RunUp;
            public Vector2 TakeOff;
            public string Risk = "";
            /// <summary>Flugbahn (Fußpunkte im Abstand von etwa 0,06 s), nur bei Sprung und Fall.</summary>
            public List<Vector2> Arc;
            /// <summary>Höchster Punkt; seitlicher Umweg um eine Kante (Meter mit Vorzeichen, 0 = keiner).</summary>
            public float PeakY, Around;
            public bool Dash;
            /// <summary>Zeitpunkt von Sprint und Doppelsprung in Physikschritten nach dem Absprung (-1 = keiner).</summary>
            public int DashTick = -1, DashDir, DoubleTick = -1;
            /// <summary>Endet in der Luft (Ausgang oben oder unten).</summary>
            public bool InAir;
            /// <summary>1 = etwas Zerbrechliches ist im Weg, 2 = ein Tor, 3 = Ranke kappen und mit der Plattform hinunterfahren.</summary>
            public int Block;
        }

        public static string LastInfo = "";
        /// <summary>Nur für den Prüfstand: Rohschritte ohne Zusammenfassen.</summary>
        public static bool DebugRaw;
        static Field current, building;

        public static Field Current { get { return current; } }

        // Letzter Fehlschlag: an derselben Stelle nicht sofort wieder rechnen (in 0.4.0 lief das 15-mal pro Sekunde)
        static float failedAt = -100f;
        static Vector2 failedOrigin;
        static string failedScene = "";

        /// <summary>Hier ist die Berechnung gerade fehlgeschlagen (gleiche Szene, 1,5 m, letzte 5 Sekunden).</summary>
        public static bool FailedFor(Vector2 feet)
        {
            return failedScene == Mod.CurrentScene && Vector2.Distance(failedOrigin, feet) < 1.5f && Time.realtimeSinceStartup - failedAt < 5f;
        }
        public static bool Computing { get { return building != null; } }

        /// <summary>Feld passt zur aktuellen Position (gleiche Szene, höchstens 1,5 m entfernt, jünger als 20 s).</summary>
        public static bool FreshFor(Vector2 feet)
        {
            return current != null && current.Scene == Mod.CurrentScene && Vector2.Distance(current.Origin, feet) < 1.5f
                && Time.realtimeSinceStartup - current.Finished < 20f;
        }

        /// <summary>Feld für Erreichbarkeit brauchbar (gleiche Szene, höchstens 6 m entfernt, jünger als 40 s).</summary>
        public static bool UsableFor(Vector2 feet)
        {
            return current != null && current.Scene == Mod.CurrentScene && Vector2.Distance(current.Origin, feet) < 6f
                && Time.realtimeSinceStartup - current.Finished < 40f;
        }

        public static void Invalidate()
        {
            current = null;
            building = null;
        }

        /// <summary>Neues Feld ab hier anstoßen (wenn nicht schon eines für diese Stelle gerechnet wird).</summary>
        public static void Request(Vector2 feet)
        {
            if (building != null && Vector2.Distance(building.Origin, feet) < 1.5f && building.Scene == Mod.CurrentScene) return;
            if (FailedFor(feet)) return;
            building = new Field(feet);
        }

        /// <summary>Jedes Bild: Hintergrundrechnung fortsetzen. auto = bei Bewegung selbst neu anstoßen.</summary>
        public static void Update(bool auto)
        {
            HeroController h = G.Hero;
            if (auto && building == null && h != null && !G.Quiet && h.cState.onGround)
            {
                bool need = current == null || current.Scene != Mod.CurrentScene
                    || Vector2.Distance(current.Origin, G.Feet) > 4f || Time.realtimeSinceStartup - current.Finished > 30f;
                if (need && !FailedFor(G.Feet)) building = new Field(G.Feet);
            }
            if (building == null) return;
            if (building.Scene != Mod.CurrentScene) { building = null; return; }
            try
            {
                if (building.Step(3f))
                {
                    current = building.Failed ? current : building;
                    if (building.Failed)
                    {
                        failedAt = Time.realtimeSinceStartup;
                        failedOrigin = building.Origin;
                        failedScene = building.Scene;
                        Log.Info("Wegfeld fehlgeschlagen bei " + building.Origin + ": " + building.Info);
                    }
                    else Log.V("Wegfeld fertig: " + building.Info);
                    LastInfo = building.Info;
                    building = null;
                }
            }
            catch (Exception e)
            {
                Mod.Error("Wegfeld", e);
                building = null;
            }
        }

        /// <summary>Sofort rechnen (blockierend), für ausdrückliche Anfragen.</summary>
        public static Field ComputeNow(Vector2 feet)
        {
            Field f = new Field(feet);
            f.Step(float.MaxValue);
            LastInfo = f.Info;
            if (f.Failed) { failedAt = Time.realtimeSinceStartup; failedOrigin = f.Origin; failedScene = f.Scene; }
            Log.Info("Wegfinder: " + f.Info);
            if (!f.Failed) { current = f; building = null; }
            return f.Failed ? null : f;
        }

        /// <summary>Weg von den Füßen zum Ziel. Null, wenn keiner gefunden wurde.</summary>
        public static List<Step> Find(Vector2 feet, Vector2 goal)
        {
            Field f = FreshFor(feet) ? current : ComputeNow(feet);
            if (f == null) return null;
            return f.PathTo(goal, 4f);
        }

        // ---------- Hindernisse ----------

        public const byte Free = 0, Hard = 1, Soft = 2, Shut = 3;

        /// <summary>
        /// Art eines Gelände-Kolliders nach seinem Objektpfad (alle Namen aus den Spieldateien geprüft):
        /// Hard = fest, Soft = zerbrechlich oder einstürzend (man kommt hindurch), Shut = Tor, Gitter oder Schiebewand (öffnet Hebel, Maut oder Kampfende).
        /// </summary>
        public static byte Classify(string path, bool quake)
        {
            string p = (path ?? "").ToLowerInvariant().Replace('_', ' ');
            if (p.IndexOf("scenemap") >= 0) return Hard; // Kacheln
            if (p.IndexOf("quake floor") >= 0 || p.IndexOf("loose floor") >= 0) return quake ? Soft : Hard;
            if (p.IndexOf("one way wall") >= 0 || p.IndexOf("breakable wall") >= 0 || p.IndexOf("break wall") >= 0 || p.IndexOf("break floor") >= 0
                || p.IndexOf("tute door") >= 0 || p.IndexOf("collapser") >= 0 || p.IndexOf("main gate/door") >= 0 || p.IndexOf("plank") >= 0) return Soft;
            int sl = p.LastIndexOf('/');
            string own = sl >= 0 ? p.Substring(sl + 1) : p;
            if (own.IndexOf("raising pillar") >= 0 || p.IndexOf("blocker/") >= 0) return Shut; // Säule am Schamanenhügel, alter Baldur im Tunnel
            if (own.IndexOf("gate") >= 0 || own.IndexOf("sliding wall") >= 0 || own.IndexOf("full wall") >= 0) return Shut;
            return Hard;
        }

        // ---------------------------------------------------------------------------------------

        /// <summary>
        /// Wegfeld für den ganzen Raum. Raster 0,5 m; Bewegung in Zeitschritten von 0,06 s mit den echten Werten des Spiels
        /// (Lauftempo 8,3, Sprungtempo 16,65 über 10 Physikschritte, Schwerkraft 47,4, höchstens 20 im Fall): In einem Zeitschritt
        /// kommt die Figur genau eine Zelle weit. Zustand = Zelle + Phase (Boden, Aufstieg 1-9, Fall 10-19, Wand 20) + verbrauchte
        /// Hilfen (Doppelsprung, Sprint). Bis 0.5.1 war das Feld auf ±90 m begrenzt und kannte nur Sprünge "hoch, hinüber, hinunter";
        /// an den echten Räumen geprüft fand es damit nur 4 von 10 möglichen Wegen.
        /// </summary>
        public class Field
        {
            const float Cell = 0.5f;
            const int PH = 21, WALL = 20, FALL = 10;
            // Zeilen je Zeitschritt: Aufstieg (Phase 1..8, zusammen 5,5 m), Scheitel (9), Fall (ab 10), danach abwechselnd 2 und 3 (18, 19)
            static readonly int[] Rise = { 0, 1, 2, 2, 2, 1, 2, 0, 1, 0 };
            // Aufpreis, wenn die Höhe dieses Schritts wirklich gebraucht wird (die letzten Zentimeter gelingen nur mit lange gehaltener Taste)
            static readonly int[] RiseCost = { 0, 0, 0, 0, 0, 0, 5, 0, 25, 0 };
            static readonly int[] Down = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3 }; // ab Phase 10
            const int Buckets = 512;

            public Vector2 Origin;
            public string Scene;
            public float Finished;
            public bool Failed;
            public string Info = "";
            float x0, y0;
            int cols, rows, flags; // flags = Anzahl Kombinationen verbrauchter Hilfen
            byte[] solid;
            bool[] danger;
            int[] nodeAt;
            readonly List<int> nodeC = new List<int>(), nodeR = new List<int>();
            readonly List<float> nodeY = new List<float>();
            readonly List<bool> nodeBad = new List<bool>();
            readonly List<bool> nodeRisky = new List<bool>();
            readonly List<int> nodeW = new List<int>();
            /// <summary>Rankenplattformen (Grünpfad): oben hängend -> unten liegend. Kappt man die Ranke, fährt man mit hinunter.</summary>
            readonly Dictionary<int, int> ride = new Dictionary<int, int>();
            readonly List<bool> nodeVine = new List<bool>();
            List<int>[] colNodes;
            bool hasDouble, hasWall, hasDash, quake;
            int[] dist, prev;
            List<int>[] bucket;
            int cur, open, start = -1, startState = -1;
            int state, buildIdx, colIdx, reachCount;
            readonly Dictionary<Collider2D, byte> kinds = new Dictionary<Collider2D, byte>();
            readonly Stopwatch total = new Stopwatch();

            public Field(Vector2 feet)
            {
                Scene = Mod.CurrentScene;
                PlayerData pd = G.PD;
                hasDouble = pd != null && pd.hasDoubleJump;
                hasWall = pd != null && pd.hasWalljump;
                hasDash = pd != null && pd.hasDash;
                quake = pd != null && pd.GetInt("quakeLevel") > 0;
                flags = 1; if (hasDouble) flags *= 2; if (hasDash) flags *= 2;
                // in der Luft: Boden darunter als Start
                float depth = G.DepthBelow(feet + new Vector2(0, 0.1f), 60f);
                if (depth > 0.3f) feet.y -= depth - 0.1f;
                Origin = feet;
                // Kacheln liegen auf ganzen Metern: Zellmitten auf 0 und 0,5, dann liegt jede Kachelkante mitten in einer Zelle
                Vector2 size = G.SceneSize;
                float w = size.x, h = size.y;
                if (w < 10f || h < 10f || w * h > 60000f) { w = Mathf.Max(feet.x + 90f, 100f); h = Mathf.Max(feet.y + 60f, 80f); }
                x0 = -3f - Cell * 0.5f; y0 = -4f - Cell * 0.5f;
                if (feet.x < x0 + 4f) x0 = (float)Math.Floor(feet.x) - 6f - Cell * 0.5f;
                if (feet.y < y0 + 4f) y0 = (float)Math.Floor(feet.y) - 6f - Cell * 0.5f;
                cols = (int)((Mathf.Max(w, feet.x + 4f) + 3.5f - x0) / Cell);
                rows = (int)((Mathf.Max(h, feet.y + 4f) + 4.5f - y0) / Cell);
                solid = new byte[cols * rows];
                danger = new bool[cols * rows];
            }

            byte Sv(int c, int r)
            {
                if (c < 0 || r < 0 || c >= cols || r >= rows) return Hard;
                return solid[r * cols + c];
            }

            /// <summary>Boden oder Wand (auch zerbrechlich oder Tor)?</summary>
            bool S(int c, int r) { return Sv(c, r) != Free; }

            float X(int c) { return x0 + (c + 0.5f) * Cell; }
            float Yc(int r) { return y0 + (r + 0.5f) * Cell; }
            int Col(float x) { return Math.Max(0, Math.Min(cols - 1, (int)Math.Floor((x - x0) / Cell))); }
            int Row(float y) { return Math.Max(0, Math.Min(rows - 1, (int)Math.Floor((y - y0) / Cell))); }

            /// <summary>Passt die Figur (drei Zellen hoch) hier hin? -1 = nein, sonst Aufpreis (zerbrechlich 20, Tor 300).</summary>
            int Body(int c, int r)
            {
                if (c < 0 || r < 0 || c >= cols || r + 2 >= rows) return -1;
                int i = r * cols + c, extra = 0;
                for (int k = 0; k < 3; k++, i += cols)
                {
                    byte s = solid[i];
                    if (s == Hard || danger[i]) return -1;
                    if (s == Soft) { if (extra < 20) extra = 20; }
                    else if (s == Shut) extra = 300;
                }
                return extra;
            }

            bool Standable(int c, int r)
            {
                return r >= 1 && r + 2 < rows && Sv(c, r) != Hard && Sv(c, r + 1) != Hard && Sv(c, r + 2) != Hard && S(c, r - 1);
            }

            /// <summary>Weiterrechnen bis zum Zeitbudget. true = fertig (oder fehlgeschlagen).</summary>
            public bool Step(float budgetMs)
            {
                Stopwatch sw = Stopwatch.StartNew();
                total.Start();
                try
                {
                    while (sw.Elapsed.TotalMilliseconds < budgetMs)
                    {
                        switch (state)
                        {
                            case 0: BuildSome(); break;
                            case 1: NodesSome(); break;
                            case 2: InitSearch(); break;
                            case 3: SearchSome(); break;
                            default: return true;
                        }
                        if (state >= 4) return true;
                    }
                    return false;
                }
                finally { total.Stop(); }
            }

            byte KindOf(Collider2D c)
            {
                if (c == null || c.isTrigger) return Free;
                byte k;
                if (kinds.TryGetValue(c, out k)) return k;
                k = Classify(G.PathOf(c), quake);
                kinds[c] = k;
                return k;
            }

            void BuildSome()
            {
                // volle Zellgröße: keine Lücken zwischen den Kästchen, durch die eine Kantenlinie fallen könnte
                Vector2 size = new Vector2(Cell, Cell);
                int n = cols * rows;
                int end = Math.Min(n, buildIdx + 256);
                for (; buildIdx < end; buildIdx++)
                {
                    Vector2 pt = new Vector2(X(buildIdx % cols), Yc(buildIdx / cols));
                    Collider2D one = Physics2D.OverlapBox(pt, size, 0f, G.TerrainMask);
                    if (one == null) continue;
                    byte k = KindOf(one);
                    if (k != Hard)
                    {
                        // mehrere übereinander: das festeste zählt (fest vor Tor vor zerbrechlich)
                        foreach (Collider2D h in Physics2D.OverlapBoxAll(pt, size, 0f, G.TerrainMask))
                        {
                            byte k2 = KindOf(h);
                            if (k2 == Hard) { k = Hard; break; }
                            if (k2 > k) k = k2;
                        }
                    }
                    solid[buildIdx] = k;
                }
                if (buildIdx < n) return;
                if (Mod.Haz != null) Mod.Haz.MarkCells(danger, cols, rows, x0, y0, Cell);
                nodeAt = new int[n];
                for (int i = 0; i < n; i++) nodeAt[i] = -1;
                colNodes = new List<int>[cols];
                state = 1;
            }

            void NodesSome()
            {
                int end = Math.Min(cols, colIdx + 8);
                for (; colIdx < end; colIdx++)
                {
                    int c = colIdx;
                    colNodes[c] = new List<int>();
                    for (int r = 1; r < rows - 2; r++)
                    {
                        if (!Standable(c, r)) continue;
                        // echter Boden genau unter der Zellmitte; sonst ist es nur eine Wandkante (kein Stehplatz)
                        RaycastHit2D h;
                        if (!G.Ray(new Vector2(X(c), Yc(r) + 0.2f), Vector2.down, Cell * 2.2f, out h)) continue;
                        if (h.normal.y < 0.5f || G.Slippery(h.collider)) continue; // zu steil: rutscht ab
                        float fy = h.point.y;
                        int id = nodeC.Count;
                        nodeC.Add(c); nodeR.Add(r); nodeY.Add(fy);
                        bool bad = danger[r * cols + c] || danger[(r + 1) * cols + c];
                        bool risky = bad;
                        for (int dc = -3; dc <= 3 && !risky; dc++)
                            for (int dr = -2; dr <= 2 && !risky; dr++)
                            {
                                int cc = c + dc, rr = r + dr;
                                if (cc >= 0 && rr >= 0 && cc < cols && rr < rows && danger[rr * cols + cc]) risky = true;
                            }
                        nodeBad.Add(bad);
                        nodeRisky.Add(risky);
                        nodeW.Add(0);
                        nodeVine.Add(false);
                        nodeAt[r * cols + c] = id;
                        colNodes[c].Add(id);
                    }
                }
                if (colIdx < cols) return;
                Vines();
                // Breite der Standfläche (Zellen gleicher Höhe nebeneinander), für den Aufpreis schmaler Landungen
                for (int i = 0; i < nodeC.Count; i++)
                {
                    int w = 1;
                    for (int d = 1; d <= 3 && Same(nodeR[i], nodeC[i] - d, nodeY[i]); d++) w++;
                    for (int d = 1; d <= 3 && Same(nodeR[i], nodeC[i] + d, nodeY[i]); d++) w++;
                    nodeW[i] = w;
                }
                state = 2;
            }

            void Vines()
            {
                foreach (Bounds[] v in G.VineSpots())
                {
                    int up = Row(v[0].max.y) + 1, dn = Row(v[1].max.y) + 1;
                    for (int c = Col(v[1].min.x + 0.3f); c <= Col(v[1].max.x - 0.3f); c++)
                    {
                        int a = -1;
                        for (int r = up - 1; r <= up + 1 && a < 0; r++) if (r > 0 && r < rows) a = nodeAt[r * cols + c];
                        if (a < 0 || dn < 1 || dn >= rows || nodeAt[dn * cols + c] >= 0 || Body(c, dn) != 0) continue;
                        int id = nodeC.Count;
                        nodeC.Add(c); nodeR.Add(dn); nodeY.Add(v[1].max.y);
                        nodeBad.Add(false); nodeRisky.Add(false); nodeW.Add(0); nodeVine.Add(true);
                        nodeAt[dn * cols + c] = id;
                        colNodes[c].Add(id);
                        ride[a] = id;
                    }
                }
            }

            int St(int c, int r, int ph, int fl) { return ((r * cols + c) * PH + ph) * flags + fl; }

            void InitSearch()
            {
                start = NodeNear(Origin, 1.5f, false);
                if (start < 0) start = NodeNear(Origin, 3f, false);
                if (start < 0) { Fail("Startpunkt nicht gefunden"); return; }
                int n = cols * rows * PH * flags;
                dist = new int[n];
                prev = new int[n];
                for (int i = 0; i < n; i++) dist[i] = int.MaxValue;
                bucket = new List<int>[Buckets];
                startState = St(nodeC[start], nodeR[start], 0, 0);
                Relax(startState, 0, -1);
                state = 3;
            }

            void Relax(int s, int d, int from)
            {
                if (d >= dist[s]) return;
                dist[s] = d; prev[s] = from;
                int b = d & (Buckets - 1);
                if (bucket[b] == null) bucket[b] = new List<int>();
                bucket[b].Add(s);
                open++;
            }

            void SearchSome()
            {
                for (int k = 0; k < 400; k++)
                {
                    if (open == 0)
                    {
                        bucket = null;
                        state = 4;
                        Finished = Time.realtimeSinceStartup;
                        int reach = 0;
                        for (int i = 0; i < nodeC.Count; i++) if (GroundDist(i) < int.MaxValue) reach++;
                        reachCount = reach;
                        Info = "Raster " + cols + "x" + rows + ", " + nodeC.Count + " Standplätze, " + reach + " erreichbar, " +
                            total.Elapsed.TotalMilliseconds.ToString("0") + " ms Rechenzeit";
                        return;
                    }
                    List<int> b = bucket[cur & (Buckets - 1)];
                    if (b == null || b.Count == 0) { cur++; continue; }
                    int s = b[b.Count - 1];
                    b.RemoveAt(b.Count - 1);
                    open--;
                    if (dist[s] != cur) continue;
                    Expand(s, cur);
                }
            }

            int GroundDist(int node)
            {
                if (dist == null) return int.MaxValue;
                return dist[St(nodeC[node], nodeR[node], 0, 0)];
            }

            /// <summary>Senkrecht um dy Zellen bewegen (Spalte c). Gibt die erreichte Zeile zurück; hit = angestoßen; Aufpreis in extra.</summary>
            int MoveV(int c, int r, int dy, ref int extra, out bool hit)
            {
                hit = false;
                int step = dy > 0 ? 1 : -1;
                for (int i = 0; i != dy; i += step)
                {
                    int x;
                    if (step < 0)
                    {
                        // Boden (auch zerbrechlicher) hält auf
                        if (r - 1 < 0 || (S(c, r - 1) && !(Sv(c, r - 1) == Soft && Sv(c, r) == Soft))) { hit = true; return r; }
                    }
                    x = Body(c, r + step);
                    if (x < 0) { hit = true; return r; }
                    if (x > extra) extra = x;
                    r += step;
                }
                return r;
            }

            void Land(int c, int r, int d, int from)
            {
                int id = nodeAt[r * cols + c];
                if (id < 0)
                {
                    // Schräge oder Kante: weiter abrutschen
                    for (int dir = -1; dir <= 1; dir += 2)
                        for (int dr = 0; dr >= -1; dr--)
                            if (Body(c + dir, r + dr) == 0 && (dr < 0 || nodeAt[r * cols + c + dir] >= 0 || !S(c + dir, r - 1))) Relax(St(c + dir, r + dr, FALL, 0), d + 3, from);
                    return;
                }
                if (nodeBad[id]) return;
                Relax(St(c, r, 0, 0), d + (nodeRisky[id] ? 14 : 0) + (nodeW[id] <= 2 ? 8 : nodeW[id] == 3 ? 4 : 0), from);
            }

            void Expand(int s, int d)
            {
                int fl = s % flags, q = s / flags;
                int ph = q % PH, cell = q / PH;
                int c = cell % cols, r = cell / cols;
                if (ph == 0) { Ground(s, c, r, d); return; }
                bool usedD = hasDouble && (fl & 1) != 0;
                int dashBit = hasDouble ? 2 : 1;
                bool usedDash = hasDash && (fl & dashBit) != 0;
                // Wandrutschen mit der Klaue
                if (hasWall && ph != WALL && ph >= 3 && Grip(c, r)) Relax(St(c, r, WALL, 0), d + 35, s); // einfache Sprünge zuerst
                if (ph == WALL)
                {
                    int x = Body(c, r + 1);
                    if (x >= 0 && Grip(c, r + 1)) Relax(St(c, r + 1, WALL, 0), d + 3 + x, s);
                    Relax(St(c, r, 3, 0), d + 3, s);
                    Relax(St(c, r, FALL, 0), d + 1, s);
                    return;
                }
                if (hasDouble && !usedD && ph >= 3) Relax(St(c, r, 1, fl | 1), d + 25, s);
                if (hasDash && !usedDash)
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        int ex = 0, cc = c, n = 0;
                        while (n < 10) { int x = Body(cc + dir, r); if (x != 0) break; cc += dir; n++; if (n == 5 || n == 10) Relax(St(cc, r, FALL, fl | dashBit), d + n + 40 + ex, s); }
                    }
                int inc, next;
                if (ph < FALL)
                {
                    inc = Rise[ph]; next = ph + 1;
                    if (ph >= 2) Relax(St(c, r, FALL, fl), d + 1, s); // Taste loslassen
                }
                else { inc = -Down[ph - FALL]; next = ph < 19 ? ph + 1 : 18; }
                int cost = 2 + (ph < FALL ? RiseCost[ph] : 0);
                bool noSide = ph == 12 || ph == 16; // Reserve: nur etwa 90 Prozent der möglichen Weite einplanen
                int far = ph == 4 || ph == 9 || ph == 14 ? 8 : 0; // sehr weite Sprünge nur, wenn es nicht anders geht
                for (int dx = noSide ? 0 : -1; dx <= (noSide ? 0 : 1); dx++)
                {
                    int c2 = c + dx, cst = cost + (dx != 0 ? far : 0);
                    int extra = 0; bool hit = false; int r2 = r;
                    if (dx != 0)
                    {
                        // Bogen: erst seitlich oder erst senkrecht, eines davon muss frei sein
                        int x = Body(c2, r);
                        if (x >= 0) { extra = x; r2 = MoveV(c2, r, inc, ref extra, out hit); }
                        else if (inc > 0)
                        {
                            r2 = MoveV(c, r, inc, ref extra, out hit);
                            if (hit) continue;
                            int x2 = Body(c2, r2);
                            if (x2 < 0) continue;
                            if (x2 > extra) extra = x2;
                        }
                        else continue;
                    }
                    else r2 = MoveV(c, r, inc, ref extra, out hit);
                    if (hit && ph < FALL) { if (r2 != r || dx != 0 || ph != FALL) Relax(St(c2, r2, FALL, fl), d + cst + extra, s); continue; }
                    if (hit) { Land(c2, r2, d + cst + extra, s); continue; }
                    if (ph >= FALL && S(c2, r2 - 1) && !(Sv(c2, r2 - 1) == Soft && Sv(c2, r2) == Soft)) { Land(c2, r2, d + cst + extra, s); continue; }
                    Relax(St(c2, r2, next, fl), d + cst + extra, s);
                }
            }

            /// <summary>Feste Wand direkt neben der Figur (für Wandsprünge)?</summary>
            bool Grip(int c, int r)
            {
                return (Sv(c - 1, r + 1) == Hard && Sv(c - 1, r) == Hard && c > 0) || (Sv(c + 1, r + 1) == Hard && Sv(c + 1, r) == Hard && c + 1 < cols);
            }

            void Ground(int s, int c, int r, int d)
            {
                int id = nodeAt[r * cols + c];
                float y = id >= 0 ? nodeY[id] : Yc(r) - Cell * 0.5f;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int c2 = c + dir;
                    if (c2 < 0 || c2 >= cols) continue;
                    bool walked = false;
                    for (int dr = -1; dr <= 1; dr++)
                    {
                        int r2 = r + dr;
                        if (r2 < 0 || r2 >= rows) continue;
                        int m = nodeAt[r2 * cols + c2];
                        if (m < 0 || nodeBad[m] || (nodeVine[m] && (id < 0 || !nodeVine[id]))) continue;
                        int x = Body(c2, r2);
                        if (x < 0) continue;
                        // Stufe hinauf: oben muss Platz sein
                        if (dr > 0 && Body(c, r2) < 0) continue;
                        if (dr > 0 && nodeY[m] - y > 0.45f && !Slope(id, m)) continue; // Stufe muss man springen
                        Relax(St(c2, r2, 0, 0), d + 2 + (dr != 0 ? 1 : 0) + x + (nodeRisky[m] ? 2 : 0), s);
                        walked = true;
                    }
                    if (!walked)
                    {
                        int x = Body(c2, r);
                        if (x >= 0) Relax(St(c2, r, FALL, 0), d + 3 + x, s);
                    }
                }
                int down;
                if (id >= 0 && ride.TryGetValue(id, out down)) Relax(St(nodeC[down], nodeR[down], 0, 0), d + 40, s);
                // Absprung
                Relax(St(c, r, 1, 0), d + 12, s);
                // zerbrechlicher Boden unter den Füßen (einstürzend, oder mit Sturzangriff)
                if (Sv(c, r - 1) == Soft && Sv(c, r) != Soft) { int x = Body(c, r - 1); if (x >= 0) Relax(St(c, r - 1, FALL, 0), d + 25, s); }
                else if (Sv(c, r - 1) == Shut) { int x = Body(c, r - 1); if (x >= 0) Relax(St(c, r - 1, FALL, 0), d + 305, s); }
            }

            /// <summary>Rampe statt Stufe: Der Boden zwischen den beiden Stehplätzen steigt schräg an.</summary>
            bool Slope(int a, int b)
            {
                float xm = (X(nodeC[a]) + X(nodeC[b])) * 0.5f;
                RaycastHit2D h;
                float top = Mathf.Max(nodeY[a], nodeY[b]) + 0.6f;
                if (!G.Ray(new Vector2(xm, top), Vector2.down, 1.6f, out h)) return false;
                float lo = Mathf.Min(nodeY[a], nodeY[b]), hi = Mathf.Max(nodeY[a], nodeY[b]);
                return h.point.y > lo + 0.05f && h.point.y < hi - 0.05f;
            }

            void Fail(string why)
            {
                Failed = true;
                Info = why;
                state = 4;
                Finished = Time.realtimeSinceStartup;
                WriteMap(Origin, why);
            }

            static readonly Dictionary<string, bool> mapsWritten = new Dictionary<string, bool>();

            /// <summary>
            /// Rasterkarte ins Protokoll (Leitfaden: bei "blockiert" zeigt sie sofort, warum der Weg nicht geht).
            /// # Wand, o zerbrechlich, H Tor, . erreichbarer Stehplatz, , nicht erreichbar, ^ Falle, S Start, Z Ziel. Je Szene und Ziel einmal.
            /// </summary>
            public void WriteMap(Vector2 goal, string why)
            {
                try
                {
                    if (solid == null || cols == 0) return;
                    string key = Scene + "|" + Math.Round(goal.x) + "|" + Math.Round(goal.y);
                    if (mapsWritten.ContainsKey(key)) return;
                    mapsWritten[key] = true;
                    int sc = Col(Origin.x), sr = Row(Origin.y + 0.5f), gc = Col(goal.x), gr = Row(goal.y);
                    int c0 = 4, c1 = cols - 5, r0 = 4, r1 = rows - 6; // ganzer Raum ohne den Rand
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    sb.Append("== ").Append(Scene).Append(" ").Append(DateTime.Now.ToString("HH:mm:ss")).Append(": ").Append(why)
                      .Append(", Start ").Append(Origin).Append(", Ziel ").Append(goal).Append(", Zelle ").Append(Cell).Append(" m\r\n");
                    for (int r = r1; r >= r0; r--)
                    {
                        for (int c = c0; c <= c1; c++)
                        {
                            byte sv = solid[r * cols + c];
                            char ch = sv == Hard ? '#' : sv == Soft ? 'o' : sv == Shut ? 'H' : ' ';
                            if (danger[r * cols + c]) ch = '^';
                            int id = nodeAt != null ? nodeAt[r * cols + c] : -1;
                            if (id >= 0 && sv == Free) ch = nodeBad[id] ? '^' : (GroundDist(id) < int.MaxValue ? '.' : ',');
                            if (DebugRaw && ch == ' ' && dist != null) for (int k = 0; k < PH * flags; k++) if (dist[(r * cols + c) * PH * flags + k] < int.MaxValue) { ch = '~'; break; }
                            if (c == sc && r == sr) ch = 'S';
                            else if (c == gc && r == gr) ch = 'Z';
                            sb.Append(ch);
                        }
                        sb.Append("\r\n");
                    }
                    Log.Proto("raster_" + Log.DateTag() + ".txt", sb.ToString());
                    Log.Info("Rasterkarte geschrieben (" + why + ")");
                }
                catch (Exception e) { Log.Err("Rasterkarte: " + e.Message); }
            }

            public int NodeNear(Vector2 p, float maxDist, bool reachableOnly)
            {
                if (colNodes == null) return -1;
                int best = -1;
                float bd = float.MaxValue;
                int c0 = Mathf.FloorToInt((p.x - x0) / Cell);
                int span = Mathf.CeilToInt(maxDist / Cell) + 1;
                for (int c = c0 - span; c <= c0 + span; c++)
                {
                    if (c < 0 || c >= cols || colNodes[c] == null) continue;
                    foreach (int id in colNodes[c])
                    {
                        if (nodeBad[id]) continue;
                        float d = Vector2.Distance(new Vector2(X(c), nodeY[id]), p);
                        if (d > maxDist) continue;
                        if (reachableOnly)
                        {
                            int gd = GroundDist(id);
                            if (gd == int.MaxValue) continue;
                            d += gd * 0.004f; // bei gleichem Abstand der bequemere Platz
                        }
                        if (d < bd) { bd = d; best = id; }
                    }
                }
                return best;
            }

            /// <summary>Liegt der Punkt (mit Rand) im gerechneten Bereich? Außerhalb weiß das Feld nichts.</summary>
            public bool Contains(Vector2 p, float margin)
            {
                return p.x > x0 + margin && p.x < x0 + cols * Cell - margin && p.y > y0 + margin && p.y < y0 + rows * Cell - margin;
            }

            /// <summary>Ist ein Punkt von der Startstelle aus erreichbar (Stehplatz im Umkreis)?</summary>
            public bool Reachable(Vector2 p, float radius)
            {
                return state == 4 && !Failed && NodeNear(p, radius, true) >= 0;
            }

            /// <summary>Bester Zustand, in dem die Figur den Bereich (Ausgang) berührt, auch in der Luft; -1 = keiner.</summary>
            int TouchState(Bounds b)
            {
                if (state != 4 || Failed) return -1;
                int c0 = Col(b.min.x - 0.2f), c1 = Col(b.max.x + 0.2f), r0 = Row(b.min.y - 1.2f), r1 = Math.Min(rows - 1, Row(b.max.y) + 1);
                int best = -1, bd = int.MaxValue;
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        int s0 = (r * cols + c) * PH * flags;
                        for (int k = 0; k < PH * flags; k++) if (dist[s0 + k] < bd) { bd = dist[s0 + k]; best = s0 + k; }
                    }
                return best;
            }

            /// <summary>Kosten bis zum Ausgang (etwa zwei je Zelle) oder -1.</summary>
            public int CostTo(Bounds b) { int s = TouchState(b); return s < 0 ? -1 : dist[s]; }
            /// <summary>Was auf dem Weg dorthin steht: -1 = kein Weg, 0 = frei, 1 = Zerbrechliches, 2 = ein Tor.</summary>
            public int BlockTo(Bounds b) { return BlockOn(TouchState(b)); }
            public int BlockTo(Vector2 p, float radius)
            {
                if (state != 4 || Failed) return -1;
                int id = NodeNear(p, radius, true);
                return id < 0 ? -1 : BlockOn(St(nodeC[id], nodeR[id], 0, 0));
            }

            int BlockOn(int s)
            {
                if (s < 0) return -1;
                int r = 0;
                for (int v = s; v >= 0 && r < 2; v = prev[v]) r = Math.Max(r, Blocking(v));
                return r;
            }

            public bool Reachable(Bounds b) { return TouchState(b) >= 0; }
            public List<Step> PathTo(Bounds b) { int s = TouchState(b); return s < 0 ? null : Build(s); }

            public List<Step> PathTo(Vector2 goal, float radius)
            {
                if (state != 4 || Failed) return null;
                int target = NodeNear(goal, radius, true);
                return target < 0 ? null : Build(St(nodeC[target], nodeR[target], 0, 0));
            }

            Vector2 FeetOf(int s, out int ph)
            {
                int q = s / flags;
                ph = q % PH;
                int cell = q / PH, c = cell % cols, r = cell / cols;
                int id = ph == 0 ? nodeAt[cell] : -1;
                return new Vector2(X(c), id >= 0 ? nodeY[id] : Yc(r) - Cell * 0.5f);
            }

            List<Step> Build(int s)
            {
                List<int> path = new List<int>();
                for (int v = s; v >= 0; v = prev[v]) path.Add(v);
                path.Reverse();
                List<Step> steps = new List<Step>();
                Step air = null;
                int lastFl = 0;
                for (int i = 1; i < path.Count; i++)
                {
                    int pa, pb;
                    Vector2 a = FeetOf(path[i - 1], out pa), b = FeetOf(path[i], out pb);
                    int fl = path[i] % flags;
                    int block = Blocking(path[i]);
                    if (pa == 0 && pb == 0 && a.y - b.y > 1.6f)
                    {
                        Step v = new Step(); v.K = Kind.Drop; v.From = a; v.To = b; v.LandX = b.x; v.Block = 3; v.PeakY = a.y;
                        steps.Add(v);
                        continue;
                    }
                    if (pa == 0 && pb == 0)
                    {
                        Step w = new Step(); w.K = Kind.Walk; w.From = a; w.To = b;
                        w.Dir = b.x > a.x ? 1 : (b.x < a.x ? -1 : 0);
                        w.Block = block;
                        steps.Add(w);
                        continue;
                    }
                    if (air == null)
                    {
                        air = new Step(); air.K = Kind.Drop; air.From = a; air.Arc = new List<Vector2>();
                        air.Arc.Add(a);
                        lastFl = 0;
                    }
                    if (block > air.Block) air.Block = block;
                    if (pb >= 1 && pb < FALL && air.K == Kind.Drop) air.K = Kind.Jump;
                    if (pb == WALL) air.K = Kind.WallJump;
                    if (hasDouble && (fl & 1) != 0 && (lastFl & 1) == 0 && air.K != Kind.WallJump) { air.K = Kind.DoubleJump; if (air.DoubleTick < 0) air.DoubleTick = (air.Arc.Count - 1) * 3; }
                    int dashBit = hasDouble ? 2 : 1;
                    if (hasDash && (fl & dashBit) != 0 && (lastFl & dashBit) == 0) { air.Dash = true; air.DashTick = (air.Arc.Count - 1) * 3; air.DashDir = b.x > a.x ? 1 : -1; }
                    lastFl = fl;
                    air.Arc.Add(b);
                    if (pb == 0) { Close(air, b, nodeAt[(path[i] / flags) / PH]); steps.Add(air); air = null; }
                }
                if (air != null) { Close(air, air.Arc[air.Arc.Count - 1], -1); air.InAir = true; steps.Add(air); }
                return DebugRaw ? steps : Merge(steps);
            }

            /// <summary>Steckt die Figur in diesem Zustand in etwas Zerbrechlichem (1) oder einem Tor (2)?</summary>
            int Blocking(int s)
            {
                int cell = (s / flags) / PH, r = 0;
                for (int k = 0; k < 3; k++) { int i = cell + k * cols; if (i >= solid.Length) break; if (solid[i] == Shut) return 2; if (solid[i] == Soft) r = 1; }
                return r;
            }

            void Close(Step s, Vector2 to, int node)
            {
                s.To = to;
                s.Dir = to.x > s.From.x + 0.1f ? 1 : (to.x < s.From.x - 0.1f ? -1 : 0);
                float lo = Mathf.Min(s.From.x, to.x), hi = Mathf.Max(s.From.x, to.x);
                s.PeakY = s.From.y;
                foreach (Vector2 p in s.Arc)
                {
                    if (p.y > s.PeakY) s.PeakY = p.y;
                    if (p.x < lo - 0.9f && lo - p.x > Mathf.Abs(s.Around)) s.Around = p.x - lo;
                    if (p.x > hi + 0.9f && p.x - hi > Mathf.Abs(s.Around)) s.Around = p.x - hi;
                }
                s.LandX = to.x;
                if (node >= 0) Landing(node, s);
            }

            /// <summary>Landefläche um den Zielknoten: zusammenhängende Stehplätze gleicher Höhe ohne Falle.</summary>
            void Landing(int b, Step s)
            {
                int r = nodeR[b], c = nodeC[b];
                int lo = c, hi = c;
                while (lo - 1 >= 0 && Same(r, lo - 1, nodeY[b])) lo--;
                while (hi + 1 < cols && Same(r, hi + 1, nodeY[b])) hi++;
                float left = X(lo) - Cell * 0.5f, right = X(hi) + Cell * 0.5f;
                s.Width = right - left;
                // etwas hinter der Kante landen (nicht ganz am Rand), aber nie über die Fläche hinaus
                float aim = X(c) + s.Dir * 0.5f;
                float m = Mathf.Min(0.4f, s.Width * 0.5f);
                s.LandX = Mathf.Clamp(aim, left + m, right - m);
                string hz = Mod.Haz != null ? Mod.Haz.HazardAt(new Vector2(X(c), nodeY[b] + 0.4f), 1.3f) : null;
                s.Risk = hz ?? "";
            }

            bool Same(int r, int c, float y)
            {
                if (c < 0 || c >= cols) return false;
                for (int dr = -1; dr <= 1; dr++)
                {
                    int rr = r + dr;
                    if (rr < 0 || rr >= rows) continue;
                    int id = nodeAt[rr * cols + c];
                    if (id >= 0 && !nodeBad[id] && Mathf.Abs(nodeY[id] - y) < 0.3f) return true;
                }
                return false;
            }
        }

        /// <summary>Aufeinanderfolgende Lauf-Schritte in dieselbe Richtung zusammenfassen, Mini-Laufstücke weglassen.</summary>
        static List<Step> Merge(List<Step> raw)
        {
            List<Step> r = new List<Step>();
            foreach (Step s in raw)
            {
                if (r.Count > 0)
                {
                    Step last = r[r.Count - 1];
                    if (s.K == Kind.Walk && last.K == Kind.Walk && s.Dir == last.Dir && (s.Block == last.Block || s.Block == 0)) { last.To = s.To; continue; }
                }
                r.Add(s);
            }
            List<Step> clean = new List<Step>();
            for (int i = 0; i < r.Count; i++)
            {
                Step s = r[i];
                if (s.K == Kind.Walk && s.Block == 0 && Mathf.Abs(s.To.x - s.From.x) < 0.6f && i + 1 < r.Count) { r[i + 1].From = s.From; continue; }
                // kurzes Laufstück direkt vor einem Sprung in dieselbe Richtung: als Anlauf in den Sprung nehmen
                // (auf schmalen Plattformen lief der Spieler sonst nach "Geh 1,5 Meter" über die Kante)
                if (s.K == Kind.Walk && s.Block == 0 && i + 1 < r.Count && r[i + 1].K != Kind.Walk && r[i + 1].K != Kind.WallJump
                    && r[i + 1].Dir == s.Dir && s.Dir != 0 && Mathf.Abs(s.To.x - s.From.x) < 2.6f)
                {
                    Step j = r[i + 1];
                    j.TakeOff = j.From;
                    j.RunUp = Mathf.Abs(s.To.x - s.From.x);
                    j.From = s.From;
                    continue;
                }
                if (s.K != Kind.Walk && s.RunUp < 0.01f) s.TakeOff = s.From;
                clean.Add(s);
            }
            return clean;
        }

        /// <summary>Schmale Landefläche oder Falle daneben ansagen (0.4.2: Spieler sprang wiederholt über kleine Plattformen in die Säure).</summary>
        static string LandInfo(Step s)
        {
            string r = "";
            if (s.Width > 0.01f && s.Width < 3f) r += Loc.T(", Landefläche nur ", ", landing only ") + Fmt.Meters(s.Width) + Loc.T(" breit", " wide");
            if (!string.IsNullOrEmpty(s.Risk)) r += Loc.T(", daneben ", ", next to it ") + s.Risk;
            return r;
        }

        /// <summary>Was den Weg versperrt und wie es aufgeht; Sonderfälle aus den Spieldateien.</summary>
        public static string GateText()
        {
            if (Mod.CurrentScene.StartsWith("Crossroads_11"))
                return Loc.T("Ein großer gepanzerter Käfer versperrt den Tunnel. Ihn besiegt der erste Zauber, den du beim Schamanen in der Vergessenen Wegkreuzung bekommst",
                    "A large armoured bug blocks the tunnel. The first spell defeats it; you get it from the shaman in the Forgotten Crossroads");
            return Loc.T("Ein Tor oder eine Schiebewand versperrt den Weg; ein Hebel oder das Ende eines Kampfes öffnet es", "A gate or sliding wall blocks the way; a lever or the end of a fight opens it");
        }

        public static string Describe(Step s)
        {
            string pre = "";
            if (s.Block == 3)
                return Loc.T("Du stehst auf einer Plattform, die an einer Ranke hängt. Schlag in der Mitte der Plattform auf die Ranke, dann fällt sie mit dir " + Fmt.Meters(s.From.y - s.To.y) + " hinunter und wird zur Stufe",
                    "You stand on a platform hanging from a vine. Hit the vine at the centre of the platform; it drops " + Fmt.Meters(s.From.y - s.To.y) + " with you and becomes a step");
            if (s.Block == 1)
                pre = s.K == Kind.Walk ? Loc.T("Zerschlag das Hindernis " + Fmt.Side(s.To.x - s.From.x) + " mit dem Nagel, dann ", "Break the obstacle on the " + Fmt.Side(s.To.x - s.From.x) + " with your nail, then ")
                    : Loc.T("Dazwischen ist etwas Zerbrechliches, zerschlag es mit dem Nagel. ", "Something breakable is in between, break it with your nail. ");
            else if (s.Block == 2) pre = GateText() + Loc.T(". Dahinter: ", ". Behind it: ");
            string t = Core(s);
            if (s.Block == 1 && s.K == Kind.Walk) t = Char.ToLowerInvariant(t[0]) + t.Substring(1);
            return pre + t;
        }

        static string Core(Step s)
        {
            float dx = s.To.x - s.From.x, dy = s.To.y - s.From.y;
            string side = Fmt.Side(dx);
            string w = Fmt.Meters(Mathf.Abs(dx));
            // Umweg um eine Kante: zuerst in die andere Richtung, dann zurück
            string around = "";
            if (Mathf.Abs(s.Around) > 0.9f)
            {
                string o = Fmt.Side(s.Around), back = Fmt.Side(-s.Around);
                around = Loc.T(", dabei um die Kante: erst nach " + o + ", dann zurück nach " + back, ", around the edge: first " + o + ", then back " + back);
            }
            string dash = s.Dash ? Loc.T(", in der Luft sprinten", ", dash in the air") : "";
            switch (s.K)
            {
                case Kind.Walk:
                    return Loc.T("Geh " + w + " nach " + side, "Walk " + w + " " + side);
                case Kind.Drop:
                    if (Mathf.Abs(dx) < 0.3f) return Loc.T("Lass dich hinunterfallen, " + Fmt.Meters(-dy) + " tief", "Drop down, " + Fmt.Meters(-dy) + " deep") + around + LandInfo(s);
                    return Loc.T("Lass dich " + side + " hinunterfallen, " + Fmt.Meters(-dy) + " tief", "Drop down " + side + ", " + Fmt.Meters(-dy) + " deep")
                        + (Mathf.Abs(dx) > 2f ? Loc.T(", dabei " + w + " nach " + side + " lenken", ", steering " + w + " " + side) : "") + around + dash + LandInfo(s);
                case Kind.WallJump:
                    if (dy < 0.6f) return Loc.T("Mit Wandsprüngen nach " + side + ", " + w + " weit", "Wall jump " + side + ", " + w + " across") + around + dash;
                    return Loc.T("Mit Wandsprüngen hinauf, " + Fmt.Meters(dy), "Wall jump up, " + Fmt.Meters(dy))
                        + (Mathf.Abs(dx) > 0.75f ? Loc.T(", dann nach ", ", then ") + side : "") + around + dash;
                default:
                    {
                        bool dbl = s.K == Kind.DoubleJump;
                        string what = dbl ? Loc.T("Doppelsprung", "Double jump") : Loc.T("Spring", "Jump");
                        if (s.RunUp > 0.01f) what = Loc.T(Fmt.Meters(s.RunUp) + " Anlauf, dann ", "Run " + Fmt.Meters(s.RunUp) + ", then ") + (dbl ? Loc.T("Doppelsprung", "double jump") : Loc.T("spring", "jump"));
                        // dx für die Weite: ab dem eigentlichen Absprung
                        if (s.RunUp > 0.01f) { dx = s.To.x - s.TakeOff.x; dy = s.To.y - s.TakeOff.y; w = Fmt.Meters(Mathf.Abs(dx)); }
                        string tail = around + dash + LandInfo(s);
                        if (Mathf.Abs(dx) < 0.75f) return what + Loc.T(" gerade hoch, ", " straight up, ") + Fmt.Meters(dy) + Loc.T(" hinauf", " up") + tail;
                        if (dy > 0.6f) return what + Loc.T(" nach ", " ") + side + ", " + Fmt.Meters(dy) + Loc.T(" hinauf, ", " up, ") + w + Loc.T(" weit", " across") + tail;
                        if (dy < -0.6f) return what + Loc.T(" nach ", " ") + side + ", " + w + Loc.T(" weit, ", " across, ") + Fmt.Meters(-dy) + Loc.T(" tiefer", " lower") + tail;
                        return what + Loc.T(" nach ", " ") + side + Loc.T(" über die Lücke, ", " over the gap, ") + w + Loc.T(" weit", " across") + tail;
                    }
            }
        }
    }
}
