using ChisakiPet.App.Desktop;

namespace ChisakiPet.Tests.Desktop;

public sealed class MonitorDpiMapperTests
{
    [Theory]
    [InlineData(100, 96, 100)]
    [InlineData(150, 144, 100)]
    [InlineData(200, 192, 100)]
    public void ConvertsEachMonitorPhysicalPixelsToDip(int pixels, uint dpi, double expected) =>
        Assert.Equal(expected, MonitorDpiMapper.ToDip(pixels, dpi));

    [Fact]
    public void MixedDpiPhysicalTopologyDoesNotScaleOrigins()
    {
        var left = PhysicalMonitorMapper.Create("L", 0, 0, 1920, 1080, true, 1);
        var right = PhysicalMonitorMapper.Create("R", 1920, 0, 3840, 2160, false, 2);
        var negative = PhysicalMonitorMapper.Create("N", -2560, 0, 2560, 1440, false, 1.5);
        Assert.Equal(left.Left + left.Width, right.Left);
        Assert.Equal(-2560, negative.Left);
        Assert.Equal(0, negative.Left + negative.Width);
    }
}
