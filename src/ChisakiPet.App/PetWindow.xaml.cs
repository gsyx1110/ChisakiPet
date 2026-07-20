using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using ChisakiPet.App.Animation;
using ChisakiPet.App.Behavior;
using ChisakiPet.App.Interop;
using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Desktop;
using ChisakiPet.App.Models;
using Application = System.Windows.Application;
using ContextMenu = System.Windows.Controls.ContextMenu;
using MenuItem = System.Windows.Controls.MenuItem;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using Separator = System.Windows.Controls.Separator;

namespace ChisakiPet.App;

public partial class PetWindow : Window
{
    private readonly PerPixelHitTester _hitTester = new();
    private readonly BehaviorController _behaviorController;
    private readonly AnimationPlayer _animationPlayer;
    private readonly DispatcherTimer _animationTimer;
    private AnimationFrame _currentFrame;
    private HwndSource? _hwndSource;
    private Point _lastDragScreen;
    private double _dragDistanceX;
    private double _dragDistanceY;
    private bool _dragging;
    private int _clickCount;
    private DateTimeOffset _lastTick;
    private readonly StartupService _startupService;
    private readonly FullscreenDetector _fullscreenDetector;
    private bool _automaticActions = true;
    private bool _isFullscreen;
    private DateTimeOffset _nextFullscreenCheck;
    private DateTimeOffset? _nextAutomaticAction;
    private AppSettings _settings;
    private readonly IMonitorService _monitorService;
    private readonly Action<string> _reportError;
    private readonly SettingsSaveQueue _saveQueue;
    private readonly PetExitCoordinator _exitCoordinator;
    private double _horizontalVelocity;
    private readonly IRandomSource _automaticRandom;
    private readonly CodexHatchPetImporter _codexImporter;
    private readonly AtlasDecoder _atlasDecoder;
    private readonly LivelinessPlanner _livelinessPlanner;
    private LivelinessContext _livelinessContext;

    public PetWindow(AppSettings settings, IMonitorService monitorService,
        Action<string> reportError, IRandomSource automaticRandom,
        BehaviorController behaviorController, StartupService startupService, FullscreenDetector fullscreenDetector,
        SettingsSaveQueue saveQueue, PetExitCoordinator exitCoordinator,
        CodexHatchPetImporter codexImporter, AtlasDecoder atlasDecoder)
    {
        _settings = settings;
        _monitorService = monitorService;
        _reportError = reportError;
        _automaticRandom = automaticRandom;
        _behaviorController = behaviorController;
        _startupService = startupService;
        _fullscreenDetector = fullscreenDetector;
        _saveQueue = saveQueue;
        _exitCoordinator = exitCoordinator;
        _codexImporter = codexImporter;
        _atlasDecoder = atlasDecoder;
        _livelinessPlanner = new LivelinessPlanner(automaticRandom);
        _livelinessContext = new LivelinessContext(ActivityMode.Normal, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 0, PetMood.Content, false, settings.Paused, false);
        InitializeComponent();
        Left = settings.Left ?? Left;
        Top = settings.Top ?? Top;
        Width = 192 * settings.Scale;
        Height = 208 * settings.Scale;
        Topmost = settings.AlwaysOnTop;
        _automaticActions = settings.AutomaticWalking;

        var animations = LoadAnimations();
        _animationPlayer = new AnimationPlayer(animations);
        _currentFrame = _animationPlayer.CurrentFrame;
        _animationPlayer.FrameChanged += OnFrameChanged;
        _animationPlayer.Completed += OnAnimationCompleted;

        _animationTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _animationTimer.Tick += OnAnimationTick;

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        Closed += OnClosed;
        PreviewMouseLeftButtonDown += OnLeftButtonDown;
        PreviewMouseMove += OnMouseMove;
        PreviewMouseLeftButtonUp += OnLeftButtonUp;
        PreviewMouseRightButtonUp += OnRightButtonUp;
    }

