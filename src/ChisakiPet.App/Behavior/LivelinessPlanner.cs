using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Behavior;

public sealed record LivelinessAction(AnimationState Animation, TimeSpan Cooldown, PetMood Mood);

public enum InteractionKind { Click, DoubleClick, DragEnded }

public sealed class LivelinessPlanner
{
    private readonly IRandomSource _random;
    private readonly TimeProvider _timeProvider;

    public LivelinessPlanner(IRandomSource random, TimeProvider? timeProvider = null)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public LivelinessAction NextIdleAction(LivelinessContext context, AnimationState? previousAnimation = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        var effectiveMood = context.Mood == PetMood.Content
            ? LivelinessContext.BaselineMood(_timeProvider.GetUtcNow().Hour)
            : context.Mood;

        var candidates = Candidates(context with { Mood = effectiveMood }).Where(a => a != AnimationState.Failed).ToArray();
        if (previousAnimation is not null && candidates.Length > 1)
        {
            var alternatives = candidates.Where(a => a != previousAnimation.Value).ToArray();
            if (alternatives.Length > 0) candidates = alternatives;
        }

        var animation = candidates[_random.Next(candidates.Length)];
        var (min, max) = CooldownBounds(context.Mode);
        var seconds = min + _random.Next(max - min + 1);
        return new LivelinessAction(animation, TimeSpan.FromSeconds(seconds), effectiveMood);
    }

    public LivelinessContext RecordInteraction(LivelinessContext context, InteractionKind kind)
    {
        ArgumentNullException.ThrowIfNull(context);
        var mood = kind switch
        {
            InteractionKind.Click => PetMood.Curious,
            InteractionKind.DoubleClick => PetMood.Energetic,
            InteractionKind.DragEnded => PetMood.Content,
            _ => context.Mood
        };
        return context with { Mood = mood, ConsecutiveIgnoredActions = 0, LastInteraction = _timeProvider.GetUtcNow() };
    }

    public LivelinessContext RecordIgnoredAction(LivelinessContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var count = context.ConsecutiveIgnoredActions + 1;
        return context with { ConsecutiveIgnoredActions = count, Mood = count > 3 ? PetMood.Bored : context.Mood };
    }

    public LivelinessContext Refresh(LivelinessContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var now = _timeProvider.GetUtcNow();
        var mood = now - context.LastInteraction > TimeSpan.FromMinutes(30)
            ? PetMood.Bored
            : context.Mood;
        return context with { Now = now, Mood = mood };
    }

    public LivelinessAction? TryNextAutomaticAction(LivelinessContext context, BehaviorMode behaviorMode = BehaviorMode.Idle, AnimationState? previousAnimation = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (behaviorMode != BehaviorMode.Idle || context.IsFullscreen || context.IsPaused || context.IsHidden)
            return null;
        return NextIdleAction(context, previousAnimation);
    }

    public static AnimationState AnimationForIntent(string intent) => intent.Trim().ToLowerInvariant() switch
    {
        "daydream" or "look" => AnimationState.Waiting,
        "stretch" or "excitement" => AnimationState.Jumping,
        "greeting" => AnimationState.Waving,
        "tidy" or "focus" => AnimationState.Review,
        "rest" => AnimationState.Idle,
        _ => AnimationState.Idle
    };

    private static AnimationState[] Candidates(LivelinessContext context)
    {
        if (context.Mood == PetMood.Sleepy)
            return [AnimationState.Waiting, AnimationState.Idle];
        if (context.Mode == ActivityMode.WorkCompanion)
            return [AnimationState.Review, AnimationState.Waiting, AnimationState.Idle];
        if (context.Mood == PetMood.Energetic)
            return [AnimationState.Jumping, AnimationState.Happy, AnimationState.Stretch];
        if (context.Mood == PetMood.Curious)
            return [AnimationState.Waving, AnimationState.WeaponInteraction];
        if (context.Mood == PetMood.Bored)
            return [AnimationState.Failed, AnimationState.Waiting];
        if (context.Mood == PetMood.Focused)
            return [AnimationState.Review, AnimationState.WeaponInteraction];
        return context.Mode switch
        {
            ActivityMode.Quiet => [AnimationState.Waiting, AnimationState.Idle],
            ActivityMode.Lively => [AnimationState.Jumping, AnimationState.Waving, AnimationState.Stretch, AnimationState.Happy],
            _ => [AnimationState.Waiting, AnimationState.Waving, AnimationState.Stretch, AnimationState.Review, AnimationState.Idle]
        };
    }

    private static (int Min, int Max) CooldownBounds(ActivityMode mode) => mode switch
    {
        ActivityMode.Quiet => (90, 180),
        ActivityMode.Normal => (45, 120),
        ActivityMode.Lively => (20, 60),
        ActivityMode.WorkCompanion => (120, 240),
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };
}
