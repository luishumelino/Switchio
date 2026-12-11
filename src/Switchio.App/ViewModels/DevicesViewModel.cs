using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Wpf.Ui.Controls;

namespace Switchio.App.ViewModels;

public sealed partial class DevicesViewModel : ObservableObject, IDisposable
{
    private readonly SwitchioCoordinator _coordinator;
    private readonly LocalizationService _loc;
    private readonly Dispatcher _dispatcher;
    private readonly AudioDeviceFlow _flow;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _areHotkeysGloballyDisabled;

    [ObservableProperty]
    private bool _hasNoDevices;

    [ObservableProperty]
    private bool _isBannerOpen;

    [ObservableProperty]
    private string _bannerTitle = string.Empty;

    [ObservableProperty]
    private string _bannerMessage = string.Empty;

    [ObservableProperty]
    private InfoBarSeverity _bannerSeverity = InfoBarSeverity.Warning;

    [ObservableProperty]
    private string _pageTitle = string.Empty;

    [ObservableProperty]
    private string _pageSubtitle = string.Empty;

    [ObservableProperty]
    private string _searchPlaceholder = string.Empty;

    [ObservableProperty]
    private string _emptyTitle = string.Empty;

    [ObservableProperty]
    private string _emptySubtitle = string.Empty;

    [ObservableProperty]
    private SymbolRegular _emptyIcon = SymbolRegular.SpeakerOff24;

    public DevicesViewModel(
        SwitchioCoordinator coordinator,
        LocalizationService loc,
        Dispatcher dispatcher,
        AudioDeviceFlow flow)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;
        _flow = flow;

        _coordinator.DevicesChanged += OnCoordinatorChanged;
        _coordinator.SettingsChanged += OnCoordinatorChanged;
        _loc.LanguageChanged += OnLanguageChanged;

        UpdateLocalizedLabels();
        ReloadDevices();
    }

    public ObservableCollection<DeviceItemViewModel> Devices { get; } = [];

    partial void OnSearchQueryChanged(string value)
    {
        ReloadDevices();
    }

    [RelayCommand]
    private void Refresh()
    {
        _coordinator.RefreshDevices();
    }

    [RelayCommand]
    private void SwitchDevice(DeviceItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        _coordinator.SwitchToDevice(item.Id);
    }

    [RelayCommand]
    private void EnableHotkeys()
    {
        _coordinator.UpdateSettings(s => s.DisableHotkeys = false);
    }

    public void AssignHotkey(DeviceItemViewModel item, HotkeyGesture gesture)
    {
        HotkeyAssignmentResult result = _coordinator.AssignHotkey(item.Id, item.Name, item.Flow, gesture);

        switch (result.Status)
        {
            case HotkeyAssignmentStatus.Success:
                IsBannerOpen = false;
                break;

            case HotkeyAssignmentStatus.ConflictWithOtherDevice:
                BannerTitle = _loc["Devices.ConflictInAppTitle"];
                BannerMessage = _loc.Format(
                    "Devices.ConflictInAppMessage",
                    gesture.ToDisplayString(),
                    result.ConflictingDeviceName ?? string.Empty);
                BannerSeverity = InfoBarSeverity.Warning;
                IsBannerOpen = true;
                break;

            case HotkeyAssignmentStatus.SystemRegistrationFailed:
                BannerTitle = _loc["Devices.ConflictSystemTitle"];
                BannerMessage = _loc.Format(
                    "Devices.ConflictSystemMessage",
                    gesture.ToDisplayString(),
                    result.SystemErrorCode);
                BannerSeverity = InfoBarSeverity.Error;
                IsBannerOpen = true;
                break;

            case HotkeyAssignmentStatus.InvalidGesture:
                NotifyInvalidHotkey();
                break;
        }

        ReloadDevices();
    }

    public void ClearHotkey(DeviceItemViewModel item)
    {
        _coordinator.RemoveHotkey(item.Id);
        IsBannerOpen = false;
        ReloadDevices();
    }

    public void NotifyInvalidHotkey()
    {
        BannerTitle = _loc["Devices.ConflictInAppTitle"];
        BannerMessage = _loc["Devices.HotkeyInvalidHint"];
        BannerSeverity = InfoBarSeverity.Informational;
        IsBannerOpen = true;
    }

    public void SetRecordingState(bool isRecording)
    {
        _coordinator.SetHotkeysTemporarilyPaused(isRecording);
    }

    public void ReloadDevices()
    {
        IReadOnlyList<AudioDeviceInfo> visible = _coordinator.GetVisibleDevices(_flow, SearchQuery);
        AreHotkeysGloballyDisabled = _coordinator.Settings.DisableHotkeys;

        Devices.Clear();
        foreach (AudioDeviceInfo device in visible)
        {
            HotkeyGesture? hotkey = _coordinator.GetHotkeyForDevice(device.Id);
            int? regError = _coordinator.GetRegistrationErrorForDevice(device.Id);
            Devices.Add(new DeviceItemViewModel(device, hotkey, regError, _loc));
        }

        HasNoDevices = Devices.Count == 0;
    }

    public void Dispose()
    {
        _coordinator.DevicesChanged -= OnCoordinatorChanged;
        _coordinator.SettingsChanged -= OnCoordinatorChanged;
        _loc.LanguageChanged -= OnLanguageChanged;
    }

    private void UpdateLocalizedLabels()
    {
        if (_flow == AudioDeviceFlow.Capture)
        {
            PageTitle = _loc["Devices.CaptureTitle"];
            PageSubtitle = _loc["Devices.CaptureSubtitle"];
            SearchPlaceholder = _loc["Devices.CaptureSearchPlaceholder"];
            EmptyTitle = _loc["Devices.CaptureEmptyTitle"];
            EmptySubtitle = _loc["Devices.CaptureEmptySubtitle"];
            EmptyIcon = SymbolRegular.MicOff24;
        }
        else
        {
            PageTitle = _loc["Devices.PlaybackTitle"];
            PageSubtitle = _loc["Devices.PlaybackSubtitle"];
            SearchPlaceholder = _loc["Devices.PlaybackSearchPlaceholder"];
            EmptyTitle = _loc["Devices.PlaybackEmptyTitle"];
            EmptySubtitle = _loc["Devices.PlaybackEmptySubtitle"];
            EmptyIcon = SymbolRegular.SpeakerOff24;
        }
    }

    private void OnCoordinatorChanged(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(ReloadDevices);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(() =>
        {
            IsBannerOpen = false;
            UpdateLocalizedLabels();
            ReloadDevices();
        });
    }
}
