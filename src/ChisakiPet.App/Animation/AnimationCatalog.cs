namespace ChisakiPet.App.Animation;

public static class AnimationCatalog
{
    public const int Columns = 8;
    public const int Rows = 9;
    public const int CellWidth = 192;
    public const int CellHeight = 208;

    public static IReadOnlyList<int> FrameCounts { get; } = [6, 8, 8, 4, 5, 8, 6, 6, 6];

    public static IReadOnlyList<AnimationState> AtlasStates { get; } =
        Enum.GetValues<AnimationState>().Take(Rows).ToArray();

    public static int Row(AnimationState state) => (int)state;

    public static int Count(AnimationState state) => FrameCounts[(int)state];
}
