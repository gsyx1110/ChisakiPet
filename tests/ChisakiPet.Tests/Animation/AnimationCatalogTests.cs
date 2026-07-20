using ChisakiPet.App.Animation;

namespace ChisakiPet.Tests.Animation;

public sealed class AnimationCatalogTests
{
    [Fact]
    public void DefinesValidatedHatchPetContract()
    {
        Assert.Equal(192, AnimationCatalog.CellWidth);
        Assert.Equal(208, AnimationCatalog.CellHeight);
        Assert.Equal(8, AnimationCatalog.Columns);
        Assert.Equal(9, AnimationCatalog.Rows);
        Assert.Equal([6, 8, 8, 4, 5, 8, 6, 6, 6], AnimationCatalog.FrameCounts);
    }

    [Theory]
    [InlineData(AnimationState.Idle, 0, 6)]
    [InlineData(AnimationState.RunningRight, 1, 8)]
    [InlineData(AnimationState.RunningLeft, 2, 8)]
    [InlineData(AnimationState.Waving, 3, 4)]
    [InlineData(AnimationState.Jumping, 4, 5)]
    [InlineData(AnimationState.Failed, 5, 8)]
    [InlineData(AnimationState.Waiting, 6, 6)]
    [InlineData(AnimationState.Running, 7, 6)]
    [InlineData(AnimationState.Review, 8, 6)]
    public void MapsStateToExpectedRowAndFrameCount(AnimationState state, int row, int count)
    {
        Assert.Equal(row, AnimationCatalog.Row(state));
        Assert.Equal(count, AnimationCatalog.Count(state));
    }
}
