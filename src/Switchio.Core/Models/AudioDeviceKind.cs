namespace Switchio.Core.Models;

/// <summary>
/// Categorizes an audio output endpoint for icon presentation.
/// </summary>
public enum AudioDeviceKind
{
    Unknown,
    Speakers,
    Headphones,
    Headset,
    Monitor,
    Bluetooth,
    Usb,
    Spdif
}
