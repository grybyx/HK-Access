using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace HKAccess
{
    /// <summary>
    /// Verbindung zum Sprachserver: HKAccessSpeech.exe (32 Bit, SAPI) oder HKAccessSpeech64.exe (64 Bit, Prism:
    /// OneCore-Stimmen oder laufender Screenreader). Gewählt im Mod-Menü unter "Sprachausgabe"; ein Wechsel startet
    /// den passenden Server sofort neu. Geht OneCore oder der Screenreader nicht, nimmt der Mod SAPI und sagt es an.
    /// Befehle über die Standardeingabe, Text als Base64 (UTF-8), damit Umlaute sicher ankommen.
    /// Jede Ansage trägt ihre Sprache: Mod-Ansagen deutsch, Spieltexte in der Spielsprache.
    /// Rückmeldungen: "E 1" spricht, "E 0" fertig, "V lcid\tName" Stimmen, "D Name" Windows-Standardstimme.
    /// Fehlerausgabe und Exit-Code des Servers landen im Protokoll; stirbt er, wird er bis zu zweimal neu gestartet.
    /// </summary>
    public static class Speech
    {
        public class VoiceEntry { public int Lcid; public string Name; }

        static Process proc;
        static StreamWriter stdin;
        static volatile bool speaking;
        static volatile bool serverOk;
        static volatile bool serverDied;
        static int restarts;
        static string lastText = "";
        static int lastLang = Lang.Mod;
        static string dir;
        static readonly List<VoiceEntry> voices = new List<VoiceEntry>();
        static readonly object voiceLock = new object();
        static string defaultVoice = "";
        static volatile bool voicesKnown;
        static volatile string backend = "";
        static volatile string fallbackNote = "";
        static int runningOutput = -1;
        static float startedAt, readyAt = -1f;
        static string lastSaid = "";
        static float lastSaidAt = -100f;

        /// <summary>Ausgabeweg: 0 SAPI, 1 OneCore, 2 Screenreader.</summary>
        public static int Output { get { return runningOutput; } }
        public static string Backend { get { return backend; } }

        /// <summary>
        /// Spricht gerade jemand? Meldet der Sprachserver das Ende nicht, gilt die Ansage 2 Sekunden nach dem geschätzten Ende als fertig
        /// (Leitfaden: sonst bleibt das Spiel für immer leise und wartende Ansagen kommen nie).
        /// </summary>
        public static bool IsSpeaking { get { return serverOk ? speaking && UnityEngine.Time.realtimeSinceStartup < expectEnd + 2f : InProcSapi.IsSpeaking(); } }
        static float expectEnd;

        static void Expect(string text, bool interrupt)
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            float cps = 9f * (float)Math.Pow(3.0, Settings.SpeechRate.Value / 10.0); // eher zu langsam geschätzt
            expectEnd = (interrupt ? now : Math.Max(now, expectEnd)) + 1f + text.Length / cps;
        }
        public static bool ServerRunning { get { return serverOk; } }
        public static string LastText { get { return lastText; } }
        public static string DefaultVoice { get { return defaultVoice; } }
        public static bool VoicesKnown { get { return voicesKnown; } }

        public static void Init(string pluginDir)
        {
            dir = pluginDir;
            Start(Settings.SpeechOutput != null ? Settings.SpeechOutput.Value : 0);
        }

        /// <summary>Server für den gewählten Ausgabeweg neu starten (Wechsel im Mod-Menü, auch nach "Verwerfen").</summary>
        public static void Restart(int output)
        {
            if (output == runningOutput && serverOk) return;
            Log.Info("Sprachausgabe wechselt zu " + output);
            StopServer();
            restarts = 0;
            Start(output);
        }

        static void StopServer()
        {
            Process p = proc;
            serverOk = false;
            try { if (stdin != null) stdin.WriteLine("Q"); } catch { }
            try { if (p != null && !p.HasExited && !p.WaitForExit(400)) p.Kill(); } catch { }
            proc = null;
            stdin = null;
            speaking = false;
            serverDied = false;
        }

        static void Start(int output)
        {
            string name = output == 0 ? "HKAccessSpeech.exe" : "HKAccessSpeech64.exe";
            string exe = Path.Combine(dir, name);
            if (output != 0 && (!File.Exists(exe) || !File.Exists(Path.Combine(dir, "prism.dll"))))
            {
                Log.Err("64-Bit-Sprachserver oder prism.dll fehlt, nehme SAPI.");
                fallbackNote = Loc.T("OneCore und Screenreader fehlen in der Installation, es spricht SAPI.", "OneCore and screen reader support are missing from the installation, SAPI is speaking.");
                output = 0;
                exe = Path.Combine(dir, "HKAccessSpeech.exe");
            }
            runningOutput = output;
            backend = output == 0 ? "SAPI" : "";
            voicesKnown = false;
            lock (voiceLock) voices.Clear();
            if (!File.Exists(exe))
            {
                Log.Err("Sprachserver fehlt: " + exe + ". Weiche auf Sprache im Spiel aus (Standardstimme, ohne Ducking).");
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                if (output == 1) psi.Arguments = "onecore";
                else if (output == 2) psi.Arguments = "reader";
                psi.UseShellExecute = false;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = new UTF8Encoding(false);
                psi.StandardErrorEncoding = new UTF8Encoding(false);
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = dir;
                proc = Process.Start(psi);
                stdin = proc.StandardInput;
                stdin.AutoFlush = true;
                serverOk = true;
                serverDied = false;
                Thread t = new Thread(ReadLoop);
                t.IsBackground = true;
                t.Start();
                Thread e = new Thread(ErrorLoop);
                e.IsBackground = true;
                e.Start();
                startedAt = UnityEngine.Time.realtimeSinceStartup;
                readyAt = -1f;
                Log.Info("Sprachserver " + name + " " + psi.Arguments + " gestartet, PID " + proc.Id);
                ApplySettings();
            }
            catch (Exception e)
            {
                serverOk = false;
                Log.Err("Sprachserver nicht startbar: " + e.Message + ". Weiche auf Sprache im Spiel aus.");
            }
        }

        static void ReadLoop()
        {
            Process p = proc;
            try
            {
                StreamReader r = p.StandardOutput;
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    if (line == "E 1") speaking = true;
                    else if (line == "E 0") speaking = false;
                    else if (line.StartsWith("V "))
                    {
                        string rest = line.Substring(2);
                        int tab = rest.IndexOf('\t');
                        if (tab > 0)
                        {
                            VoiceEntry v = new VoiceEntry();
                            int.TryParse(rest.Substring(0, tab), System.Globalization.NumberStyles.HexNumber, null, out v.Lcid);
                            v.Name = rest.Substring(tab + 1);
                            lock (voiceLock) voices.Add(v);
                        }
                    }
                    else if (line.StartsWith("D "))
                    {
                        defaultVoice = line.Substring(2);
                        voicesKnown = true;
                        readyFlag = true;
                        int n;
                        lock (voiceLock) n = voices.Count;
                        if (n == 0) Log.Err("Sprachserver meldet 0 Stimmen!");
                        else Log.Info("Sprachserver meldet " + n + " Stimmen, Windows-Standard: " + defaultVoice);
                    }
                    else if (line == "VCLEAR")
                    {
                        lock (voiceLock) voices.Clear();
                    }
                    else if (line.StartsWith("B "))
                    {
                        backend = line.Substring(2);
                        Log.Info("Sprachausgabe über " + backend);
                    }
                    else if (line.StartsWith("F "))
                    {
                        string why = line.Substring(2);
                        Log.Err("Sprachserver-Rückfall: " + why);
                        if (why == "noreader") fallbackNote = Loc.T("Kein laufender Screenreader gefunden, es spricht OneCore.", "No running screen reader found, OneCore is speaking.");
                    }
                    else Log.Info("Sprachserver: " + line);
                }
            }
            catch (Exception e) { Log.Err("Sprachserver-Lesefehler: " + e.Message); }
            if (p != proc) { Log.Info("Alter Sprachserver beendet (Wechsel des Ausgabewegs)."); return; }
            serverOk = false;
            speaking = false;
            string code = "";
            try { if (p.WaitForExit(500)) code = ", Exit-Code " + p.ExitCode; } catch { }
            Log.Err("Sprachserver beendet" + code + ".");
            serverDied = true;
        }

        static void ErrorLoop()
        {
            Process p = proc;
            try
            {
                StreamReader r = p.StandardError;
                string line;
                while ((line = r.ReadLine()) != null)
                    if (line.Trim().Length > 0) Log.Err("Sprachserver-Fehler: " + line);
            }
            catch { }
        }

        static volatile bool readyFlag;

        /// <summary>
        /// Jedes Bild: Bereitmeldung abwarten (8 s, sonst Sprache im Spiel), Rückfall ansagen,
        /// abgestürzten Sprachserver neu starten (höchstens zweimal); 64-Bit-Server ohne Ausgabeweg -> SAPI.
        /// </summary>
        public static void Update()
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            FreshUpdate();
            if (readyFlag) { readyFlag = false; readyAt = now; Log.Info("Sprachserver bereit nach " + (now - startedAt).ToString("0.0") + " s"); }
            if (serverOk && readyAt < 0 && now - startedAt > 8f)
            {
                Log.Err("Sprachserver meldet sich nicht binnen 8 Sekunden, spreche im Spiel.");
                restarts = 99;
                StopServer();
                InProcSapi.Speak(Loc.T("Der Sprachserver antwortet nicht. Es spricht die Windows-Standardstimme.", "The speech server does not answer. The Windows default voice is speaking."), true);
                return;
            }
            if (fallbackNote.Length > 0 && (serverOk || runningOutput == 0))
            {
                string n = fallbackNote;
                fallbackNote = "";
                Queue(n);
            }
            if (!serverDied) return;
            serverDied = false;
            if (runningOutput != 0 && readyAt < 0)
            {
                // Prism oder OneCore nicht verfügbar: auf SAPI zurückfallen und es sagen
                fallbackNote = Loc.T("Diese Sprachausgabe ist hier nicht verfügbar, es spricht SAPI.", "This speech output is not available here, SAPI is speaking.");
                Start(0);
                return;
            }
            if (restarts < 2)
            {
                restarts++;
                Log.Info("Starte Sprachserver neu, Versuch " + restarts);
                Start(runningOutput < 0 ? 0 : runningOutput);
                if (serverOk && lastText.Length > 0) Send("S i " + lastLang.ToString("X") + " " + B64(lastText));
            }
            else Log.Err("Sprachserver bleibt aus. Weiche auf Sprache im Spiel aus (Standardstimme).");
        }

        /// <summary>Stimmen einer Hauptsprache (z. B. 0x07 für Deutsch), wie der Sprachserver sie meldet.</summary>
        public static string[] VoiceNames(int primaryLang)
        {
            List<string> r = new List<string>();
            lock (voiceLock)
                foreach (VoiceEntry v in voices)
                    if ((v.Lcid & 0x3FF) == (primaryLang & 0x3FF)) r.Add(v.Name);
            return r.ToArray();
        }

        static Entry VoiceStore(int output) { return output == 1 ? Settings.VoicesOneCore : Settings.VoicesSapi; }

        /// <summary>Gespeicherte Wunschstimmen eines Ausgabewegs: Hauptsprache -> Stimmenname.</summary>
        public static Dictionary<int, string> VoiceMap(int output)
        {
            Dictionary<int, string> d = new Dictionary<int, string>();
            Entry e = VoiceStore(output);
            if (e == null || string.IsNullOrEmpty(e.Str)) return d;
            foreach (string part in e.Str.Split(new char[] { ';' }))
            {
                int c = part.IndexOf(':');
                int lang;
                if (c > 0 && int.TryParse(part.Substring(0, c), System.Globalization.NumberStyles.HexNumber, null, out lang))
                    d[lang & 0x3FF] = part.Substring(c + 1);
            }
            return d;
        }

        /// <summary>Wunschstimme für eine Sprache im laufenden Ausgabeweg ("" = automatisch).</summary>
        public static string WantedVoice(int lang)
        {
            string v;
            return VoiceMap(runningOutput).TryGetValue(lang & 0x3FF, out v) ? v : "";
        }

        public static void SetWantedVoice(int lang, string name)
        {
            Entry e = VoiceStore(runningOutput);
            if (e == null) return;
            Dictionary<int, string> d = VoiceMap(runningOutput);
            d[lang & 0x3FF] = name ?? "";
            List<string> parts = new List<string>();
            foreach (KeyValuePair<int, string> kv in d) if (kv.Value.Length > 0) parts.Add(kv.Key.ToString("X") + ":" + kv.Value.Replace(";", ","));
            e.Str = string.Join(";", parts.ToArray());
        }

        public static VoiceEntry[] AllVoices()
        {
            lock (voiceLock) return voices.ToArray();
        }

        static void Send(string cmd)
        {
            if (!serverOk || stdin == null) return;
            try { stdin.WriteLine(cmd); }
            catch (Exception e) { serverOk = false; Log.Err("Sprachserver nicht erreichbar: " + e.Message); }
        }

        static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }

        public static void ApplySettings()
        {
            int rate = Settings.SpeechRate.Value;
            if (serverOk)
            {
                Send("C rate " + rate);
                Send("C volume 100");
                // Wunschstimmen je Sprache für den laufenden Ausgabeweg ("7:Hedda;9:Zira"); leere Sprachen = automatisch
                Dictionary<int, string> map = VoiceMap(runningOutput);
                if (!map.ContainsKey(7)) map[7] = "";
                if (!map.ContainsKey(9)) map[9] = "";
                foreach (KeyValuePair<int, string> kv in map) Send("C voice " + kv.Key.ToString("X") + " " + B64(kv.Value));
            }
            else InProcSapi.SetRate(rate);
        }

        /// <summary>Mod-Ansage sprechen und Laufendes abbrechen.</summary>
        public static void Say(string text) { Speak(text, true, Lang.Mod); }
        public static void Say(string text, bool interrupt) { Speak(text, interrupt, Lang.Mod); }

        /// <summary>Langen englischen Text (Lizenz) mit englischer Stimme in Absätzen vorlesen.</summary>
        public static void ReadEnglish(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            bool first = true;
            System.Text.StringBuilder part = new System.Text.StringBuilder();
            foreach (string raw in (text.Replace("\r", "") + "\n\n").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0) { part.Append(line).Append(' '); if (part.Length < 900) continue; }
                if (part.Length == 0) continue;
                Speak(part.ToString(), first, 0x409);
                first = false;
                part.Length = 0;
            }
        }

        /// <summary>Mod-Ansage anhängen, ohne Laufendes abzubrechen.</summary>
        public static void Queue(string text) { Speak(text, false, Lang.Mod); }

        static Func<string> freshBuild;
        static float freshSince;

        /// <summary>
        /// Anhängen, aber den Text erst beim Sprechen bauen (frische Richtung). Wartet er länger als 4 Sekunden, verfällt er.
        /// Gibt der Baustein null zurück, entfällt die Ansage.
        /// </summary>
        public static void QueueFresh(Func<string> build)
        {
            if (!IsSpeaking)
            {
                string t = build();
                if (!string.IsNullOrEmpty(t)) Queue(t);
                return;
            }
            freshBuild = build;
            freshSince = UnityEngine.Time.realtimeSinceStartup;
        }

        static void FreshUpdate()
        {
            if (freshBuild == null) return;
            float now = UnityEngine.Time.realtimeSinceStartup;
            if (now - freshSince > 4f) { freshBuild = null; Log.V("Wartende Richtungsansage verfallen"); return; }
            if (IsSpeaking) return;
            Func<string> b = freshBuild;
            freshBuild = null;
            string t = null;
            try { t = b(); } catch { }
            if (!string.IsNullOrEmpty(t)) Queue(t);
        }

        /// <summary>Text aus dem Spiel, in der Sprache des Spiels.</summary>
        public static void SayGame(string text, bool interrupt) { Speak(text, interrupt, Lang.Game); }

        public static void Speak(string text, bool interrupt) { Speak(text, interrupt, Lang.Mod); }

        /// <summary>Spieltext plus Mod-Zusatz (z. B. "1 von 5"). Bei deutschem Spiel in einer Ansage, sonst getrennt.</summary>
        public static void SayMixed(string gameText, string modText, bool interrupt)
        {
            bool hasGame = !string.IsNullOrEmpty(gameText), hasMod = !string.IsNullOrEmpty(modText);
            int g = Lang.Game;
            if ((g & 0x3FF) == (Lang.Mod & 0x3FF) || !hasGame || !hasMod)
            {
                string t = hasGame && hasMod ? gameText + ". " + modText : (hasGame ? gameText : modText);
                Speak(t, interrupt, hasGame ? g : Lang.Mod);
                return;
            }
            Speak(gameText, interrupt, g);
            Speak(modText, false, Lang.Mod);
        }

        public static void Speak(string text, bool interrupt, int lang)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = text.Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (text.Length == 0) return;
            // Jede Ansage hat genau einen Besitzer (Leitfaden Regel 16): derselbe Text binnen 3 Sekunden ohne eigene
            // Eingabe dazwischen ist eine Doppelung -> verwerfen und die Herkunft ins Protokoll schreiben.
            float t = UnityEngine.Time.realtimeSinceStartup;
            if (text == lastSaid && t - lastSaidAt < 3f && Keys.LastInput < lastSaidAt)
            {
                Log.V("Doppelte Ansage verworfen: " + text + " | " + Origin());
                return;
            }
            lastSaid = text;
            lastSaidAt = t;
            lastText = text;
            lastLang = lang;
            Log.Info("Sage" + (interrupt ? "" : " (angehängt)") + (lang != Lang.Mod ? " [" + lang.ToString("X") + "]" : "") + ": " + text);
            Expect(text, interrupt);
            if (serverOk) Send("S " + (interrupt ? "i" : "q") + " " + lang.ToString("X") + " " + B64(text));
            else InProcSapi.Speak(text, interrupt);
        }

        static string Origin()
        {
            try
            {
                string[] lines = Environment.StackTrace.Split('\n');
                List<string> r = new List<string>();
                foreach (string l in lines)
                {
                    string x = l.Trim();
                    if (x.IndexOf("HKAccess.Speech.") >= 0 || x.IndexOf("System.Environment") >= 0 || x.Length == 0) continue;
                    r.Add(x.Replace("at HKAccess.", ""));
                    if (r.Count >= 3) break;
                }
                return string.Join(" < ", r.ToArray());
            }
            catch { return "?"; }
        }

        public static void Stop()
        {
            if (serverOk) Send("X");
            else InProcSapi.Stop();
        }

        public static void Repeat()
        {
            lastSaidAt = -100f;
            if (lastText.Length > 0) Speak(lastText, true, lastLang);
        }

        public static void Shutdown()
        {
            restarts = 99;
            runningOutput = -1;
            try { Send("Q"); } catch { }
            try { if (proc != null && !proc.HasExited) proc.WaitForExit(300); } catch { }
            try { if (proc != null && !proc.HasExited) proc.Kill(); } catch { }
        }
    }
}
