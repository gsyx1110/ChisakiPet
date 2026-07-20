using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace ChisakiPet.App.Desktop;

public interface IMonitorService
{
    IReadOnlyList<MonitorWorkArea> GetMonitors();
    string GetMonitorAt(double left, double top);
}

public sealed class MonitorService : IMonitorService
{
    public IReadOnlyList<MonitorWorkArea> GetMonitors() => Screen.AllScreens.Select(ToWorkArea).ToArray();

    public string GetMonitorAt(double left, double top) =>
        Screen.FromPoint(new System.Drawing.Point((int)Math.Round(left), (int)Math.Round(top))).DeviceName;

    private static MonitorWorkArea ToWorkArea(Screen screen)
    {
        var center = new NativePoint(screen.Bounds.Left + screen.Bounds.Width / 2, screen.Bounds.Top + screen.Bounds.Height / 2);
        var monitor = MonitorFromPoint(center, 2);
        var dpi = GetDpiForMonitor(monitor, 0, out var dpiX, out _) == 0 ? dpiX : 96u;
        return PhysicalMonitorMapper.Create(screen.DeviceName, screen.WorkingArea.Left, screen.WorkingArea.Top,
            screen.WorkingArea.Width, screen.WorkingArea.Height, screen.Primary, dpi / 96d);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativePoint(int X, int Y);
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
}
