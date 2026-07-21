using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Behavior;

public sealed class BehaviorController
{
    private const double WalkingSpeed = 72;
    private const int MinimumAutomaticDelaySeconds = 30;
    private const int AutomaticDelayRangeSeconds = 61;

    private static readonly AnimationState[] AmbientActions =
    [
        AnimationState.Waving,
        AnimationState.Jumping,
        AnimationState.Review
    ];

    private static readonly AnimationState[] DoubleClickActions =
    [
        AnimationState.Waving,
        AnimationState.Jumping
    ];

    private readonly IRandomSource _randomSource;
    private readonly TimeProvider _timeProvider;
    private ControllerState _state;

    public BehaviorController(IRandomSource randomSource, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(randomSource);
        _randomSource = randomSource;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _state = CreateIdle(ControllerState.Initial);
    }

    public BehaviorMode Mode => _state.Mode;

    public AnimationState CurrentState => _state.Animation;

    public BehaviorDecision Handle(BehaviorEvent behaviorEvent)
    {
        ArgumentNullException.ThrowIfNull(behaviorEvent);

        _state = behaviorEvent switch
        {
            BehaviorEvent.HiddenChanged hidden => ChangeHidden(hidden.IsHidden),
            BehaviorEvent.DragStarted => ChangeDragging(true),
            BehaviorEvent.DragMoved drag when _state.IsDragging => AnimateDrag(drag.Direction),
            BehaviorEvent.DragEnded => ChangeDragging(false),
            BehaviorEvent.PauseChanged pause => ChangePaused(pause.IsPaused),
            BehaviorEvent.MenuChanged menu => ChangeMenu(menu.IsOpen),
            BehaviorEvent.FullscreenChanged fullscreen => ChangeFullscreen(fullscreen.IsFullscreen),
            BehaviorEvent.AnimationCompleted when _state.Mode == BehaviorMode.Interacting =>
                CreateIdle(_state),
            BehaviorEvent.WalkCompleted when _state.Mode == BehaviorMode.Walking => CreateIdle(_state),
            _ when BlocksActions(_state) => _state,
            BehaviorEvent.WalkRequested when _state.Mode == BehaviorMode.Interacting => _state,
            BehaviorEvent.WalkRequested walk => Walk(walk.Direction),
            BehaviorEvent.Clicked => Interact(AnimationState.Waiting),
            BehaviorEvent.DoubleClicked => Interact(SelectRandom(DoubleClickActions)),
            BehaviorEvent.AmbientRequested ambient when _state.Mode == BehaviorMode.Idle =>
                Interact(ambient.Animation ?? SelectRandom(AmbientActions)),
            _ => _state
        };

        return ToDecision(_state);
    }

    private ControllerState ChangeHidden(bool value) =>
        value == _state.IsHidden ? _state : Resolve(_state with { IsHidden = value });

    private ControllerState ChangeDragging(bool value) =>
        value == _state.IsDragging ? _state : Resolve(_state with { IsDragging = value });

    private ControllerState AnimateDrag(int direction) => direction == 0
        ? _state
        : _state with
        {
            Animation = direction < 0 ? AnimationState.RunningLeft : AnimationState.RunningRight
        };

    private ControllerState ChangePaused(bool value) =>
        value == _state.IsPaused ? _state : Resolve(_state with { IsPaused = value });

    private ControllerState ChangeMenu(bool value) =>
        value == _state.IsMenuOpen ? _state : Resolve(_state with { IsMenuOpen = value });

    private ControllerState ChangeFullscreen(bool value) =>
        value == _state.IsFullscreen ? _state : Resolve(_state with { IsFullscreen = value });

    private ControllerState Walk(int direction)
    {
        if (direction == 0)
        {
            return _state;
        }

        return _state with
        {
            Mode = BehaviorMode.Walking,
            Animation = direction < 0 ? AnimationState.RunningLeft : AnimationState.RunningRight,
            NextAutomaticActionDeadline = null
        };
    }

    private ControllerState Interact(AnimationState animation) =>
        _state with
        {
            Mode = BehaviorMode.Interacting,
            Animation = animation,
            NextAutomaticActionDeadline = null
        };

    private ControllerState Resolve(ControllerState state)
    {
        if (state.IsHidden)
        {
            return Block(state, BehaviorMode.Hidden);
        }

        if (state.IsDragging)
        {
            return Block(state, BehaviorMode.Dragging);
        }

        if (state.IsPaused || state.IsMenuOpen)
        {
            return Block(state, BehaviorMode.Paused);
        }

        if (state.IsFullscreen)
        {
            return Block(state, BehaviorMode.Idle);
        }

        return CreateIdle(state);
    }

    private static ControllerState Block(ControllerState state, BehaviorMode mode) =>
        state with
        {
            Mode = mode,
            Animation = AnimationState.Idle,
            NextAutomaticActionDeadline = null
        };

    private ControllerState CreateIdle(ControllerState state) =>
        state with
        {
            Mode = BehaviorMode.Idle,
            Animation = AnimationState.Idle,
            NextAutomaticActionDeadline = _timeProvider.GetUtcNow().AddSeconds(
                MinimumAutomaticDelaySeconds + _randomSource.Next(AutomaticDelayRangeSeconds))
        };

    private static bool BlocksActions(ControllerState state) =>
        state.IsHidden ||
        state.IsDragging ||
        state.IsPaused ||
        state.IsMenuOpen ||
        state.IsFullscreen;

    private static BehaviorDecision ToDecision(ControllerState state)
    {
        var velocity = state.Mode == BehaviorMode.Walking ? state.Animation switch
        {
            AnimationState.RunningLeft => -WalkingSpeed,
            AnimationState.RunningRight => WalkingSpeed,
            _ => 0
        } : 0;

        return new BehaviorDecision(
            state.Mode,
            state.Animation,
            velocity,
            state.Mode == BehaviorMode.Walking ||
                state.Mode == BehaviorMode.Dragging && state.Animation is (AnimationState.RunningLeft or AnimationState.RunningRight),
            state.NextAutomaticActionDeadline);
    }

    private AnimationState SelectRandom(AnimationState[] actions) =>
        actions[_randomSource.Next(actions.Length)];

    private sealed record ControllerState(
        BehaviorMode Mode,
        AnimationState Animation,
        bool IsHidden,
        bool IsDragging,
        bool IsPaused,
        bool IsMenuOpen,
        bool IsFullscreen,
        DateTimeOffset? NextAutomaticActionDeadline)
    {
        public static ControllerState Initial { get; } = new(
            BehaviorMode.Idle,
            AnimationState.Idle,
            false,
            false,
            false,
            false,
            false,
            null);
    }
}
