namespace ChisakiPet.App.Behavior;

public static class AutomaticActionScheduler
{
    public static BehaviorEvent? Choose(int choice, bool enabled, bool paused, bool fullscreen)
    {
        if (!enabled || paused || fullscreen) return null;
        return choice switch
        {
            0 => new BehaviorEvent.WalkRequested(-1),
            1 => new BehaviorEvent.WalkRequested(1),
            _ => new BehaviorEvent.AmbientRequested()
        };
    }
}
