namespace Switchio.Core.Models;

/// <summary>
/// Immutable snapshot of a Windows audio playback or capture device.
/// </summary>
public sealed record AudioDeviceInfo(
    string Id,
    string Name,
    string Description,
    AudioDeviceState State,
    AudioDeviceKind Kind,
    AudioDeviceFlow Flow,
    bool IsDefault,
    bool IsDefaultCommunications)
{
    public bool IsActive => State == AudioDeviceState.Active;
}
