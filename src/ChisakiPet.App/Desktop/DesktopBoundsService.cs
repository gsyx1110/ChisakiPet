using ChisakiPet.App.Models;

namespace ChisakiPet.App.Desktop;

public sealed class DesktopBoundsService
{
    private const double DefaultMargin = 24;

    public AppSettings Clamp(
        AppSettings settings,
        IReadOnlyList<MonitorWorkArea> monitors,
        double petWidth,
        double petHeight)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            throw new ArgumentException("At least one monitor is required.", nameof(monitors));
        }

        var selected = monitors.FirstOrDefault(monitor => monitor.DeviceName == settings.MonitorDeviceName);
        var monitorWasRemoved = selected is null;
        selected ??= monitors.FirstOrDefault(monitor => monitor.IsPrimary) ?? monitors[0];

        var minimumLeft = selected.Left;
        var maximumLeft = Math.Max(minimumLeft, selected.Left + selected.Width - petWidth);
        var minimumTop = selected.Top;
        var maximumTop = Math.Max(minimumTop, selected.Top + selected.Height - petHeight);
        var requestedLeft = monitorWasRemoved || settings.Left is null
            ? maximumLeft - DefaultMargin
            : settings.Left.Value;
        var requestedTop = monitorWasRemoved || settings.Top is null
            ? maximumTop - DefaultMargin
            : settings.Top.Value;

        return settings with
        {
            Left = Math.Clamp(requestedLeft, minimumLeft, maximumLeft),
            Top = Math.Clamp(requestedTop, minimumTop, maximumTop),
            MonitorDeviceName = selected.DeviceName
        };
    }
}
