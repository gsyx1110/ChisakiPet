using ChisakiPet.App.Infrastructure;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class SingleInstanceCoordinatorTests
{
    [Fact]
    public void UsesStablePerUserNames()
    {
        Assert.Equal(@"Local\ChisakiPet.SingleInstance", SingleInstanceCoordinator.MutexName);
        Assert.Equal("ChisakiPet.Activate", SingleInstanceCoordinator.PipeName);
        Assert.Equal("activate", SingleInstanceCoordinator.ActivationMessage);
    }

    [Theory]
    [InlineData(true, SingleInstanceRole.Primary)]
    [InlineData(false, SingleInstanceRole.Secondary)]
    public void MutexOwnershipDeterminesRole(bool createdNew, SingleInstanceRole expected) =>
        Assert.Equal(expected, SingleInstanceCoordinator.DecideRole(createdNew));
}
