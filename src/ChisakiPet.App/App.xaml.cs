using System.Configuration;
using System.Data;
using System.Windows;
using ChisakiPet.App.Desktop;
using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Behavior;
using ChisakiPet.App.Animation;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;

namespace ChisakiPet.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private Infrastructure.SingleInstanceCoordinator? _singleInstance;
    private Infrastructure.TrayController? _tray;
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            CrashLog.Write(args.Exception, "WPF dispatcher");
            args.Handled = false;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
                CrashLog.Write(exception, "AppDomain");
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            CrashLog.Write(args.Exception, "Unobserved task");
            args.SetObserved();
        };
        try
        {
            var store = new AtomicJsonSettingsStore(AppPaths.SettingsDirectory);
            var monitorService = new MonitorService();
            var startupService = new StartupService(new RegistryStartupRegistry(),
                Environment.ProcessPath ?? typeof(App).Assembly.Location);
            var loaded = PetSettingsCoordinator.SyncStartup(await store.LoadAsync(), startupService.IsEnabled());
            var monitors = monitorService.GetMonitors();
            var device = loaded.Left is { } savedLeft && loaded.Top is { } savedTop
                ? monitorService.GetMonitorAt(savedLeft, savedTop) : loaded.MonitorDeviceName;
            loaded = loaded with { MonitorDeviceName = device };
            var selected = monitors.FirstOrDefault(m => m.DeviceName == device) ?? monitors.First(m => m.IsPrimary);
            var settings = new DesktopBoundsService().Clamp(loaded, monitors,
                192 * loaded.Scale * selected.DpiScale, 208 * loaded.Scale * selected.DpiScale);
            var services = new ServiceCollection();
            services.AddSingleton(settings);
            services.AddSingleton(store);
            services.AddSingleton<SettingsSaveQueue>();
            services.AddSingleton<IMonitorService>(monitorService);
            services.AddSingleton(startupService);
            services.AddSingleton<AtlasDecoder>();
            services.AddSingleton<CodexHatchPetImporter>();
            services.AddSingleton<DeepSeekApiKeyStore>();
            services.AddSingleton<OllamaChatClient>();
            services.AddSingleton<ConversationMemoryStore>();
            services.AddSingleton<DeepSeekChatClient>();
            services.AddSingleton<ConversationMemoryCompactor>();
            services.AddSingleton<IForegroundWindowApi, Win32ForegroundWindowApi>();
            services.AddSingleton<FullscreenDetector>();
            services.AddSingleton<IRandomSource, AppRandomSource>();
            services.AddSingleton<BehaviorController>();
            services.AddSingleton<Action<string>>(_ => message => System.Windows.MessageBox.Show(
                message, "Chisaki Pet", MessageBoxButton.OK, MessageBoxImage.Warning));
            services.AddSingleton<PetExitCoordinator>(provider => new PetExitCoordinator(
                async settings =>
                {
                    var queue = provider.GetRequiredService<SettingsSaveQueue>();
                    await queue.Enqueue(settings);
                    await queue.FlushAsync();
                },
                provider.GetRequiredService<Action<string>>(),
                Shutdown));
            services.AddSingleton<PetWindow>();
            services.AddSingleton<SingleInstanceCoordinator>();
            services.AddSingleton<ActivationRelay>();
            services.AddSingleton<TrayController>(provider =>
            {
                var pet = provider.GetRequiredService<PetWindow>();
                return new TrayController(pet.ExecuteCommand, pet.IsCommandChecked,
                    () => pet.UiLanguage, () => pet.PetName);
            });
            _services = services.BuildServiceProvider();
            _singleInstance = _services.GetRequiredService<SingleInstanceCoordinator>();
            if (_singleInstance.Role == SingleInstanceRole.Secondary)
            {
                try { await _singleInstance.NotifyPrimaryAsync(); Shutdown(); }
                catch (IOException exception) { Debug.WriteLine(exception); Shutdown(2); }
                catch (TimeoutException exception) { Debug.WriteLine(exception); Shutdown(2); }
                return;
            }
            var relay = _services.GetRequiredService<ActivationRelay>();
            _singleInstance.Listen(() => Dispatcher.BeginInvoke(relay.Signal));
            var window = _services.GetRequiredService<PetWindow>();
            MainWindow = window;
            _tray = _services.GetRequiredService<TrayController>();
            relay.Attach(window.ActivateFromSecondInstance);
            window.Show();
        }
        catch (FileNotFoundException exception)
        {
            System.Windows.MessageBox.Show($"Chisaki could not load her animation atlas.\n\n{exception.Message}",
                "Chisaki Pet", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
        catch (Exception exception)
        {
            System.Windows.MessageBox.Show($"Chisaki could not initialize.\n\n{exception.Message}",
                "Chisaki Pet", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _services?.GetService<SettingsSaveQueue>()?.FlushAsync().GetAwaiter().GetResult(); }
        catch (Exception exception) { Debug.WriteLine($"Settings flush failed during shutdown: {exception}"); }
        try
        {
            _services?.Dispose();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Service disposal failed during shutdown: {exception}");
        }
        base.OnExit(e);
    }
}

public sealed class AppRandomSource : Behavior.IRandomSource
{
    public int Next(int maxExclusive) => Random.Shared.Next(maxExclusive);
}

