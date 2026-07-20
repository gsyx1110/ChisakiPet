using ChisakiPet.App.Infrastructure;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class ActivationRelayTests
{
    [Fact]
    public void SignalBeforeAttachIsDeliveredOnce()
    {
        var relay = new ActivationRelay(); var calls = 0;
        relay.Signal(); relay.Attach(() => calls++);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SignalAfterAttachIsDelivered()
    {
        var relay = new ActivationRelay(); var calls = 0;
        relay.Attach(() => calls++); relay.Signal();
        Assert.Equal(1, calls);
    }
}
