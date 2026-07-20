using Microsoft.Win32;

namespace ChisakiPet.App.Infrastructure;

public interface IStartupRegistry
{
    string? Read(string name);
    void Write(string name, string value);
    void Delete(string name);
}

public sealed class RegistryStartupRegistry : IStartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public string? Read(string name) { using var key = Registry.CurrentUser.OpenSubKey(RunKey); return key?.GetValue(name) as string; }
    public void Write(string name, string value) { using var key = Registry.CurrentUser.CreateSubKey(RunKey, true); key.SetValue(name, value, RegistryValueKind.String); }
    public void Delete(string name) { using var key = Registry.CurrentUser.OpenSubKey(RunKey, true); key?.DeleteValue(name, false); }
}

public sealed class StartupService
{
    public const string ValueName = "ChisakiPet";
    private readonly IStartupRegistry _registry;
    private readonly string _command;

    public StartupService(IStartupRegistry registry, string executablePath)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _registry = registry;
        _command = $"\"{executablePath}\"";
    }

    public bool IsEnabled() => string.Equals(
        _registry.Read(ValueName),
        _command,
        StringComparison.OrdinalIgnoreCase);

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            _registry.Write(ValueName, _command);
            return;
        }

        _registry.Delete(ValueName);
    }
}
