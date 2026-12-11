using Switchio.Core.Localization;
using Switchio.Core.Models;

namespace Switchio.App.ViewModels;

public sealed class DeviceItemViewModel
{
    public DeviceItemViewModel(
        AudioDeviceInfo device,
        HotkeyGesture? assignedHotkey,
        int? registrationErrorCode,
        LocalizationService loc)
    {
        Device = device;
        AssignedHotkey = assignedHotkey;
        RegistrationErrorCode = registrationErrorCode;
        StatusLabel = ResolveStatusLabel(device.State, loc);
        RegistrationErrorMessage = registrationErrorCode.HasValue
            ? loc.Format("Devices.DeviceOsConflictBadge", registrationErrorCode.Value)
            : string.Empty;
        ShowRememberedHint = device.State == AudioDeviceState.NotPresent && assignedHotkey is not null;
    }

    public AudioDeviceInfo Device { get; }

    public string Id => Device.Id;

    public string Name => Device.Name;

    public string Description => Device.Description;

    public bool HasDescription => !string.IsNullOrWhiteSpace(Device.Description);

    public AudioDeviceState State => Device.State;

    public AudioDeviceKind Kind => Device.Kind;

    public AudioDeviceFlow Flow => Device.Flow;

    public bool IsDefault => Device.IsDefault;

    public bool IsDefaultCommunications => Device.IsDefaultCommunications;

    public bool IsActive => Device.IsActive;

    public bool IsUnavailable => !Device.IsActive;

    public bool CanSwitch => Device.IsActive && !Device.IsDefault;

    public HotkeyGesture? AssignedHotkey { get; }

    public int? RegistrationErrorCode { get; }

    public bool HasRegistrationError => RegistrationErrorCode.HasValue;

    public string RegistrationErrorMessage { get; }

    public string StatusLabel { get; }

    public bool ShowRememberedHint { get; }

    public double CardOpacity => Device.IsActive ? 1.0 : 0.72;

    private static string ResolveStatusLabel(AudioDeviceState state, LocalizationService loc)
    {
        return state switch
        {
            AudioDeviceState.Active => loc["Devices.BadgeActive"],
            AudioDeviceState.Disabled => loc["Devices.BadgeDisabled"],
            AudioDeviceState.Unplugged => loc["Devices.BadgeUnplugged"],
            AudioDeviceState.NotPresent => loc["Devices.BadgeNotPresent"],
            _ => loc["Devices.BadgeNotPresent"]
        };
    }
}
