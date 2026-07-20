using ChisakiPet.App.Animation;

namespace ChisakiPet.Tests.Animation;

public sealed class AnimationPlayerTests
{
    [Fact]
    public void LoopedAnimationWrapsToFirstFrame()
    {
        var player = CreatePlayer(AnimationState.Waving, 4);

        player.Play(AnimationState.Waving, loop: true);
        player.Advance(TimeSpan.FromMilliseconds(480));

        Assert.Equal(0, player.FrameIndex);
        Assert.False(player.IsComplete);
    }

    [Fact]
    public void OneShotAnimationStopsOnLastFrameAndCompletesOnce()
    {
        var player = CreatePlayer(AnimationState.Waving, 4);
        var completions = 0;
        player.Completed += (_, _) => completions++;

        player.Play(AnimationState.Waving, loop: false);
        player.Advance(TimeSpan.FromMilliseconds(900));
        player.Advance(TimeSpan.FromMilliseconds(900));

        Assert.Equal(3, player.FrameIndex);
        Assert.True(player.IsComplete);
        Assert.Equal(1, completions);
    }

    [Fact]
    public void PlayingNewStateResetsFrameAndCompletion()
    {
        var player = CreatePlayer(AnimationState.Waving, 4);
        player.Play(AnimationState.Waving, loop: false);
        player.Advance(TimeSpan.FromMilliseconds(900));

        player.Play(AnimationState.Idle, loop: true);

        Assert.Equal(AnimationState.Idle, player.State);
        Assert.Equal(0, player.FrameIndex);
        Assert.False(player.IsComplete);
    }

    [Fact]
    public void ReducedMotionKeepsFirstFrameVisible()
    {
        var player = CreatePlayer(AnimationState.Idle, 6, reducedMotion: true);

        player.Play(AnimationState.Idle, loop: true);
        player.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(0, player.FrameIndex);
    }

    [Theory]
    [InlineData(AnimationState.Idle, 160)]
    [InlineData(AnimationState.RunningRight, 90)]
    [InlineData(AnimationState.RunningLeft, 90)]
    [InlineData(AnimationState.Review, 120)]
    public void UsesStateSpecificFrameDuration(AnimationState state, int milliseconds)
    {
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), AnimationPlayer.DurationFor(state));
    }

    private static AnimationPlayer CreatePlayer(
        AnimationState state,
        int frameCount,
        bool reducedMotion = false)
    {
        var fallback = Enumerable.Range(0, 2).Select(_ => CreateFrame()).ToArray();
        var animations = Enum.GetValues<AnimationState>().ToDictionary(
            candidate => candidate,
            candidate => (IReadOnlyList<AnimationFrame>)(candidate == state
                ? Enumerable.Range(0, frameCount).Select(_ => CreateFrame()).ToArray()
                : fallback));
        return new AnimationPlayer(animations, reducedMotion);
    }

    private static AnimationFrame CreateFrame() => new(1, 1, 4, new byte[4], new byte[1]);
}
