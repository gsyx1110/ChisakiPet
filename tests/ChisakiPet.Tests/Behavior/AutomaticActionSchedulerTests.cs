using ChisakiPet.App.Behavior;

namespace ChisakiPet.Tests.Behavior;

public sealed class AutomaticActionSchedulerTests
{
    [Theory]
    [InlineData(0, -1)]
    [InlineData(1, 1)]
    public void WalkingChoicesProduceWalkRequest(int choice, int direction)
    {
        var action = AutomaticActionScheduler.Choose(choice, enabled: true, paused: false, fullscreen: false);
        var walk = Assert.IsType<BehaviorEvent.WalkRequested>(action);
        Assert.Equal(direction, walk.Direction);
    }

    [Fact]
    public void AmbientChoiceIsReachable() =>
        Assert.IsType<BehaviorEvent.AmbientRequested>(AutomaticActionScheduler.Choose(2, true, false, false));

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void BlockedStatesDoNotDispatch(bool enabled, bool paused, bool fullscreen) =>
        Assert.Null(AutomaticActionScheduler.Choose(0, enabled, paused, fullscreen));

    [Fact]
    public void WalkCompletedReturnsControllerToIdle()
    {
        var controller = new BehaviorController(new FixedRandom());
        controller.Handle(new BehaviorEvent.WalkRequested(1));
        var actual = controller.Handle(new BehaviorEvent.WalkCompleted());
        Assert.Equal(BehaviorMode.Idle, actual.Mode);
        Assert.Equal(0, actual.HorizontalVelocity);
    }

    private sealed class FixedRandom : IRandomSource { public int Next(int maxExclusive) => 0; }
}
