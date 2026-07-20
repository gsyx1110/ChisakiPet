namespace ChisakiPet.App.Desktop;

public readonly record struct PetMotionResult(double Left, double Top, bool HitEdge);

public static class PetMotion
{
    public static PetMotionResult Advance(double left, double top, double velocity, TimeSpan elapsed,
        MonitorWorkArea area, double width, double height)
    {
        var minimum = area.Left;
        var maximum = Math.Max(minimum, area.Left + area.Width - width);
        var requested = left + velocity * elapsed.TotalSeconds;
        var clamped = Math.Clamp(requested, minimum, maximum);
        return new PetMotionResult(clamped, area.Top + area.Height - height, Math.Abs(clamped - requested) > .001);
    }
}
