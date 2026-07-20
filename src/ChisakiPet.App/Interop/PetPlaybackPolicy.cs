using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Interop;

public static class PetPlaybackPolicy
{
    public static bool ShouldLoop(AnimationState animation, bool controllerLoop) =>
        controllerLoop || animation == AnimationState.Idle;
}
