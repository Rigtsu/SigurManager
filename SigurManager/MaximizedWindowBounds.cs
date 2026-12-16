using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SigurManager
{
    internal static class MaximizedWindowBounds
    {
        internal static void Attach(Window window)
        {
            window.SourceInitialized += (_, _) =>
            {
                if (PresentationSource.FromVisual(window) is HwndSource source)
                    source.AddHook(ApplyWorkArea);
            };
        }

        private static IntPtr ApplyWorkArea(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int getMinMaxInfo = 0x0024;
            const uint nearestMonitor = 2;
            if (message != getMinMaxInfo || lParam == IntPtr.Zero)
                return IntPtr.Zero;

            IntPtr monitor = MonitorFromWindow(hwnd, nearestMonitor);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
                return IntPtr.Zero;

            // MINMAXINFO stores the maximized position and size as two pairs of pixel coordinates.
            Marshal.WriteInt32(lParam, 8, info.Work.Right - info.Work.Left);
            Marshal.WriteInt32(lParam, 12, info.Work.Bottom - info.Work.Top);
            Marshal.WriteInt32(lParam, 16, info.Work.Left - info.Monitor.Left);
            Marshal.WriteInt32(lParam, 20, info.Work.Top - info.Monitor.Top);
            return IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public Rect Monitor, Work;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}