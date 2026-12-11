using System;
using System.Windows.Threading;
using Switchio.App.Views;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;

namespace Switchio.App.Services;

/// <summary>
/// Displays a non-activating Windows 11 OSD toast when switching outputs or microphones via hotkey.
/// </summary>
public sealed class OsdNotificationService : IDisposable
{
    private readonly SwitchioCoordinator _coordinator;
    private readonly LocalizationService _loc;
    private readonly Dispatcher _dispatcher;
    private SwitchOsdWindow? _osdWindow;
    private bool _disposed;

    public OsdNotificationService(SwitchioCoordinator coordinator, LocalizationService loc, Dispatcher dispatcher)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;

        _coordinator.DeviceSwitched += OnDeviceSwitched;
        _coordinator.DeviceSwitchFailed += OnDeviceSwitchFailed;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _coordinator.DeviceSwitched -= OnDeviceSwitched;
        _coordinator.DeviceSwitchFailed -= OnDeviceSwitchFailed;

        if (_osdWindow is not null)
        {
            _osdWindow.Close();
            _osdWindow = null;
        }
    }

    private void OnDeviceSwitched(object? sender, DeviceSwitchedEventArgs e)
    {
        if (_disposed || !_coordinator.Settings.ShowSwitchNotification || e.TriggeredBy is null)
        {
            return;
        }

        string title = e.Device.Flow == AudioDeviceFlow.Capture
            ? _loc["Osd.CaptureSwitchedTitle"]
            : _loc["Osd.PlaybackSwitchedTitle"];

        _dispatcher.BeginInvoke(() =>
        {
            EnsureWindow().ShowSuccess(
                title: title,
                deviceName: e.Device.Name,
                hotkeyLabel: e.TriggeredBy.ToDisplayString(),
                deviceKind: e.Device.Kind,
                deviceFlow: e.Device.Flow);
        });
    }

    private void OnDeviceSwitchFailed(object? sender, DeviceSwitchFailedEventArgs e)
    {
        if (_disposed || !_coordinator.Settings.ShowSwitchNotification || e.TriggeredBy is null)
        {
            return;
        }

        string title = e.Flow == AudioDeviceFlow.Capture
            ? _loc["Osd.CaptureSwitchFailedTitle"]
            : _loc["Osd.PlaybackSwitchFailedTitle"];

        _dispatcher.BeginInvoke(() =>
        {
            EnsureWindow().ShowError(
                title: title,
                message: _loc.Format("Osd.DeviceUnavailable", e.DeviceName),
                hotkeyLabel: e.TriggeredBy.ToDisplayString());
        });
    }

    private SwitchOsdWindow EnsureWindow()
    {
        if (_osdWindow is null)
        {
            _osdWindow = new SwitchOsdWindow();
        }

        return _osdWindow;
    }
}
