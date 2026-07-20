using ChisakiPet.App.Interop;

namespace ChisakiPet.Tests.Interop;

public sealed class PerPixelHitTesterTests
{
    private readonly PerPixelHitTester _hitTester = new();

    [Theory]
    [InlineData(32)]
    [InlineData(255)]
    public void Opaque_pixels_are_interactive(byte alpha)
    {
        var mask = new byte[] { 0, alpha, 0, 0 };

        Assert.True(_hitTester.IsInteractive(mask, 2, 2, 1.25, 0.25, 1, false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void Transparent_pixels_are_not_interactive(byte alpha)
    {
        var mask = new byte[] { 0, alpha, 0, 0 };

        Assert.False(_hitTester.IsInteractive(mask, 2, 2, 1.25, 0.25, 1, false));
    }

    [Theory]
    [InlineData(-0.01, 0)]
    [InlineData(0, -0.01)]
    [InlineData(2, 0)]
    [InlineData(0, 2)]
    public void Coordinates_outside_the_scaled_frame_are_not_interactive(double x, double y)
    {
        Assert.False(_hitTester.IsInteractive([255, 255, 255, 255], 2, 2, x, y, 1, false));
    }

    [Fact]
    public void Scale_maps_device_independent_coordinates_to_frame_pixels()
    {
        var mask = new byte[]
        {
            0, 0,
            0, 255
        };

        Assert.True(_hitTester.IsInteractive(mask, 2, 2, 2.5, 2.5, 2, false));
        Assert.False(_hitTester.IsInteractive(mask, 2, 2, 1.5, 1.5, 2, false));
    }

    [Theory]
    [InlineData(-100, -100)]
    [InlineData(1000, 1000)]
    public void Dragging_expands_capture_to_the_whole_window(double x, double y)
    {
        Assert.True(_hitTester.IsInteractive([], 0, 0, x, y, 1, true));
    }
}
