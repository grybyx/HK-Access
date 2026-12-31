using System;
using System.Runtime.InteropServices;

namespace HKAccess
{
    /// <summary>
    /// Tastatur über GetAsyncKeyState (unabhängig vom Eingabesystem des Spiels) und Controller über XInput.
    /// Reagiert nur, wenn das Spielfenster im Vordergrund ist.
    /// </summary>
    public static class Keys
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        public const int BACK = 0x08, TAB = 0x09, RETURN = 0x0D, SHIFT = 0x10, CONTROL = 0x11, ALT = 0x12, ESCAPE = 0x1B, SPACE = 0x20,
            LEFT = 0x25, UP = 0x26, RIGHT = 0x27, DOWN = 0x28,
            F1 = 0x70, F2 = 0x71, F3 = 0x72, F4 = 0x73, F5 = 0x74, F6 = 0x75, F7 = 0x76, F8 = 0x77, F9 = 0x78, F10 = 0x79, F11 = 0x7A, F12 = 0x7B;

        static readonly int[] tracked = { BACK, TAB, RETURN, SHIFT, CONTROL, ALT, ESCAPE, SPACE, LEFT, UP, RIGHT, DOWN,
            F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12 };
        static readonly bool[] now = new bool[256];
        static readonly bool[] prev = new bool[256];
        static uint myPid;
        static bool ctrlClean;

        public static bool Focused;
        /// <summary>Strg wurde allein gedrückt und losgelassen (ohne andere Taste).</summary>
        public static bool CtrlAloneReleased;

        // Controller
        public const int PAD_UP = 0x1, PAD_DOWN = 0x2, PAD_LEFT = 0x4, PAD_RIGHT = 0x8, PAD_START = 0x10, PAD_BACK = 0x20,
            PAD_LS = 0x40, PAD_RS = 0x80, PAD_LB = 0x100, PAD_RB = 0x200, PAD_A = 0x1000, PAD_B = 0x2000, PAD_X = 0x4000, PAD_Y = 0x8000,
            LS_UP = 1 << 16, LS_DOWN = 1 << 17, LS_LEFT = 1 << 18, LS_RIGHT = 1 << 19,
            PAD_LT = 1 << 24, PAD_RT = 1 << 25, RS_UP = 1 << 20, RS_DOWN = 1 << 21, RS_LEFT = 1 << 22, RS_RIGHT = 1 << 23;

