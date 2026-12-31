// HKAccessSpeech64: Sprachserver für HKAccess über die Bibliothek Prism 0.18.3 (MPL-2.0, prism.dll, nur 64 Bit).
// Start: HKAccessSpeech64.exe onecore  -> OneCore-Stimmen (Katja, Stefan, Hedda ...)
//        HKAccessSpeech64.exe reader   -> laufender Screenreader (JAWS, NVDA, ZoomText ...), sonst OneCore
// Befehle und Rückmeldungen wie HKAccessSpeech.exe (SAPI):
//   S i|q <lcid> <base64>, X, C rate|volume|voice, L, Q
//   E 1 / E 0 (spricht / fertig), VCLEAR, V <lcid>\t<name>, D <name>
// Zusätzlich: "B <Name>" Ausgabeweg, der wirklich läuft; "F <Grund>" Rückfall (z. B. kein Screenreader gefunden).
// Exit-Code 2: Prism oder Ausgabeweg nicht verfügbar -> der Mod nimmt SAPI und sagt es an.
// Wichtig: nur Typen aus mscorlib benutzen, die es in .NET Framework 4 dort auch gibt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HKAccessSpeech64
{
    internal static class Program
    {
        const string Dll = "prism.dll";
        const ulong BACKEND_ONE_CORE = 0x6797D32F0D994CB4UL;
        const ulong BACKEND_JAWS = 0xAC3D60E9BD84B53EUL;
        const ulong BACKEND_NVDA = 0x89CC19C5C4AC1A56UL;
        const ulong BACKEND_ZOOM_TEXT = 0xAE439D62DC7B1479UL;
        const ulong BACKEND_ZDSR = 0x3D93C56C9E7F2A2EUL;
        const ulong BACKEND_PC_TALKER = 0x344B951962E3B835UL;
        const ulong BACKEND_BOY_PC_READER = 0x285ABA1C16F3300FUL;
        const ulong BACKEND_SYSTEM_ACCESS = 0x8380F2A37B2C3EB6UL;
        const ulong BACKEND_SENSE_READER = 0xED4760890B55C2F2UL;
        const ulong BACKEND_WINDOW_EYES = 0x9120D89908785C13UL;
        const int ERROR_BACKEND_NOT_AVAILABLE = 16;
        static ulong backendId;
        const ulong SUPPORTS_IS_SPEAKING = 1UL << 6;

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr prism_init(IntPtr cfg);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void prism_shutdown(IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] [return: MarshalAs(UnmanagedType.I1)] static extern bool prism_registry_exists(IntPtr ctx, ulong id);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr prism_registry_create(IntPtr ctx, ulong id);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern void prism_backend_free(IntPtr b);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr prism_backend_name(IntPtr b);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern ulong prism_backend_get_features(IntPtr b);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_initialize(IntPtr b);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_speak(IntPtr b, byte[] utf8, [MarshalAs(UnmanagedType.I1)] bool interrupt);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_output(IntPtr b, byte[] utf8, [MarshalAs(UnmanagedType.I1)] bool interrupt);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_stop(IntPtr b);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_is_speaking(IntPtr b, [MarshalAs(UnmanagedType.I1)] out bool speaking);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_set_volume(IntPtr b, float v);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_set_rate(IntPtr b, float r);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_count_voices(IntPtr b, out UIntPtr count);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_get_voice_name(IntPtr b, UIntPtr id, out IntPtr name);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_get_voice_language(IntPtr b, UIntPtr id, out IntPtr lang);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_set_voice(IntPtr b, UIntPtr id);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int prism_backend_get_voice(IntPtr b, out UIntPtr id);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr prism_error_string(int err);

        class VoiceInfo { public int Index; public string Name; public string Tag; public int Lcid; }

        static IntPtr ctx, backend;
        static bool reader;          // Screenreader: spricht selbst, Tempo und Stimme bestimmt er
        static bool canAskSpeaking;
        static string backendName = "";
        static readonly List<string> commands = new List<string>();
        static readonly object lk = new object();
        static volatile bool running = true;
        static StreamWriter log;
        static string dir;
        static List<VoiceInfo> voices = new List<VoiceInfo>();
        static VoiceInfo defaultVoice, currentVoice;
        static int rate = 2, volume = 100;
        static readonly Dictionary<int, string> wanted = new Dictionary<int, string>();
        // Screenreader melden nicht, wann sie fertig sind: 250 ms + 45 ms je Zeichen, höchstens 10 s (Leitfaden)
        static DateTime estimatedEnd = DateTime.MinValue;

        [STAThread]
        static int Main(string[] args)
        {
            dir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                log = new StreamWriter(Path.Combine(dir, "HKAccessSpeech64.log"), false, new UTF8Encoding(true));
                log.AutoFlush = true;
            }
            catch { }
            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "onecore";
            Log("HKAccessSpeech64 0.5.0 (Prism 0.18.3) startet, Modus " + mode + ", 64-Bit-Prozess: " + Environment.Is64BitProcess);
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            try
            {
                ctx = prism_init(IntPtr.Zero);
            }
            catch (Exception e)
            {
                Log("prism.dll nicht ladbar: " + e.Message);
                Out("F prism");
                return 2;
            }
            if (ctx == IntPtr.Zero) { Log("prism_init fehlgeschlagen"); Out("F prism"); return 2; }

            if (mode == "reader")
            {
                // Reihenfolge wie in RCGAccess
                ulong[] readers = { BACKEND_NVDA, BACKEND_JAWS, BACKEND_ZDSR, BACKEND_SYSTEM_ACCESS, BACKEND_ZOOM_TEXT, BACKEND_PC_TALKER,
                    BACKEND_SENSE_READER, BACKEND_BOY_PC_READER, BACKEND_WINDOW_EYES };
                foreach (ulong id in readers)
                    if (TryBackend(id)) { reader = true; break; }
                if (!reader)
                {
                    Log("Kein laufender Screenreader gefunden, nehme OneCore.");
                    Out("F noreader");
                }
            }
            if (backend == IntPtr.Zero && !TryBackend(BACKEND_ONE_CORE))
            {
                Log("OneCore nicht verfügbar.");
                Out("F onecore");
                prism_shutdown(ctx);
                return 2;
            }
            canAskSpeaking = (prism_backend_get_features(backend) & SUPPORTS_IS_SPEAKING) != 0;
            Out("B " + backendName);
            Log("Ausgabe über " + backendName + (reader ? " (Screenreader)" : "") + ", Sprechende abfragbar: " + canAskSpeaking);
            if (!reader) ListVoices();
            else { Out("VCLEAR"); Out("D " + backendName); }
            ApplyAll();

            Thread t = new Thread(ReadLoop);
            t.IsBackground = true;
            t.Start();

            bool lastSpeaking = false;
            while (running)
            {
                string cmd = null;
                lock (lk)
                {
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
            if (backend != IntPtr.Zero)
            {
                try { prism_backend_stop(backend); } catch { }
                try { prism_backend_free(backend); } catch { }
            }
            try { prism_shutdown(ctx); } catch { }
            Log("HKAccessSpeech64 beendet.");
            return 0;
        }

        static bool TryBackend(ulong id)
        {
            try
            {
                if (!prism_registry_exists(ctx, id)) return false;
                IntPtr b = prism_registry_create(ctx, id);
                if (b == IntPtr.Zero) return false;
                string name = Str(prism_backend_name(b));
                int r = prism_backend_initialize(b);
                if (r != 0)
                {
                    Log("Ausgabeweg " + name + " nicht bereit: " + Err(r));
                    prism_backend_free(b);
                    return false;
                }
                backend = b;
                backendName = name;
                backendId = id;
                return true;
            }
            catch (Exception e) { Log("Ausgabeweg " + id.ToString("X") + ": " + e.Message); return false; }
        }

        static void ReadLoop()
        {
            try
            {
                StreamReader r = new StreamReader(Console.OpenStandardInput(), Encoding.ASCII);
                string line;
                while ((line = r.ReadLine()) != null) lock (lk) commands.Add(line);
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
                        bool interrupt = p[0] == "i";
                        // OneCore ersetzt beim Sprechen immer das Laufende: Angehängtes wartet, bis es still ist.
                        // Screenreader reihen selbst ein.
                        if (!interrupt && !reader && IsSpeaking()) return false;
                        if (!reader) UseVoice(Pick(lang), lang);
                        Speak(text, interrupt);
                        break;
                    }
                case 'X':
                    try { if (backend != IntPtr.Zero) prism_backend_stop(backend); } catch { }
                    estimatedEnd = DateTime.MinValue;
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

        static void Speak(string text, bool interrupt)
        {
            if (backend == IntPtr.Zero && !TryBackend(backendId)) return;
            byte[] utf8 = Utf8z(text);
            int r = reader ? prism_backend_output(backend, utf8, interrupt) : prism_backend_speak(backend, utf8, interrupt);
            if (r == ERROR_BACKEND_NOT_AVAILABLE)
            {
                // z. B. der Screenreader wurde neu gestartet: einmal neu verbinden
                Log(backendName + " nicht mehr erreichbar, verbinde neu.");
                try { prism_backend_free(backend); } catch { }
                backend = IntPtr.Zero;
                if (TryBackend(backendId))
                    r = reader ? prism_backend_output(backend, utf8, interrupt) : prism_backend_speak(backend, utf8, interrupt);
            }
            if (r != 0) Log("Sprechen fehlgeschlagen: " + Err(r));
            if (reader || !canAskSpeaking)
            {
                DateTime now = DateTime.Now;
                double ms = Math.Min(10000, 250 + 45 * text.Length);
                DateTime from = interrupt || estimatedEnd < now ? now : estimatedEnd;
                estimatedEnd = from.AddMilliseconds(ms);
            }
        }

        static bool IsSpeaking()
        {
            if (reader || !canAskSpeaking || backend == IntPtr.Zero) return DateTime.Now < estimatedEnd;
            bool sp;
            try { if (prism_backend_is_speaking(backend, out sp) == 0) return sp; } catch { }
            return false;
        }

        static void ApplyAll()
        {
            if (reader || backend == IntPtr.Zero) return; // Tempo, Stimme und Lautstärke bestimmt der Screenreader
            try
            {
                // Prism: 0,5 ist normal, die Skala ist exponentiell; Stufen -10..10 -> 0,5 + r/20
                prism_backend_set_rate(backend, 0.5f + rate / 20f);
                prism_backend_set_volume(backend, volume / 100f);
            }
            catch (Exception e) { Log("Tempo/Lautstärke: " + e.Message); }
        }

        static void ListVoices()
        {
            voices = new List<VoiceInfo>();
            try
            {
                UIntPtr cnt;
                if (prism_backend_count_voices(backend, out cnt) != 0) { Log("Stimmen nicht zählbar."); return; }
                int n = (int)cnt.ToUInt32();
                UIntPtr cur;
                int curIdx = prism_backend_get_voice(backend, out cur) == 0 ? (int)cur.ToUInt32() : 0;
                for (int i = 0; i < n; i++)
                {
                    IntPtr pn, pl;
                    VoiceInfo v = new VoiceInfo();
                    v.Index = i;
                    v.Name = prism_backend_get_voice_name(backend, new UIntPtr((uint)i), out pn) == 0 ? Str(pn) : ("Stimme " + i);
                    v.Tag = prism_backend_get_voice_language(backend, new UIntPtr((uint)i), out pl) == 0 ? Str(pl) : "";
                    v.Lcid = Lcid(v.Tag);
                    voices.Add(v);
                    if (i == curIdx) defaultVoice = v;
                }
            }
            catch (Exception e) { Log("Stimmenliste: " + e.Message); }
            currentVoice = defaultVoice;
            StringBuilder file = new StringBuilder();
            Out("VCLEAR");
            foreach (VoiceInfo v in voices)
            {
                Log("Stimme: " + v.Name + " (" + v.Tag + ", " + v.Lcid.ToString("X") + ")" + (v == defaultVoice ? " Standard" : ""));
                file.Append(v.Name).Append('\t').Append(v.Lcid.ToString("X")).Append('\t').Append(v.Tag).Append("\r\n");
                Out("V " + v.Lcid.ToString("X") + "\t" + v.Name);
            }
            if (voices.Count == 0) Log("FEHLER: 0 Stimmen gefunden!");
            Out("D " + (defaultVoice != null ? defaultVoice.Name : ""));
            // ohne BOM (Leitfaden: sonst wird die erste Zeile falsch erkannt)
            try { File.WriteAllText(Path.Combine(dir, "HKAccessVoices64.txt"), file.ToString(), new UTF8Encoding(false)); } catch { }
        }

        /// <summary>BCP-47 (de-DE) in eine Windows-Sprachkennung, damit der Mod wie bei SAPI vergleichen kann.</summary>
        static int Lcid(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return 0;
            try { return System.Globalization.CultureInfo.GetCultureInfo(tag).LCID; } catch { }
            string p = tag.Split(new char[] { '-', '_' })[0].ToLowerInvariant();
            switch (p)
            {
                case "de": return 0x407;
                case "en": return 0x409;
                case "fr": return 0x40C;
                case "es": return 0x40A;
                case "it": return 0x410;
                case "pt": return 0x416;
                default: return 0;
            }
        }

        static bool Speaks(VoiceInfo v, int lang, bool exact)
        {
            if (v.Lcid == lang) return true;
            return !exact && (v.Lcid & 0x3FF) == (lang & 0x3FF);
        }

        static VoiceInfo Pick(int lang)
        {
            if (lang == 0) return defaultVoice;
            string w;
            if (wanted.TryGetValue(lang & 0x3FF, out w) && !string.IsNullOrEmpty(w))
                foreach (VoiceInfo v in voices) if (v.Name == w) return v;
            if (defaultVoice != null && Speaks(defaultVoice, lang, false)) return defaultVoice;
            foreach (VoiceInfo v in voices) if (Speaks(v, lang, true)) return v;
            foreach (VoiceInfo v in voices) if (Speaks(v, lang, false)) return v;
            return currentVoice ?? defaultVoice;
        }

        static void UseVoice(VoiceInfo v, int lang)
        {
            if (v == null || v == currentVoice) return;
            int r = prism_backend_set_voice(backend, new UIntPtr((uint)v.Index));
            if (r != 0) { Log("Stimme " + v.Name + " nicht setzbar: " + Err(r)); return; }
            currentVoice = v;
            ApplyAll();
            Log("Stimme für Sprache " + lang.ToString("X") + ": " + v.Name);
        }

        static byte[] Utf8z(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            byte[] r = new byte[b.Length + 1];
            Buffer.BlockCopy(b, 0, r, 0, b.Length);
            return r;
        }

        static string Str(IntPtr p)
        {
            if (p == IntPtr.Zero) return "";
            int len = 0;
            while (Marshal.ReadByte(p, len) != 0) len++;
            byte[] b = new byte[len];
            Marshal.Copy(p, b, 0, len);
            return Encoding.UTF8.GetString(b);
        }

        static string Err(int e)
        {
            try { return e + " " + Str(prism_error_string(e)); } catch { return e.ToString(); }
        }

        static string Decode(string b64)
        {
            if (string.IsNullOrEmpty(b64)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64.Trim())); }
            catch { return ""; }
        }

        static readonly object outLock = new object();

        static void Out(string s)
        {
            lock (outLock) { try { Console.Out.WriteLine(s); Console.Out.Flush(); } catch { } }
        }

        static void Log(string s)
        {
            try { if (log != null) log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); } catch { }
        }
    }
}
