namespace Switchio.Core.Models;

/// <summary>
/// Represents the availability state of a Windows audio endpoint device.
/// Mirrors Windows Core Audio DEVICE_STATE_* bitmask values.
/// </summary>
public enum AudioDeviceState
{
    Active = 1,
    Disabled = 2,
    NotPresent = 4,
    Unplugged = 8
}
