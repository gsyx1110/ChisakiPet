using ChisakiPet.App.Infrastructure;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class StartupServiceTests
{
    [Fact]
    public void EnablingWritesQuotedExecutablePath()
    {
        var registry = new FakeStartupRegistry();
        var service = new StartupService(registry, @"C:\Program Files\Chisaki\ChisakiPet.App.exe");

        service.SetEnabled(true);

        Assert.Equal("\"C:\\Program Files\\Chisaki\\ChisakiPet.App.exe\"", registry.Value);
        Assert.True(service.IsEnabled());
    }

    [Fact]
    public void DisablingDeletesOnlyApplicationValue()
    {
        var registry = new FakeStartupRegistry { Value = "existing" };
        var service = new StartupService(registry, @"C:\ChisakiPet.App.exe");

        service.SetEnabled(false);

        Assert.Null(registry.Value);
        Assert.Equal(1, registry.DeleteCalls);
    }

    private sealed class FakeStartupRegistry : IStartupRegistry
    {
        public string? Value { get; set; }
        public int DeleteCalls { get; private set; }
        public string? Read(string name) => Value;
        public void Write(string name, string value) => Value = value;
        public void Delete(string name)
        {
            DeleteCalls++;
            Value = null;
        }
    }
}
