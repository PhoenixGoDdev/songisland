using System;
using System.Runtime.InteropServices;

namespace SongIsland
{
    static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const long WS_EX_TOOLWINDOW = 0x00000080L;
        public const long WS_EX_NOACTIVATE = 0x08000000L;

        public const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        public const int WM_HOTKEY = 0x0312;

        /// <summary>Dark title bar for the Settings window (Windows 10 build 18985 and later).</summary>
        public static void UseDarkTitleBar(IntPtr hwnd)
        {
            try { int on = 1; DwmSetWindowAttribute(hwnd, 20, ref on, 4); } catch { }
        }
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

        public static void AddExStyle(IntPtr hwnd, long style)
        {
            long cur = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(cur | style));
        }

        /// <summary>Scale factor (1.0 = 96 dpi) of the monitor that contains the given physical-pixel point.</summary>
        public static double ScaleAt(double x, double y)
        {
            try
            {
                var h = MonitorFromPoint(new POINT { X = (int)x, Y = (int)y }, 2 /* nearest */);
                if (h != IntPtr.Zero && GetDpiForMonitor(h, 0, out uint dx, out _) == 0 && dx > 0) return dx / 96.0;
            }
            catch { }
            return 1.0;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);

        /// <summary>True while a full-screen app, game or presentation covers the given monitor (physical-pixel bounds).</summary>
        public static bool IsFullscreenAppRunning(System.Drawing.Rectangle monitor)
        {
            try
            {
                if (Environment.GetEnvironmentVariable("SONGISLAND_IGNOREFULLSCREEN") == "1") return false;   // debugging aid
                if (SHQueryUserNotificationState(out int s) != 0) return false;
                if (s == 4) return true;                                    // presentation mode
                if (s != 2 && s != 3) return false;                         // 2 = full-screen app, 3 = full-screen game
                // Windows only says "some app is full screen". Only hide if it is on this monitor.
                var fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || !GetWindowRect(fg, out var r)) return true;
                return r.Left <= monitor.Left + 1 && r.Top <= monitor.Top + 1 && r.Right >= monitor.Right - 1 && r.Bottom >= monitor.Bottom - 1;
            }
            catch { return false; }
        }
    }
}
