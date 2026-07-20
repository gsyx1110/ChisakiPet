using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class PetExitCoordinator(
    Func<AppSettings, Task> persist,
    Action<string> reportError,
    Action shutdown)
{
    public async Task ExitAsync(AppSettings settings)
    {
        try
        {
            await persist(settings);
        }
        catch (Exception exception)
        {
            reportError($"Chisaki could not save settings: {exception.Message}");
        }
        finally
        {
            shutdown();
        }
    }
}
