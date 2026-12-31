using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Vorausberechnung eines Sprungs oder Falls mit den Bewegungswerten des Spiels (HeroController, geprüft an den Spieldateien):
    /// Jeder Physikschritt (0,02 s) wird gegen das echte Gelände gerechnet. Gesucht wird, wie lange die Sprungtaste gehalten und wann
    /// gelenkt werden muss, damit die Figur sicher auf der Landefläche steht. Das Ergebnis führt Pilot.cs Schritt für Schritt aus.
    /// </summary>
    public class JumpPlan
    {
        public const float Dt = 0.02f, Run = 8.3f, JumpV = 16.65f, Grav = 47.4f, MaxFall = 20f, DashV = 20f;
        /// <summary>
        /// JumpSteps: so viele Physikschritte lang trägt der Sprung (gerechnet wären es 10 und 5,6 m; gemessen hat der Spieler 5,27 m, das sind 9).
        /// FullHold: ab dieser Haltedauer ist der Scheitel erreicht, Loslassen ändert nichts mehr. Früheres Loslassen beendet den Aufstieg sofort.
        /// </summary>
        public const int JumpSteps = 9, FullHold = 26, DashTicks = 13;

        /// <summary>Haltedauer der Sprungtaste in Physikschritten (0 = nur fallen lassen).</summary>
        public int Hold;
        /// <summary>Lenkung je Physikschritt (-1 bis 1), danach die Landestelle ansteuern.</summary>
        public readonly List<float> Move = new List<float>();
        public readonly List<Vector2> Path = new List<Vector2>();
        /// <summary>Physikschritt für Sprint und Doppelsprung (-1 = keiner).</summary>
        public int DashAt = -1, DashDir, DoubleAt = -1;
        public Vector2 Land;
        public int Sims;

        // ---------- Gelände ----------

        static readonly Dictionary<Collider2D, bool> pass = new Dictionary<Collider2D, bool>();

        static bool Solid(Vector2 center, Vector2 size)
        {
            Collider2D c = Physics2D.OverlapBox(center, size, 0f, G.TerrainMask);
            if (c == null) return false;
            if (!c.isTrigger) return true;
            foreach (Collider2D o in Physics2D.OverlapBoxAll(center, size, 0f, G.TerrainMask)) if (o != null && !o.isTrigger) return true;
            return false;
        }

        static bool Blocked(Vector2 feet) { return Solid(feet + new Vector2(0, G.HalfH + 0.005f), new Vector2(G.HalfW * 2f - 0.02f, G.HalfH * 2f - 0.01f)); }

        /// <summary>Steht die Figur mit diesen Füßen auf Boden?</summary>
        public static bool OnFloor(Vector2 feet) { return Solid(feet + new Vector2(0, -0.02f), new Vector2(G.HalfW * 2f - 0.04f, 0.08f)); }

        // ---------- Rechnen eines Versuchs ----------

        class Try
        {
            public bool Ok, Exit;
            public List<float> Mv = new List<float>();
            public List<Vector2> P = new List<Vector2>();
            public Vector2 End;
        }

        /// <summary>Wunsch-x zu einem Zeitpunkt oder einer Höhe entlang der Flugbahn des Wegfelds.</summary>
        static float ArcX(List<Vector2> arc, ref int idx, float t, float y, bool byTime, float scale)
        {
            if (byTime)
            {
                float f = t / (0.06f * scale);
                int i = (int)f;
                if (i >= arc.Count - 1) return arc[arc.Count - 1].x;
                return Mathf.Lerp(arc[i].x, arc[i + 1].x, f - i);
            }
            while (idx < arc.Count - 1 && y <= arc[idx].y + 0.05f) idx++;
            return arc[idx].x;
        }

        /// <summary>Wunsch-x für die Sprunghilfe der Stufe "lenken": im Aufstieg nach der Zeit, im Fall nach der Höhe.</summary>
        public static float Want(Route.Step st, float t, float y, bool falling)
        {
            int i = 0;
            if (!falling) return ArcX(st.Arc, ref i, t, y, true, 1f);
            for (int k = 1; k < st.Arc.Count; k++) if (st.Arc[k].y >= st.PeakY - 0.6f) i = k; // hinter dem Scheitel suchen
            return ArcX(st.Arc, ref i, t, y, false, 1f);
        }

        /// <summary>mode 0 = Flugbahn nach Zeit, 1 = Flugbahn nach Höhe, 2 = erst warten, dann zur Landestelle.</summary>
        static Try Simulate(Route.Step st, Vector2 start, int hold, int shift, int mode, float param, float landX, float tol, List<Collider2D> haz, bool exit, Bounds area)
        {
            Try r = new Try();
            Vector2 p = start;
            float vy = 0f;
            int idx = 0, dash = 0, dashDir = 0, dbl = -1;
            bool air = hold > 0;
            int dashAt = st.DashTick >= 0 ? Math.Max(0, st.DashTick + shift) : -1;
            for (int k = 0; k < 400; k++)
            {
                float want;
                if (st.Arc == null || st.Arc.Count < 2) want = landX;
                else if (mode == 2) want = k < (int)param ? start.x : landX;
                else want = ArcX(st.Arc, ref idx, (dashAt >= 0 && k > dashAt ? Math.Max(dashAt, k - DashTicks + 3) : k) * Dt, p.y, mode == 0, param);
                if (mode != 2 && idx >= (st.Arc != null ? st.Arc.Count - 1 : 0)) want = landX;
                float mv = Mathf.Clamp((want - p.x) / (Run * Dt), -1f, 1f);
                r.Mv.Add(mv);
                float vx = mv * Run;
                if (k == dashAt && !OnFloor(p)) { dash = DashTicks; dashDir = st.DashDir; }
                if (k == st.DoubleTick && st.DoubleTick >= 0) dbl = 0;
                if (dash > 0) { vx = dashDir * DashV; vy = 0f; dash--; }
                else
                {
                    if (k < hold && k < JumpSteps) vy = JumpV;
                    else if (k == hold && hold > 0 && hold < FullHold && vy > 0f && dbl < 0) vy = 0f;
                    if (dbl >= 0 && dbl <= 9) { if (dbl > 3) vy = JumpV * 1.1f; dbl++; }
                    bool ground = vy <= 0f && OnFloor(p);
                    if (ground) vy = 0f; else { air = true; vy = Mathf.Max(vy, -MaxFall) - Grav * Dt; }
                }
                // seitlich, dann senkrecht
                float nx = p.x + vx * Dt;
                if (vx != 0f && !Blocked(new Vector2(nx, p.y))) p.x = nx;
                float dy = vy * Dt;
                if (dy != 0f)
                {
                    Vector2 q = new Vector2(p.x, p.y + dy);
                    if (!Blocked(q)) p = q;
                    else if (dy > 0f) vy = 0f;
                    else
                    {
                        // bis auf den Boden absetzen
                        float lo = 0f, hi = -dy;
                        for (int i = 0; i < 6; i++) { float m = (lo + hi) * 0.5f; if (Blocked(new Vector2(p.x, p.y - m))) hi = m; else lo = m; }
                        p.y -= lo;
                        vy = 0f;
                    }
                }
                r.P.Add(p);
                if (exit)
                {
                    if (p.x + G.HalfW > area.min.x && p.x - G.HalfW < area.max.x && p.y + 2f * G.HalfH > area.min.y && p.y < area.max.y) { r.Ok = r.Exit = true; r.End = p; return r; }
                }
                if (Mod.Haz != null && Hits(haz, p)) return r;
                if (air && vy <= 0f && k >= JumpSteps * (hold > 0 ? 1 : 0) / 2 + 1 && OnFloor(p))
                {
                    r.End = p;
                    r.Ok = !exit && Mathf.Abs(p.y - st.To.y) < 0.6f && Mathf.Abs(p.x - landX) <= tol;
                    return r;
                }
                if (!air && k > 90) return r; // kommt nicht von der Kante weg
                if (p.y < Mathf.Min(st.To.y, start.y) - 3f && !exit) return r;
            }
            return r;
        }

        /// <summary>Nur für den Prüfstand.</summary>
        public static bool Trace;
        static void T(string s) { if (Trace) Console.WriteLine(s); }

        static bool Hits(List<Collider2D> haz, Vector2 feet)
        {
            Vector2 a = feet + new Vector2(0, 0.25f), b = feet + new Vector2(0, G.HalfH * 2f - 0.25f);
            foreach (Collider2D c in haz)
            {
                if (Vector2.Distance(c.ClosestPoint(a), a) < 0.3f || Vector2.Distance(c.ClosestPoint(b), b) < 0.3f) return true;
            }
            return false;
        }

        // ---------- Suche ----------

        /// <summary>
        /// Plan für einen Sprung- oder Fallschritt ab dieser Stelle, oder null. area = Ausgang, wenn der Schritt in der Luft endet.
        /// </summary>
        public static JumpPlan Make(Route.Step st, Vector2 feet, Bounds? area)
        {
            if (st.K == Route.Kind.Walk || st.K == Route.Kind.WallJump || st.Block > 1) return null;
            bool exit = st.InAir && area.HasValue;
            if (st.InAir && !exit) return null;
            Bounds ar = exit ? area.Value : new Bounds();
            float landX = st.Width > 0.01f ? st.LandX : st.To.x;
            // Landefläche: höchstens die halbe Breite neben dem Landepunkt gilt noch als getroffen
            float tol = st.Width > 0.01f ? Mathf.Clamp(st.Width * 0.5f, 0.35f, 1.5f) : 0.6f;
            List<Collider2D> haz = new List<Collider2D>();
            if (Mod.Haz != null)
            {
                float x0 = Mathf.Min(feet.x, st.To.x) - 6f, x1 = Mathf.Max(feet.x, st.To.x) + 6f, y0 = Mathf.Min(feet.y, st.To.y) - 4f, y1 = Mathf.Max(feet.y, st.PeakY) + 3f;
                Mod.Haz.Collect(new Vector2(x0, y0), new Vector2(x1, y1), haz);
            }
            int sims = 0, hold0 = 0;
            bool jump = st.K == Route.Kind.Jump || st.K == Route.Kind.DoubleJump;
            float need = Mathf.Max(st.PeakY, st.To.y) - feet.y;
            int[] shifts = st.DashTick >= 0 ? new int[] { 0, 3, -3, 6, -6 } : new int[] { 0 };
            for (int pass = 0; pass < 2; pass++) foreach (int shift in shifts)
            {
                float t2 = pass == 0 ? tol * 0.6f : tol; // zuerst sichere Landungen, dann knappe
                if (!jump)
                {
                    float[] sc = { 1f };
                    foreach (float s in sc) { Try r = Simulate(st, feet, 0, shift, 1, s, landX, t2, haz, exit, ar); sims++; if (Trace) T("  Halten " + (jump ? hold0 : 0) + " Ende " + r.P[r.P.Count - 1] + " Schritte " + r.P.Count + " Ziel " + landX + " tol " + t2); if (r.Ok) return Done(st, 0, shift, r, sims); }
                    for (int w = 0; w <= 24; w += 3) { Try r = Simulate(st, feet, 0, shift, 2, w, landX, t2, haz, exit, ar); sims++; if (Trace) T("  Halten " + (jump ? hold0 : 0) + " Ende " + r.P[r.P.Count - 1] + " Schritte " + r.P.Count + " Ziel " + landX + " tol " + t2); if (r.Ok) return Done(st, 0, shift, r, sims); }
                    float[] sc2 = { 1f, 0.8f, 1.25f };
                    foreach (float s in sc2) { Try r = Simulate(st, feet, 0, shift, 0, s, landX, t2, haz, exit, ar); sims++; if (Trace) T("  Halten " + (jump ? hold0 : 0) + " Ende " + r.P[r.P.Count - 1] + " Schritte " + r.P.Count + " Ziel " + landX + " tol " + t2); if (r.Ok) return Done(st, 0, shift, r, sims); }
                    continue;
                }
                // so hoch wie nötig, zuerst mit etwas Reserve
                int h0 = 4;
                while (h0 < FullHold && Height(h0) < need) h0++;
                int[] holds = st.DoubleTick >= 0 ? new int[] { FullHold } : new int[] { h0 + 2, h0 + 1, h0 + 4, FullHold, h0 };
                for (int o = 0; o < holds.Length; o++)
                {
                    int hold = Math.Min(FullHold, holds[o]); hold0 = hold;
                    if (hold < 4 || (o > 0 && o != 3 && hold == FullHold)) continue;
                    float[] sc = { 1f, 0.85f, 1.15f };
                    foreach (float s in sc) { Try r = Simulate(st, feet, hold, shift, 0, s, landX, t2, haz, exit, ar); sims++; if (Trace) T("  Halten " + (jump ? hold0 : 0) + " Ende " + r.P[r.P.Count - 1] + " Schritte " + r.P.Count + " Ziel " + landX + " tol " + t2); if (r.Ok) return Done(st, hold, shift, r, sims); }
                    for (int w = 0; w <= 24; w += 3) { Try r = Simulate(st, feet, hold, shift, 2, w, landX, t2, haz, exit, ar); sims++; if (Trace) T("  Halten " + (jump ? hold0 : 0) + " Ende " + r.P[r.P.Count - 1] + " Schritte " + r.P.Count + " Ziel " + landX + " tol " + t2); if (r.Ok) return Done(st, hold, shift, r, sims); }
                }
            }
            Log.V("Kein sicherer Sprung gefunden (" + sims + " Versuche): " + st.K + " " + feet + " -> " + st.To);
            return null;
        }

        /// <summary>Sprunghöhe bei so vielen gehaltenen Physikschritten.</summary>
        public static float Height(int hold)
        {
            float v = JumpV - Grav * Dt, h = 0f;
            for (int k = 0; k < hold && v > 0f; k++) { h += v * Dt; if (k >= JumpSteps - 1) v -= Grav * Dt; }
            return h;
        }

        static JumpPlan Done(Route.Step st, int hold, int shift, Try r, int sims)
        {
            JumpPlan p = new JumpPlan();
            p.Hold = hold;
            p.Move.AddRange(r.Mv);
            p.Path.AddRange(r.P);
            p.DashAt = st.DashTick >= 0 ? Math.Max(0, st.DashTick + shift) : -1; p.DashDir = st.DashDir; p.DoubleAt = st.DoubleTick;
            p.Land = r.End;
            p.Sims = sims;
            return p;
        }
    }
}
