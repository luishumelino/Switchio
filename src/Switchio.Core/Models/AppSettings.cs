namespace Switchio.Core.Models;

/// <summary>
/// Persisted user configuration and unlimited device-to-hotkey bindings.
/// </summary>
public sealed class AppSettings
{
    public bool StartWithWindows { get; set; }

    public bool StartMinimized { get; set; }

    public bool DisableHotkeys { get; set; }

    public bool ShowDisabledDevices { get; set; }

    public bool ShowDisconnectedDevices { get; set; }

    public CloseBehavior CloseBehavior { get; set; } = CloseBehavior.MinimizeToTray;

    public bool ShowSwitchNotification { get; set; } = true;

    public bool SwitchCommunicationsDevice { get; set; } = true;

    public AppLanguage Language { get; set; } = AppLanguage.Auto;

    public List<DeviceHotkeyBinding> Hotkeys { get; set; } = [];

    public AppSettings Clone()
    {
        return new AppSettings
        {
            StartWithWindows = StartWithWindows,
            StartMinimized = StartMinimized,
            DisableHotkeys = DisableHotkeys,
            ShowDisabledDevices = ShowDisabledDevices,
            ShowDisconnectedDevices = ShowDisconnectedDevices,
            CloseBehavior = CloseBehavior,
            ShowSwitchNotification = ShowSwitchNotification,
            SwitchCommunicationsDevice = SwitchCommunicationsDevice,
            Language = Language,
            Hotkeys = Hotkeys
                .Select(b => b with { Gesture = b.Gesture with { } })
                .ToList()
        };
    }
}
