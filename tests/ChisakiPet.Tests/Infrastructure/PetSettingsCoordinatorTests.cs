using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class PetSettingsCoordinatorTests
{
    [Fact]
    public void DragSavePreservesUnrelatedSettings()
    {
        var original = new AppSettings(1, 2, "OLD", 1.5, false, false, true, true);
        var actual = PetSettingsCoordinator.WithPosition(original, 30, 40, "DISPLAY2");
        Assert.Equal(original with { Left = 30, Top = 40, MonitorDeviceName = "DISPLAY2" }, actual);
    }

    [Theory]
    [InlineData(PetCommand.AutomaticWalking)]
    [InlineData(PetCommand.AlwaysOnTop)]
    [InlineData(PetCommand.PauseResume)]
    public void ToggleCommandsReturnNewSettings(PetCommand command)
    {
        var original = AppSettings.Default;
        var actual = PetSettingsCoordinator.Apply(original, command);
        Assert.NotSame(original, actual);
        Assert.NotEqual(original, actual);
    }

    [Fact]
    public void SizeCommandsSelectExplicitScales()
    {
        Assert.Equal(.75, PetSettingsCoordinator.Apply(AppSettings.Default, PetCommand.Size75).Scale);
        Assert.Equal(1.25, PetSettingsCoordinator.Apply(AppSettings.Default, PetCommand.Size125).Scale);
        Assert.Equal(1.5, PetSettingsCoordinator.Apply(AppSettings.Default, PetCommand.Size150).Scale);
    }

    [Fact]
    public void StartupRegistryStateOverridesStaleJsonSetting()
    {
        var stale = AppSettings.Default with { StartWithWindows = false };
        Assert.True(PetSettingsCoordinator.SyncStartup(stale, true).StartWithWindows);
    }
}

public sealed class SettingsSaveQueueTests
{
    [Fact]
    public async Task FlushWaitsForQueuedSave()
    {
        AppSettings? saved = null;
        var queue = new SettingsSaveQueue(settings => { saved = settings; return Task.CompletedTask; });
        var expected = AppSettings.Default with { Left = 42 };
        _ = queue.Enqueue(expected);
        await queue.FlushAsync();
        Assert.Equal(expected, saved);
    }

    [Fact]
    public async Task FlushPropagatesSaveFailure()
    {
        var queue = new SettingsSaveQueue(_ => Task.FromException(new IOException("disk full")));
        _ = queue.Enqueue(AppSettings.Default);
        var error = await Assert.ThrowsAsync<IOException>(() => queue.FlushAsync());
        Assert.Equal("disk full", error.Message);
    }

    [Fact]
    public async Task FlushDoesNotPostSaveContinuationsToCapturedSynchronizationContext()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = SynchronizationContext.Current;
        var context = new NonPumpingContext();
        SynchronizationContext.SetSynchronizationContext(context);
        var queue = new SettingsSaveQueue(async _ => await completion.Task.ConfigureAwait(false));
        _ = queue.Enqueue(AppSettings.Default);
        var flush = queue.FlushAsync();
        SynchronizationContext.SetSynchronizationContext(original);
        try
        {
            _ = Task.Run(() => completion.SetResult());
            await flush.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal(0, context.PostCount);
        }
        finally { SynchronizationContext.SetSynchronizationContext(original); }
    }

    private sealed class NonPumpingContext : SynchronizationContext
    {
        public int PostCount { get; private set; }
        public override void Post(SendOrPostCallback d, object? state) => PostCount++;
    }
}
