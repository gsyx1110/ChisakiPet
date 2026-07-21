using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Behavior;

public abstract record BehaviorEvent
{
    private BehaviorEvent()
    {
    }

    public sealed record WalkRequested(int Direction) : BehaviorEvent;
    public sealed record WalkCompleted : BehaviorEvent;

    public sealed record DragStarted : BehaviorEvent;

    public sealed record DragMoved(int Direction) : BehaviorEvent;

    public sealed record DragEnded : BehaviorEvent;

    public sealed record PauseChanged(bool IsPaused) : BehaviorEvent;

    public sealed record MenuChanged(bool IsOpen) : BehaviorEvent;

    public sealed record HiddenChanged(bool IsHidden) : BehaviorEvent;

    public sealed record Clicked : BehaviorEvent;

    public sealed record DoubleClicked : BehaviorEvent;

    public sealed record AmbientRequested(AnimationState? Animation = null) : BehaviorEvent;

    public sealed record AnimationCompleted : BehaviorEvent;

    public sealed record FullscreenChanged(bool IsFullscreen) : BehaviorEvent;
}
