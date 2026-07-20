using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class SettingsSaveQueue : IDisposable
{
    private readonly Func<AppSettings, Task> _save;
    private readonly object _gate = new();
    private Task _tail = Task.CompletedTask;

    public SettingsSaveQueue(AtomicJsonSettingsStore store) : this(settings => store.SaveAsync(settings)) { }
    public SettingsSaveQueue(Func<AppSettings, Task> save) => _save = save;

    public Task Enqueue(AppSettings settings)
    {
        lock (_gate)
        {
            _tail = SaveAfterAsync(_tail, settings);
            return _tail;
        }
    }

    private async Task SaveAfterAsync(Task previous, AppSettings settings)
    {
        try { await previous.ConfigureAwait(false); } catch { }
        await _save(settings).ConfigureAwait(false);
    }

    public Task FlushAsync() { lock (_gate) return _tail; }
    public void Dispose() { }
}
