using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HKAccess
{
    public enum EntryKind { Toggle, Number, Choice, Action, Hidden, Text, Submenu }

    /// <summary>Ein Eintrag im Mod-Menü und in HKAccess.cfg. Texte deutsch und englisch.</summary>
    public class Entry
    {
        public string Key, Label, Help, Group, Unit;
        public string LabelEn, HelpEn, UnitEn;
        public EntryKind Kind;
        public int Value, Default, Min, Max, Step;
        public string Str, StrDefault;
        public string[] Choices, ChoicesEn;
        public Action Run;
        /// <summary>Aktion mit Zustand ("Szenenbeschreibung: aus"): Wert zum Ansagen.</summary>
        public Func<string> State;
        public Action<int> Preview;
        /// <summary>Für Stimmen-Einträge: Hauptsprache (0x07 Deutsch, 0x09 Englisch).</summary>
        public int VoiceLang;
        /// <summary>Für Auswahllisten, deren Inhalt erst zur Laufzeit feststeht.</summary>
        public Func<string[]> DynamicChoices;
        /// <summary>Beschriftung, die sich zur Laufzeit ändert ("Stimme für Deutsch").</summary>
        public Func<string> DynamicLabel;
        /// <summary>Ton, der zu diesem Eintrag gehört (Töne lernen im Mod-Menü).</summary>
        public string ToneKey;
        /// <summary>Untermenü: Einträge dieser Ebene (ohne "Zurück", das fügt das Menü an).</summary>
        public List<Entry> Children;

        public string[] GetChoices()
        {
            if (DynamicChoices != null) return DynamicChoices();
            return Loc.En && ChoicesEn != null ? ChoicesEn : Choices;
        }
        public string L { get { return DynamicLabel != null ? DynamicLabel() : Loc.T(Label, LabelEn ?? Label); } }
        public string H { get { return Loc.T(Help ?? "", HelpEn ?? Help ?? ""); } }
        public string U { get { return Loc.T(Unit ?? "", UnitEn ?? Unit ?? ""); } }

        public Entry En(string label, string help)
        {
            LabelEn = label; HelpEn = help;
            return this;
        }
    }

    /// <summary>Alle Schalter und Werte. Datei: BepInEx/config/HKAccess.cfg</summary>
    public static class Settings
    {
        public const int CurrentControlsVersion = 2;
        /// <summary>Bei neuen Menüeinträgen erhöhen: dann erscheint das Menü einmal beim Start.</summary>
        public const int CurrentMenuVersion = 9;
        public static readonly List<Entry> All = new List<Entry>();
        public static bool Ready;
        static string path;
        public static bool MenuIsNew;

        // Funktionen
        public static Entry Cutscenes, ReadMenus, ReadTexts, ReadDialogs, PromptHints, ObstacleHints, EdgeHints, HazardWarnings,
            EnemyRadar, EnemyKnock, EnemyAlarm, HealthHints, Navigator, OnlyReachable, MainPath, Teleport, AutoGuide, StatusQuery, DuckSpeech, DuckTones;
        // Werte
        public static Entry ModLanguage, SpeechOutput, Voice, VoiceEn, VoicesSapi, VoicesOneCore, SpeechRate, ToneVolume, KnockVolume, DuckLevel;
        // Feinheiten
        public static Entry AnnounceDefeated, AnnounceGeo, SoulTone, NavRightStick, RouteRightStick, VerboseLog, ShowMenuOnStart, MenuTones;
        // Erleichterungen
        public static Entry ProtectTraps, ProtectEnemies, EnemyDamage, GameSpeed, JumpAssist, ResumeAtTakeoff;
        // Controller
        public static Entry NavButton, TeleportCombo, StopButton;
        // Steuerungsansage, Szenenbeschreibung, Lautstärke je Tongruppe
        public static Entry ControlsAnnounce, ControlsShown, SceneOn, ScenePadEntry, SceneKeyEntry, SceneAutoUpdateEntry, SceneNoteEntry, SceneCountEntry;
        public static Entry VolBeacon, VolObstacles, VolDanger, VolAlarm, VolStatus;
        public static bool SceneEnabled { get { return On(SceneOn); } set { SceneOn.Value = value ? 1 : 0; } }
        public static int ScenePad { get { return ScenePadEntry.Value == 2 ? 0 : ScenePadEntry.Value + 1; } }
        public static int SceneKey { get { return SceneKeyEntry.Value; } }
        public static bool SceneAutoUpdate { get { return On(SceneAutoUpdateEntry); } }
        public static bool SceneNoteShown { get { return On(SceneNoteEntry); } set { SceneNoteEntry.Value = value ? 1 : 0; } }
        public static int SceneCount { get { return SceneCountEntry.Value; } set { SceneCountEntry.Value = value; } }
        // Versteckt
        public static Entry FirstRun, JumpSingleCm, JumpDoubleCm, JumpMeasured, ControlsVersion, MenuVersion, ExplainedReset, ExplainedWall, ExplainedEnemy, ExplainedJumpAssist, ExplainedPause, ExplainedGuide;

        public static bool On(Entry e) { return e != null && e.Value != 0; }

        static Entry Toggle(string key, string label, bool def, string help)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = label; e.Kind = EntryKind.Toggle; e.Default = def ? 1 : 0; e.Value = e.Default; e.Help = help;
            e.Min = 0; e.Max = 1; e.Step = 1;
            All.Add(e);
            return e;
        }

        static Entry Number(string key, string label, int def, int min, int max, int step, string unit, string help)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = label; e.Kind = EntryKind.Number; e.Default = def; e.Value = def;
            e.Min = min; e.Max = max; e.Step = step; e.Unit = unit; e.Help = help;
            if (unit == "Prozent") e.UnitEn = "percent";
            All.Add(e);
            return e;
        }

        static Entry Vol(string key, string label, string labelEn, string help, string helpEn)
        {
            return Number(key, label, 100, 0, 200, 10, "Prozent", help + " 100 Prozent ist normal, 0 schaltet diese Töne aus.").En(labelEn, helpEn + " 100 percent is normal, 0 turns these tones off.");
        }

        static Entry Choice(string key, string label, int def, string[] choices, string[] choicesEn, string help)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = label; e.Kind = EntryKind.Choice; e.Default = def; e.Value = def;
            e.Choices = choices; e.ChoicesEn = choicesEn; e.Min = 0; e.Max = choices.Length - 1; e.Step = 1; e.Help = help;
            All.Add(e);
            return e;
        }

        static Entry VoiceEntry(string key, string label, int lang, string help)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = label; e.Kind = EntryKind.Text; e.Str = ""; e.StrDefault = ""; e.Help = help; e.VoiceLang = lang;
            All.Add(e);
            return e;
        }

        /// <summary>Gespeicherter Text ohne eigenen Menüeintrag (z. B. Wunschstimmen je Ausgabeweg "7:Hedda;9:Zira").</summary>
        static Entry TextValue(string key)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = key; e.Kind = EntryKind.Text; e.Str = ""; e.StrDefault = "";
            All.Add(e);
            return e;
        }

        static Entry Hidden(string key, int def)
        {
            Entry e = new Entry();
            e.Key = key; e.Label = key; e.Kind = EntryKind.Hidden; e.Default = def; e.Value = def;
            e.Min = int.MinValue; e.Max = int.MaxValue;
            All.Add(e);
            return e;
        }

        public static void Init(string configDir)
        {
            All.Clear();
            Cutscenes = Toggle("Cutscenes", "Zwischensequenzen beschreiben", true, "Beschreibt die Videos des Spiels kurz in Sprechpausen: Vorspann, Zwischensequenzen und alle Enden. Überspringst du ein Video, verstummt auch die Beschreibung.")
                .En("Describe cutscenes", "Briefly describes the videos of the game in pauses: the opening, cutscenes and all endings. If you skip a video, its description stops, too.");
            ReadMenus = Toggle("ReadMenus", "Menüs vorlesen", true, "Liest die Auswahl in den Menüs des Spiels vor, mit Wert und Position.")
                .En("Read menus", "Reads the selected item in the game's menus, with value and position.");
            ReadTexts = Toggle("ReadTexts", "Bildschirmtexte vorlesen", true, "Liest neue Texte vor: Gebietsnamen, Gegenstände, Inventar, Läden, Einblendungen.")
                .En("Read screen texts", "Reads new texts: area names, items, inventory, shops, pop-ups.");
            ReadDialogs = Toggle("ReadDialogs", "Gespräche vorlesen", true, "Liest jede Seite eines Gesprächs und jede Schrifttafel vor.")
                .En("Read dialogues", "Reads every page of a conversation and every lore tablet.");
            PromptHints = Toggle("PromptHints", "Interaktionshinweise", true, "Sagt an, wenn du mit etwas sprechen, dich setzen oder etwas lesen kannst, und welche Richtung du dafür drückst.")
                .En("Interaction hints", "Tells you when you can talk, sit or read something, and which direction to press.");
            ObstacleHints = Toggle("ObstacleHints", "Wand-Hinweise", true, "Wenn du gegen eine Wand läufst: Seite, Höhe und ob ein Sprung reicht. Klick, wenn du an einer Wand hängst.")
                .En("Wall hints", "When you walk into a wall: side, height and whether a jump is enough. A click when you cling to a wall.");
            EdgeHints = Toggle("EdgeHints", "Kanten und Abgründe", true, "Leiser Klick vor einer Kante in Laufrichtung. Warnung bei tiefen Abgründen, Gefahr darunter und bekannten Absturzstellen.")
                .En("Edges and pits", "A soft click before an edge ahead. Warning for deep pits, hazards below and known fall spots.");
            HazardWarnings = Toggle("HazardWarnings", "Gefahrenwarnungen", true, "Warnt vor Stacheln, Säure und anderen Fallen in Laufrichtung, mit Lage und Tipp. Sagt die Ursache von Schaden und Zurücksetzen.")
                .En("Hazard warnings", "Warns about spikes, acid and other traps ahead, with position and a tip. Tells the cause of damage and resets.");
            EnemyRadar = Toggle("EnemyRadar", "Gegner-Radar", true, "Sagt sichtbare Gegner mit Seite und Entfernung an und meldet besiegte Gegner.")
                .En("Enemy radar", "Announces visible enemies with side and distance and reports defeated enemies.");
            EnemyKnock = Toggle("EnemyKnock", "Gegner-Klopfen", true, "Weiches Klopfen für den nächsten sichtbaren Gegner bis 10 Meter. Seite gleich Stereo, schneller gleich näher, höher gleich oberhalb.")
                .En("Enemy knock", "A soft knock for the nearest visible enemy up to 10 meters. Side is stereo, faster is closer, higher is above.");
            EnemyAlarm = Toggle("EnemyAlarm", "Gegner-Alarm bei Annäherung", true, "Harter Warnton und kurze Ansage, wenn ein Gegner auf deiner Höhe schnell näher kommt, früh genug zum Reagieren.")
                .En("Enemy approach alarm", "A sharp warning tone and short announcement when an enemy at your height comes closer, early enough to react.");
            HealthHints = Toggle("HealthHints", "Kampf- und Gesundheitshinweise", true, "Töne bei Schaden und Heilung, Warnpuls bei der letzten Maske, Ansage bei Tod und Schatten.")
                .En("Combat and health hints", "Tones for damage and healing, a warning pulse on the last mask, announcements for death and your shade.");
            Navigator = Toggle("Navigator", "Navigator", true, "Peilton zu Ausgängen, Bänken, Figuren und Gegenständen. F8 ein und aus, Umschalt plus F8 nächstes Ziel, Strg plus F5 Wegfinder.")
                .En("Navigator", "Beacon tone to exits, benches, characters and items. F8 on and off, Shift plus F8 next target, Control plus F5 path finder.");
            OnlyReachable = Toggle("OnlyReachable", "Nur erreichbare Ziele", true, "Der Navigator bietet nur Ziele an, die du von deinem Standort aus zu Fuß und mit Sprüngen erreichen kannst. Ziele in anderen Abschnitten bleiben stumm. Ein gewähltes Ziel führt dich Schritt für Schritt über den Weg.")
                .En("Only reachable targets", "The navigator only offers targets you can reach from where you are by walking and jumping. Targets in other sections stay silent. A chosen target leads you step by step along the path.");
            MainPath = Toggle("MainPath", "Hauptweg", true, "Der Mod kennt die Räume des Spiels und die übliche Reihenfolge der Story-Ziele. Der Navigator bietet zuerst den Ausgang an, der zum nächsten erreichbaren Ziel führt, und beim Betreten eines Raums sagt der Mod kurz, wo der Hauptweg weitergeht. Strg plus F6 sagt den Hauptweg jederzeit.")
                .En("Main path", "The mod knows the game's rooms and the usual order of story goals. The navigator first offers the exit that leads to the next reachable goal, and when you enter a room the mod briefly says where the main path continues. Control plus F6 tells the main path at any time.");
            Teleport = Toggle("Teleport", "Rettungs-Teleport", true, "Notausgang, wenn du feststeckst: Strg plus F8 zweimal teleportiert über die Wand vor dir oder zum Navigator-Ziel. Strg plus Umschalt plus F8 bringt dich zurück zur letzten sicheren Stelle. Landeplätze werden vorher geprüft.")
                .En("Rescue teleport", "Emergency exit when you are stuck: Control plus F8 twice teleports over the wall ahead or to the navigator target. Control plus Shift plus F8 returns you to the last safe spot. Landing spots are checked first.");
            AutoGuide = Toggle("AutoGuide", "Hinführen", true, "Nur auf Tastendruck: Strg plus F7, oder rechten Stick eine knappe Sekunde zur Seite halten. Der Mod läuft und springt dann selbst den Weg zum Navigator-Ziel und zerschlägt unterwegs Zerbrechliches. Jede eigene Eingabe beendet es sofort. Vor Gegnern hält er an, außer die Erleichterung gegen Gegnerschaden ist an.")
                .En("Guiding", "Only on key press: Control plus F7, or hold the right stick sideways for almost a second. The mod then walks and jumps the path to the navigator target itself and breaks breakable things on the way. Any input of yours ends it at once. It stops before enemies unless the assist against enemy damage is on.");
            StatusQuery = Toggle("StatusQuery", "Statusabfrage", true, "F5 sagt Masken, Seele, Geo und Gebiet. Umschalt plus F5 beschreibt die Umgebung.")
                .En("Status query", "F5 tells masks, soul, geo and area. Shift plus F5 describes the surroundings.");
            DuckSpeech = Toggle("DuckSpeech", "Spiel leiser bei Sprache", true, "Macht das Spiel leiser, solange der Mod spricht.")
                .En("Duck game for speech", "Lowers the game volume while the mod speaks.");
            DuckTones = Toggle("DuckTones", "Spiel leiser bei Tönen", false, "Macht das Spiel auch bei Orientierungstönen kurz leiser.")
                .En("Duck game for tones", "Also lowers the game volume briefly for orientation tones.");

            ModLanguage = Choice("ModLanguage", "Sprache des Mods", 0, new string[] { "automatisch wie das Spiel", "Deutsch", "English" },
                new string[] { "automatic, like the game", "Deutsch", "English" },
                "Automatisch: Ist das Spiel auf Deutsch, spricht der Mod deutsch, sonst englisch. Texte aus dem Spiel werden immer in der Spielsprache vorgelesen.")
                .En("Mod language", "Automatic: if the game is in German the mod speaks German, otherwise English. Game texts are always read in the game's language.");
            SpeechOutput = Choice("SpeechOutput", "Sprachausgabe", 0, new string[] { "SAPI", "OneCore", "Screenreader" },
                new string[] { "SAPI", "OneCore", "screen reader" },
                "SAPI: klassische Windows-Stimmen wie Hedda. OneCore: die neueren Windows-Stimmen wie Katja. Screenreader: der Mod spricht über deinen laufenden Screenreader, zum Beispiel JAWS oder NVDA, auch auf der Braillezeile; Tempo und Stimme bestimmt dann der Screenreader. Ein Wechsel gilt sofort. Geht ein Weg nicht, sagt der Mod es und nimmt den nächsten.")
                .En("Speech output", "SAPI: classic Windows voices like Hedda. OneCore: the newer Windows voices like Katja. Screen reader: the mod speaks through your running screen reader, for example JAWS or NVDA, also on braille; rate and voice are then set by the screen reader. A change applies at once. If a way does not work, the mod says so and takes the next one.");
            VoicesSapi = TextValue("VoicesSapi");
            VoicesOneCore = TextValue("VoicesOneCore");
            Voice = VoiceEntry("Voice", "Deutsche Stimme", 0x07, "Welche deutsche SAPI-Stimme spricht. Automatisch: deine Windows-Standardstimme, wenn sie Deutsch spricht, sonst die erste deutsche Stimme.")
                .En("German voice", "Which German SAPI voice speaks. Automatic: your Windows default voice if it speaks German, otherwise the first German voice.");
            VoiceEn = VoiceEntry("VoiceEn", "Englische Stimme", 0x09, "Welche englische SAPI-Stimme spricht. Automatisch: deine Windows-Standardstimme, wenn sie Englisch spricht, sonst die erste englische Stimme.")
                .En("English voice", "Which English SAPI voice speaks. Automatic: your Windows default voice if it speaks English, otherwise the first English voice.");
            SpeechRate = Number("SpeechRate", "Sprechtempo", 2, -10, 10, 1, "", "Tempo der Stimme. F7 schneller, Umschalt plus F7 langsamer.")
                .En("Speech rate", "Speed of the voice. F7 faster, Shift plus F7 slower.");
            ToneVolume = Number("ToneVolume", "Lautstärke der Orientierungstöne", 70, 0, 100, 5, "Prozent", "Lautstärke aller Töne des Mods.")
                .En("Orientation tone volume", "Volume of all mod tones.");
            KnockVolume = Number("KnockVolume", "Gegner-Klopfen", 100, 0, 200, 10, "Prozent", "Zusätzliche Lautstärke für das Gegner-Klopfen, damit es im Kampflärm hörbar bleibt.")
                .En("Enemy knock volume", "Extra volume for the enemy knock so it stays audible in battle noise.");
            VolBeacon = Vol("VolBeacon", "Lautstärke Navigator-Töne", "Navigator tone volume", "Peilton, Ziel erreicht, Landeton, Teleport.", "Beacon, target reached, landing tone, teleport.");
            VolObstacles = Vol("VolObstacles", "Lautstärke Wand- und Kantentöne", "Wall and edge tone volume", "Wand-Stopp, Kantenklick, Wandhängen, Sturz, oben angekommen.", "Wall stop, edge click, wall cling, fall, made it up.");
            VolDanger = Vol("VolDanger", "Lautstärke Gefahrentöne", "Danger tone volume", "Stacheln, Säure, Dornen und tiefe Abgründe voraus.", "Spikes, acid, thorns and deep pits ahead.");
            VolAlarm = Vol("VolAlarm", "Lautstärke Gegner-Alarm und besiegte Gegner", "Enemy alarm and defeat volume", "Warnton bei Annäherung und der Ton für besiegte Gegner. Das Klopfen hat einen eigenen Regler.", "Approach warning and the tone for defeated enemies. The knock has its own setting.");
            VolStatus = Vol("VolStatus", "Lautstärke Gesundheit und Hinweise", "Health and hint tone volume", "Schaden, Heilung, letzte Maske, genug Seele, Interaktion, Erfolg.", "Damage, healing, last mask, enough soul, interaction, success.");
            DuckLevel = Number("DuckLevel", "Spiel-Lautstärke beim Sprechen", 60, 10, 100, 10, "Prozent", "So laut bleibt das Spiel, während der Mod spricht.")
                .En("Game volume while speaking", "How loud the game stays while the mod speaks.");

            AnnounceDefeated = Toggle("AnnounceDefeated", "Besiegte Gegner melden", true, "Ton von der Seite des Gegners, bei Bossen auch eine Ansage.")
                .En("Report defeated enemies", "A tone from the enemy's side, for bosses also an announcement.");
            AnnounceGeo = Toggle("AnnounceGeo", "Aufgesammeltes Geo ansagen", false, "Sagt kurz an, wie viel Geo du gerade aufgesammelt hast.")
                .En("Announce collected geo", "Briefly tells how much geo you just collected.");
            SoulTone = Toggle("SoulTone", "Ton, wenn Heilen möglich", true, "Heller Ton, sobald genug Seele zum Heilen da ist.")
                .En("Tone when healing is possible", "A bright tone as soon as you have enough soul to heal.");
            NavRightStick = Toggle("NavRightStick", "Navigator-Ziel mit rechtem Stick wechseln", true, "Rechter Stick hoch oder runter wechselt das Navigator-Ziel.")
                .En("Change navigator target with right stick", "Right stick up or down changes the navigator target.");
            RouteRightStick = Toggle("RouteRightStick", "Wegfinder mit rechtem Stick links oder rechts", true, "Rechter Stick nach links oder rechts sucht den Weg zum Navigator-Ziel, wie Strg plus F5. Hollow Knight benutzt den rechten Stick nicht.")
                .En("Path finder with right stick left or right", "Right stick left or right finds the path to the navigator target, like Control plus F5. Hollow Knight does not use the right stick.");
            VerboseLog = Toggle("VerboseLog", "Ausführliches Protokoll", false, "Schreibt viele Messwerte ins Protokoll. Zum Testen und vor einer Fehlermeldung einschalten.")
                .En("Verbose log", "Writes many measurements to the log. Turn it on for testing and before reporting a problem.");
            MenuTones = Toggle("MenuTones", "Töne im Menü vorspielen", true, "Gehört zu einem Eintrag ein Ton, spielt das Menü ihn nach der Ansage vor, sobald die Sprache ruhig ist.")
                .En("Play tones in the menu", "If an entry has a tone, the menu plays it after the announcement once speech is quiet.");
            ShowMenuOnStart = Toggle("ShowMenuOnStart", "Mod-Menü bei jedem Start zeigen", false, "Öffnet dieses Menü bei jedem Spielstart.")
                .En("Show mod menu on every start", "Opens this menu every time the game starts.");

            ProtectTraps = Toggle("ProtectTraps", "Erleichterung: Fallen kosten keine Maske", false, "Stacheln, Säure und Dornen setzen dich weiter zurück, kosten aber keine Maske. Standardmäßig aus.")
                .En("Assist: traps cost no mask", "Spikes, acid and thorns still reset you but cost no mask. Off by default.");
            ProtectEnemies = Toggle("ProtectEnemies", "Erleichterung: Gegner verursachen keinen Schaden", false, "Treffer von Gegnern kosten keine Maske und stoßen dich nicht zurück. Gegner bleiben besiegbar. Standardmäßig aus.")
                .En("Assist: enemies deal no damage", "Enemy hits cost no mask and do not knock you back. Enemies can still be defeated. Off by default.");
            EnemyDamage = Choice("EnemyDamage", "Erleichterung: Schaden an Gegnern", 0, new string[] { "normal", "doppelt", "dreifach", "vierfach" },
                new string[] { "normal", "double", "triple", "quadruple" },
                "Deine Treffer zählen mehrfach, bei allen Gegnern und Bossen. Kämpfe werden kürzer. Standardmäßig normal.")
                .En("Assist: damage to enemies", "Your hits count several times, against all enemies and bosses. Fights get shorter. Normal by default.");
            JumpAssist = Choice("JumpAssist", "Erleichterung: Sprunghilfe", 0, new string[] { "aus", "lenkt in der Luft", "übernimmt den ganzen Sprung" }, new string[] { "off", "steers in the air", "does the whole jump" },
                "Hilft bei Sprüngen, während der Navigator dich führt. Lenkt in der Luft: Du springst und hältst die Sprungtaste selbst, der Mod lenkt zum Landepunkt und bremst dort. Übernimmt den ganzen Sprung: Du tippst an der Absprungstelle nur die Sprungtaste, Höhe und Richtung rechnet der Mod aus. Gegenlenken beendet die Hilfe für diesen Sprung. Standardmäßig aus.")
                .En("Assist: jump help", "Helps with jumps while the navigator guides you. Steers in the air: you jump and hold the jump button yourself, the mod steers to the landing spot and stops there. Does the whole jump: at the take-off spot you only tap the jump button, the mod works out height and direction. Steering against it ends the help for that jump. Off by default.");
            ResumeAtTakeoff = Toggle("ResumeAtTakeoff", "Erleichterung: nach einer Falle am Absprung weiter", false, "Nach Stacheln oder Säure setzt dich das Spiel oft weit zurück. Mit dieser Hilfe stehst du danach wieder dort, wo du zuletzt sicher standest. Standardmäßig aus.")
                .En("Assist: continue at take-off after a trap", "After spikes or acid the game often puts you far back. With this assist you are put back where you last stood safely. Off by default.");
            GameSpeed = Number("GameSpeed", "Erleichterung: Spielgeschwindigkeit", 100, 50, 100, 10, "Prozent", "Verlangsamt das ganze Spiel. 100 Prozent ist normal.")
                .En("Assist: game speed", "Slows down the whole game. 100 percent is normal.");

            NavButton = Choice("NavButton", "Navigator-Taste am Controller", 0,
                new string[] { "rechten Stick drücken (R3)", "aus" }, new string[] { "press right stick (R3)", "off" },
                "Mit welcher Controller-Taste der Navigator ein- und ausgeschaltet wird. Hollow Knight benutzt den rechten Stick nicht.")
                .En("Navigator button on controller", "Which controller button turns the navigator on and off. Hollow Knight does not use the right stick.");
            TeleportCombo = Choice("TeleportCombo", "Teleport am Controller", 0,
                new string[] { "linken Stick halten, rechten Stick zweimal drücken (L3 + R3)", "aus" },
                new string[] { "hold left stick, press right stick twice (L3 + R3)", "off" },
                "Rettungs-Teleport am Controller. Hollow Knight benutzt beide Stick-Tasten nicht. Solange der linke Stick gedrückt ist, schaltet R3 den Navigator nicht um.")
                .En("Teleport on controller", "Rescue teleport on the controller. Hollow Knight uses neither stick button. While the left stick is pressed, R3 does not toggle the navigator.");
            StopButton = Choice("StopButton", "Sprache stoppen am Controller", 0,
                new string[] { "aus", "linken Stick drücken (L3)" }, new string[] { "off", "press left stick (L3)" },
                "Controller-Taste, die die Sprache sofort unterbricht, wie Strg. Hollow Knight benutzt L3 nicht, aber beim Laufen drückt man ihn leicht aus Versehen.")
                .En("Stop speech on controller", "Controller button that stops speech at once, like Control. Hollow Knight does not use L3, but it is easy to press by accident while walking.");

            ControlsAnnounce = Choice("ControlsAnnounce", "Steuerung zu Beginn ansagen", 1, new string[] { "aus", "nur beim ersten Mal", "bei jedem Spielstart" }, new string[] { "off", "only the first time", "every time the game starts" },
                "Sobald du die Figur steuern kannst, hält das Spiel an und der Mod sagt die Tasten. Eine beliebige Taste geht weiter.")
                .En("Announce controls at the beginning", "As soon as you can control the character, the game pauses and the mod tells the keys. Any key continues.");
            ControlsShown = Hidden("ControlsShown", 0);
            SceneOn = Hidden("SceneEnabled", 0);
            ScenePadEntry = Choice("ScenePad", "Taste am Controller", 0, new string[] { "beide Sticks und LB und RB, bei PlayStation L1 und R1", "beide Sticks und LT und RT, bei PlayStation L2 und R2", "aus" },
                new string[] { "both sticks plus LB and RB, L1 and R1 on PlayStation", "both sticks plus LT and RT, L2 and R2 on PlayStation", "off" },
                "Womit du am Controller die Szenenbeschreibung startest. Erst beide Sticks drücken, dann die beiden anderen Tasten dazu.")
                .En("Controller buttons", "What starts the scene description on the controller. Press both sticks first, then add the other two buttons.");
            SceneKeyEntry = Choice("SceneKey", "Taste auf der Tastatur", 0, new string[] { "Umschalt F11", "Strg Umschalt F7", "aus" }, new string[] { "Shift F11", "Control Shift F7", "off" },
                "Womit du auf der Tastatur die Szenenbeschreibung startest.").En("Keyboard shortcut", "What starts the scene description on the keyboard.");
            SceneAutoUpdateEntry = Toggle("SceneAutoUpdate", "Automatisch nach Modell-Updates sehen", true, "Sieht bei eingeschalteter Szenenbeschreibung höchstens einmal in 7 Tagen beim Spielstart nach, für alle Mods zusammen. Dabei wird nur die Katalogdatei geladen und nichts über dich gesendet.")
                .En("Check for model updates automatically", "With scene description on, checks at most once every 7 days when the game starts, for all mods together. Only the catalog file is loaded and nothing about you is sent.");
            SceneNoteEntry = Hidden("SceneNoteShown", 0);
            SceneCountEntry = Hidden("SceneCount", 0);

            FirstRun = Hidden("FirstRun", 1);
            JumpSingleCm = Hidden("JumpSingleCm", 460);
            JumpDoubleCm = Hidden("JumpDoubleCm", 760);
            JumpMeasured = Hidden("JumpMeasured", 0);
            ControlsVersion = Hidden("ControlsVersion", 0);
            MenuVersion = Hidden("MenuVersion", 0);
            ExplainedReset = Hidden("ExplainedReset", 0);
            ExplainedWall = Hidden("ExplainedWall", 0);
            ExplainedEnemy = Hidden("ExplainedEnemy", 0);
            ExplainedJumpAssist = Hidden("ExplainedJumpAssist", 0);
            ExplainedPause = Hidden("ExplainedPause", 0);
            ExplainedGuide = Hidden("ExplainedGuide", 0);

            path = Path.Combine(configDir, "HKAccess.cfg");
            bool existed = File.Exists(path);
            Load();
            if (!existed) { ControlsVersion.Value = CurrentControlsVersion; MenuVersion.Value = CurrentMenuVersion; }
            if (ControlsVersion.Value < CurrentControlsVersion)
            {
                NavButton.Value = NavButton.Default;
                TeleportCombo.Value = TeleportCombo.Default;
                ControlsVersion.Value = CurrentControlsVersion;
            }
            // Bis 0.4.x gab es zwei Stimmen-Einträge (deutsch, englisch) nur für SAPI: in die neue Liste übernehmen
            if (string.IsNullOrEmpty(VoicesSapi.Str) && (!string.IsNullOrEmpty(Voice.Str) || !string.IsNullOrEmpty(VoiceEn.Str)))
            {
                List<string> parts = new List<string>();
                if (!string.IsNullOrEmpty(Voice.Str)) parts.Add("7:" + Voice.Str);
                if (!string.IsNullOrEmpty(VoiceEn.Str)) parts.Add("9:" + VoiceEn.Str);
                VoicesSapi.Str = string.Join(";", parts.ToArray());
                Voice.Str = ""; VoiceEn.Str = "";
            }
            if (MenuVersion.Value < CurrentMenuVersion)
            {
                MenuIsNew = true;
                MenuVersion.Value = CurrentMenuVersion;
            }
            Save();
            Ready = true;
        }

        public static Entry Find(string key)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Key == key) return All[i];
            return null;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(path)) { Save(); return; }
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    Entry e = Find(line.Substring(0, eq).Trim());
                    if (e == null) continue;
                    string v = line.Substring(eq + 1).Trim();
                    if (e.Kind == EntryKind.Text) { e.Str = v; continue; }
                    int n;
                    if (int.TryParse(v, out n))
                    {
                        if (e.Kind != EntryKind.Hidden) n = Math.Max(e.Min, Math.Min(e.Max, n));
                        e.Value = n;
                    }
                }
            }
            catch (Exception ex) { Log.Err("Einstellungen nicht lesbar: " + ex.Message); }
        }

        public static void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("# HKAccess Einstellungen. Am besten im Spiel mit F11 ändern.\r\n");
                foreach (Entry e in All)
                {
                    if (e.Kind == EntryKind.Action) continue;
                    if (e.Kind != EntryKind.Hidden && e.Label != null) sb.Append("# ").Append(e.Label).Append("\r\n");
                    sb.Append(e.Key).Append('=').Append(e.Kind == EntryKind.Text ? (e.Str ?? "") : e.Value.ToString()).Append("\r\n");
                }
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex) { Log.Err("Einstellungen nicht speicherbar: " + ex.Message); }
        }

        public static Dictionary<string, string> Snapshot()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (Entry e in All) d[e.Key] = e.Kind == EntryKind.Text ? (e.Str ?? "") : e.Value.ToString();
            return d;
        }

        public static void Restore(Dictionary<string, string> d)
        {
            foreach (Entry e in All)
            {
                string v;
                if (!d.TryGetValue(e.Key, out v)) continue;
                if (e.Kind == EntryKind.Text) e.Str = v; else e.Value = int.Parse(v);
            }
        }
    }
}
