namespace ChisakiPet.App.Animation;

public sealed record AnimationFrame(
    int Width,
    int Height,
    int Stride,
    ReadOnlyMemory<byte> BgraPixels,
    ReadOnlyMemory<byte> AlphaMask);
