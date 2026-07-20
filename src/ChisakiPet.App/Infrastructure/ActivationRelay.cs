namespace ChisakiPet.App.Infrastructure;

public sealed class ActivationRelay
{
    private readonly object _gate = new();
    private Action? _activate;
    private bool _pending;

    public void Signal()
    {
        Action? activate;
        lock (_gate) { activate = _activate; if (activate is null) _pending = true; }
        activate?.Invoke();
    }

    public void Attach(Action activate)
    {
        bool pending;
        lock (_gate) { _activate = activate; pending = _pending; _pending = false; }
        if (pending) activate();
    }
}
