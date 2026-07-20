namespace ChisakiPet.App.Models;

using ChisakiPet.App.Behavior;

public sealed record AppSettings(
    double? Left = null,
    double? Top = null,
    string? MonitorDeviceName = null,
    double Scale = 1.0,
    bool AutomaticWalking = true,
    bool AlwaysOnTop = true,
    bool StartWithWindows = false,
    bool Paused = false,
    ActivityMode ActivityMode = ActivityMode.Normal)
{
    public static AppSettings Default { get; } = new();
}
