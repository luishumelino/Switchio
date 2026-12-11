using System;
using System.Windows;
using Switchio.App.Localization;
using Switchio.App.Services;
using Switchio.App.ViewModels;
using Switchio.App.Views;
using Switchio.Core.Localization;
using Switchio.Core.Services;
using Switchio.Windows.Services;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Switchio.App;

public partial class App : Application
{
    private SingleInstanceGuard? _singleInstanceGuard;
    private SwitchioCoordinator? _coordinator;
    private TrayIconService? _trayIconService;
    private OsdNotificationService? _osdNotificationService;
    private MainWindowViewModel? _mainViewModel;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceGuard = new SingleInstanceGuard();
        if (!_singleInstanceGuard.IsPrimaryInstance)
        {
            _singleInstanceGuard.SignalPrimaryInstance();
            _singleInstanceGuard.Dispose();
            _singleInstanceGuard = null;
            Shutdown(0);
            return;
        }

        ApplySystemTheme();

        JsonSettingsStore settingsStore = new();
        LocalizationService localizationService = new();
        Loc.Instance = localizationService;

        WindowsAudioDeviceService audioDeviceService = new();
        WindowsGlobalHotkeyService globalHotkeyService = new();
        WindowsRegistryStartupService startupService = new();

        _coordinator = new SwitchioCoordinator(
            audioDeviceService,
            globalHotkeyService,
            settingsStore,
            startupService,
            localizationService);

        _coordinator.Initialize();

        _mainViewModel = new MainWindowViewModel(_coordinator, localizationService, Dispatcher);
        _mainWindow = new MainWindow(_mainViewModel, _coordinator);

        _trayIconService = new TrayIconService(_coordinator, localizationService, Dispatcher);
        _trayIconService.OpenRequested += (_, _) => ShowMainWindow();
        _trayIconService.ExitRequested += (_, _) => ExitApplication();

        _osdNotificationService = new OsdNotificationService(_coordinator, localizationService, Dispatcher);

        _singleInstanceGuard.ActivationRequested += (_, _) => Dispatcher.BeginInvoke(ShowMainWindow);

        if (!_coordinator.Settings.StartMinimized)
        {
            ShowMainWindow();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _osdNotificationService?.Dispose();
        _trayIconService?.Dispose();
        _mainViewModel?.Dispose();
        _coordinator?.Dispose();
        _singleInstanceGuard?.Dispose();

        base.OnExit(e);
    }

    private void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
        _mainWindow.Topmost = true;
        _mainWindow.Topmost = false;
        _mainWindow.Focus();
    }

    private void ExitApplication()
    {
        _mainWindow?.AllowExitAndClose();
        Shutdown(0);
    }

    private static void ApplySystemTheme()
    {
        if (ApplicationThemeManager.IsSystemHighContrast())
        {
            ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.Mica, true);
            return;
        }

        SystemTheme systemTheme = ApplicationThemeManager.GetSystemTheme();
        ApplicationTheme target = systemTheme == SystemTheme.Light
            ? ApplicationTheme.Light
            : ApplicationTheme.Dark;

        ApplicationThemeManager.Apply(target, WindowBackdropType.Mica, true);
    }
}
