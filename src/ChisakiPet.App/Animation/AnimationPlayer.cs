namespace ChisakiPet.App.Animation;

public sealed class AnimationPlayer
{
    private IReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>> _animations;
    private readonly bool _reducedMotion;
    private TimeSpan _elapsed;
    private bool _loop;

    public AnimationPlayer(
        IReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>> animations,
        bool reducedMotion = false)
    {
        ArgumentNullException.ThrowIfNull(animations);
        foreach (var state in Enum.GetValues<AnimationState>())
        {
            if (!animations.TryGetValue(state, out var frames) || frames.Count == 0)
            {
                throw new ArgumentException($"Animation {state} must contain at least one frame.", nameof(animations));
            }
        }

        _animations = animations;
        _reducedMotion = reducedMotion;
        State = AnimationState.Idle;
    }

    public event EventHandler? FrameChanged;

    public event EventHandler? Completed;

    public void ReplaceAnimations(IReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>> animations)
    {
        ArgumentNullException.ThrowIfNull(animations);
        foreach (var state in Enum.GetValues<AnimationState>())
            if (!animations.TryGetValue(state, out var frames) || frames.Count == 0)
                throw new ArgumentException($"Animation {state} must contain at least one frame.", nameof(animations));
        _animations = new Dictionary<AnimationState, IReadOnlyList<AnimationFrame>>(animations);
        State = AnimationState.Idle; FrameIndex = 0; IsComplete = false; _elapsed = TimeSpan.Zero;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public AnimationState State { get; private set; }

    public int FrameIndex { get; private set; }

    public bool IsComplete { get; private set; }

    public AnimationFrame CurrentFrame => _animations[State][FrameIndex];

    public static TimeSpan DurationFor(AnimationState state) => state switch
    {
        AnimationState.Idle => TimeSpan.FromMilliseconds(160),
        AnimationState.RunningRight or AnimationState.RunningLeft => TimeSpan.FromMilliseconds(90),
        _ => TimeSpan.FromMilliseconds(120)
    };

    public void Play(AnimationState state, bool loop)
    {
        State = state;
        FrameIndex = 0;
        IsComplete = false;
        _elapsed = TimeSpan.Zero;
        _loop = loop;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        }

        if (_reducedMotion || IsComplete)
        {
            return;
        }

        _elapsed += elapsed;
        var duration = DurationFor(State);
        while (_elapsed >= duration && !IsComplete)
        {
            _elapsed -= duration;
            AdvanceFrame();
        }
    }

    private void AdvanceFrame()
    {
        var frameCount = _animations[State].Count;
        if (FrameIndex + 1 < frameCount)
        {
            FrameIndex++;
            FrameChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_loop)
        {
            FrameIndex = 0;
            FrameChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsComplete = true;
        Completed?.Invoke(this, EventArgs.Empty);
    }
}