        [StructLayout(LayoutKind.Sequential)]
        struct XGamepad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [StructLayout(LayoutKind.Sequential)]
        struct XState { public uint Packet; public XGamepad Pad; }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint XGet14(uint idx, out XState s);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] static extern uint XGet910(uint idx, out XState s);

        static int xiMode; // 0 = 1_4, 1 = 9_1_0, 2 = keins
        static int padNow, padPrev;
        static int padIndex = -1;
        static float nextPadScan;

        public static void Update()
        {
            if (myPid == 0) myPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            Focused = IsFocused();
            for (int i = 0; i < tracked.Length; i++)
            {
                int vk = tracked[i];
                prev[vk] = now[vk];
                now[vk] = Focused && (GetAsyncKeyState(vk) & 0x8000) != 0;
            }
            // Strg allein
            CtrlAloneReleased = false;
            if (now[CONTROL] && !prev[CONTROL]) ctrlClean = true;
            if (now[CONTROL])
            {
                for (int i = 0; i < tracked.Length; i++)
                {
                    int vk = tracked[i];
                    if (vk != CONTROL && now[vk]) ctrlClean = false;
                }
            }
            if (!now[CONTROL] && prev[CONTROL] && ctrlClean) { CtrlAloneReleased = true; ctrlClean = false; }

            padPrev = padNow;
            padNow = Focused ? ReadPad() : 0;
            // Tasten, die das Spiel selbst belegt hat (Prüfung der Spielbelegung), gehören im Spiel dem Spiel
            if (!Freeze.On) padNow &= ~GameBound;
            anyPrev = anyNow;
            anyNow = Freeze.On && Focused && ScanKeys();
            // Zeitpunkt der letzten eigenen Eingabe (für den Doppel-Filter der Ansagen)
            bool any = (padNow & ~padPrev) != 0;
            for (int i = 0; i < tracked.Length && !any; i++) if (now[tracked[i]] && !prev[tracked[i]]) any = true;
            if (any) LastInput = UnityEngine.Time.realtimeSinceStartup;
        }

        static bool anyNow, anyPrev;

        /// <summary>Irgendeine Tastaturtaste (ohne Umschalt, Strg, Alt, Windows, F10 und Maus); nur, solange der Mod das Spiel anhält.</summary>
        static bool ScanKeys()
        {
            for (int vk = 8; vk < 255; vk++)
            {
                if (vk >= 0x10 && vk <= 0x12 || vk >= 0xA0 && vk <= 0xA5 || vk == 0x5B || vk == 0x5C || vk == F10 || vk == 0x14 || vk == 0x90 || vk == 0x91) continue;
                if ((GetAsyncKeyState(vk) & 0x8000) != 0) return true;
            }
            return false;
        }

        /// <summary>Neue Taste oder Controller-Taste, während das Spiel angehalten ist.</summary>
        public static bool AnyNew { get { return (anyNow && !anyPrev) || AnyPadPressed; } }
        public static bool AnyHeld { get { return anyNow || padNow != 0; } }

        public static float LastInput = -100f;
        /// <summary>Controller-Tasten, die das Spiel laut seiner Belegung benutzt; der Mod lässt sie im Spiel in Ruhe.</summary>
        public static int GameBound;

        static bool IsFocused()
        {
            try
            {
                uint pid;
                GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                return pid == myPid;
            }
            catch { return true; }
        }

        public static bool Down(int vk) { return now[vk]; }
        public static bool Pressed(int vk) { return now[vk] && !prev[vk]; }
        public static bool Shift { get { return now[SHIFT]; } }
        public static bool Ctrl { get { return now[CONTROL]; } }
        public static bool Alt { get { return now[ALT]; } }

        /// <summary>Taste ohne Umschalt, Strg und Alt.</summary>
        public static bool Plain(int vk) { return Pressed(vk) && !Shift && !Ctrl && !Alt; }
        public static bool WithShift(int vk) { return Pressed(vk) && Shift && !Ctrl && !Alt; }
        public static bool WithCtrl(int vk) { return Pressed(vk) && Ctrl && !Shift && !Alt; }
        public static bool WithCtrlShift(int vk) { return Pressed(vk) && Ctrl && Shift && !Alt; }

        public static bool PadDown(int b) { return (padNow & b) != 0; }
        public static bool PadPressed(int b) { return (padNow & b) != 0 && (padPrev & b) == 0; }

        static bool Get(uint idx, out XState s)
        {
            s = new XState();
            if (xiMode == 0)
            {
                try { return XGet14(idx, out s) == 0; }
                catch (DllNotFoundException) { xiMode = 1; }
                catch (EntryPointNotFoundException) { xiMode = 1; }
            }
            if (xiMode == 1)
            {
                try { return XGet910(idx, out s) == 0; }
                catch (Exception) { xiMode = 2; Log.Info("XInput nicht verfügbar, Controller-Funktionen des Mods aus."); }
            }
            return false;
        }

        static int ReadPad()
        {
            if (xiMode == 2) return 0;
            float t = UnityEngine.Time.realtimeSinceStartup;
            XState s;
            if (padIndex < 0)
            {
                if (t < nextPadScan) return 0;
                nextPadScan = t + 2f;
                for (uint i = 0; i < 4; i++) if (Get(i, out s)) { padIndex = (int)i; Log.Info("Controller gefunden an XInput-Platz " + i); break; }
                if (padIndex < 0) return 0;
            }
            if (!Get((uint)padIndex, out s)) { padIndex = -1; return 0; }
            int b = s.Pad.Buttons;
            if (s.Pad.LT > 100) b |= PAD_LT;
            if (s.Pad.RT > 100) b |= PAD_RT;
            b |= Stick(s.Pad.LY, LS_UP, LS_DOWN, padPrev);
            b |= Stick(s.Pad.LX, LS_RIGHT, LS_LEFT, padPrev);
            int rv = Stick(s.Pad.RY, RS_UP, RS_DOWN, padPrev);
            int rh = Stick(s.Pad.RX, RS_RIGHT, RS_LEFT, padPrev);
            // rechter Stick schräg: nur die stärkere Richtung zählt, damit hoch/runter und links/rechts sich nicht mischen
            if (rv != 0 && rh != 0)
            {
                if (Math.Abs((int)s.Pad.RY) >= Math.Abs((int)s.Pad.RX)) rh = 0; else rv = 0;
            }
            b |= rv | rh;
            return b;
        }

        /// <summary>Stick als Taste, mit Hysterese (an ab 60 %, aus unter 40 %).</summary>
        static int Stick(short v, int posBit, int negBit, int prevBits)
        {
            float f = v / 32767f;
            int r = 0;
            if (f > 0.6f || ((prevBits & posBit) != 0 && f > 0.4f)) r |= posBit;
            if (f < -0.6f || ((prevBits & negBit) != 0 && f < -0.4f)) r |= negBit;
            return r;
        }

        /// <summary>Irgendeine Taste oder Controller-Taste neu gedrückt (für "Ruhe" bei Ansagen).</summary>
        public static bool AnyPadPressed { get { return (padNow & ~padPrev) != 0; } }
    }
}
