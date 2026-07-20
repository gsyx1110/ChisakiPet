using ChisakiPet.App.Interop;

namespace ChisakiPet.Tests.Interop;

public sealed class DragCoordinateMapperTests
{
    [Theory]
    [InlineData(1.00, 100, 80, 100, 80)]
    [InlineData(1.25, 125, 100, 100, 80)]
    [InlineData(1.50, 150, 120, 100, 80)]
    [InlineData(2.00, 200, 160, 100, 80)]
    public void Converts_device_pixel_delta_to_wpf_dip(
        double dpiScale,
        double deviceX,
        double deviceY,
        double expectedX,
        double expectedY)
    {
        var actual = DragCoordinateMapper.ToDipDelta(deviceX, deviceY, dpiScale, dpiScale);

        Assert.Equal(expectedX, actual.X, precision: 8);
        Assert.Equal(expectedY, actual.Y, precision: 8);
    }

    [Fact]
    public void Preserves_negative_delta_across_monitors()
    {
        var actual = DragCoordinateMapper.ToDipDelta(-250, -125, 1.25, 1.25);

        Assert.Equal(-200, actual.X, precision: 8);
        Assert.Equal(-100, actual.Y, precision: 8);
    }

    [Theory]
    [InlineData(1.25)]
    [InlineData(1.50)]
    [InlineData(2.00)]
    public void Higher_dpi_never_amplifies_device_delta(double dpiScale)
    {
        var actual = DragCoordinateMapper.ToDipDelta(100, -100, dpiScale, dpiScale);

        Assert.InRange(actual.X, 0, 100);
        Assert.InRange(actual.Y, -100, 0);
    }
}
