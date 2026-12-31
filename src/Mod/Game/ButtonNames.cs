using System;
using System.Collections.Generic;
using InControl;

namespace HKAccess
{
    /// <summary>
    /// Übersetzt die Belegung des Spiels in gesprochene Namen. Hollow Knight benutzt InControl;
    /// die Belegung kommt direkt aus dem InputHandler, je nachdem, ob zuletzt Controller oder Tastatur benutzt wurde.
    /// </summary>
    public static class ButtonNames
    {
        public static bool PadActive
        {
            get
            {
                try
                {
                    InputHandler ih = InputHandler.Instance;
                    return ih != null && ih.lastActiveController == BindingSourceType.DeviceBindingSource;
                }
                catch { return false; }
            }
        }

        public static string Pad(InputControlType t)
        {
            switch (t)
            {
                case InputControlType.Action1: return "A";
                case InputControlType.Action2: return "B";
                case InputControlType.Action3: return "X";
                case InputControlType.Action4: return "Y";
                case InputControlType.LeftBumper: return "LB (L1)";
                case InputControlType.RightBumper: return "RB (R1)";
                case InputControlType.LeftTrigger: return "LT (L2)";
                case InputControlType.RightTrigger: return "RT (R2)";
                case InputControlType.LeftStickButton: return Loc.T("linken Stick drücken (L3)", "press left stick (L3)");
                case InputControlType.RightStickButton: return Loc.T("rechten Stick drücken (R3)", "press right stick (R3)");
                case InputControlType.DPadUp: return Loc.T("Steuerkreuz hoch", "d-pad up");
                case InputControlType.DPadDown: return Loc.T("Steuerkreuz runter", "d-pad down");
                case InputControlType.DPadLeft: return Loc.T("Steuerkreuz links", "d-pad left");
                case InputControlType.DPadRight: return Loc.T("Steuerkreuz rechts", "d-pad right");
                case InputControlType.Back:
                case InputControlType.Select:
                case InputControlType.View:
                case InputControlType.Share: return Loc.T("Ansicht", "View");
                case InputControlType.Start:
                case InputControlType.Menu:
                case InputControlType.Options: return Loc.T("Menü", "Menu");
                case InputControlType.None: return Loc.T("nicht belegt", "not assigned");
                default: return t.ToString();
            }
        }

        static readonly Dictionary<string, string> keyNames = new Dictionary<string, string>
        {
            { "UpArrow", "Pfeil hoch" }, { "DownArrow", "Pfeil runter" }, { "LeftArrow", "Pfeil links" }, { "RightArrow", "Pfeil rechts" },
            { "Space", "Leertaste" }, { "Return", "Eingabe" }, { "Escape", "Escape" }, { "Tab", "Tabulator" },
            { "LeftShift", "Umschalt links" }, { "RightShift", "Umschalt rechts" }, { "LeftControl", "Strg links" }, { "RightControl", "Strg rechts" },
            { "LeftAlt", "Alt links" }, { "RightAlt", "Alt Gr" }, { "Backspace", "Rücktaste" }, { "None", "nicht belegt" }
        };

        static string EnKey(string k)
        {
            switch (k)
            {
                case "UpArrow": return "arrow up";
                case "DownArrow": return "arrow down";
                case "LeftArrow": return "arrow left";
                case "RightArrow": return "arrow right";
                case "Return": return "Enter";
                case "LeftShift": return "left Shift";
                case "RightShift": return "right Shift";
                case "LeftControl": return "left Control";
                case "RightControl": return "right Control";
                case "LeftAlt": return "left Alt";
                case "RightAlt": return "Alt Gr";
                case "None": return "not assigned";
                default: return k;
            }
        }

        public static string Key(string k)
        {
            if (string.IsNullOrEmpty(k)) return Loc.T("nicht belegt", "not assigned");
            string n;
            if (keyNames.TryGetValue(k, out n)) return Loc.En ? EnKey(k) : n;
            if (k.StartsWith("Key") && k.Length == 4) return k.Substring(3);
            if (k.StartsWith("Alpha") && k.Length == 6) return k.Substring(5);
            return k;
        }

