namespace ChisakiPet.App.Behavior;

public sealed record LivelinessContext(
    ActivityMode Mode,
    DateTimeOffset Now,
    DateTimeOffset LastInteraction,
    int ConsecutiveIgnoredActions,
    PetMood Mood,
    bool IsFullscreen,
    bool IsPaused,
    bool IsHidden)
{
    public static double FrequencyMultiplier(ActivityMode mode) => mode switch
    {
        ActivityMode.Quiet => 0.35,
        ActivityMode.Normal => 1.0,
        ActivityMode.Lively => 1.6,
        ActivityMode.WorkCompanion => 0.6,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static PetMood BaselineMood(int hour) => hour switch
    {
        >= 0 and < 7 => PetMood.Sleepy,
        >= 7 and < 14 => PetMood.Energetic,
        >= 14 and < 23 => PetMood.Content,
        23 => PetMood.Sleepy,
        _ => throw new ArgumentOutOfRangeException(nameof(hour))
    };
}
