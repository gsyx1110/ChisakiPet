namespace ChisakiPet.App.Interop;

public sealed class PerPixelHitTester
{
    private const byte InteractiveAlphaThreshold = 32;

    public bool IsInteractive(
        ReadOnlySpan<byte> alphaMask,
        int frameWidth,
        int frameHeight,
        double x,
        double y,
        double scale,
        bool dragging)
    {
        if (dragging)
        {
            return true;
        }

        if (frameWidth <= 0 ||
            frameHeight <= 0 ||
            !double.IsFinite(x) ||
            !double.IsFinite(y) ||
            !double.IsFinite(scale) ||
            scale <= 0)
        {
            return false;
        }

        var pixelX = (int)Math.Floor(x / scale);
        var pixelY = (int)Math.Floor(y / scale);
        if (pixelX < 0 || pixelX >= frameWidth || pixelY < 0 || pixelY >= frameHeight)
        {
            return false;
        }

        var index = ((long)pixelY * frameWidth) + pixelX;
        return index < alphaMask.Length && alphaMask[(int)index] >= InteractiveAlphaThreshold;
    }
}
