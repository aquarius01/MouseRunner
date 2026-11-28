using System;
using System.Runtime.InteropServices;

namespace MouseRunner
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // MOUSEINPUT jest największym członem unii INPUT, więc taki układ ma poprawny rozmiar (x86 i x64).
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        private const uint INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_MOVE = 0x0001;

        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        /// <summary>Czas od ostatniej aktywności użytkownika (mysz/klawiatura) w całym systemie.</summary>
        public static TimeSpan IdleTime()
        {
            var lii = new LASTINPUTINFO();
            lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref lii))
                return TimeSpan.Zero;
            uint now = unchecked((uint)Environment.TickCount);
            return TimeSpan.FromMilliseconds(unchecked(now - lii.dwTime));
        }

        /// <summary>Przesuwa kursor o 1 piksel w prawo i z powrotem – niewidoczne, ale system widzi aktywność.</summary>
        public static void Nudge()
        {
            var inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].mi.dx = 1;
            inputs[0].mi.dwFlags = MOUSEEVENTF_MOVE;
            inputs[1].type = INPUT_MOUSE;
            inputs[1].mi.dx = -1;
            inputs[1].mi.dwFlags = MOUSEEVENTF_MOVE;
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        /// <summary>Blokuje (lub zwalnia blokadę) uśpienia systemu i wygaszania ekranu.</summary>
        public static void KeepAwake(bool on, bool display)
        {
            if (!on)
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                return;
            }
            uint flags = ES_CONTINUOUS | ES_SYSTEM_REQUIRED;
            if (display) flags |= ES_DISPLAY_REQUIRED;
            SetThreadExecutionState(flags);
        }
    }
}
