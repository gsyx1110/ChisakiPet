namespace ChisakiPet.App.Infrastructure;

public enum PetCommand
{
    Interact,
    WalkLeft,
    WalkRight,
    Chat,
    PetSettings,
    AutomaticWalking,
    AlwaysOnTop,
    Size75,
    Size100,
    Size125,
    Size150,
    Startup,
    PauseResume,
    ActivityQuiet,
    ActivityNormal,
    ActivityLively,
    ActivityWorkCompanion,
    HideWake,
    ImportFromCodex,
    Exit
}

public static class PetCommandCatalog
{
    public static IReadOnlyList<PetCommand> SizeCommands { get; } = Array.AsReadOnly(new[]
    {
        PetCommand.Size75, PetCommand.Size100, PetCommand.Size125, PetCommand.Size150
    });

    public static IReadOnlyList<PetCommand> Commands { get; } = Array.AsReadOnly(
        new[]
        {
            PetCommand.Interact, PetCommand.WalkLeft, PetCommand.WalkRight,
            PetCommand.Chat,
            PetCommand.PetSettings,
            PetCommand.AutomaticWalking, PetCommand.AlwaysOnTop,
            PetCommand.Size75, PetCommand.Size100, PetCommand.Size125, PetCommand.Size150,
            PetCommand.Startup, PetCommand.PauseResume,
            PetCommand.ActivityQuiet, PetCommand.ActivityNormal, PetCommand.ActivityLively,
            PetCommand.ActivityWorkCompanion,
            PetCommand.HideWake, PetCommand.ImportFromCodex, PetCommand.Exit
        });
}