        /// <summary>Name der Taste für eine Aktion des Spiels, z. B. "A" oder "Z".</summary>
        public static string For(PlayerAction a)
        {
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih == null || a == null) return "";
                if (PadActive) return Pad(ih.GetButtonBindingForAction(a));
                InputHandler.KeyOrMouseBinding kb = ih.GetKeyBindingForAction(a);
                return Key(kb.ToString());
            }
            catch { return ""; }
        }

        public static string Jump { get { return Safe(delegate (HeroActions h) { return h.jump; }); } }
        public static string Dash { get { return Safe(delegate (HeroActions h) { return h.dash; }); } }

        static string Safe(Func<HeroActions, PlayerAction> pick)
        {
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih == null || ih.inputActions == null) return "";
                return For(pick(ih.inputActions));
            }
            catch { return ""; }
        }

        /// <summary>
        /// Taste zu einem Tipp-Text des Spiels ("Halte Springen", "Angreifen"), über Schlüsselwörter in vielen Sprachen.
        /// Leer, wenn kein Wort sicher passt.
        /// </summary>
        public static string ForWords(string text)
        {
            string t = (text ?? "").ToLowerInvariant();
            string[][] map = {
                new[] { "superdash", "superDash" }, new[] { "supersprint", "superDash" }, new[] { "kristall", "superDash" },
                new[] { "traumnagel", "dreamNail" }, new[] { "dream nail", "dreamNail" },
                new[] { "springen", "jump" }, new[] { "jump", "jump" },
                new[] { "angreifen", "attack" }, new[] { "attack", "attack" }, new[] { "angriff", "attack" },
                new[] { "fokus", "cast" }, new[] { "focus", "cast" }, new[] { "zaubern", "cast" }, new[] { "zauber", "cast" },
                new[] { "sprint", "dash" }, new[] { "dash", "dash" },
                new[] { "inventar", "openInventory" }, new[] { "inventory", "openInventory" },
                new[] { "karte", "quickMap" }, new[] { "map", "quickMap" },
            };
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih == null || ih.inputActions == null) return "";
                HeroActions h = ih.inputActions;
                foreach (string[] m in map)
                {
                    if (!t.Contains(m[0])) continue;
                    PlayerAction a = null;
                    switch (m[1])
                    {
                        case "superDash": a = h.superDash; break;
                        case "dreamNail": a = h.dreamNail; break;
                        case "jump": a = h.jump; break;
                        case "attack": a = h.attack; break;
                        case "cast": a = h.cast; break;
                        case "dash": a = h.dash; break;
                        case "openInventory": a = h.openInventory; break;
                        case "quickMap": a = h.quickMap; break;
                    }
                    return For(a);
                }
            }
            catch { }
            return "";
        }

        public static string Attack { get { return Safe(delegate (HeroActions h) { return h.attack; }); } }

        public static string Cast { get { return Safe(delegate (HeroActions h) { return h.cast; }); } }
        public static string Inventory { get { return Safe(delegate (HeroActions h) { return h.openInventory; }); } }

        /// <summary>F4: aktuelle Belegung der wichtigsten Aktionen.</summary>
        public static string Overview()
        {
            try
            {
                InputHandler ih = InputHandler.Instance;
                if (ih == null || ih.inputActions == null) return Loc.T("Belegung nicht verfügbar.", "Bindings not available.");
                HeroActions h = ih.inputActions;
                string[] names = Loc.En
                    ? new string[] { "Jump", "Attack", "Dash", "Focus and cast", "Quick cast", "Super dash", "Dream nail", "Inventory", "Quick map" }
                    : new string[] { "Springen", "Angreifen", "Dash", "Fokus und Zauber", "Schnellzauber", "Superdash", "Traumnagel", "Inventar", "Schnellkarte" };
                PlayerAction[] acts = { h.jump, h.attack, h.dash, h.cast, h.quickCast, h.superDash, h.dreamNail, h.openInventory, h.quickMap };
                List<string> parts = new List<string>();
                for (int i = 0; i < acts.Length; i++) parts.Add(names[i] + " " + For(acts[i]));
                return (PadActive ? "Controller: " : Loc.T("Tastatur: ", "Keyboard: ")) + string.Join(", ", parts.ToArray()) + ".";
            }
            catch (Exception e)
            {
                Log.Err("Belegung: " + e.Message);
                return Loc.T("Belegung nicht verfügbar.", "Bindings not available.");
            }
        }
    }
}
