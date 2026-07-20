using ChisakiPet.App.Desktop;

namespace ChisakiPet.Tests.Desktop;

public sealed class FullscreenDetectorTests
{
    private static readonly WindowRect Monitor = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(0, 0, 1920, 1080)]
    [InlineData(1, 1, 1919, 1079)]
    [InlineData(-1, -1, 1921, 1081)]
    public void MonitorFillingWindowIsFullscreen(int left, int top, int right, int bottom)
    {
        var api = new FakeApi(new ForegroundWindowSnapshot(
            true, false, "game.exe", new WindowRect(left, top, right, bottom), Monitor));

        Assert.True(new FullscreenDetector(api).IsForegroundFullscreen());
    }

    [Theory]
    [InlineData(false, false, "game.exe", 0, 0, 1920, 1080)]
    [InlineData(true, true, "game.exe", 0, 0, 1920, 1080)]
    [InlineData(true, false, "explorer.exe", 0, 0, 1920, 1080)]
    [InlineData(true, false, "game.exe", 100, 100, 1000, 800)]
    [InlineData(true, false, "game.exe", 2, 0, 1920, 1080)]
    public void NonFullscreenWindowsReturnFalse(
        bool visible, bool minimized, string process, int left, int top, int right, int bottom)
    {
        var api = new FakeApi(new ForegroundWindowSnapshot(
            visible, minimized, process, new WindowRect(left, top, right, bottom), Monitor));

        Assert.False(new FullscreenDetector(api).IsForegroundFullscreen());
    }

    private sealed class FakeApi(ForegroundWindowSnapshot snapshot) : IForegroundWindowApi
    {
        public ForegroundWindowSnapshot? GetForegroundWindow() => snapshot;
    }

    [Fact]
    public void ApiFailureDegradesToNotFullscreen()
    {
        Assert.False(new FullscreenDetector(new ThrowingApi()).IsForegroundFullscreen());
    }

    private sealed class ThrowingApi : IForegroundWindowApi
    {
        public ForegroundWindowSnapshot? GetForegroundWindow() => throw new InvalidOperationException("gone");
    }
}
