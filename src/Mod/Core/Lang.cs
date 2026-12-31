using System;
using UnityEngine;

namespace HKAccess
{
    /// <summary>Übersetzung der Mod-Texte: Loc.T("deutsch", "english").</summary>
    public static class Loc
    {
        public static bool En { get { return Lang.ModEnglish; } }
        public static string T(string de, string en) { return Lang.ModEnglish ? en : de; }
    }

    /// <summary>
    /// Sprachen nach Leitfaden: Der Mod spricht die Sprache des Spiels (Deutsch, sonst Englisch),
    /// Texte aus dem Spiel werden in der Spielsprache vorgelesen. Wechsel werden angesagt,
    /// fehlende Stimmen gemeldet. Einstellung "Sprache des Mods": automatisch, Deutsch, English.
    /// </summary>
    public static class Lang
    {
        static int game = 0x407;
        static string gameCode = "";
        static float next;
        static bool modEnglish;
        static bool started;
        static int announcedGame = -1;
        static bool announcedEnglish;
        static float voiceCheckAt = -1f;
        static string candidate = "";
        static float candidateSince;
        static float initAt;

        public static bool ModEnglish { get { return modEnglish; } }

        /// <summary>LCID der Mod-Ansagen: 0x407 oder 0x409.</summary>
        public static int Mod { get { return modEnglish ? 0x409 : 0x407; } }

        /// <summary>Windows-Sprachkennung (LCID) der Spielsprache.</summary>
        public static int Game
        {
            get
            {
                float now = Time.realtimeSinceStartup;
                if (now >= next)
                {
                    next = now + 0.4f;
                    try
                    {
                        // Neuen Wert erst übernehmen, wenn er 1,2 Sekunden stabil ist (beim Start wechseln Spiele kurz die Sprache)
                        string code = TeamCherry.Localization.Language.CurrentLanguage().ToString();
                        if (code != candidate) { candidate = code; candidateSince = now; }
                        if (code != gameCode && (gameCode.Length == 0 || now - candidateSince >= 1.2f))
                        {
                            gameCode = code;
                            game = FromCode(code);
                            Log.Info("Spielsprache: " + code + " -> " + game.ToString("X"));
                        }
                    }
                    catch { }
                }
                return game;
            }
        }

        public static bool GameIsGerman { get { return (Game & 0x3FF) == 0x07; } }

        static bool WantEnglish()
        {
            int s = Settings.ModLanguage != null ? Settings.ModLanguage.Value : 0;
            if (s == 1) return false;
            if (s == 2) return true;
            return !GameIsGerman;
        }

        /// <summary>Beim Start ohne Ansage festlegen.</summary>
        public static void Init()
        {
            modEnglish = WantEnglish();
            announcedEnglish = modEnglish;
            announcedGame = Game;
            started = true;
            initAt = Time.realtimeSinceStartup;
            voiceCheckAt = Time.realtimeSinceStartup + 4f;
            Log.Info("Mod-Sprache: " + (modEnglish ? "Englisch" : "Deutsch"));
        }

        /// <summary>Jedes Bild: Sprachwechsel erkennen und ansagen, fehlende Stimmen melden.</summary>
        public static void Update()
        {
            if (!started) return;
            float now = Time.realtimeSinceStartup;
            int g = Game;
            bool en = WantEnglish();
            bool changed = false;
            if (en != modEnglish)
            {
                modEnglish = en;
                Speech.ApplySettings();
                Log.Info("Mod-Sprache gewechselt: " + (en ? "Englisch" : "Deutsch"));
                changed = true;
            }
            if (g != announcedGame || en != announcedEnglish)
            {
                announcedGame = g;
                announcedEnglish = en;
                changed = true;
            }
            // Wechselansagen in den ersten Sekunden nach dem Start unterdrücken (Leitfaden)
            if (changed && now - initAt > 8f)
            {
                Speech.Queue(Loc.T("Sprache: ", "Language: ") + Name(g));
                voiceCheckAt = now + 0.5f;
            }
            else if (changed) Log.Info("Sprachwechsel beim Start, ohne Ansage: " + Name(g));
            if (voiceCheckAt > 0 && now >= voiceCheckAt && Speech.VoicesKnown)
            {
                voiceCheckAt = -1f;
                CheckVoice(g);
                if ((Mod & 0x3FF) != (g & 0x3FF)) CheckVoice(Mod);
            }
        }

        static void CheckVoice(int lcid)
        {
            if (Speech.VoiceNames(lcid).Length > 0) return;
            if (Speech.Output == 2 && Speech.Backend != "OneCore") return; // Screenreader wählt selbst
            string way = Speech.Output == 1 ? "OneCore" : "SAPI";
            string msg = Loc.T("Für " + Name(lcid) + " ist keine " + way + "-Stimme installiert. Es spricht die bisherige Stimme.",
                "No " + way + " voice is installed for " + Name(lcid) + ". The previous voice keeps speaking.");
            Log.Err("Keine Stimme für " + lcid.ToString("X"));
            Speech.Queue(msg);
        }

        public static int FromCode(string code)
        {
            switch ((code ?? "").ToUpperInvariant())
            {
                case "DE": case "DEU": case "GER": return 0x407;
                case "DE_AT": return 0xC07;
                case "DE_CH": return 0x807;
                case "EN": case "EN_US": case "ENG": return 0x409;
                case "EN_GB": return 0x809;
                case "ES": return 0x40A;
                case "ES_MX": return 0x80A;
                case "FR": return 0x40C;
                case "FR_CA": return 0xC0C;
                case "IT": return 0x410;
                case "JA": return 0x411;
                case "KO": return 0x412;
                case "PT": return 0x816;
                case "PT_BR": return 0x416;
                case "RU": return 0x419;
                case "ZH": case "ZH_CN": return 0x804;
                case "ZH_TW": case "ZH_HK": return 0x404;
                case "PL": return 0x415;
                case "NL": return 0x413;
                case "TR": return 0x41F;
                case "UK": return 0x422;
                default: return 0x409;
            }
        }

        public static string Name(int lcid)
        {
            switch (lcid & 0x3FF)
            {
                case 0x07: return Loc.T("Deutsch", "German");
                case 0x09: return Loc.T("Englisch", "English");
                case 0x0A: return Loc.T("Spanisch", "Spanish");
                case 0x0C: return Loc.T("Französisch", "French");
                case 0x10: return Loc.T("Italienisch", "Italian");
                case 0x11: return Loc.T("Japanisch", "Japanese");
                case 0x12: return Loc.T("Koreanisch", "Korean");
                case 0x16: return Loc.T("Portugiesisch", "Portuguese");
                case 0x19: return Loc.T("Russisch", "Russian");
                case 0x04: return Loc.T("Chinesisch", "Chinese");
                case 0x15: return Loc.T("Polnisch", "Polish");
                case 0x13: return Loc.T("Niederländisch", "Dutch");
                case 0x1F: return Loc.T("Türkisch", "Turkish");
                case 0x22: return Loc.T("Ukrainisch", "Ukrainian");
                default: return Loc.T("Sprache ", "language ") + lcid.ToString("X");
            }
        }
    }
}
