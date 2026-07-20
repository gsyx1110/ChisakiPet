using ChisakiPet.App.Desktop;

namespace ChisakiPet.Tests.Desktop;

public sealed class PetMotionTests
{
    [Fact]
    public void IntegratesVelocityAndPinsToBottom()
    {
        var actual = PetMotion.Advance(100, 0, 72, TimeSpan.FromSeconds(.5), new MonitorWorkArea("D", 0, 0, 500, 400, true), 100, 120);
        Assert.Equal(136, actual.Left);
        Assert.Equal(280, actual.Top);
        Assert.False(actual.HitEdge);
    }

    [Fact]
    public void ClampsAtHorizontalEdge()
    {
        var actual = PetMotion.Advance(390, 0, 72, TimeSpan.FromSeconds(1), new MonitorWorkArea("D", 0, 0, 500, 400, true), 100, 120);
        Assert.Equal(400, actual.Left);
        Assert.True(actual.HitEdge);
    }
}
