using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public static class StartupCommandCoordinator
{
    public static AppSettings TrySet(AppSettings current, bool enabled, Action<bool> setRegistry, Action<string> report)
    {
        try
        {
            setRegistry(enabled);
            return current with { StartWithWindows = enabled };
        }
        catch (Exception exception)
        {
            report($"Chisaki could not update startup: {exception.Message}");
            return current;
        }
    }
}
