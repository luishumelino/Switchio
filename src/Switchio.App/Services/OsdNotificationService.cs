using System;
using System.Windows.Threading;
using Switchio.App.Views;
using Switchio.Core.Localization;
using Switchio.Core.Services;

namespace Switchio.App.Services;

/// <summary>
/// Displays a non-activating Windows 11 OSD toast when switching outputs via hotkey.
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
        if (_disposed || !_coordinator.Settings.ShowSwitchNotification)
        {
            return;
        }

        // Show OSD notification when triggered by a global hotkey (or keep unobtrusive).
        if (e.TriggeredBy is null)
        {
            return;
        }

        _dispatcher.BeginInvoke(() =>
        {
            EnsureWindow().ShowSuccess(
                title: _loc["Osd.SwitchedTitle"],
                deviceName: e.Device.Name,
                hotkeyLabel: e.TriggeredBy.ToDisplayString(),
                deviceKind: e.Device.Kind);
        });
    }

    private void OnDeviceSwitchFailed(object? sender, DeviceSwitchFailedEventArgs e)
    {
        if (_disposed || !_coordinator.Settings.ShowSwitchNotification || e.TriggeredBy is null)
        {
            return;
        }

        _dispatcher.BeginInvoke(() =>
        {
            EnsureWindow().ShowError(
                title: _loc["Osd.SwitchFailedTitle"],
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
