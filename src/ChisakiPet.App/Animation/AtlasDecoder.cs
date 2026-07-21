using System.Collections.ObjectModel;
using System.IO;
using SkiaSharp;

namespace ChisakiPet.App.Animation;

public interface IAtlasDecoder
{
    void Validate(Stream stream);
}

public sealed class AtlasDecoder : IAtlasDecoder
{
    private const int ExpectedWidth = AnimationCatalog.Columns * AnimationCatalog.CellWidth;
    private const int ExpectedHeight = AnimationCatalog.Rows * AnimationCatalog.CellHeight;

    public IReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>> Decode(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
        {
            throw new ArgumentException("Atlas stream must be readable.", nameof(stream));
        }

        using var bitmap = SKBitmap.Decode(stream)
            ?? throw new InvalidDataException("The animation atlas could not be decoded.");
        if (bitmap.Width != ExpectedWidth || bitmap.Height != ExpectedHeight)
        {
            throw new InvalidDataException(
                $"Animation atlas must be {ExpectedWidth}x{ExpectedHeight}, but was {bitmap.Width}x{bitmap.Height}.");
        }

        var animations = AnimationCatalog.AtlasStates
            .ToDictionary(state => state, state => DecodeState(bitmap, state));
        return new ReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>>(animations);
    }

    public void Validate(Stream stream) { _ = Decode(stream); }

    public IReadOnlyList<AnimationFrame> DecodeStrip(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var bitmap = SKBitmap.Decode(stream)
            ?? throw new InvalidDataException("The animation strip could not be decoded.");
        if (bitmap.Height != AnimationCatalog.CellHeight ||
            bitmap.Width < AnimationCatalog.CellWidth || bitmap.Width % AnimationCatalog.CellWidth != 0)
        {
            throw new InvalidDataException("Animation strips must contain 192x208 horizontal frames.");
        }

        return Array.AsReadOnly(Enumerable.Range(0, bitmap.Width / AnimationCatalog.CellWidth)
            .Select(column => DecodeFrame(bitmap, 0, column)).ToArray());
    }

    private static IReadOnlyList<AnimationFrame> DecodeState(SKBitmap bitmap, AnimationState state)
    {
        var frames = Enumerable.Range(0, AnimationCatalog.Count(state))
            .Select(column => DecodeFrame(bitmap, AnimationCatalog.Row(state), column))
            .ToArray();
        return Array.AsReadOnly(frames);
    }

    private static AnimationFrame DecodeFrame(SKBitmap bitmap, int row, int column)
    {
        var pixelCount = AnimationCatalog.CellWidth * AnimationCatalog.CellHeight;
        var pixels = new byte[pixelCount * 4];
        var alphaMask = new byte[pixelCount];
        var startX = column * AnimationCatalog.CellWidth;
        var startY = row * AnimationCatalog.CellHeight;

        for (var y = 0; y < AnimationCatalog.CellHeight; y++)
        {
            for (var x = 0; x < AnimationCatalog.CellWidth; x++)
            {
                var color = bitmap.GetPixel(startX + x, startY + y);
                var maskIndex = (y * AnimationCatalog.CellWidth) + x;
                var pixelOffset = maskIndex * 4;
                alphaMask[maskIndex] = color.Alpha;
                if (color.Alpha == 0)
                {
                    continue;
                }

                pixels[pixelOffset] = color.Blue;
                pixels[pixelOffset + 1] = color.Green;
                pixels[pixelOffset + 2] = color.Red;
                pixels[pixelOffset + 3] = color.Alpha;
            }
        }

        return new AnimationFrame(
            AnimationCatalog.CellWidth,
            AnimationCatalog.CellHeight,
            AnimationCatalog.CellWidth * 4,
            pixels,
            alphaMask);
    }
}
