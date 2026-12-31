using System;
using UnityEngine;

namespace HKAccess
{
    /// <summary>Zahlen und Richtungen gesprochen formatieren (Komma statt Punkt, ohne CultureInfo).</summary>
    public static class Fmt
    {
        public static string Two(int v) { return v < 10 ? "0" + v : v.ToString(); }

        /// <summary>"34 Zentimeter", "2,5 Meter", "12 Meter".</summary>
        public static string Meters(float m)
        {
            if (m < 0) m = -m;
            if (m < 0.95f)
            {
                int cm = (int)Math.Round(m * 100f);
                if (cm < 5) cm = 5;
                return cm + Loc.T(" Zentimeter", " centimeters");
            }
            if (m < 10f)
            {
                int tenths = (int)Math.Round(m * 10f);
                int whole = tenths / 10, frac = tenths % 10;
                if (frac == 0) return whole == 1 ? Loc.T("1 Meter", "1 meter") : whole + Loc.T(" Meter", " meters");
                return whole + Loc.T(",", ".") + frac + Loc.T(" Meter", " meters");
            }
            return ((int)Math.Round(m)) + Loc.T(" Meter", " meters");
        }

        public static string Side(float dx) { return dx < 0 ? Loc.T("links", "left") : Loc.T("rechts", "right"); }

        /// <summary>Seite zuerst, dann oben/unten, dann Entfernung: "links und oben, 7 Meter".</summary>
        public static string Direction(Vector2 from, Vector2 to)
        {
            float dx = to.x - from.x, dy = to.y - from.y;
            float dist = Vector2.Distance(from, to);
            string side = Mathf.Abs(dx) < 0.75f ? "" : Side(dx);
            string vert = dy > 1.5f ? Loc.T("oben", "up") : (dy < -1.5f ? Loc.T("unten", "down") : "");
            string dir;
            if (side.Length > 0 && vert.Length > 0) dir = side + Loc.T(" und ", " and ") + vert;
            else if (side.Length > 0) dir = side;
            else if (vert.Length > 0) dir = vert;
            else dir = Loc.T("direkt hier", "right here");
            return dir + ", " + Meters(dist);
        }

        /// <summary>Wie Direction, aber mit einzelner Höhenangabe: "rechts, 15 Meter, 3 Meter höher".</summary>
        public static string DirectionDetailed(Vector2 from, Vector2 to)
        {
            float dx = to.x - from.x, dy = to.y - from.y;
            string s = (Mathf.Abs(dx) < 0.75f ? (dy >= 0 ? Loc.T("direkt über dir", "straight above you") : Loc.T("direkt unter dir", "straight below you")) : Side(dx) + ", " + Meters(Mathf.Abs(dx)));
            if (dy > 1.5f) s += ", " + Meters(dy) + Loc.T(" höher", " higher");
            else if (dy < -1.5f) s += ", " + Meters(-dy) + Loc.T(" tiefer", " lower");
            return s;
        }

        /// <summary>
        /// Stereo-Lage nach Leitfaden "StrongPan": stärker als linear zur Seite ziehen, damit ein Ton nahe der Mitte
        /// nicht "von nirgendwo" klingt. Schon 1 Meter seitlich ist deutlich auf einer Seite.
        /// </summary>
        public static float Pan(float dx, float range)
        {
            float p = Mathf.Clamp(dx / range, -1f, 1f);
            if (Mathf.Abs(dx) < 0.3f) return 0f;
            float a = Mathf.Sqrt(Mathf.Abs(p));
            a = Mathf.Max(a, 0.45f);
            return Mathf.Sign(p) * Mathf.Min(1f, a);
        }

        /// <summary>Spielnamen säubern: "Crawler (3)(Clone)" -> "Crawler".</summary>
        public static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            n = n.Replace("(Clone)", "");
            int p = n.IndexOf('(');
            if (p > 0) n = n.Substring(0, p);
            n = n.Replace('_', ' ').Trim();
            while (n.Length > 0 && (char.IsDigit(n[n.Length - 1]) || n[n.Length - 1] == ' ')) n = n.Substring(0, n.Length - 1);
            return n.Trim();
        }
    }
}
