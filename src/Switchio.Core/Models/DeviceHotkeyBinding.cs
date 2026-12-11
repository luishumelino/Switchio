namespace Switchio.Core.Models;

/// <summary>
/// Persists the link between a Windows audio device endpoint ID and its assigned global shortcut.
/// </summary>
public sealed record DeviceHotkeyBinding(
    string DeviceId,
    string LastKnownDeviceName,
    HotkeyGesture Gesture,
    AudioDeviceFlow Flow = AudioDeviceFlow.Playback);
