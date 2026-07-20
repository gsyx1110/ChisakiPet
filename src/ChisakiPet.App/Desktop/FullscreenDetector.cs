using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ChisakiPet.App.Desktop;

public readonly record struct WindowRect(int Left, int Top, int Right, int Bottom);

public sealed record ForegroundWindowSnapshot(
    bool IsVisible,
    bool IsMinimized,
    string ProcessName,
    WindowRect WindowBounds,
    WindowRect MonitorBounds);

public interface IForegroundWindowApi
{
    ForegroundWindowSnapshot? GetForegroundWindow();
}

public sealed class FullscreenDetector(IForegroundWindowApi api)
{
    private const int BorderTolerance = 1;

    public bool IsForegroundFullscreen()
    {
        ForegroundWindowSnapshot? window;
        try { window = api.GetForegroundWindow(); }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or ArgumentException)
        {
            return false;
        }
        if (window is null || !window.IsVisible || window.IsMinimized ||
            string.Equals(window.ProcessName, "explorer.exe", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return IsClose(window.WindowBounds.Left, window.MonitorBounds.Left) &&
               IsClose(window.WindowBounds.Top, window.MonitorBounds.Top) &&
               IsClose(window.WindowBounds.Right, window.MonitorBounds.Right) &&
               IsClose(window.WindowBounds.Bottom, window.MonitorBounds.Bottom);
    }

    private static bool IsClose(int value, int expected) =>
        Math.Abs((long)value - expected) <= BorderTolerance;
}

public sealed class Win32ForegroundWindowApi : IForegroundWindowApi
{
    public ForegroundWindowSnapshot? GetForegroundWindow()
    {
        var window = Native.GetForegroundWindow();
        if (window == IntPtr.Zero || !Native.GetWindowRect(window, out var bounds))
        {
            return null;
        }

        var monitor = Native.MonitorFromWindow(window, Native.MonitorDefaultToNearest);
        var monitorInfo = new Native.MonitorInfo { Size = Marshal.SizeOf<Native.MonitorInfo>() };
        if (monitor == IntPtr.Zero || !Native.GetMonitorInfo(monitor, ref monitorInfo))
        {
            return null;
        }

        Native.GetWindowThreadProcessId(window, out var processId);
        string processName;
        try
        {
            processName = $"{Process.GetProcessById(unchecked((int)processId)).ProcessName}.exe";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }

        return new ForegroundWindowSnapshot(
            Native.IsWindowVisible(window),
            Native.IsIconic(window),
            processName,
            bounds.ToWindowRect(),
            monitorInfo.Monitor.ToWindowRect());
    }

    private static class Native
    {
        internal const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            internal int Left;
            internal int Top;
            internal int Right;
            internal int Bottom;
            internal readonly WindowRect ToWindowRect() => new(Left, Top, Right, Bottom);
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MonitorInfo
        {
            internal int Size;
            internal Rect Monitor;
            internal Rect Work;
            internal uint Flags;
        }

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")]
        internal static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
