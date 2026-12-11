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
    private bool _isDevicesTabSelected = true;

    [ObservableProperty]
    private bool _isSettingsTabSelected;

    [ObservableProperty]
    private string _currentDefaultDeviceName = string.Empty;

    [ObservableProperty]
    private bool _areHotkeysDisabled;

    [ObservableProperty]
    private string _hotkeyStatusLabel = string.Empty;

    public MainWindowViewModel(SwitchioCoordinator coordinator, LocalizationService loc, Dispatcher dispatcher)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;

        Devices = new DevicesViewModel(coordinator, loc, dispatcher);
        Settings = new SettingsViewModel(coordinator, loc, dispatcher);

        _coordinator.DevicesChanged += OnCoordinatorUpdated;
        _coordinator.SettingsChanged += OnCoordinatorUpdated;
        _loc.LanguageChanged += OnCoordinatorUpdated;

        RefreshStatusIndicators();
    }

    public DevicesViewModel Devices { get; }

    public SettingsViewModel Settings { get; }

    partial void OnSelectedNavIndexChanged(int value)
    {
        IsDevicesTabSelected = value == 0;
        IsSettingsTabSelected = value == 1;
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
        Devices.Dispose();
        Settings.Dispose();
    }

    private void RefreshStatusIndicators()
    {
        AudioDeviceInfo? current = _coordinator.GetCurrentDefaultPlaybackDevice();
        CurrentDefaultDeviceName = current?.Name ?? _loc["Nav.NoneActive"];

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
