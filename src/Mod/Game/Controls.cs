using UnityEngine;

namespace HKAccess
{
    /// <summary>
    /// Steuerungsansage beim ersten Spielen (Leitfaden): Das Spiel steht, der Mod sagt Tasten und Orientierung und wartet auf eine
    /// beliebige Taste. R3 oder F9 wiederholt, Strg stoppt nur die Sprache. In der ersten halben Sekunde zählt keine Taste,
    /// und weiter geht es erst, wenn alles losgelassen ist.
    /// </summary>
    public static class Controls
    {
        /// <summary>Fassung des Textes: steigt sie, kommt "nur beim ersten Mal" einmal wieder.</summary>
        public const int TextVersion = 1;
        static bool active, shown, releasing;
        static float since, playingSince = -1f;

        public static bool Active { get { return active; } }

        static string K(string bound, string std) { return bound.Length > 0 ? bound : std; }

        public static string Text()
        {
            bool pad = ButtonNames.PadActive;
            string t = Loc.T("Steuerung. Du siehst die Welt von der Seite, läufst nach links und rechts, springst und fällst. ",
                "Controls. You see the world from the side; you walk left and right, jump and fall. ");
            t += Loc.T("Bewegen: ", "Move: ") + (pad ? Loc.T("linker Stick oder Steuerkreuz. ", "left stick or d-pad. ") : Loc.T("Pfeiltasten. ", "arrow keys. "));
            t += Loc.T("Springen: ", "Jump: ") + K(ButtonNames.Jump, "A") + Loc.T(", länger halten springt höher. Mit dem Nagel schlagen: ", ", holding it longer jumps higher. Strike with the nail: ") + K(ButtonNames.Attack, "X")
                + Loc.T(", mit hoch oder runter auch nach oben, und in der Luft nach unten. Heilen: ", ", with up or down also upwards, and downwards in the air. Heal: ") + K(ButtonNames.Cast, "B")
                + Loc.T(" am Boden halten, das kostet Seele, die du mit Treffern sammelst. ", " held on the ground; it costs soul, which you gain by hitting enemies. ");
            t += Loc.T("Sprechen, lesen, setzen, Türen: nach oben drücken. An einer Bank wird gespeichert. Inventar: ", "Talk, read, sit, doors: press up. A bench saves the game. Inventory: ") + K(ButtonNames.Inventory, Loc.T("Ansicht-Taste", "View button")) + ". ";
            t += Loc.T("Tasten des Mods: ", "Mod keys: ");
            if (pad)
                t += Loc.T("Rechter Stick gedrückt schaltet den Navigator ein, er zeigt mit Tönen den Weg. Rechter Stick hoch und runter wählt das Ziel. Rechter Stick kurz zur Seite sagt den Weg an, zur Seite gehalten führt er dich selbst hin. ",
                    "Pressing the right stick turns on the navigator, which shows the way with tones. Right stick up and down selects the target. Right stick briefly sideways tells the path, held sideways it takes you there itself. ");
            else
                t += Loc.T("F8 schaltet den Navigator ein, er zeigt mit Tönen den Weg. Umschalt F8 wählt das nächste Ziel. Strg F5 sagt den Weg an, Strg F7 führt dich selbst hin. ",
                    "F8 turns on the navigator, which shows the way with tones. Shift F8 selects the next target. Control F5 tells the path, Control F7 takes you there itself. ");
            t += Loc.T("Strg F6 sagt, wo die Geschichte weitergeht. F5 sagt deinen Zustand. F11 öffnet das Mod-Menü, Strg stoppt die Sprache. ",
                "Control F6 tells where the story goes on. F5 tells your status. F11 opens the mod menu, Control stops speech. ");
            if (Settings.SceneEnabled) t += SceneAI.KeyText();
            return t;
        }

        static bool Due()
        {
            if (Settings.ControlsAnnounce.Value == 0 || shown) return false;
            return Settings.ControlsAnnounce.Value == 2 || Settings.ControlsShown.Value < TextVersion;
        }

        /// <summary>Jedes Bild; beginnt, sobald der Spieler eine Sekunde lang wirklich steuern kann.</summary>
        public static void Update()
        {
            if (active) { UpdateActive(); return; }
            if (!Due()) return;
            HeroController h = G.Hero;
            if (G.Quiet || h == null || !h.cState.onGround) { playingSince = -1f; return; }
            float now = Time.realtimeSinceStartup;
            if (playingSince < 0f) { playingSince = now; return; }
            if (now - playingSince < 1f) return;
            active = true; shown = true; releasing = false; since = now;
            Freeze.Begin();
            Log.Info("Steuerungsansage (Fassung " + TextVersion + ")");
            Speech.Say(Text() + Loc.T("Weiter mit einer beliebigen Taste. Rechter Stick gedrückt oder F9 wiederholt.", "Continue with any key. Right stick pressed or F9 repeats."));
        }

        static void UpdateActive()
        {
            Freeze.Hold();
            if (releasing) { if (!Keys.AnyHeld) End(); return; }
            if (Time.realtimeSinceStartup - since < 0.5f) return;
            if (Keys.PadPressed(Keys.PAD_RS) || Keys.Plain(Keys.F9))
            {
                Speech.Say(Text() + Loc.T("Weiter mit einer beliebigen Taste.", "Continue with any key."));
                return;
            }
            if (Keys.Alt) return; // Alt+F4 und Alt+Tab gehören Windows
            if (Keys.AnyNew) releasing = true;
        }

        public static void Abort() { active = false; }

        static void End()
        {
            active = false;
            Freeze.End();
            if (Settings.ControlsShown.Value < TextVersion) { Settings.ControlsShown.Value = TextVersion; Settings.Save(); }
            Log.Info("Steuerungsansage beendet");
            Speech.Say(Loc.T("Los geht's.", "Here we go."));
        }
    }
}
