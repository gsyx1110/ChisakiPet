using ChisakiPet.App.Models;
using ChisakiPet.App.Behavior;

namespace ChisakiPet.App.Infrastructure;

public static class PetSettingsCoordinator
{
    public static AppSettings SyncStartup(AppSettings settings, bool enabled) =>
        settings with { StartWithWindows = enabled };
    public static AppSettings WithPosition(AppSettings settings, double left, double top, string monitor) =>
        settings with { Left = left, Top = top, MonitorDeviceName = monitor };

    public static AppSettings Apply(AppSettings settings, PetCommand command) => command switch
    {
        PetCommand.AutomaticWalking => settings with { AutomaticWalking = !settings.AutomaticWalking },
        PetCommand.AlwaysOnTop => settings with { AlwaysOnTop = !settings.AlwaysOnTop },
        PetCommand.Size75 => settings with { Scale = .75 },
        PetCommand.Size100 => settings with { Scale = 1.0 },
        PetCommand.Size125 => settings with { Scale = 1.25 },
        PetCommand.Size150 => settings with { Scale = 1.5 },
        PetCommand.Startup => settings with { StartWithWindows = !settings.StartWithWindows },
        PetCommand.PauseResume => settings with { Paused = !settings.Paused },
        PetCommand.ActivityQuiet => settings with { ActivityMode = ActivityMode.Quiet },
        PetCommand.ActivityNormal => settings with { ActivityMode = ActivityMode.Normal },
        PetCommand.ActivityLively => settings with { ActivityMode = ActivityMode.Lively },
        PetCommand.ActivityWorkCompanion => settings with { ActivityMode = ActivityMode.WorkCompanion },
        _ => settings
    };
}