    private IReadOnlyDictionary<AnimationState, IReadOnlyList<AnimationFrame>> LoadAnimations()
    {
        if (_codexImporter.ExistingImportedAtlasPath is { } importedPath)
        {
            using var external = File.OpenRead(importedPath);
            return _atlasDecoder.Decode(external);
        }

        var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/spritesheet.webp"));
        if (resource is null)
        {
            throw new FileNotFoundException("The packaged Chisaki animation atlas was not found.");
        }

        using (resource.Stream)
        {
            return _atlasDecoder.Decode(resource.Stream);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowFrame(_currentFrame);
        ApplyDecision(_behaviorController.Handle(new BehaviorEvent.FullscreenChanged(false)));
        if (_settings.Paused)
        {
            ApplyDecision(_behaviorController.Handle(new BehaviorEvent.PauseChanged(true)));
        }
        _lastTick = DateTimeOffset.UtcNow;
        _animationTimer.Start();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            _hwndSource = source;
            source.AddHook(WindowProc);
            if (_settings.Left is { } left && _settings.Top is { } top)
                SetWindowPos(source.Handle, IntPtr.Zero, (int)Math.Round(left), (int)Math.Round(top), 0, 0, 0x0001 | 0x0004);
        }
    }

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != NativeMethods.WmNcHitTest)
        {
            return IntPtr.Zero;
        }

        var packed = unchecked((long)lParam);
        var screenPoint = new Point((short)(packed & 0xffff), (short)((packed >> 16) & 0xffff));
        var clientPoint = PointFromScreen(screenPoint);
        var scale = _currentFrame.Width == 0 ? 1 : ActualWidth / _currentFrame.Width;
        var interactive = _hitTester.IsInteractive(
            _currentFrame.AlphaMask.Span,
            _currentFrame.Width,
            _currentFrame.Height,
            clientPoint.X,
            clientPoint.Y,
            scale,
            _dragging);

        handled = true;
        return interactive ? new IntPtr(NativeMethods.HtClient) : new IntPtr(NativeMethods.HtTransparent);
    }

    private void OnLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _clickCount = e.ClickCount;
        _lastDragScreen = PointToScreen(e.GetPosition(this));
        _dragDistanceX = 0;
        _dragDistanceY = 0;
        CaptureMouse();
        ApplyDecision(_behaviorController.Handle(new BehaviorEvent.DragStarted()));
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var currentScreen = PointToScreen(e.GetPosition(this));
        var deviceDeltaX = currentScreen.X - _lastDragScreen.X;
        var deviceDeltaY = currentScreen.Y - _lastDragScreen.Y;
        var transform = _hwndSource?.CompositionTarget.TransformFromDevice ?? Matrix.Identity;
        var dpiScaleX = transform.M11 == 0 ? 1 : 1 / transform.M11;
        var dpiScaleY = transform.M22 == 0 ? 1 : 1 / transform.M22;
        var dipDelta = DragCoordinateMapper.ToDipDelta(deviceDeltaX, deviceDeltaY, dpiScaleX, dpiScaleY);

        Left += dipDelta.X;
        Top += dipDelta.Y;
        _dragDistanceX += Math.Abs(dipDelta.X);
        _dragDistanceY += Math.Abs(dipDelta.Y);
        _lastDragScreen = currentScreen;
    }

    private void OnLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        var moved = _dragDistanceX >= SystemParameters.MinimumHorizontalDragDistance ||
                    _dragDistanceY >= SystemParameters.MinimumVerticalDragDistance;
        _dragging = false;
        ReleaseMouseCapture();
        ApplyDecision(_behaviorController.Handle(new BehaviorEvent.DragEnded()));
        if (moved) _livelinessContext = _livelinessPlanner.RecordInteraction(_livelinessContext, InteractionKind.DragEnded);

        if (!moved)
        {
            ApplyDecision(_behaviorController.Handle(
                _clickCount >= 2 ? new BehaviorEvent.DoubleClicked() : new BehaviorEvent.Clicked()));
            _livelinessContext = _livelinessPlanner.RecordInteraction(_livelinessContext,
                _clickCount >= 2 ? InteractionKind.DoubleClick : InteractionKind.Click);
        }
        else
        {
            var physical = PointToScreen(new Point(0, 0));
            _settings = PetSettingsCoordinator.WithPosition(_settings, physical.X, physical.Y,
                _monitorService.GetMonitorAt(physical.X, physical.Y));
            SaveSettings();
        }

        e.Handled = true;
    }

    private void OnRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var menu = new ContextMenu();
        var sizeMenu = new MenuItem { Header = "Size" };
        foreach (var command in PetCommandCatalog.Commands)
        {
            var item = new MenuItem { Header = GetCommandLabel(command), Tag = command,
                IsCheckable = command is PetCommand.AutomaticWalking or PetCommand.AlwaysOnTop or PetCommand.Startup or
                    PetCommand.PauseResume or PetCommand.HideWake || TrayController.IsSize(command),
                IsChecked = IsCommandChecked(command) };
            item.Click += (_, _) => ExecuteCommand((PetCommand)item.Tag);
            if (TrayController.IsSize(command)) sizeMenu.Items.Add(item); else menu.Items.Add(item);
        }
        menu.Items.Insert(3, sizeMenu);
        menu.Opened += (_, _) =>
            ApplyDecision(_behaviorController.Handle(new BehaviorEvent.MenuChanged(true)));
        menu.Closed += (_, _) =>
            ApplyDecision(_behaviorController.Handle(new BehaviorEvent.MenuChanged(false)));
        menu.PlacementTarget = PetImage;
        menu.IsOpen = true;
        e.Handled = true;
    }

    public bool IsCommandChecked(PetCommand command) => command switch
    {
        PetCommand.AutomaticWalking => _settings.AutomaticWalking,
        PetCommand.AlwaysOnTop => _settings.AlwaysOnTop,
        PetCommand.Startup => _settings.StartWithWindows,
        PetCommand.PauseResume => _settings.Paused,
        PetCommand.HideWake => !IsVisible,
        PetCommand.Size75 => Math.Abs(_settings.Scale - .75) < .01,
        PetCommand.Size100 => Math.Abs(_settings.Scale - 1.0) < .01,
        PetCommand.Size125 => Math.Abs(_settings.Scale - 1.25) < .01,
        PetCommand.Size150 => Math.Abs(_settings.Scale - 1.5) < .01,
        _ => false
    };

    private string GetCommandLabel(PetCommand command) => command switch
    {
        PetCommand.PauseResume => _settings.Paused ? "Resume" : "Pause",
        PetCommand.HideWake => IsVisible ? "Hide" : "Wake",
        _ => TrayController.GetLabel(command)
    };

    public void ExecuteCommand(PetCommand command)
    {
        var updated = command == PetCommand.Startup
            ? StartupCommandCoordinator.TrySet(_settings, !_settings.StartWithWindows,
                _startupService.SetEnabled, _reportError)
            : PetSettingsCoordinator.Apply(_settings, command);
        if (!ReferenceEquals(updated, _settings) && updated != _settings)
        {
            _settings = updated;
        }
        switch (command)
        {
            case PetCommand.Interact: ApplyDecision(_behaviorController.Handle(new BehaviorEvent.Clicked())); break;
            case PetCommand.AutomaticWalking: _automaticActions = _settings.AutomaticWalking; break;
            case PetCommand.AlwaysOnTop: Topmost = _settings.AlwaysOnTop; break;
            case PetCommand.Size75:
            case PetCommand.Size100:
            case PetCommand.Size125:
            case PetCommand.Size150:
                Width = 192 * _settings.Scale;
                Height = 208 * _settings.Scale;
                break;
            case PetCommand.Startup: break;
            case PetCommand.PauseResume:
                ApplyDecision(_behaviorController.Handle(new BehaviorEvent.PauseChanged(_settings.Paused)));
                break;
            case PetCommand.HideWake:
                var hide = IsVisible;
                ApplyDecision(_behaviorController.Handle(new BehaviorEvent.HiddenChanged(hide)));
                if (hide) Hide(); else ActivateFromSecondInstance();
                break;
            case PetCommand.ImportFromCodex: _ = ImportFromCodexAsync(); break;
            case PetCommand.Exit: _ = ExitAsync(); break;
            default: throw new ArgumentOutOfRangeException(nameof(command));
        }
        if (command is PetCommand.AutomaticWalking or PetCommand.AlwaysOnTop or PetCommand.Size75 or
            PetCommand.Size100 or PetCommand.Size125 or PetCommand.Size150 or
            PetCommand.Startup or PetCommand.PauseResume)
        {
            SaveSettings();
        }
    }

    private async Task ImportFromCodexAsync()
    {
        try
        {
            var destination = await _codexImporter.ImportDefaultAsync();
            using var stream = File.OpenRead(destination);
            _animationPlayer.ReplaceAnimations(_atlasDecoder.Decode(stream));
            _currentFrame = _animationPlayer.CurrentFrame;
            ShowFrame(_currentFrame);
            System.Windows.MessageBox.Show("Codex Hatch Pet 图集已导入并立即生效。", "Chisaki Pet",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _reportError($"无法导入 Codex Hatch Pet 图集：{exception.Message}");
        }
    }

    public void ActivateFromSecondInstance()
    {
        ApplyDecision(_behaviorController.Handle(new BehaviorEvent.HiddenChanged(false)));
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void ApplyDecision(BehaviorDecision decision)
    {
        _nextAutomaticAction = decision.NextAutomaticActionDeadline;
        _horizontalVelocity = decision.HorizontalVelocity;
        _animationPlayer.Play(
            decision.Animation,
            PetPlaybackPolicy.ShouldLoop(decision.Animation, decision.Loop));
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.UtcNow;
        if (now >= _nextFullscreenCheck)
        {
            _nextFullscreenCheck = now.AddSeconds(1);
            var fullscreen = _fullscreenDetector.IsForegroundFullscreen();
            if (fullscreen != _isFullscreen)
            {
                _isFullscreen = fullscreen;
                ApplyDecision(_behaviorController.Handle(new BehaviorEvent.FullscreenChanged(fullscreen)));
            }
        }
        if (_automaticActions && !_isFullscreen && _nextAutomaticAction is { } deadline && now >= deadline)
        {
            var action = AutomaticActionScheduler.Choose(_automaticRandom.Next(3), _settings.AutomaticWalking,
                _settings.Paused, _isFullscreen);
            if (action is not null) ApplyDecision(_behaviorController.Handle(action));
        }
        var requiredAnimation = MotionAnimationSynchronizer.GetRequiredState(
            _horizontalVelocity,
            _animationPlayer.State);
        if (requiredAnimation != _animationPlayer.State)
        {
            _animationPlayer.Play(requiredAnimation, loop: true);
        }
        _animationPlayer.Advance(now - _lastTick);
        if (Math.Abs(_horizontalVelocity) > .01 && !_isFullscreen && !_settings.Paused && _settings.AutomaticWalking)
        {
            var physical = PointToScreen(new Point(0, 0));
            var toDevice = _hwndSource?.CompositionTarget.TransformToDevice ?? Matrix.Identity;
            var physicalWidth = ActualWidth * toDevice.M11;
            var physicalHeight = ActualHeight * toDevice.M22;
            var monitor = _monitorService.GetMonitors().FirstOrDefault(m =>
                string.Equals(m.DeviceName, _monitorService.GetMonitorAt(physical.X, physical.Y), StringComparison.Ordinal));
            if (monitor is not null)
            {
                var motion = PetMotion.Advance(physical.X, physical.Y, _horizontalVelocity * toDevice.M11,
                    now - _lastTick, monitor, physicalWidth, physicalHeight);
                if (_hwndSource is not null)
                    SetWindowPos(_hwndSource.Handle, IntPtr.Zero, (int)Math.Round(motion.Left), (int)Math.Round(motion.Top), 0, 0, 0x0001 | 0x0004);
                if (motion.HitEdge)
                {
                    ApplyDecision(_behaviorController.Handle(new BehaviorEvent.WalkCompleted()));
                    PersistCurrentPosition();
                }
            }
        }
        _lastTick = now;
    }

    private void SaveSettings()
    {
        _ = _saveQueue.Enqueue(_settings).ContinueWith(task => Dispatcher.BeginInvoke(() =>
            _reportError($"Chisaki could not save settings: {task.Exception?.GetBaseException().Message}")),
            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
    }

    private void PersistCurrentPosition()
    {
        var physical = PointToScreen(new Point(0, 0));
        _settings = PetSettingsCoordinator.WithPosition(_settings, physical.X, physical.Y,
            _monitorService.GetMonitorAt(physical.X, physical.Y));
        SaveSettings();
    }

    private async Task ExitAsync()
    {
        var physical = PointToScreen(new Point(0, 0));
        _settings = PetSettingsCoordinator.WithPosition(_settings, physical.X, physical.Y,
            _monitorService.GetMonitorAt(physical.X, physical.Y));
        await _exitCoordinator.ExitAsync(_settings);
    }

    private void OnFrameChanged(object? sender, EventArgs e)
    {
        _currentFrame = _animationPlayer.CurrentFrame;
        ShowFrame(_currentFrame);
    }

    private void OnAnimationCompleted(object? sender, EventArgs e) =>
        ApplyDecision(_behaviorController.Handle(new BehaviorEvent.AnimationCompleted()));

    private void ShowFrame(AnimationFrame frame)
    {
        var bitmap = BitmapSource.Create(
            frame.Width,
            frame.Height,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            frame.BgraPixels.ToArray(),
            frame.Stride);
        bitmap.Freeze();
        PetImage.Source = bitmap;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _animationTimer.Stop();
        _animationPlayer.FrameChanged -= OnFrameChanged;
        _animationPlayer.Completed -= OnAnimationCompleted;
        _hwndSource?.RemoveHook(WindowProc);
        _hwndSource = null;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

}
