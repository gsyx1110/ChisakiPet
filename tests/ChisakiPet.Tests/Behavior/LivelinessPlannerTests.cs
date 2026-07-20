using ChisakiPet.App.Behavior;
using ChisakiPet.App.Animation;
using ChisakiPet.App.Models;
using System.Text.Json;

namespace ChisakiPet.Tests.Behavior;

public sealed class LivelinessPlannerTests
{
    [Theory]
    [InlineData(ActivityMode.Quiet, 0.35)]
    [InlineData(ActivityMode.Normal, 1.0)]
    [InlineData(ActivityMode.Lively, 1.6)]
    [InlineData(ActivityMode.WorkCompanion, 0.6)]
    public void Activity_mode_controls_action_frequency(ActivityMode mode, double expected) =>
        Assert.Equal(expected, LivelinessContext.FrequencyMultiplier(mode));

    [Theory]
    [InlineData(7, PetMood.Energetic)]
    [InlineData(14, PetMood.Content)]
    [InlineData(23, PetMood.Sleepy)]
    public void Time_of_day_supplies_the_baseline_mood(int hour, PetMood expected) =>
        Assert.Equal(expected, LivelinessContext.BaselineMood(hour));

    [Fact]
    public void Older_settings_without_activity_mode_default_to_normal()
    {
        var settings = JsonSerializer.Deserialize<AppSettings>("{}");

        Assert.NotNull(settings);
        Assert.Equal(ActivityMode.Normal, settings.ActivityMode);
    }

    [Theory]
    [InlineData("daydream", AnimationState.Waiting)]
    [InlineData("look", AnimationState.Waiting)]
    [InlineData("stretch", AnimationState.Jumping)]
    [InlineData("excitement", AnimationState.Jumping)]
    [InlineData("greeting", AnimationState.Waving)]
    [InlineData("tidy", AnimationState.Review)]
    [InlineData("focus", AnimationState.Review)]
    [InlineData("rest", AnimationState.Idle)]
    public void Semantic_intents_map_to_safe_animations(string intent, AnimationState expected) =>
        Assert.Equal(expected, LivelinessPlanner.AnimationForIntent(intent));

    [Theory]
    [InlineData(ActivityMode.Quiet, 90, 180)]
    [InlineData(ActivityMode.Normal, 45, 120)]
    [InlineData(ActivityMode.Lively, 20, 60)]
    [InlineData(ActivityMode.WorkCompanion, 120, 240)]
    public void Cooldown_is_within_mode_bounds(ActivityMode mode, int min, int max)
    {
        var planner = new LivelinessPlanner(new FixedRandom(0), TimeProvider.System);
        var action = planner.NextIdleAction(Context(mode));
        Assert.InRange(action.Cooldown.TotalSeconds, min, max);
    }

    [Fact]
    public void Work_companion_never_jumps_and_sleepy_only_waits_or_idles()
    {
        var planner = new LivelinessPlanner(new FixedRandom(0), TimeProvider.System);
        Assert.NotEqual(AnimationState.Jumping, planner.NextIdleAction(Context(ActivityMode.WorkCompanion)).Animation);
        var sleepy = planner.NextIdleAction(Context(ActivityMode.Normal, PetMood.Sleepy));
        Assert.Contains(sleepy.Animation, new[] { AnimationState.Waiting, AnimationState.Idle });
    }

    [Fact]
    public void Failed_is_never_selected_and_previous_animation_is_avoided()
    {
        var planner = new LivelinessPlanner(new FixedRandom(0), TimeProvider.System);
        var action = planner.NextIdleAction(Context(ActivityMode.Lively), AnimationState.Waiting);
        Assert.NotEqual(AnimationState.Failed, action.Animation);
        Assert.NotEqual(AnimationState.Waiting, action.Animation);
    }

    [Fact]
    public void Clock_derives_sleepy_candidates_for_content_at_23()
    {
        var planner = new LivelinessPlanner(new FixedRandom(0), new FixedTimeProvider(new DateTimeOffset(2026, 1, 1, 23, 0, 0, TimeSpan.Zero)));
        var action = planner.NextIdleAction(Context(ActivityMode.Normal, PetMood.Content));
        Assert.Contains(action.Animation, new[] { AnimationState.Waiting, AnimationState.Idle });
        Assert.Equal(PetMood.Sleepy, action.Mood);
    }

    [Fact]
    public void Explicit_non_content_mood_remains_authoritative_over_clock()
    {
        var planner = new LivelinessPlanner(new FixedRandom(0), new FixedTimeProvider(new DateTimeOffset(2026, 1, 1, 23, 0, 0, TimeSpan.Zero)));
        var action = planner.NextIdleAction(Context(ActivityMode.Normal, PetMood.Energetic));
        Assert.Equal(AnimationState.Waiting, action.Animation);
        Assert.Equal(PetMood.Energetic, action.Mood);
    }

    [Theory]
    [InlineData(InteractionKind.Click, PetMood.Curious)]
    [InlineData(InteractionKind.DoubleClick, PetMood.Energetic)]
    [InlineData(InteractionKind.DragEnded, PetMood.Content)]
    public void Interaction_updates_mood_and_resets_ignored_count(InteractionKind kind, PetMood mood)
    {
        var context = Context(ActivityMode.Normal) with { ConsecutiveIgnoredActions = 3 };
        var result = new LivelinessPlanner(new FixedRandom(0)).RecordInteraction(context, kind);
        Assert.Equal(mood, result.Mood);
        Assert.Equal(0, result.ConsecutiveIgnoredActions);
    }

    [Fact]
    public void Four_ignored_actions_make_pet_bored()
    {
        var planner = new LivelinessPlanner(new FixedRandom(0));
        var context = Context(ActivityMode.Normal);
        for (var i = 0; i < 4; i++) context = planner.RecordIgnoredAction(context);
        Assert.Equal(PetMood.Bored, context.Mood);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void Automatic_action_is_blocked_by_visibility_flags(bool fullscreen, bool paused, bool hidden)
    {
        var planner = new LivelinessPlanner(new FixedRandom(0));
        var context = Context(ActivityMode.Normal) with { IsFullscreen = fullscreen, IsPaused = paused, IsHidden = hidden };
        Assert.Null(planner.TryNextAutomaticAction(context));
    }

    private static LivelinessContext Context(ActivityMode mode, PetMood mood = PetMood.Content) =>
        new(mode, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(-5), 0, mood, false, false, false);

    private sealed class FixedRandom(int value) : IRandomSource
    {
        public int Next(int maximumExclusive) => Math.Min(value, maximumExclusive - 1);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
