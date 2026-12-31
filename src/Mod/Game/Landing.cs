using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Sichere Landeplätze für den Teleport. Ohne Spielobjekte geschrieben, damit der Prüfstand (tools/roomtest) dieselbe Rechnung
    /// in allen echten Räumen laufen lassen kann.
    /// </summary>
    public static class Landing
    {
        /// <summary>Auslöser der Ausgänge, die beim Berühren sofort den Raum wechseln (ohne Türen).</summary>
        public static Func<List<Bounds>> Gates = delegate { return new List<Bounds>(); };

        static bool Solid(Vector2 center, Vector2 size)
        {
            foreach (Collider2D c in Physics2D.OverlapBoxAll(center, size, 0f, G.TerrainMask)) if (c != null && !c.isTrigger) return true;
            return false;
        }

        /// <summary>Bodenhöhe unter einem Punkt (bis maxDown), oder NaN.</summary>
        public static float FloorAt(float x, float yFrom, float maxDown)
        {
            RaycastHit2D h;
            if (G.Ray(new Vector2(x, yFrom), Vector2.down, maxDown, out h) && h.normal.y > 0.5f && !G.Slippery(h.collider)) return h.point.y;
            return float.NaN;
        }

        /// <summary>Prüft einen Landeplatz (Fußpunkt). dir = Laufrichtung für die Abgrund-Prüfung (0 = beide Seiten).</summary>
        public static bool Ok(Vector2 feet, int dir, out string why)
        {
            why = "";
            Vector2 size = new Vector2(G.HalfW * 2f * 0.9f, G.HalfH * 2f * 0.9f);
            Vector2 center = feet + new Vector2(0, G.HalfH + 0.08f);
            if (Solid(center, size)) { why = "kein Platz"; return false; }
            if (float.IsNaN(FloorAt(feet.x, feet.y + 0.3f, 0.8f))) { why = "kein Boden"; return false; }
            // nicht in oder direkt an einem Ausgang landen (sonst wechselt sofort der Raum; Fehler in 0.4.0)
            Bounds hb = new Bounds(new Vector3(center.x, center.y, 0), new Vector3(size.x + 1.4f, size.y + 1.2f, 10f));
            foreach (Bounds gb in Gates()) if (Touch(gb, hb)) { why = "zu nah am Ausgang"; return false; }
            // keine Falle in 1,8 m
            if (Mod.Haz != null && Mod.Haz.HazardAt(feet + new Vector2(0, 0.5f), 1.8f) != null) { why = "Falle in der Nähe"; return false; }
            // kein Abgrund in 4 m Laufrichtung
            for (int side = -1; side <= 1; side += 2)
            {
                if (dir != 0 && side != dir) continue;
                for (float x = 0.5f; x <= 4f; x += 0.5f)
                {
                    float px = feet.x + side * x;
                    if (G.Ray(new Vector2(feet.x, feet.y + 0.6f), new Vector2(side, 0), x)) break; // Wand: dahinter zählt nicht
                    // Ausgang an der Seite: dahinter endet der Raum, das ist kein Abgrund (0.4.2: Ausgang links in Crossroads_12 abgelehnt)
                    if (NearGate(new Vector2(px, feet.y + 1f), 1.5f)) break;
                    float f = FloorAt(px, feet.y + 0.3f, 6.3f);
                    if (float.IsNaN(f)) { why = "Abgrund in " + x + " m"; return false; }
                }
            }
            return true;
        }

        static bool Touch(Bounds a, Bounds b)
        {
            return a.min.x <= b.max.x && a.max.x >= b.min.x && a.min.y <= b.max.y && a.max.y >= b.min.y;
        }

        /// <summary>Liegt p innerhalb eines Ausgangs-Auslösers oder höchstens margin Meter waagrecht davor?</summary>
        static bool NearGate(Vector2 p, float margin)
        {
            foreach (Bounds b in Gates())
                if (p.x > b.min.x - margin && p.x < b.max.x + margin && p.y > b.min.y - 1f && p.y < b.max.y + 1f) return true;
            return false;
        }

        /// <summary>
        /// Sicherer Landeplatz nahe dem Ziel (nächster zum Ziel), oder false. Sucht seitlich bis 12 m und in mehreren Höhen.
        /// strict = alle Prüfungen; sonst darf ein Abgrund in der Nähe sein (Falle und Platz bleiben Pflicht).
        /// </summary>
        public static bool Near(Vector2 target, Bounds? area, bool strict, out Vector2 landing)
        {
            landing = Vector2.zero;
            float best = float.MaxValue;
            // Blickpunkte: das Ziel selbst und Punkte quer durch den Ausgangsbereich (die Mitte liegt oft hinter der Raumkante)
            List<Vector2> eyes = new List<Vector2>();
            eyes.Add(target + new Vector2(0, 0.2f));
            float lo = target.y, hi = target.y;
            if (area.HasValue)
            {
                Bounds a = area.Value;
                lo = a.min.y; hi = Mathf.Min(a.max.y, a.min.y + 12f);
                for (float y = lo + 0.5f; y < hi; y += 1.5f) { eyes.Add(new Vector2(a.min.x - 0.1f, y)); eyes.Add(new Vector2(a.max.x + 0.1f, y)); }
                for (float x = a.min.x + 0.5f; x < a.max.x; x += 1.5f) { eyes.Add(new Vector2(x, a.min.y - 0.1f)); eyes.Add(new Vector2(x, a.max.y + 0.1f)); }
            }
            for (float dx = -12f; dx <= 12.01f; dx += 0.5f)
            {
                float last = float.NaN;
                for (float y0 = hi + 6f; y0 >= lo - 0.5f; y0 -= 1f)
                {
                    float px = target.x + dx;
                    float f = FloorAt(px, y0, 12f);
                    if (float.IsNaN(f) || f == last) continue;
                    last = f;
                    Vector2 p = new Vector2(px, f);
                    float d = Vector2.Distance(p, target);
                    if (d >= best) continue;
                    bool seen = false;
                    foreach (Vector2 e in eyes) if (G.LineOfSight(e, p + new Vector2(0, G.HalfH))) { seen = true; break; }
                    if (!seen) continue;
                    string why;
                    if (!Ok(p, 0, out why) && (strict || !why.StartsWith("Abgrund"))) continue;
                    best = d; landing = p;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>
        /// Ausgang unten ohne Boden daneben (Schacht): Punkt 1,5 bis 5 m über dem Ausgang, frei, ohne Falle auf dem Weg nach unten.
        /// Ausgang oben ohne Boden darunter: Punkt gleich unter dem Ausgang, die Figur berührt ihn beim Erscheinen.
        /// </summary>
        public static bool InAir(Bounds b, bool bottom, out Vector2 spot)
        {
            spot = Vector2.zero;
            Vector2 size = new Vector2(G.HalfW * 2f, G.HalfH * 2f);
            for (int i = 0; i <= 8; i++)
            {
                // Mitte zuerst, dann abwechselnd nach außen
                float x = b.center.x + b.extents.x * 0.85f * ((i + 1) / 2) / 4f * (i % 2 == 0 ? 1f : -1f);
                if (!bottom)
                {
                    Vector2 up = new Vector2(x, b.min.y - G.HalfH * 2f + 0.2f);
                    if (Solid(up + new Vector2(0, G.HalfH), size)) continue;
                    if (Mod.Haz != null && Mod.Haz.HazardAt(up + new Vector2(0, G.HalfH), 0.8f) != null) continue;
                    spot = up;
                    return true;
                }
                float top = b.max.y;
                for (float hgt = 1.5f; hgt <= 5.01f; hgt += 0.5f)
                {
                    Vector2 feet = new Vector2(x, top + hgt);
                    if (Solid(feet + new Vector2(0, G.HalfH + 0.05f), size)) continue;
                    if (G.Ray(feet + new Vector2(0, 0.05f), Vector2.down, hgt - 0.1f)) continue; // Boden dazwischen
                    bool hz = false;
                    for (float y = feet.y; y >= top - 0.5f; y -= 0.5f)
                        if (Mod.Haz != null && Mod.Haz.HazardAt(new Vector2(x, y), 0.6f) != null) { hz = true; break; }
                    if (hz) continue;
                    spot = feet;
                    return true;
                }
            }
            return false;
        }
    }
}
