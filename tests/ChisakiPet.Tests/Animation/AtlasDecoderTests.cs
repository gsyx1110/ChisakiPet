using ChisakiPet.App.Animation;
using SkiaSharp;

namespace ChisakiPet.Tests.Animation;

public sealed class AtlasDecoderTests
{
    [Fact]
    public void DecodesEveryConfiguredFrameFromValidatedAtlas()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "spritesheet.webp"));

        var animations = new AtlasDecoder().Decode(stream);

        Assert.Equal(AnimationCatalog.Rows, animations.Count);
        foreach (var state in Enum.GetValues<AnimationState>())
        {
            var frames = animations[state];
            Assert.Equal(AnimationCatalog.Count(state), frames.Count);
            Assert.All(frames, frame =>
            {
                Assert.Equal(AnimationCatalog.CellWidth, frame.Width);
                Assert.Equal(AnimationCatalog.CellHeight, frame.Height);
                Assert.Equal(frame.Width * 4, frame.Stride);
                Assert.Equal(frame.Width * frame.Height * 4, frame.BgraPixels.Length);
                Assert.Equal(frame.Width * frame.Height, frame.AlphaMask.Length);
            });
        }
    }

    [Fact]
    public void NormalizesRgbBytesForFullyTransparentPixels()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "spritesheet.webp"));
        var frame = new AtlasDecoder().Decode(stream)[AnimationState.Idle][0];
        var pixels = frame.BgraPixels.Span;
        var alpha = frame.AlphaMask.Span;

        for (var index = 0; index < alpha.Length; index++)
        {
            if (alpha[index] != 0)
            {
                continue;
            }

            var pixelOffset = index * 4;
            Assert.Equal((byte)0, pixels[pixelOffset]);
            Assert.Equal((byte)0, pixels[pixelOffset + 1]);
            Assert.Equal((byte)0, pixels[pixelOffset + 2]);
        }
    }

    [Fact]
    public void RejectsAtlasWithUnexpectedDimensions()
    {
        using var bitmap = new SKBitmap(10, 10);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream(data.ToArray());

        var error = Assert.Throws<InvalidDataException>(() => new AtlasDecoder().Decode(stream));

        Assert.Contains("1536x1872", error.Message, StringComparison.Ordinal);
    }
}
