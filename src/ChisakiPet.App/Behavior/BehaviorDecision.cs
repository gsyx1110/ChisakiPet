using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Behavior;

public sealed record BehaviorDecision(
    BehaviorMode Mode,
    AnimationState Animation,
    double HorizontalVelocity,
    bool Loop,
    DateTimeOffset? NextAutomaticActionDeadline);
