namespace Switchio.Core.Models;

/// <summary>
/// Immutable snapshot of a Windows audio playback device.
/// </summary>
public sealed record AudioDeviceInfo(
    string Id,
    string Name,
    string Description,
    AudioDeviceState State,
    AudioDeviceKind Kind,
    bool IsDefaultPlayback,
    bool IsDefaultCommunications)
{
    public bool IsActive => State == AudioDeviceState.Active;
}
