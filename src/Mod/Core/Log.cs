using System;
using System.IO;
using System.Text;

namespace HKAccess
{
    /// <summary>Eigenes Protokoll (HKAccess.log) plus Protokoll-Dateien im Ordner Protokolle.</summary>
    public static class Log
    {
        static StreamWriter writer;
        static readonly object lk = new object();
        public static string Dir;
        public static string ProtoDir;
        public static BepInEx.Logging.ManualLogSource Bep;

        public static void Init(string dir, BepInEx.Logging.ManualLogSource bep)
        {
            Dir = dir;
            Bep = bep;
            ProtoDir = Path.Combine(dir, "Protokolle");
            // Ist der Spielordner schreibgeschützt, weichen Protokolle nach %LOCALAPPDATA%\HKAccess aus
            try
            {
                Directory.CreateDirectory(ProtoDir);
                string probe = Path.Combine(ProtoDir, ".schreibtest");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
            }
            catch
            {
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HKAccess");
                Dir = dir;
                ProtoDir = Path.Combine(dir, "Protokolle");
            }
            try
            {
                Directory.CreateDirectory(ProtoDir);
                string p = Path.Combine(dir, "HKAccess.log");
                if (File.Exists(p))
                    File.Copy(p, Path.Combine(dir, "HKAccess_vorher.log"), true);
                writer = new StreamWriter(p, false, new UTF8Encoding(true));
                writer.AutoFlush = true;
            }
            catch (Exception e)
            {
                if (bep != null) bep.LogError("HKAccess-Log nicht anlegbar: " + e);
            }
        }

        static string Stamp()
        {
            DateTime n = DateTime.Now;
            return Fmt.Two(n.Hour) + ":" + Fmt.Two(n.Minute) + ":" + Fmt.Two(n.Second) + "." + (n.Millisecond / 10).ToString("00");
        }

        public static void Info(string s) { Write("I", s); }
        public static void Err(string s) { Write("E", s); }
        public static void V(string s) { if (Settings.Ready && Settings.On(Settings.VerboseLog)) Write("V", s); }

        public static void Write(string lvl, string s)
        {
            lock (lk)
            {
                try { if (writer != null) writer.WriteLine(Stamp() + " " + lvl + " " + s); } catch { }
            }
            try
            {
                if (Bep != null)
                {
                    if (lvl == "E") Bep.LogError(s);
                    else if (lvl == "I") Bep.LogInfo(s);
                }
            }
            catch { }
        }

        /// <summary>Hängt eine Zeile an eine Protokoll-Datei an (Datum im Dateinamen, wenn gewünscht).</summary>
        public static void Proto(string file, string line)
        {
            lock (lk)
            {
                try
                {
                    File.AppendAllText(Path.Combine(ProtoDir, file), Stamp() + " " + line + "\r\n", new UTF8Encoding(false));
                }
                catch { }
            }
        }

        public static string DateTag()
        {
            DateTime n = DateTime.Now;
            return n.Year + "-" + Fmt.Two(n.Month) + "-" + Fmt.Two(n.Day);
        }
    }
}
