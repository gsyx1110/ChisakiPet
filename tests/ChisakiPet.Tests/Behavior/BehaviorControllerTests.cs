using ChisakiPet.App.Animation;
using ChisakiPet.App.Behavior;

namespace ChisakiPet.Tests.Behavior;

public sealed class BehaviorControllerTests
{
    [Fact]
    public void DraggingInterruptsAutomaticWalking()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.WalkRequested(1));

        controller.Handle(new BehaviorEvent.DragStarted());

        Assert.Equal(BehaviorMode.Dragging, controller.Mode);
        Assert.Equal(AnimationState.Idle, controller.CurrentState);
    }

    [Fact]
    public void DraggingUsesDirectionalWalkingFramesWithoutMovingTheWindow()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.DragStarted());

        var decision = controller.Handle(new BehaviorEvent.DragMoved(-1));

        Assert.Equal(BehaviorMode.Dragging, decision.Mode);
        Assert.Equal(AnimationState.RunningLeft, decision.Animation);
        Assert.Equal(0, decision.HorizontalVelocity);
        Assert.True(decision.Loop);
    }

    [Fact]
    public void PausedModeBlocksUserAndAutomaticActions()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.PauseChanged(true));

        controller.Handle(new BehaviorEvent.DoubleClicked());
        controller.Handle(new BehaviorEvent.WalkRequested(-1));

        Assert.Equal(BehaviorMode.Paused, controller.Mode);
        Assert.Equal(AnimationState.Idle, controller.CurrentState);
    }

    [Theory]
    [InlineData(-1, AnimationState.RunningLeft, -72)]
    [InlineData(1, AnimationState.RunningRight, 72)]
    public void WalkingChoosesDirectionAndVelocity(int direction, AnimationState state, double velocity)
    {
        var decision = CreateController().Handle(new BehaviorEvent.WalkRequested(direction));

        Assert.Equal(state, decision.Animation);
        Assert.Equal(velocity, decision.HorizontalVelocity);
        Assert.True(decision.Loop);
    }

    [Fact]
    public void SingleClickUsesWaitingReaction()
    {
        var decision = CreateController().Handle(new BehaviorEvent.Clicked());

        Assert.Equal(BehaviorMode.Interacting, decision.Mode);
        Assert.Equal(AnimationState.Waiting, decision.Animation);
        Assert.False(decision.Loop);
    }

    [Fact]
    public void AmbientRequestUsesPlannerAnimation()
    {
        var decision = CreateController().Handle(new BehaviorEvent.AmbientRequested(AnimationState.Review));

        Assert.Equal(BehaviorMode.Interacting, decision.Mode);
        Assert.Equal(AnimationState.Review, decision.Animation);
    }

    [Theory]
    [InlineData(0, AnimationState.Waving)]
    [InlineData(1, AnimationState.Jumping)]
    public void DoubleClickSelectsConfiguredInteraction(int randomValue, AnimationState expected)
    {
        var decision = CreateController(randomValue).Handle(new BehaviorEvent.DoubleClicked());

        Assert.Equal(expected, decision.Animation);
        Assert.False(decision.Loop);
    }

    [Fact]
    public void AmbientActionsNeverSelectFailed()
    {
        var controller = CreateController(0, 1, 2, 0, 1, 2);

        var actions = Enumerable.Range(0, 30).Select(_ =>
        {
            var action = controller.Handle(new BehaviorEvent.AmbientRequested()).Animation;
            controller.Handle(new BehaviorEvent.AnimationCompleted());
            return action;
        }).ToArray();

        Assert.DoesNotContain(AnimationState.Failed, actions);
        Assert.All(actions, state => Assert.Contains(state, new[]
        {
            AnimationState.Waving,
            AnimationState.Jumping,
            AnimationState.Review
        }));
    }

    [Fact]
    public void FullscreenSuspendsWalkingUntilCleared()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.FullscreenChanged(true));

        controller.Handle(new BehaviorEvent.WalkRequested(1));
        Assert.Equal(AnimationState.Idle, controller.CurrentState);

        controller.Handle(new BehaviorEvent.FullscreenChanged(false));
        controller.Handle(new BehaviorEvent.WalkRequested(1));
        Assert.Equal(AnimationState.RunningRight, controller.CurrentState);
    }

    [Fact]
    public void PriorityOrderMatchesTheDesign()
    {
        Assert.True(BehaviorPriority.Hidden > BehaviorPriority.Dragging);
        Assert.True(BehaviorPriority.Dragging > BehaviorPriority.PausedOrMenu);
        Assert.True(BehaviorPriority.PausedOrMenu > BehaviorPriority.Interacting);
        Assert.True(BehaviorPriority.Interacting > BehaviorPriority.Walking);
        Assert.True(BehaviorPriority.Walking > BehaviorPriority.Idle);
    }

    [Fact]
    public void DraggingRemainsActiveWhenPauseAndMenuOpenThenFallsBackByPriority()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.DragStarted());

        controller.Handle(new BehaviorEvent.PauseChanged(true));
        controller.Handle(new BehaviorEvent.MenuChanged(true));
        Assert.Equal(BehaviorMode.Dragging, controller.Mode);

        controller.Handle(new BehaviorEvent.DragEnded());
        Assert.Equal(BehaviorMode.Paused, controller.Mode);

        controller.Handle(new BehaviorEvent.PauseChanged(false));
        Assert.Equal(BehaviorMode.Paused, controller.Mode);

        controller.Handle(new BehaviorEvent.MenuChanged(false));
        Assert.Equal(BehaviorMode.Idle, controller.Mode);
    }

    [Fact]
    public void OpenMenuBlocksUserAutomaticAndAmbientActions()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.MenuChanged(true));

        var click = controller.Handle(new BehaviorEvent.Clicked());
        var walk = controller.Handle(new BehaviorEvent.WalkRequested(1));

        Assert.Equal(BehaviorMode.Paused, click.Mode);
        Assert.Equal(BehaviorMode.Paused, walk.Mode);
        Assert.Equal(BehaviorMode.Paused,
            controller.Handle(new BehaviorEvent.AmbientRequested()).Mode);
    }

    [Fact]
    public void HiddenOverridesDraggingUntilShownAgain()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.DragStarted());

        controller.Handle(new BehaviorEvent.HiddenChanged(true));
        Assert.Equal(BehaviorMode.Hidden, controller.Mode);

        controller.Handle(new BehaviorEvent.HiddenChanged(false));
        Assert.Equal(BehaviorMode.Dragging, controller.Mode);
    }

    [Fact]
    public void OnlyIdleDecisionSchedulesTheNextAutomaticAction()
    {
        var controller = CreateController();

        var idle = controller.Handle(new BehaviorEvent.MenuChanged(false));
        var walking = controller.Handle(new BehaviorEvent.WalkRequested(1));
        var interacting = controller.Handle(new BehaviorEvent.Clicked());
        var dragging = controller.Handle(new BehaviorEvent.DragStarted());
        var paused = controller.Handle(new BehaviorEvent.PauseChanged(true));

        Assert.NotNull(idle.NextAutomaticActionDeadline);
        Assert.Null(walking.NextAutomaticActionDeadline);
        Assert.Null(interacting.NextAutomaticActionDeadline);
        Assert.Null(dragging.NextAutomaticActionDeadline);
        Assert.Null(paused.NextAutomaticActionDeadline);
    }

    [Fact]
    public void IdleDeadlineIsAbsoluteRandomAndStableAcrossNoOpEvents()
    {
        var now = new DateTimeOffset(2026, 7, 17, 12, 0, 0, TimeSpan.Zero);
        var controller = CreateController(new StubTimeProvider(now), 15);

        var first = controller.Handle(new BehaviorEvent.MenuChanged(false));
        var second = controller.Handle(new BehaviorEvent.FullscreenChanged(false));

        Assert.Equal(now.AddSeconds(45), first.NextAutomaticActionDeadline);
        Assert.Equal(first.NextAutomaticActionDeadline, second.NextAutomaticActionDeadline);
    }

    [Fact]
    public void AmbientRequestEntersInteractionAndCompletionReturnsToIdle()
    {
        var controller = CreateController(2);

        var ambient = controller.Handle(new BehaviorEvent.AmbientRequested());
        var completed = controller.Handle(new BehaviorEvent.AnimationCompleted());

        Assert.Equal(BehaviorMode.Interacting, ambient.Mode);
        Assert.Equal(AnimationState.Review, ambient.Animation);
        Assert.Null(ambient.NextAutomaticActionDeadline);
        Assert.Equal(BehaviorMode.Idle, completed.Mode);
        Assert.NotNull(completed.NextAutomaticActionDeadline);
    }

    [Fact]
    public void WalkingCannotInterruptInteraction()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.Clicked());

        var decision = controller.Handle(new BehaviorEvent.WalkRequested(1));

        Assert.Equal(BehaviorMode.Interacting, decision.Mode);
        Assert.Equal(AnimationState.Waiting, decision.Animation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnchangedControlEventsPreserveTheCurrentActivity(bool interacting)
    {
        var controller = CreateController();
        controller.Handle(interacting
            ? new BehaviorEvent.Clicked()
            : new BehaviorEvent.WalkRequested(1));

        controller.Handle(new BehaviorEvent.PauseChanged(false));
        controller.Handle(new BehaviorEvent.MenuChanged(false));
        var decision = controller.Handle(new BehaviorEvent.FullscreenChanged(false));

        Assert.Equal(interacting ? BehaviorMode.Interacting : BehaviorMode.Walking, decision.Mode);
    }

    [Fact]
    public void AnimationCompletionDoesNotReleaseABlockedState()
    {
        var controller = CreateController();
        controller.Handle(new BehaviorEvent.Clicked());
        controller.Handle(new BehaviorEvent.PauseChanged(true));

        var decision = controller.Handle(new BehaviorEvent.AnimationCompleted());

        Assert.Equal(BehaviorMode.Paused, decision.Mode);
        Assert.Null(decision.NextAutomaticActionDeadline);
    }

    private static BehaviorController CreateController(params int[] values) =>
        new(new SequenceRandomSource(values.Length == 0 ? [0] : values));

    private static BehaviorController CreateController(TimeProvider timeProvider, params int[] values) =>
        new(new SequenceRandomSource(values.Length == 0 ? [0] : values), timeProvider);

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class SequenceRandomSource(int[] values) : IRandomSource
    {
        private int _index;
        public int Next(int maximumExclusive)
        {
            var value = values[_index++ % values.Length];
            return Math.Abs(value) % maximumExclusive;
        }
    }
}
