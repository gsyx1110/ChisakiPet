using ChisakiPet.App.Desktop;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Desktop;

public sealed class DesktopBoundsServiceTests
{
    private static readonly MonitorWorkArea Primary = new("DISPLAY1", 0, 0, 1920, 1040, true);

    [Fact]
    public void ClampsPositionToVisibleWorkingArea()
    {
        var settings = AppSettings.Default with { Left = 1900, Top = 1030, MonitorDeviceName = "DISPLAY1" };

        var actual = new DesktopBoundsService().Clamp(settings, [Primary], 192, 208);

        Assert.Equal(1728, actual.Left);
        Assert.Equal(832, actual.Top);
        Assert.Equal(settings.Scale, actual.Scale);
    }

    [Fact]
    public void MissingMonitorFallsBackToPrimaryLowerRight()
    {
        var settings = AppSettings.Default with { Left = 4000, Top = 2000, MonitorDeviceName = "REMOVED" };

        var actual = new DesktopBoundsService().Clamp(settings, [Primary], 192, 208);

        Assert.Equal("DISPLAY1", actual.MonitorDeviceName);
        Assert.Equal(1704, actual.Left);
        Assert.Equal(808, actual.Top);
    }

    [Fact]
    public void UsesScaledPetDimensions()
    {
        var settings = AppSettings.Default with { Left = 1800, Top = 900, Scale = 1.5, MonitorDeviceName = "DISPLAY1" };

        var actual = new DesktopBoundsService().Clamp(settings, [Primary], 192 * settings.Scale, 208 * settings.Scale);

        Assert.Equal(1632, actual.Left);
        Assert.Equal(728, actual.Top);
    }
}
