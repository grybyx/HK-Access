using System;
using System.Runtime.InteropServices;

namespace HKAccess
{
    /// <summary>
    /// Notlösung, wenn der Sprachserver fehlt: SAPI direkt im Spielprozess über die COM-Funktionstabelle.
    /// Kein Ducking, keine Stimmenwahl (Standardstimme), Töne laufen trotzdem im Spiel.
    /// </summary>
    public static class InProcSapi
    {
        [DllImport("ole32.dll")]
        static extern int CoInitializeEx(IntPtr reserved, uint coInit);

        [DllImport("ole32.dll")]
        static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint ctx, ref Guid iid, out IntPtr ppv);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int SpeakFn(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string text, uint flags, IntPtr streamNumber);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int SetRateFn(IntPtr self, int rate);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int SetVolumeFn(IntPtr self, ushort volume);

        [StructLayout(LayoutKind.Sequential)]
        struct SPVOICESTATUS
        {
            public uint ulCurrentStream, ulLastStreamQueued;
            public int hrLastResult;
            public uint dwRunningState;
            public uint ulInputWordPos, ulInputWordLen, ulInputSentPos, ulInputSentLen;
            public int lBookmarkId;
            public ushort PhonemeId;
            public int VisemeId;
            public uint dwReserved1, dwReserved2;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetStatusFn(IntPtr self, out SPVOICESTATUS status, IntPtr bookmark);

        static IntPtr voice = IntPtr.Zero;
        static SpeakFn speak;
        static SetRateFn setRate;
        static SetVolumeFn setVolume;
        static GetStatusFn getStatus;
        static bool tried;

        // Reihenfolge der ISpVoice-Funktionstabelle: IUnknown 0-2, ISpNotifySource 3-9, ISpEventSource 10-12, ISpVoice ab 13
        const int IDX_SPEAK = 20, IDX_GETSTATUS = 22, IDX_SETRATE = 28, IDX_SETVOLUME = 30;
        const uint SPF_ASYNC = 1, SPF_PURGEBEFORESPEAK = 2, SPF_IS_NOT_XML = 0x10;

        static T Fn<T>(int idx) where T : class
        {
            IntPtr vt = Marshal.ReadIntPtr(voice);
            IntPtr fp = Marshal.ReadIntPtr(vt, idx * IntPtr.Size);
            return Marshal.GetDelegateForFunctionPointer(fp, typeof(T)) as T;
        }

        public static void Init()
        {
            if (tried) return;
            tried = true;
            try
            {
                CoInitializeEx(IntPtr.Zero, 2);
                Guid clsid = new Guid("96749377-3391-11D2-9EE3-00C04F797396");
                Guid iid = new Guid("6C44DF74-72B9-4992-A1EC-EF996E0422D4");
                int hr = CoCreateInstance(ref clsid, IntPtr.Zero, 1 | 4, ref iid, out voice);
                if (hr != 0 || voice == IntPtr.Zero) { Log.Err("SAPI im Spiel nicht verfügbar, hr=" + hr); voice = IntPtr.Zero; return; }
                speak = Fn<SpeakFn>(IDX_SPEAK);
                setRate = Fn<SetRateFn>(IDX_SETRATE);
                setVolume = Fn<SetVolumeFn>(IDX_SETVOLUME);
                getStatus = Fn<GetStatusFn>(IDX_GETSTATUS);
                setVolume(voice, 100);
                setRate(voice, Settings.SpeechRate.Value);
                Log.Info("SAPI im Spiel bereit (Notlösung, Standardstimme).");
            }
            catch (Exception e)
            {
                voice = IntPtr.Zero;
                Log.Err("SAPI im Spiel fehlgeschlagen: " + e.Message);
            }
        }

        public static void Speak(string text, bool interrupt)
        {
            if (!tried) Init();
            if (voice == IntPtr.Zero) return;
            try { speak(voice, text, SPF_ASYNC | SPF_IS_NOT_XML | (interrupt ? SPF_PURGEBEFORESPEAK : 0), IntPtr.Zero); }
            catch (Exception e) { Log.Err("SAPI Speak: " + e.Message); }
        }

        public static void Stop()
        {
            if (voice == IntPtr.Zero) return;
            try { speak(voice, "", SPF_ASYNC | SPF_PURGEBEFORESPEAK, IntPtr.Zero); } catch { }
        }

        public static void SetRate(int r)
        {
            if (voice == IntPtr.Zero) return;
            try { setRate(voice, r); } catch { }
        }

        public static bool IsSpeaking()
        {
            if (voice == IntPtr.Zero) return false;
            try
            {
                SPVOICESTATUS st;
                getStatus(voice, out st, IntPtr.Zero);
                return st.dwRunningState == 2;
            }
            catch { return false; }
        }
    }
}
