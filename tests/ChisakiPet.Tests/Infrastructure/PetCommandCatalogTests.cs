using ChisakiPet.App.Infrastructure;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class PetCommandCatalogTests
{
    [Fact]
    public void TrayAndPetMenusExposeSameCompleteCommandSet()
    {
        var expected = new[]
        {
            PetCommand.Interact, PetCommand.WalkLeft, PetCommand.WalkRight, PetCommand.Chat,
            PetCommand.PetSettings,
            PetCommand.AutomaticWalking, PetCommand.AlwaysOnTop,
            PetCommand.Size75, PetCommand.Size100, PetCommand.Size125, PetCommand.Size150,
            PetCommand.Startup, PetCommand.PauseResume,
            PetCommand.ActivityQuiet, PetCommand.ActivityNormal, PetCommand.ActivityLively,
            PetCommand.ActivityWorkCompanion,
            PetCommand.HideWake, PetCommand.ImportFromCodex, PetCommand.Exit
        };

        Assert.Equal(expected, PetCommandCatalog.Commands);
    }

    [Fact]
    public void SizeParentGroupsFourExplicitOptions() => Assert.Equal(
        new[] { PetCommand.Size75, PetCommand.Size100, PetCommand.Size125, PetCommand.Size150 },
        PetCommandCatalog.SizeCommands);
}
