using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class AtomicJsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"chisaki-tests-{Guid.NewGuid():N}");

    [Fact]
    public async Task MissingFileReturnsDefaults()
    {
        var settings = await new AtomicJsonSettingsStore(_directory).LoadAsync();

        Assert.Equal(AppSettings.Default, settings);
    }

    [Fact]
    public async Task SavedSettingsRoundTripWithoutMutation()
    {
        var store = new AtomicJsonSettingsStore(_directory);
        var expected = AppSettings.Default with { Left = 42, Top = 84, Scale = 1.25, StartWithWindows = true };

        await store.SaveAsync(expected);
        var actual = await store.LoadAsync();

        Assert.Equal(expected, actual);
        Assert.False(File.Exists(Path.Combine(_directory, "settings.json.tmp")));
    }

    [Fact]
    public async Task CorruptJsonIsQuarantinedAndDefaultsReturned()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), "not-json");

        var actual = await new AtomicJsonSettingsStore(_directory).LoadAsync();

        Assert.Equal(AppSettings.Default, actual);
        Assert.Single(Directory.GetFiles(_directory, "settings.corrupt-*.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
