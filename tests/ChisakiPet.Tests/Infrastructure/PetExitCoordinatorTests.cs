using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class PetExitCoordinatorTests
{
    [Fact]
    public async Task SaveFailureIsReportedAndStillShutsDown()
    {
        string? reported = null;
        var shutdown = false;
        var coordinator = new PetExitCoordinator(
            _ => Task.FromException(new IOException("disk full")),
            message => reported = message,
            () => shutdown = true);

        await coordinator.ExitAsync(AppSettings.Default);

        Assert.Contains("disk full", reported);
        Assert.True(shutdown);
    }
}
