using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class StartupCommandCoordinatorTests
{
    [Fact]
    public void RegistryFailureKeepsOldSettingsAndReports()
    {
        var original = AppSettings.Default;
        string? reported = null;
        var actual = StartupCommandCoordinator.TrySet(original, true,
            _ => throw new InvalidOperationException("denied"), message => reported = message);
        Assert.Same(original, actual);
        Assert.Contains("denied", reported);
    }
}
