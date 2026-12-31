// HKAccessSpeech: kleiner Sprachserver für HKAccess (32 Bit, damit die 32-Bit-SAPI-Stimmen verfügbar sind).
// Befehle über die Standardeingabe, eine Zeile pro Befehl:
//   S i <lcid> <base64>   sprechen in Sprache lcid (hex, z. B. 407), Laufendes abbrechen
//   S q <lcid> <base64>   anhängen
//   X                     sofort stoppen
//   C rate <n>            Tempo -10..10
//   C volume <n>          Lautstärke 0..100
//   C voice <lcid> <b64>  Wunschstimme für diese Sprache (leer = automatisch)
//   L <text>              Zeile ins Protokoll
//   Q                     beenden
// Rückmeldungen über die Standardausgabe: "E 1" spricht, "E 0" fertig, "VCLEAR" und "V <lcid>\t<name>" alle Stimmen,
// "D <name>" Windows-Standardstimme.
// Wahl der Stimme je Sprache: 1. Wunschstimme, 2. Windows-Standardstimme, wenn sie diese Sprache spricht,
// 3. erste Stimme mit genau dieser Sprache, 4. erste Stimme mit derselben Hauptsprache, 5. Windows-Standardstimme.
// Wichtig: nur Typen aus mscorlib benutzen, die es in .NET Framework 4 dort auch gibt (List, Dictionary, StringBuilder).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

namespace HKAccessSpeech
{
    internal static class Program
    {
        class VoiceInfo { public object Token; public string Name; public int[] Langs; public object Sp; }

        static object voice;
        static Type voiceType;
        static readonly List<string> commands = new List<string>();
        static readonly object lk = new object();
        static volatile bool running = true;
        static StreamWriter log;
        static string dir;
        static List<VoiceInfo> voices = new List<VoiceInfo>();
        static VoiceInfo defaultVoice;
        static VoiceInfo currentVoice;
        static int rate = 2, volume = 100;
        static readonly Dictionary<int, string> wanted = new Dictionary<int, string>();
        const int SVSFlagsAsync = 1, SVSFPurgeBeforeSpeak = 2, SVSFIsNotXML = 16;

        [STAThread]
        static int Main(string[] args)
        {
            dir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                log = new StreamWriter(Path.Combine(dir, "HKAccessSpeech.log"), false, new UTF8Encoding(true));
                log.AutoFlush = true;
            }
            catch { }
            Log("HKAccessSpeech 0.5.0 startet, 64-Bit-Prozess: " + Environment.Is64BitProcess);
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            try
            {
                voiceType = Type.GetTypeFromProgID("SAPI.SpVoice");
                voice = Activator.CreateInstance(voiceType);
            }
            catch (Exception e)
            {
                Log("SAPI nicht verfügbar: " + e);
                Out("SAPI nicht verfügbar: " + e.Message);
                return 1;
            }
            ListVoices();

            Thread reader = new Thread(ReadLoop);
            reader.IsBackground = true;
            reader.Start();

            bool lastSpeaking = false;
            while (running)
            {
                string cmd = null;
                lock (lk)
                {
                    // Wartende angehängte Texte verwerfen, wenn danach ein Abbruch kommt
                    while (commands.Count > 1 && commands[0].StartsWith("S q") && HasInterruptAfter())
                        commands.RemoveAt(0);
                    if (commands.Count > 0) cmd = commands[0];
                }
                if (cmd != null)
                {
                    bool done = true;
                    try { done = Handle(cmd); }
                    catch (Exception e) { Log("Fehler bei '" + cmd + "': " + e.Message); }
                    if (done)
                    {
                        lock (lk) { if (commands.Count > 0) commands.RemoveAt(0); }
                        continue;
                    }
                }
                bool sp = IsSpeaking();
                if (sp != lastSpeaking)
                {
                    lastSpeaking = sp;
                    Out(sp ? "E 1" : "E 0");
                }
                Thread.Sleep(15);
            }
            StopAll();
            Log("HKAccessSpeech beendet.");
            return 0;
        }

