using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Wand, Kante, Abgrund, Wandhängen, Sturz; misst die eigenen Sprunghöhen. Umschalt+F5 beschreibt die Umgebung.
    /// Reagiert nur auf eigene Eingaben (Laufrichtung gedrückt).
    /// </summary>
    public class ObstacleHints : GameModule
    {
        // Wand
        float stopSince = -1f;
        bool stopAnnounced;
        string lastWallKey = "";
        float lastWallTime = -100f;
        // Hochklettern bestätigen
        float climbTargetY, climbWallX, climbUntil;
        // Kanten
        readonly Dictionary<string, float> edgeClicks = new Dictionary<string, float>();
        readonly Dictionary<string, float> abyssSaid = new Dictionary<string, float>();
        // Luft
        bool prevGrounded = true, jumpedThisAir, fallToneDone, wasSliding;
        float airStart;
        // Sprungmessung
        bool measuring, usedDouble, disturbed, ceilingAtPeak;
        float takeoffY, peakY, takeoffTime, lastHeld, peakTime;

        public override void OnScene(string scene)
        {
            edgeClicks.Clear();
            abyssSaid.Clear();
            climbUntil = 0;
            measuring = false;
            stopSince = -1f;
        }

        public override void Update()
        {
            float now = G.Now;
            if (Keys.WithShift(Keys.F5) && Settings.On(Settings.StatusQuery)) Speech.Say(Describe());
            HeroController h = G.Hero;
            if (G.Quiet || h == null)
            {
                stopSince = -1f;
                measuring = false;
                prevGrounded = true;
                wasSliding = false;
                return;
            }
            HeroControllerStates cs = h.cState;
            bool grounded = cs.onGround;
            CheckStale();
            JumpMeasure(cs, grounded, now);
            if (Settings.On(Settings.ObstacleHints))
            {
                Wall(grounded, now);
                Cling(cs);
                Climb(grounded, now);
            }
            if (Settings.On(Settings.EdgeHints))
            {
                Edge(grounded, now);
                Fall(cs, grounded, now);
            }
            prevGrounded = grounded;
        }

        // ---------- Wand ----------

        void Wall(bool grounded, float now)
        {
            int dir = G.MoveDir;
            bool combat = Mod.Radar != null && Mod.Radar.InCombat;
            if (!grounded || dir == 0 || combat)
            {
                stopSince = -1f;
                if (dir == 0) stopAnnounced = false;
                return;
            }
            Vector2 d = new Vector2(dir, 0);
            float len = G.HalfW + 0.35f;
            RaycastHit2D hit;
            bool wall = G.Ray(G.Center, d, len, out hit) || G.Ray(new Vector2(G.Center.x, G.Feet.y + 0.15f), d, len, out hit);
            bool stuck = Mathf.Abs(G.SpeedX) < 0.5f;
            if (wall && stuck)
            {
                if (stopSince < 0) stopSince = now;
                if (!stopAnnounced && now - stopSince > 0.15f)
                {
                    stopAnnounced = true;
                    AnnounceWall(dir, hit, now);
                }
            }
            else
            {
                stopSince = -1f;
                if (!wall) stopAnnounced = false;
            }
        }

        /// <summary>Höhe über den Füßen, ab der die Wand frei ist und die Figur Platz hat; -1 = nicht gefunden.</summary>
        public static float WallHeight(int dir, out bool ceilingBlocks)
        {
            ceilingBlocks = false;
            float maxY = 25f;
            RaycastHit2D up;
            if (G.Ray(G.Center, Vector2.up, 30f, out up)) maxY = Mathf.Min(maxY, up.point.y - G.Feet.y);
            Vector2 d = new Vector2(dir, 0);
            float len = G.HalfW + 0.6f;
            float body = G.HalfH * 1.8f;
            for (float y = 0.1f; y <= maxY; y += 0.2f)
            {
                if (G.Ray(new Vector2(G.Center.x, G.Feet.y + y), d, len)) continue;
                if (!G.Ray(new Vector2(G.Center.x, G.Feet.y + y + body), d, len)) return y;
            }
            ceilingBlocks = maxY < 25f;
            return -1f;
        }

        static string JumpAdvice(float h)
        {
            PlayerData pd = G.PD;
            float single = Settings.JumpSingleCm.Value / 100f, dbl = Settings.JumpDoubleCm.Value / 100f;
            bool hasDouble = pd != null && pd.hasDoubleJump, hasWall = pd != null && pd.hasWalljump;
            if (h <= 0.5f) return Loc.T("kleine Stufe, kurz springen", "small step, short jump");
            if (h <= single - 0.15f) return Loc.T("Sprung reicht", "a jump is enough");
            if (h <= single + 0.25f) return Loc.T("knapp, voll springen", "close, jump fully");
            if (hasDouble && h <= dbl - 0.15f) return Loc.T("Doppelsprung nötig", "double jump needed");
            if (hasWall) return Loc.T("mit Wandsprung erreichbar", "reachable with wall jump");
            return TooHigh;
        }

        static string TooHigh { get { return Loc.T("zu hoch für deine Sprünge, anderen Weg suchen", "too high for your jumps, find another way"); } }

        static bool IsTooHigh(float h)
        {
            return JumpAdvice(h) == TooHigh;
        }

        void AnnounceWall(int dir, RaycastHit2D hit, float now)
        {
            float wallX = hit.point.x;
            Sfx.WallStop(dir);
            Teleport.NoteWall(dir);
            bool ceiling;
            float h = WallHeight(dir, out ceiling);
            string breakable = G.BreakableKind(hit.collider);
            string key = Mathf.RoundToInt(wallX) + ":" + Mathf.RoundToInt(G.Feet.y) + ":" + dir;
            Log.Info("Wand " + Fmt.Side(dir) + " bei " + G.Center + ", Höhe " + h.ToString("0.0") + ", Objekt " + (hit.collider != null ? G.Path(hit.collider.transform) : "?") + (breakable != null ? ", zerbrechlich: " + breakable : ""));
            if (key == lastWallKey && now - lastWallTime < 20f) return; // gleiche Wand: nur der Ton
            lastWallKey = key;
            lastWallTime = now;
            string side = Fmt.Side(dir);
            string s;
            if (breakable != null)
            {
                string atk = ButtonNames.Attack;
                string with = atk.Length > 0 ? Loc.T(" mit ", " with ") + atk : "";
                if (breakable.StartsWith("?"))
                    s = G.KindName(breakable) + " " + side + Loc.T(", kein normales Gelände. Vielleicht lässt es sich zerschlagen, angreifen" + with + " probieren",
                        ", not normal terrain. Maybe it can be broken, try attacking" + with);
                else
                    s = G.KindName(breakable) + " " + side + Loc.T(", lässt sich vermutlich zerschlagen: mehrmals angreifen" + with,
                        ", can probably be broken: attack several times" + with);
            }
            else
            {
                s = Loc.T("Wand ", "Wall ") + side;
                if (h < 0 && ceiling)
                {
                    s += Loc.T(", geht bis zur Decke, hier geht es nicht weiter", ", reaches the ceiling, no way through here");
                    string hint = Mod.Nav != null ? Mod.Nav.NextStepHint() : "";
                    if (hint.Length > 0) s += ". " + hint;
                    else
                    {
                        Route.Request(G.Feet);
                        s += Loc.T(". Strg plus F5 oder rechter Stick zur Seite sucht einen Weg", ". Control plus F5 or right stick sideways finds a path");
                    }
                }
                else if (h < 0) s += Loc.T(", sehr hoch", ", very high");
                else
                {
                    s += ", " + Fmt.Meters(h) + Loc.T(" hoch, ", " high, ") + JumpAdvice(h);
                    // Wichtigstes zuerst: Teleport möglich vor der Wandbeschreibung
                    Navigator.Target chosen = Mod.Nav != null ? Mod.Nav.Current : null;
                    if (IsTooHigh(h) && chosen != null && Settings.On(Settings.Teleport))
                    {
                        s += Loc.T(". Zweimal Strg plus F8 teleportiert dich direkt zum Ziel " + chosen.Name, ". Control plus F8 twice teleports you straight to the target " + chosen.Name);
                    }
                    else if (IsTooHigh(h) && Teleport.CanOverWall(dir))
                    {
                        Sfx.TeleportPossible();
                        // Wandbeschreibung zuerst, dann klar sagen, wie der Teleport geht (0.4.1 klang kryptisch)
                        s += Loc.T(". Du kannst dich darüber teleportieren: zweimal Strg plus F8", ". You can teleport over it: press Control plus F8 twice");
                        if (Settings.TeleportCombo.Value == 0) s += Loc.T(", am Controller linken Stick halten und zweimal R3", ", on the controller hold the left stick and press R3 twice");
                    }
                    climbTargetY = G.Feet.y + h;
                    climbWallX = wallX;
                    climbUntil = now + 20f;
                }
                if (Settings.ExplainedWall.Value == 0)
                {
                    s += Loc.T(". Die Höhe misst der Mod selbst. Ob ein Sprung reicht, lernt er aus deinen eigenen vollen Sprüngen.",
                        ". The mod measures the height itself. Whether a jump is enough it learns from your own full jumps.");
                    Settings.ExplainedWall.Value = 1;
                    Settings.Save();
                }
            }
            SayObstacle(s);
        }

        // Veraltetes abbrechen: Hindernis-Ansage stoppen, sobald der Spieler 2,5 Meter weiter ist
        Vector2 obstacleSaidAt;
        string obstacleText = "";
        float obstacleSaidTime;

        void SayObstacle(string s)
        {
            // dieselbe Ansage nicht zweimal kurz hintereinander (Kante und Abgrund kamen doppelt)
            if (s == lastObstacle && G.Now - lastObstacleTime < 1.5f) return;
            lastObstacle = s;
            lastObstacleTime = G.Now;
            obstacleSaidAt = G.Feet;
            obstacleText = s;
            obstacleSaidTime = G.Now;
            Speech.Say(s);
        }

        string lastObstacle = "";
        float lastObstacleTime = -100f;

        void CheckStale()
        {
            if (obstacleText.Length == 0) return;
            if (Speech.LastText != obstacleText) { obstacleText = ""; return; }
            if (!Speech.IsSpeaking) { if (G.Now - obstacleSaidTime > 1.5f) obstacleText = ""; return; }
            if (Vector2.Distance(G.Feet, obstacleSaidAt) > 2.5f)
            {
                Speech.Stop();
                Log.V("Veraltete Hindernis-Ansage abgebrochen");
                obstacleText = "";
            }
        }

        void Climb(bool grounded, float now)
        {
            if (now > climbUntil || !grounded) return;
            if (G.Feet.y >= climbTargetY - 0.3f && Mathf.Abs(G.Center.x - climbWallX) < 3f)
            {
                climbUntil = 0;
                Sfx.ArrivedTop();
            }
        }

        void Cling(HeroControllerStates cs)
        {
            bool sliding = cs.wallSliding;
            if (sliding && !wasSliding)
            {
                int side = G.Ray(G.Center, Vector2.right, G.HalfW + 0.4f) ? 1 : -1;
                Sfx.WallCling(side);
            }
            wasSliding = sliding;
        }

        // ---------- Kanten und Sturz ----------

        void Edge(bool grounded, float now)
        {
            int dir = G.MoveDir;
            if (!grounded || dir == 0) return;
            Vector2 d = new Vector2(dir, 0);
            if (G.Ray(G.Center, d, G.HalfW + 0.6f)) return; // Wand, nicht Kante
            float px = G.Center.x + dir * (G.HalfW + 0.5f);
            if (G.Ray(new Vector2(px, G.Feet.y + 0.3f), Vector2.down, 1.3f)) return;
            string key = Mathf.RoundToInt(px) + ":" + Mathf.RoundToInt(G.Feet.y);
            float last;
            if (edgeClicks.TryGetValue(key, out last) && now - last < 4f) return;
            edgeClicks[key] = now;
            Sfx.EdgeClick(dir);

            Vector2 probe = new Vector2(px + dir * 0.4f, G.Feet.y + 0.3f);
            float depth = G.DepthBelow(probe, 60f);
            if (depth > 0) depth = Mathf.Max(0.05f, depth - 0.3f);
            Vector2 bottom = new Vector2(probe.x, depth > 0 ? probe.y - 0.3f - depth : probe.y - 20f);
            string haz = Mod.Haz != null && depth > 0 ? Mod.Haz.HazardAt(bottom, 1.5f) : null;
            bool exitBelow = Mod.Nav != null && Mod.Nav.HasExitBelow(probe.x, G.Feet.y);
            bool knownFall = Hazards.NearFallSpot(G.Feet, 2.5f);
            if (haz == null && !knownFall && depth >= 0 && depth <= 6f) return;
            if (abyssSaid.TryGetValue(key, out last) && now - last < 15f) return;
            abyssSaid[key] = now;
            string side = Fmt.Side(dir);
            if (haz != null) { Sfx.Danger(dir); SayObstacle(Loc.T("Kante ", "Edge ") + side + ", " + haz + Loc.T(" darunter, ", " below, ") + Fmt.Meters(depth) + Loc.T(" tief", " deep")); }
            else if (exitBelow) SayObstacle(Loc.T("Kante ", "Edge ") + side + Loc.T(", Ausgang nach unten", ", exit downwards"));
            else if (knownFall) { Sfx.Abyss(dir); SayObstacle(Loc.T("Vorsicht, bekannte Absturzstelle ", "Careful, known fall spot ") + side); }
            else if (depth < 0) { Sfx.Abyss(dir); SayObstacle(Loc.T("Abgrund ", "Pit ") + side + Loc.T(", sehr tief", ", very deep")); }
            else { Sfx.Abyss(dir); SayObstacle(Loc.T("Abgrund ", "Pit ") + side + ", " + Fmt.Meters(depth) + Loc.T(" tief", " deep")); }
        }

        void Fall(HeroControllerStates cs, bool grounded, float now)
        {
            if (grounded) return;
            if (prevGrounded)
            {
                airStart = now;
                jumpedThisAir = cs.jumping || now - G.LastJumpPress < 0.3f;
                fallToneDone = false;
            }
            if (cs.jumping || cs.doubleJumping || cs.wallJumping || cs.bouncing || cs.shroomBouncing || cs.dashing || cs.superDashing || cs.recoiling)
                jumpedThisAir = true;
            if (!jumpedThisAir && !fallToneDone && cs.falling && now - airStart > 0.25f)
            {
                fallToneDone = true;
                Sfx.Fall();
            }
        }

        // ---------- Sprunghöhe messen ----------

        void JumpMeasure(HeroControllerStates cs, bool grounded, float now)
        {
            if (!grounded && prevGrounded && cs.jumping)
            {
                measuring = true;
                takeoffY = G.Feet.y;
                peakY = takeoffY;
                takeoffTime = now;
                peakTime = now;
                lastHeld = now;
                ceilingAtPeak = false;
                usedDouble = false;
                disturbed = false;
            }
            if (!measuring) return;
            if (!grounded)
            {
                if (G.Feet.y > peakY)
                {
                    peakY = G.Feet.y;
                    peakTime = now;
                    ceilingAtPeak = G.Ray(G.Center, Vector2.up, G.HalfH + 0.35f);
                }
                if (G.InJump) lastHeld = now;
                if (cs.doubleJumping) usedDouble = true;
                if (cs.wallJumping || cs.wallSliding || cs.bouncing || cs.shroomBouncing || cs.recoiling || cs.superDashing || cs.swimming || cs.dashing)
                    disturbed = true;
                return;
            }
            measuring = false;
            float hgt = peakY - takeoffY;
            // voll gesprungen: Taste bis zum höchsten Punkt gehalten, nicht an die Decke gestoßen
            bool full = lastHeld >= peakTime - 0.06f && peakTime - takeoffTime >= 0.25f && !ceilingAtPeak;
            if (disturbed || !full || hgt < 1f || hgt > 14f) return;
            int cm = (int)(hgt * 100f);
            // erste Messung nur, wenn sie zur Schätzung passt (verhindert zu kleine Werte aus halben Sprüngen)
            if (!usedDouble && (Settings.JumpMeasured.Value & 1) == 0 && cm < 0.75f * 460) return;
            if (usedDouble && (Settings.JumpMeasured.Value & 2) == 0 && cm < 0.75f * 760) return;
            bool changed = false;
            if (!usedDouble)
            {
                if ((Settings.JumpMeasured.Value & 1) == 0 || cm > Settings.JumpSingleCm.Value)
                {
                    Settings.JumpSingleCm.Value = cm;
                    Settings.JumpMeasured.Value |= 1;
                    changed = true;
                }
            }
            else if ((Settings.JumpMeasured.Value & 2) == 0 || cm > Settings.JumpDoubleCm.Value)
            {
                Settings.JumpDoubleCm.Value = cm;
                Settings.JumpMeasured.Value |= 2;
                changed = true;
            }
            if (changed)
            {
                Log.Info("Sprunghöhe gemessen: " + (usedDouble ? "doppelt " : "einfach ") + cm + " cm");
                Settings.Save();
            }
        }

        // ---------- Umgebung (Umschalt+F5) ----------

        public string Describe()
        {
            if (!G.HasHero) return Loc.T("Kein Spiel geladen.", "No game loaded.");
            List<string> p = new List<string>();
            float[] wallDist = new float[2];
            for (int i = 0; i < 2; i++)
            {
                int dir = i == 0 ? -1 : 1;
                RaycastHit2D hit;
                if (G.Ray(G.Center, new Vector2(dir, 0), 25f, out hit))
                {
                    wallDist[i] = hit.distance - G.HalfW;
                    p.Add(Loc.T("Wand ", "Wall ") + Fmt.Side(dir) + ", " + Fmt.Meters(Mathf.Max(0.05f, wallDist[i])));
                }
                else { wallDist[i] = 25f; p.Add(Fmt.Side(dir) + Loc.T(" frei", " clear")); }
            }
            RaycastHit2D c;
            if (G.Ray(G.Center, Vector2.up, 30f, out c))
            {
                string bk = G.BreakableKind(c.collider);
                string bkText = "";
                if (bk != null) bkText = bk.StartsWith("?") ? Loc.T(", dort ", ", there ") + G.KindName(bk) + Loc.T(", vielleicht zerbrechlich", ", maybe breakable")
                    : Loc.T(", dort ", ", there ") + G.KindName(bk) + Loc.T(", vermutlich zerbrechlich: nach oben schlagen", ", probably breakable: attack upwards");
                p.Add(Loc.T("Decke ", "Ceiling ") + Fmt.Meters(c.point.y - G.Feet.y) + Loc.T(" über dem Boden", " above the floor") + bkText);
            }
            else p.Add(Loc.T("keine Decke in der Nähe", "no ceiling nearby"));
            HeroController h = G.Hero;
            if (h != null && !h.cState.onGround)
            {
                float d = G.DepthBelow(G.Feet, 60f);
                p.Add(d < 0 ? Loc.T("kein Boden unter dir", "no floor below you") : Loc.T("Boden ", "Floor ") + Fmt.Meters(d) + Loc.T(" unter dir", " below you"));
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    int dir = i == 0 ? -1 : 1;
                    for (float x = G.HalfW + 0.5f; x < Mathf.Min(wallDist[i], 15f); x += 0.5f)
                    {
                        float px = G.Center.x + dir * x;
                        if (G.Ray(new Vector2(px, G.Feet.y + 0.3f), Vector2.down, 1.3f)) continue;
                        float depth = G.DepthBelow(new Vector2(px + dir * 0.3f, G.Feet.y + 0.3f), 60f);
                        p.Add(Loc.T("Kante ", "Edge ") + Fmt.Side(dir) + Loc.T(" in ", " in ") + Fmt.Meters(x) + (depth < 0 ? Loc.T(", sehr tief", ", very deep") : ", " + Fmt.Meters(depth) + Loc.T(" tief", " deep")));
                        break;
                    }
                }
            }
            if (Mod.Haz != null) p.AddRange(Mod.Haz.Nearby(8f));
            if (Mod.Nav != null) p.AddRange(Mod.Nav.Nearest(3));
            return string.Join(". ", p.ToArray()) + ".";
        }
    }
}
