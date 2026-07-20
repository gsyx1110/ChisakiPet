using ChisakiPet.App.Animation;
using ChisakiPet.App.Interop;

namespace ChisakiPet.Tests.Interop;

public sealed class PetPlaybackPolicyTests
{
    [Fact]
    public void Idle_always_loops_to_avoid_completion_restart_churn()
    {
        Assert.True(PetPlaybackPolicy.ShouldLoop(AnimationState.Idle, controllerLoop: false));
    }

    [Fact]
    public void One_shot_interaction_remains_one_shot()
    {
        Assert.False(PetPlaybackPolicy.ShouldLoop(AnimationState.Waiting, controllerLoop: false));
    }

    [Fact]
    public void Controller_loop_request_is_preserved()
    {
        Assert.True(PetPlaybackPolicy.ShouldLoop(AnimationState.RunningRight, controllerLoop: true));
    }
}
