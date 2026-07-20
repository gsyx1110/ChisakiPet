using ChisakiPet.App.Animation;
using ChisakiPet.App.Behavior;

namespace ChisakiPet.Tests.Behavior;

public sealed class MotionAnimationSynchronizerTests
{
    [Theory]
    [InlineData(-0.02, AnimationState.RunningLeft)]
    [InlineData(0.02, AnimationState.RunningRight)]
    public void MovingVelocityRequiresMatchingRunningAnimation(
        double velocity,
        AnimationState expected)
    {
        var actual = MotionAnimationSynchronizer.GetRequiredState(velocity, AnimationState.Idle);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ZeroVelocityPreservesCurrentNonRunningAnimation()
    {
        var actual = MotionAnimationSynchronizer.GetRequiredState(0, AnimationState.Waving);

        Assert.Equal(AnimationState.Waving, actual);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(0.01)]
    public void VelocityAtMovementThresholdPreservesCurrentAnimation(double velocity)
    {
        var actual = MotionAnimationSynchronizer.GetRequiredState(velocity, AnimationState.Waiting);

        Assert.Equal(AnimationState.Waiting, actual);
    }
}
