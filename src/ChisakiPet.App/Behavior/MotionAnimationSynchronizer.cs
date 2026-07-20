using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Behavior;

public static class MotionAnimationSynchronizer
{
    private const double MovementThreshold = 0.01;

    public static AnimationState GetRequiredState(double horizontalVelocity, AnimationState currentState) =>
        horizontalVelocity switch
        {
            < -MovementThreshold => AnimationState.RunningLeft,
            > MovementThreshold => AnimationState.RunningRight,
            _ => currentState
        };
}
