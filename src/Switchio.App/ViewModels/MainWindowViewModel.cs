using System;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;

namespace Switchio.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly SwitchioCoordinator _coordinator;
    private readonly LocalizationService _loc;
    private readonly Dispatcher _dispatcher;

    [ObservableProperty]
    private int _selectedNavIndex;

    [ObservableProperty]
    private bool _isPlaybackTabSelected = true;

    [ObservableProperty]
    private bool _isCaptureTabSelected;

    [ObservableProperty]
    private bool _isSettingsTabSelected;

    [ObservableProperty]
    private string _currentDefaultOutputName = string.Empty;

    [ObservableProperty]
    private string _currentDefaultInputName = string.Empty;

    [ObservableProperty]
    private bool _areHotkeysDisabled;

    [ObservableProperty]
    private string _hotkeyStatusLabel = string.Empty;

    public MainWindowViewModel(SwitchioCoordinator coordinator, LocalizationService loc, Dispatcher dispatcher)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;

        PlaybackDevices = new DevicesViewModel(coordinator, loc, dispatcher, AudioDeviceFlow.Playback);
        CaptureDevices = new DevicesViewModel(coordinator, loc, dispatcher, AudioDeviceFlow.Capture);
        Settings = new SettingsViewModel(coordinator, loc, dispatcher);

        _coordinator.DevicesChanged += OnCoordinatorUpdated;
        _coordinator.SettingsChanged += OnCoordinatorUpdated;
        _loc.LanguageChanged += OnCoordinatorUpdated;

        RefreshStatusIndicators();
    }

    public DevicesViewModel PlaybackDevices { get; }

    public DevicesViewModel CaptureDevices { get; }

    public SettingsViewModel Settings { get; }

    partial void OnSelectedNavIndexChanged(int value)
    {
        IsPlaybackTabSelected = value == 0;
        IsCaptureTabSelected = value == 1;
        IsSettingsTabSelected = value == 2;
    }

    public void SelectTab(int index)
    {
        SelectedNavIndex = index;
    }

    public void Dispose()
    {
        _coordinator.DevicesChanged -= OnCoordinatorUpdated;
        _coordinator.SettingsChanged -= OnCoordinatorUpdated;
        _loc.LanguageChanged -= OnCoordinatorUpdated;
        PlaybackDevices.Dispose();
        CaptureDevices.Dispose();
        Settings.Dispose();
    }

    private void RefreshStatusIndicators()
    {
        AudioDeviceInfo? currentOutput = _coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Playback);
        CurrentDefaultOutputName = currentOutput?.Name ?? _loc["Nav.NoneActive"];

        AudioDeviceInfo? currentInput = _coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Capture);
        CurrentDefaultInputName = currentInput?.Name ?? _loc["Nav.NoneActive"];

        AreHotkeysDisabled = _coordinator.Settings.DisableHotkeys;
        HotkeyStatusLabel = AreHotkeysDisabled
            ? _loc["Nav.HotkeysPaused"]
            : _loc["Nav.HotkeysActive"];
    }

    private void OnCoordinatorUpdated(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(RefreshStatusIndicators);
    }
}