        static void ReadLoop()
        {
            try
            {
                Stream s = Console.OpenStandardInput();
                StreamReader r = new StreamReader(s, Encoding.ASCII);
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    lock (lk) commands.Add(line);
                }
            }
            catch (Exception e) { Log("Eingabe-Fehler: " + e.Message); }
            running = false;
        }

        static bool HasInterruptAfter()
        {
            for (int i = 1; i < commands.Count; i++)
                if (commands[i].StartsWith("X") || commands[i].StartsWith("S i")) return true;
            return false;
        }

        static int Hex(string s)
        {
            int v;
            if (int.TryParse((s ?? "").Trim(), System.Globalization.NumberStyles.HexNumber, null, out v)) return v;
            return 0;
        }

        /// <summary>false = Befehl muss noch warten (andere Stimme spricht noch einen angehängten Text).</summary>
        static bool Handle(string cmd)
        {
            if (cmd.Length == 0) return true;
            char c = cmd[0];
            string rest = cmd.Length > 2 ? cmd.Substring(2) : "";
            string[] p = rest.Split(new char[] { ' ' });
            switch (c)
            {
                case 'S':
                    {
                        if (p.Length < 3) return true;
                        int lang = Hex(p[1]);
                        string text = Decode(p[2]);
                        VoiceInfo v = Pick(lang);
                        bool interrupt = p[0] == "i";
                        if (interrupt) StopAll();
                        else if (currentVoice != null && v != currentVoice && SpeakingOn(currentVoice)) return false;
                        UseVoice(v, lang);
                        int f = SVSFlagsAsync | SVSFIsNotXML;
                        if (interrupt) f |= SVSFPurgeBeforeSpeak;
                        Speak(text, f);
                        break;
                    }
                case 'X':
                    StopAll();
                    break;
                case 'C':
                    {
                        int n;
                        if (p[0] == "rate" && p.Length > 1 && int.TryParse(p[1], out n)) { rate = Math.Max(-10, Math.Min(10, n)); ApplyAll(); }
                        else if (p[0] == "volume" && p.Length > 1 && int.TryParse(p[1], out n)) { volume = Math.Max(0, Math.Min(100, n)); ApplyAll(); }
                        else if (p[0] == "voice" && p.Length > 1)
                        {
                            int lang = Hex(p[1]);
                            wanted[lang] = p.Length > 2 ? Decode(p[2]) : "";
                            Log("Wunschstimme für " + lang.ToString("X") + ": '" + wanted[lang] + "'");
                        }
                        break;
                    }
                case 'L':
                    Log("Mod: " + rest);
                    break;
                case 'Q':
                    running = false;
                    break;
            }
            return true;
        }

        static string Decode(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64.Trim())); }
            catch { return ""; }
        }

        // ---------- SAPI über späte Bindung ----------

        static object Call(object o, string name, params object[] args)
        {
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
        }

        static object Get(object o, string name)
        {
            return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
        }

        static void Set(object sp, string name, object value)
        {
            try { sp.GetType().InvokeMember(name, BindingFlags.SetProperty, null, sp, new object[] { value }); }
            catch (Exception e) { Log("Setzen " + name + " fehlgeschlagen: " + e.Message); }
        }

        /// <summary>Für jede Stimme ein eigenes SpVoice-Objekt, damit beim Wechsel nichts hängen bleibt.</summary>
        static object Instance(VoiceInfo v)
        {
            if (v == null) return voice;
            if (v.Sp != null) return v.Sp;
            try
            {
                object sp = Activator.CreateInstance(voiceType);
                sp.GetType().InvokeMember("Voice", BindingFlags.PutRefDispProperty, null, sp, new object[] { v.Token });
                Set(sp, "Rate", rate);
                Set(sp, "Volume", volume);
                v.Sp = sp;
                return sp;
            }
            catch (Exception e)
            {
                Log("Stimme " + v.Name + " nicht nutzbar: " + e.Message);
                return voice;
            }
        }

        static void ApplyAll()
        {
            Set(voice, "Rate", rate);
            Set(voice, "Volume", volume);
            foreach (VoiceInfo v in voices) if (v.Sp != null) { Set(v.Sp, "Rate", rate); Set(v.Sp, "Volume", volume); }
        }

        static void Speak(string text, int flags)
        {
            object sp = Instance(currentVoice);
            Call(sp, "Speak", text, flags);
        }

        static void StopAll()
        {
            try { Call(voice, "Speak", "", SVSFlagsAsync | SVSFPurgeBeforeSpeak); } catch { }
            foreach (VoiceInfo v in voices)
                if (v.Sp != null) { try { Call(v.Sp, "Speak", "", SVSFlagsAsync | SVSFPurgeBeforeSpeak); } catch { } }
        }

        static bool SpeakingOn(object sp)
        {
            try
            {
                object status = Get(sp, "Status");
                return Convert.ToInt32(Get(status, "RunningState")) == 2;
            }
            catch { return false; }
        }

        static bool SpeakingOn(VoiceInfo v) { return v != null && v.Sp != null && SpeakingOn(v.Sp); }

        static bool IsSpeaking()
        {
            if (SpeakingOn(voice)) return true;
            foreach (VoiceInfo v in voices) if (SpeakingOn(v)) return true;
            return false;
        }

        static int[] ParseLangs(string s)
        {
            List<int> r = new List<int>();
            foreach (string part in (s ?? "").Split(new char[] { ';' }))
            {
                int v = Hex(part);
                if (v != 0) r.Add(v);
            }
            return r.ToArray();
        }

        static void ListVoices()
        {
            try
            {
                string defName = "";
                try { defName = Convert.ToString(Call(Get(voice, "Voice"), "GetDescription", 0)); } catch { }
                object tokens = Call(voice, "GetVoices", "", "");
                int count = Convert.ToInt32(Get(tokens, "Count"));
                voices = new List<VoiceInfo>();
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        object t = Call(tokens, "Item", i);
                        VoiceInfo v = new VoiceInfo();
                        v.Token = t;
                        v.Name = Convert.ToString(Call(t, "GetDescription", 0));
                        string lang = "";
                        try { lang = Convert.ToString(Call(t, "GetAttribute", "Language")); } catch { }
                        v.Langs = ParseLangs(lang);
                        voices.Add(v);
                        if (v.Name == defName) defaultVoice = v;
                    }
                    catch (Exception e) { Log("Stimme " + i + " nicht lesbar: " + e.Message); }
                }
                currentVoice = defaultVoice;
                ApplyAll();
                StringBuilder file = new StringBuilder();
                Out("VCLEAR");
                foreach (VoiceInfo v in voices)
                {
                    int l = v.Langs.Length > 0 ? v.Langs[0] : 0;
                    Log("Stimme: " + v.Name + " (Sprache " + l.ToString("X") + ")" + (v == defaultVoice ? " Windows-Standard" : ""));
                    file.Append(v.Name).Append('\t').Append(l.ToString("X")).Append("\r\n");
                    Out("V " + l.ToString("X") + "\t" + v.Name);
                }
                if (voices.Count == 0) Log("FEHLER: 0 Stimmen gefunden!");
                Out("D " + defName);
                File.WriteAllText(Path.Combine(dir, "HKAccessVoices.txt"), file.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e) { Log("Stimmenliste: " + e); }
        }

        static bool Speaks(VoiceInfo v, int lang, bool exact)
        {
            foreach (int l in v.Langs)
            {
                if (l == lang) return true;
                if (!exact && (l & 0x3FF) == (lang & 0x3FF)) return true;
            }
            return false;
        }

        static VoiceInfo Pick(int lang)
        {
            if (lang == 0) return defaultVoice;
            string w;
            if (wanted.TryGetValue(lang & 0x3FF, out w) && !string.IsNullOrEmpty(w))
                foreach (VoiceInfo v in voices) if (v.Name == w) return v;
            if (wanted.TryGetValue(lang, out w) && !string.IsNullOrEmpty(w))
                foreach (VoiceInfo v in voices) if (v.Name == w) return v;
            if (defaultVoice != null && Speaks(defaultVoice, lang, false)) return defaultVoice;
            foreach (VoiceInfo v in voices) if (Speaks(v, lang, true)) return v;
            foreach (VoiceInfo v in voices) if (Speaks(v, lang, false)) return v;
            Log("Keine Stimme für Sprache " + lang.ToString("X") + ", es bleibt " + (currentVoice != null ? currentVoice.Name : "die Standardstimme"));
            return currentVoice ?? defaultVoice;
        }

        static void UseVoice(VoiceInfo v, int lang)
        {
            if (v == null || v == currentVoice) return;
            currentVoice = v;
            Log("Stimme für Sprache " + lang.ToString("X") + ": " + v.Name);
        }

        static readonly object outLock = new object();

        static void Out(string s)
        {
            lock (outLock)
            {
                try { Console.Out.WriteLine(s); Console.Out.Flush(); } catch { }
            }
        }

        static void Log(string s)
        {
            try { if (log != null) log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); } catch { }
        }
    }
}
