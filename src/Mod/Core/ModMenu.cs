using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HKAccess
{
    /// <summary>
    /// Gesprochenes Mod-Menü (F11). Solange es offen ist, steht das Spiel still und reagiert nicht auf die Menütasten.
    /// </summary>
    public static partial class ModMenu
    {
        public static bool IsOpen;
        // Ebenen: Hauptebene, darunter Untermenüs (Leitfaden: ab etwa zehn Einträgen gliedern)
        static List<Entry> main = new List<Entry>();
        static List<Entry> items = new List<Entry>();
        static Entry currentSub;
        static int mainIndex;
        static int index;
        static Dictionary<string, string> snapshot;
        static float openedAt;
        // Töne lernen: Ton des Eintrags nach der Ansage vorspielen, sobald die Sprache ruhig ist
        static Sfx.Sample pendingTone;
        static float pendingToneSince;

        static Entry Action(string label, string help, Action run)
        {
            Entry e = new Entry();
            e.Key = "_" + label; e.Label = label; e.Kind = EntryKind.Action; e.Help = help; e.Run = run;
            return e;
        }

        static Entry Sub(string label, string labelEn, string help, string helpEn, params Entry[] children)
        {
            Entry e = new Entry();
            e.Key = "_sub_" + label; e.Label = label; e.LabelEn = labelEn; e.Help = help; e.HelpEn = helpEn;
            e.Kind = EntryKind.Submenu;
            e.Children = new List<Entry>();
            foreach (Entry c in children) if (c != null) e.Children.Add(c);
            return e;
        }

        static Entry Tone(Entry e, string key) { e.ToneKey = key; return e; }

        /// <summary>Ein Eintrag "Stimme für &lt;aktuelle Sprache&gt;", gespeichert je Sprache und je Ausgabeweg.</summary>
        static Entry voiceEntry;

        static Entry VoiceChoice()
        {
            if (voiceEntry != null) return voiceEntry;
            Entry e = new Entry();
            e.Key = "_voice"; e.Kind = EntryKind.Text; e.Label = "Stimme";
            e.DynamicLabel = delegate { return Loc.T("Stimme für ", "Voice for ") + Lang.Name(Lang.Mod); };
            e.Help = "Welche Stimme die Mod-Sprache spricht. Automatisch: deine Windows-Standardstimme, wenn sie diese Sprache spricht, sonst die erste passende. Gespeichert wird je Sprache und je Sprachausgabe. Texte des Spiels in einer anderen Sprache bekommen automatisch eine passende Stimme.";
            e.HelpEn = "Which voice speaks the mod language. Automatic: your Windows default voice if it speaks this language, otherwise the first matching one. Saved per language and per speech output. Game texts in another language automatically get a matching voice.";
            voiceEntry = e;
            return e;
        }

        static void Build()
        {
            main.Clear();
            main.Add(Sub("Sprache und Stimme", "Language and voice", "Sprache des Mods, Sprachausgabe, Stimme, Tempo, Spiel leiser beim Sprechen.", "Mod language, speech output, voice, rate, ducking.",
                Settings.ModLanguage, Settings.SpeechOutput, VoiceChoice(), Settings.SpeechRate, Settings.DuckSpeech, Settings.DuckTones, Settings.DuckLevel,
                Action("Stimmen anzeigen", "Sagt, welche Stimmen gefunden wurden und über welchen Weg der Mod spricht.", VoiceReport)
                    .En("Show voices", "Tells which voices were found and which output the mod uses.")));
            main.Add(Sub("Vorlesen", "Reading", "Menüs, Bildschirmtexte, Gespräche, Hinweise, Status.", "Menus, screen texts, dialogues, hints, status.",
                Settings.ReadMenus, Settings.ReadTexts, Settings.ReadDialogs, Settings.Cutscenes, Tone(Settings.PromptHints, "prompt"), Settings.StatusQuery, Settings.AnnounceGeo));
            main.Add(Sub("Gegner und Kampf", "Enemies and combat", "Gegner-Radar, Klopfen, Alarm, Gefahren, Gesundheit.", "Enemy radar, knock, alarm, hazards, health.",
                Settings.EnemyRadar, Tone(Settings.EnemyKnock, "knock"), Tone(Settings.EnemyAlarm, "alarm"), Tone(Settings.AnnounceDefeated, "defeated"),
                Tone(Settings.HazardWarnings, "danger"), Tone(Settings.HealthHints, "damage"), Tone(Settings.SoulTone, "soul")));
            main.Add(Sub("Navigation und Teleport", "Navigation and teleport", "Navigator, Hauptweg, Wände, Kanten, Rettungs-Teleport.", "Navigator, main path, walls, edges, rescue teleport.",
                Tone(Settings.Navigator, "beacon"), Settings.MainPath, Settings.OnlyReachable, Tone(Settings.ObstacleHints, "wall"), Tone(Settings.EdgeHints, "edge"), Settings.AutoGuide, Tone(Settings.Teleport, "tpPossible")));
            main.Add(Sub("Töne und Lautstärke", "Tones and volume", "Lautstärken, Töne im Menü, alle Töne vorspielen.", "Volumes, tones in the menu, play all tones.",
                Tone(Settings.ToneVolume, "beacon"), Tone(Settings.KnockVolume, "knock"), Settings.VolBeacon, Settings.VolObstacles, Settings.VolDanger, Settings.VolAlarm, Settings.VolStatus, Settings.MenuTones,
                Action("Alle Töne vorspielen", "Spielt jeden Ton des Mods mit seiner Bedeutung vor. Strg unterbricht die Ansage, Rücktaste oder B beendet.", ToneTest.Start)
                    .En("Play all tones", "Plays every tone of the mod with its meaning. Control stops the speech, Backspace or B ends it.")));
            main.Add(Sub("Erleichterungen", "Assists", "Schutz vor Schaden, mehr Schaden an Gegnern, Sprunghilfe, Spielgeschwindigkeit. Alle standardmäßig aus.", "Damage protection, more damage to enemies, jump help, game speed. All off by default.",
                Settings.ProtectTraps, Settings.ProtectEnemies, Settings.EnemyDamage, Tone(Settings.JumpAssist, "land"), Settings.ResumeAtTakeoff, Settings.GameSpeed));
            main.Add(Sub("Controller", "Controller", "Tasten am Controller für Navigator, Wegfinder, Teleport und Sprache stoppen.", "Controller buttons for navigator, path finder, teleport and stopping speech.",
                Settings.NavButton, Settings.NavRightStick, Settings.RouteRightStick, Settings.TeleportCombo, Settings.StopButton));
            main.Add(Sub("Erweitert", "Advanced", "Protokoll und Start-Verhalten.", "Log and start behaviour.",
                Settings.ControlsAnnounce, Settings.VerboseLog, Settings.ShowMenuOnStart));
            BuildScene();
            main.Add(Action("Steuerung ansagen", "Sagt die Tasten des Spiels und des Mods.", delegate { Speech.Say(Controls.Text()); })
                .En("Announce controls", "Tells the keys of the game and of the mod."));
            main.Add(Action("Donation", "Öffnet die Spendenseite im Browser.", delegate { OpenUrl("https://buymeacoffee.com/blindretrogamer/", "Donation"); })
                .En("Donation", "Opens the donation page in the browser."));
            main.Add(Action("Accessibility Mods by Grybyx", "Öffnet die Seite mit weiteren Zugänglichkeits-Mods im Browser.", delegate { OpenUrl("https://github.com/grybyx/", "Accessibility Mods by Grybyx"); })
                .En("Accessibility Mods by Grybyx", "Opens the page with more accessibility mods in the browser."));
            main.Add(Action("Speichern und schließen", "Speichert alle Werte und kehrt ins Spiel zurück. Taste F11.", delegate { Close(true); })
                .En("Save and close", "Saves all values and returns to the game. Key F11."));
            main.Add(Action("Verwerfen und schließen", "Stellt alle Werte auf den Stand beim Öffnen zurück. Rücktaste oder B auf der Hauptebene.", delegate { Close(false); })
                .En("Discard and close", "Restores all values to how they were when the menu opened. Backspace or B on the main level."));
            items = main;
            currentSub = null;
        }

        static Entry backEntry;
        static Entry Back()
        {
            if (backEntry == null)
                backEntry = Action("Zurück", "Zurück zur Hauptebene. Rücktaste oder B.", LeaveSub).En("Back", "Back to the main level. Backspace or B.");
            return backEntry;
        }

        static void EnterSub(Entry sub)
        {
            mainIndex = index;
            currentSub = sub;
            items = new List<Entry>(sub.Children);
            items.Add(Back());
            index = 0;
            Sfx.MenuClick();
            Say(sub.L + ". " + Describe(items[0]), items[0]);
        }

        static void LeaveSub()
        {
            if (currentSub == null) return;
            items = main;
            currentSub = null;
            index = mainIndex;
            Sfx.MenuClick();
            Say(Describe(items[index]), items[index]);
        }

        static void OpenUrl(string url, string name)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(url);
                psi.UseShellExecute = true;
                System.Diagnostics.Process.Start(psi);
                Speech.Say(Loc.T("Öffne " + name + " im Browser. Mit Alt und Tab kommst du zurück ins Spiel.", "Opening " + name + " in the browser. Alt plus Tab takes you back to the game."));
            }
            catch (Exception ex)
            {
                Log.Err("Browser: " + ex.Message);
                Speech.Say(Loc.T("Der Browser ließ sich nicht öffnen. Die Adresse steht in der Anleitung: " + url, "The browser could not be opened. The address is in the readme: " + url));
            }
        }

        static string OutputName()
        {
            switch (Speech.Output)
            {
                case 1: return "OneCore";
                case 2: return Loc.T("Screenreader ", "screen reader ") + Speech.Backend;
                default: return "SAPI";
            }
        }

        static void VoiceReport()
        {
            if (!Speech.ServerRunning) { Speech.Say(Loc.T("Der Sprachserver läuft nicht. Es spricht die Windows-Standardstimme. Bitte die Daten schicken.", "The speech server is not running. The Windows default voice is speaking. Please send the data.")); return; }
            List<string> parts = new List<string>();
            parts.Add(Loc.T("Sprachausgabe: ", "Speech output: ") + OutputName());
            if (Speech.Output == 2 && Speech.Backend != "OneCore")
            {
                parts.Add(Loc.T("Stimme und Tempo bestimmt der Screenreader", "Voice and rate are set by the screen reader"));
                Speech.Say(string.Join(". ", parts.ToArray()) + ".");
                return;
            }
            Speech.VoiceEntry[] all = Speech.AllVoices();
            Dictionary<string, List<string>> byLang = new Dictionary<string, List<string>>();
            List<string> order = new List<string>();
            foreach (Speech.VoiceEntry v in all)
            {
                string l = Lang.Name(v.Lcid);
                if (!byLang.ContainsKey(l)) { byLang[l] = new List<string>(); order.Add(l); }
                byLang[l].Add(v.Name);
            }
            parts.Add(Loc.T("Standardstimme: ", "Default voice: ") + (Speech.DefaultVoice.Length > 0 ? Speech.DefaultVoice : Loc.T("unbekannt", "unknown")));
            foreach (string l in order) parts.Add(l + ": " + string.Join(", ", byLang[l].ToArray()));
            parts.Add(Loc.T("Spielsprache: ", "Game language: ") + Lang.Name(Lang.Game));
            Speech.Say(string.Join(". ", parts.ToArray()) + ".");
        }

        public static void Open()
        {
            if (IsOpen) return;
            Build();
            snapshot = Settings.Snapshot();
            index = 0;
            IsOpen = true;
            openedAt = Time.realtimeSinceStartup;
            Freeze.Begin();
            bool first = Settings.On(Settings.FirstRun);
            string intro = first
                ? Loc.T("Willkommen bei Hollow Knight Zugang. Dies ist das Mod-Menü. Pfeil hoch und runter oder Steuerkreuz wählt, Eingabe oder A öffnet ein Untermenü oder schaltet um, Pfeil links und rechts ändert, F1 oder Y erklärt, Rücktaste oder B geht zurück. Mit Speichern geht es ins Spiel. ",
                        "Welcome to Hollow Knight Access. This is the mod menu. Arrow up and down or the d-pad selects, Enter or A opens a submenu or toggles, arrow left and right changes, F1 or Y explains, Backspace or B goes back. Save takes you into the game. ")
                : (Settings.MenuIsNew ? Loc.T("Mod-Menü. Es gibt neue Einträge und Untermenüs. ", "Mod menu. There are new entries and submenus. ") : Loc.T("Mod-Menü. ", "Mod menu. "));
            Settings.MenuIsNew = false;
            Say(intro + Describe(items[index]), items[index]);
            Log.Info("Mod-Menü geöffnet");
            OfferSceneUpdate(false);
        }

        public static void Close(bool save)
        {
            if (!IsOpen) return;
            ToneTest.Stop();
            pendingTone = null;
            if (save)
            {
                Settings.FirstRun.Value = 0;
                Settings.Save();
                Speech.ApplySettings();
                Speech.Say(Loc.T("Gespeichert.", "Saved."));
            }
            else
            {
                Settings.Restore(snapshot);
                // Ausgabeweg sofort zurück, auch nach "Verwerfen"
                Speech.Restart(Settings.SpeechOutput.Value);
                Speech.ApplySettings();
                Speech.Say(Loc.T("Verworfen.", "Discarded."));
            }
            IsOpen = false;
            dialogs.Clear();
            dialogTitle = null;
            items = main;
            currentSub = null;
            Freeze.End();
            Log.Info("Mod-Menü geschlossen, gespeichert=" + save);
        }

        static string ValueText(Entry e)
        {
            switch (e.Kind)
            {
                case EntryKind.Toggle: return e.Value != 0 ? Loc.T("an", "on") : Loc.T("aus", "off");
                case EntryKind.Number: return e.Value + (string.IsNullOrEmpty(e.U) ? "" : " " + e.U);
                case EntryKind.Choice:
                    {
                        string[] c = e.GetChoices();
                        return (c != null && e.Value >= 0 && e.Value < c.Length) ? c[e.Value] : e.Value.ToString();
                    }
                case EntryKind.Text:
                    {
                        if (e == voiceEntry)
                        {
                            if (Speech.Output == 2 && Speech.Backend != "OneCore") return Loc.T("bestimmt der Screenreader", "set by the screen reader");
                            string w = Speech.WantedVoice(Lang.Mod);
                            return w.Length == 0 ? Loc.T("automatisch", "automatic") : w;
                        }
                        return string.IsNullOrEmpty(e.Str) ? Loc.T("automatisch", "automatic") : e.Str;
                    }
                default: return e.State != null ? e.State() : "";
            }
        }

        // ---------- Anzeige auf dem Bildschirm (für sehende Helfer; aus RCGAccess 0.4.6 übernommen) ----------

        static Texture2D texBack, texPanel, texSel;
        static GUIStyle stTitle, stItem, stSel, stHelp, stKeys;
        static int styleSize;
        static bool drawFailed;

        static Texture2D Tex(Color c)
        {
            Texture2D t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        static GUIStyle Style(int size, Color c, bool bold, bool wrap)
        {
            GUIStyle s = new GUIStyle(GUI.skin.label);
            s.fontSize = size;
            s.normal.textColor = c;
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.wordWrap = wrap;
            s.richText = false;
            return s;
        }

        /// <summary>Zeichnet das Menü (IMGUI, aus Runner.OnGUI). Fehler werden nur einmal protokolliert.</summary>
        public static void Draw()
        {
            if (!IsOpen || items == null || items.Count == 0) return;
            try
            {
                float sc = Mathf.Max(0.5f, Screen.height / 1080f);
                int fs = Mathf.RoundToInt(28 * sc);
                if (texBack == null) { texBack = Tex(new Color(0f, 0f, 0f, 0.75f)); texPanel = Tex(new Color(0.08f, 0.08f, 0.12f, 0.95f)); texSel = Tex(new Color(0.95f, 0.8f, 0.2f, 1f)); }
                if (stTitle == null || styleSize != fs)
                {
                    styleSize = fs;
                    stTitle = Style(Mathf.RoundToInt(34 * sc), Color.white, true, false);
                    stItem = Style(fs, new Color(0.92f, 0.92f, 0.92f), false, false);
                    stSel = Style(fs, Color.black, true, false);
                    stHelp = Style(Mathf.RoundToInt(24 * sc), new Color(0.85f, 0.85f, 0.7f), false, true);
                    stKeys = Style(Mathf.RoundToInt(20 * sc), new Color(0.7f, 0.7f, 0.7f), false, true);
                }
                GUI.depth = -1000;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), texBack);
                float w = Mathf.Min(1150f * sc, Screen.width - 40f), h = Mathf.Min(900f * sc, Screen.height - 40f);
                Rect panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
                GUI.DrawTexture(panel, texPanel);
                float pad = 24f * sc, x = panel.x + pad, y = panel.y + pad, iw = w - 2 * pad;
                string title = "HKAccess " + Mod.Version + (dialogTitle != null ? "  >  " + dialogTitle : currentSub != null ? "  >  " + currentSub.L : "") + "   (" + (index + 1) + "/" + items.Count + ")";
                GUI.Label(new Rect(x, y, iw, 46f * sc), title, stTitle);
                y += 60f * sc;
                float lineH = 42f * sc;
                float helpH = 170f * sc;
                int visible = Mathf.Max(3, (int)((panel.yMax - pad - helpH - y) / lineH));
                int first = Mathf.Clamp(index - visible / 2, 0, Mathf.Max(0, items.Count - visible));
                if (first > 0) GUI.Label(new Rect(x + iw - 40f * sc, y - 34f * sc, 40f * sc, 34f * sc), "\u25B2", stItem);
                for (int i = first; i < items.Count && i < first + visible; i++)
                {
                    Entry e = items[i];
                    string v = ValueText(e);
                    string text = (i == index ? "\u25BA " : "   ") + e.L + (v.Length > 0 ? ":  " + v : "") + (e.Kind == EntryKind.Submenu ? "  ..." : "");
                    Rect r = new Rect(x, y, iw, lineH);
                    if (i == index) GUI.DrawTexture(r, texSel);
                    GUI.Label(new Rect(x + 8f * sc, y + 2f * sc, iw - 16f * sc, lineH), text, i == index ? stSel : stItem);
                    y += lineH;
                }
                if (first + visible < items.Count) GUI.Label(new Rect(x + iw - 40f * sc, y, 40f * sc, 34f * sc), "\u25BC", stItem);
                float hy = panel.yMax - pad - helpH;
                GUI.Label(new Rect(x, hy, iw, helpH - 50f * sc), items[index].H, stHelp);
                GUI.Label(new Rect(x, panel.yMax - pad - 46f * sc, iw, 46f * sc),
                    Loc.T("Pfeil hoch/runter wählen, links/rechts ändern, Eingabe umschalten oder öffnen, F1 erklären, Rücktaste zurück, F11 speichern und schließen",
                        "Up/down select, left/right change, Enter toggle or open, F1 explain, Backspace back, F11 save and close"), stKeys);
            }
            catch (Exception ex)
            {
                if (!drawFailed) { drawFailed = true; Log.Err("Mod-Menü zeichnen: " + ex.Message); }
            }
        }

        static string Describe(Entry e)
        {
            string v = ValueText(e);
            string kind = e.Kind == EntryKind.Action && e.State == null && dialogs.Count == 0 ? Loc.T(", Aktion", ", action") : (e.Kind == EntryKind.Submenu ? Loc.T(", Untermenü", ", submenu") : "");
            return e.L + (v.Length > 0 ? ": " + v : "") + kind + ". " + (index + 1) + Loc.T(" von ", " of ") + items.Count;
        }

        /// <summary>Ansage im Menü; gehört zum Eintrag ein Ton, wird er danach vorgespielt.</summary>
        static void Say(string text, Entry e)
        {
            Speech.Say(text);
            pendingTone = null;
            if (e != null && !string.IsNullOrEmpty(e.ToneKey) && Settings.On(Settings.MenuTones))
            {
                pendingTone = Sfx.Find(e.ToneKey);
                pendingToneSince = Time.realtimeSinceStartup;
            }
        }

        static void Move(int d)
        {
            index = (index + d + items.Count) % items.Count;
            Sfx.MenuClick();
            Say(Describe(items[index]), items[index]);
        }

        static void Change(int d)
        {
            Entry e = items[index];
            switch (e.Kind)
            {
                case EntryKind.Toggle:
                    e.Value = e.Value != 0 ? 0 : 1;
                    break;
                case EntryKind.Number:
                    e.Value = Math.Max(e.Min, Math.Min(e.Max, e.Value + d * e.Step));
                    break;
                case EntryKind.Choice:
                    {
                        int n = e.GetChoices().Length;
                        e.Value = (e.Value + d + n) % n;
                        break;
                    }
                case EntryKind.Text:
                    {
                        if (e != voiceEntry) return;
                        if (Speech.Output == 2 && Speech.Backend != "OneCore")
                        {
                            Speech.Say(Loc.T("Die Stimme bestimmt der Screenreader.", "The voice is set by the screen reader."));
                            return;
                        }
                        string[] v = Speech.VoiceNames(Lang.Mod);
                        if (v.Length == 0)
                        {
                            Speech.Say(Loc.T("Keine Stimmen dieser Sprache gefunden.", "No voices for this language found."));
                            return;
                        }
                        List<string> c = new List<string>();
                        c.Add("");
                        c.AddRange(v);
                        int cur = Math.Max(0, c.IndexOf(Speech.WantedVoice(Lang.Mod)));
                        cur = (cur + d + c.Count) % c.Count;
                        Speech.SetWantedVoice(Lang.Mod, c[cur]);
                        Speech.ApplySettings();
                        break;
                    }
                default:
                    return;
            }
            if (e == Settings.SpeechRate) Speech.ApplySettings();
            if (e == Settings.SpeechOutput)
            {
                // sofort umschalten; der neue Server spricht die Ansage schon
                Speech.Restart(e.Value);
            }
            if (e == Settings.ToneVolume) Sfx.Beacon(0, 0, false);
            if (e == Settings.KnockVolume) Sfx.Knock(0, 0);
            if (e == Settings.VolBeacon) Sfx.Beacon(0, 0, false);
            if (e == Settings.VolObstacles) Sfx.WallStop(0);
            if (e == Settings.VolDanger) Sfx.Danger(0);
            if (e == Settings.VolAlarm) Sfx.EnemyAlarm(0);
            if (e == Settings.VolStatus) Sfx.Damage();
            Speech.Say(ValueText(e));
        }

        static void Activate()
        {
            Entry e = items[index];
            if (e.Kind == EntryKind.Submenu) { EnterSub(e); return; }
            if (e.Kind == EntryKind.Action) { if (e.Run != null) e.Run(); return; }
            Change(1);
        }

        static void GoBack()
        {
            if (ToneTest.Running) { ToneTest.Stop(); Speech.Say(Loc.T("Tontest beendet.", "Tone test ended.")); return; }
            if (dialogs.Count > 0) { PopDialog(); Speech.Say(Describe(items[index])); return; }
            if (currentSub != null) LeaveSub();
            else Close(false);
        }

        public static void Update()
        {
            if (!IsOpen) return;
            Freeze.Hold();
            ToneTest.Update();
            if (pendingTone != null && !Speech.IsSpeaking && Time.realtimeSinceStartup - pendingToneSince > 0.4f)
            {
                Sfx.Sample t = pendingTone;
                pendingTone = null;
                t.Play();
            }
            if (Time.realtimeSinceStartup - openedAt < 0.2f) return;

            if (Keys.Pressed(Keys.UP) || Keys.PadPressed(Keys.PAD_UP) || Keys.PadPressed(Keys.LS_UP)) Move(-1);
            else if (Keys.Pressed(Keys.DOWN) || Keys.PadPressed(Keys.PAD_DOWN) || Keys.PadPressed(Keys.LS_DOWN)) Move(1);
            else if (Keys.Pressed(Keys.LEFT) || Keys.PadPressed(Keys.PAD_LEFT) || Keys.PadPressed(Keys.LS_LEFT)) Change(-1);
            else if (Keys.Pressed(Keys.RIGHT) || Keys.PadPressed(Keys.PAD_RIGHT) || Keys.PadPressed(Keys.LS_RIGHT)) Change(1);
            else if (Keys.Pressed(Keys.RETURN) || Keys.Pressed(Keys.SPACE) || Keys.PadPressed(Keys.PAD_A)) Activate();
            else if (Keys.Pressed(Keys.F1) || Keys.PadPressed(Keys.PAD_Y))
            {
                Entry e = items[index];
                string h = e.H;
                Speech.Say(h.Length > 0 ? h : Loc.T("Keine Erklärung.", "No explanation."));
            }
            else if (Keys.Pressed(Keys.BACK) || Keys.PadPressed(Keys.PAD_B)) GoBack();
            else if (Keys.Pressed(Keys.F11)) Close(true);
        }
    }

    /// <summary>Spielt alle Töne nacheinander mit ihrer Bedeutung vor (Umschalt+F6 oder Mod-Menü). Quelle: Sfx.Catalog.</summary>
    public static class ToneTest
    {
        static int step = -1;
        static float next;
        static Sfx.Sample pending;
        static float playAt;

        public static bool Running { get { return step >= 0; } }
        public static void Start() { step = 0; next = Time.realtimeSinceStartup; }
        public static void Stop() { step = -1; pending = null; }

        public static void Update()
        {
            if (step < 0 || Time.realtimeSinceStartup < next) return;
            if (Speech.IsSpeaking && step > 0 && Time.realtimeSinceStartup < next + 3f) return;
            List<Sfx.Sample> all = Sfx.Catalog;
            if (step >= all.Count) { step = -1; Speech.Say(Loc.T("Tontest fertig.", "Tone test finished.")); return; }
            Sfx.Sample s = all[step];
            Speech.Say(s.Name);
            step++;
            next = Time.realtimeSinceStartup + 1.8f;
            pending = s;
            playAt = Time.realtimeSinceStartup + 0.9f;
        }

        public static void LateUpdate()
        {
            if (pending == null) return;
            // erst wenn die Ansage verklungen ist (oder spätestens nach 2,5 s)
            if (Time.realtimeSinceStartup < playAt) return;
            if (Speech.IsSpeaking && Time.realtimeSinceStartup < playAt + 2.5f) return;
            Sfx.Sample s = pending;
            pending = null;
            s.Play();
            next = Mathf.Max(next, Time.realtimeSinceStartup + 0.9f);
        }
    }
}
