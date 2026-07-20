namespace ChisakiPet.App.Interop;

public static class DragCoordinateMapper
{
    public static DipDelta ToDipDelta(
        double deviceDeltaX,
        double deviceDeltaY,
        double dpiScaleX,
        double dpiScaleY)
    {
        if (!double.IsFinite(deviceDeltaX) ||
            !double.IsFinite(deviceDeltaY) ||
            !double.IsFinite(dpiScaleX) ||
            !double.IsFinite(dpiScaleY) ||
            dpiScaleX <= 0 ||
            dpiScaleY <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dpiScaleX), "DPI scales and deltas must be finite, and scales must be positive.");
        }

        return new DipDelta(deviceDeltaX / dpiScaleX, deviceDeltaY / dpiScaleY);
    }
}

public readonly record struct DipDelta(double X, double Y);
