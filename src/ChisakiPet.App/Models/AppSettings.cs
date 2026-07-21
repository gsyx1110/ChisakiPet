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
    ActivityMode ActivityMode = ActivityMode.Normal,
    string UiLanguage = "zh-CN",
    string PetName = "Chisaki",
    string Personality = "温柔、活泼、体贴，尊重用户边界",
    bool RememberConversations = true,
    bool LowPowerMode = false)
{
    public static AppSettings Default { get; } = new();
}
