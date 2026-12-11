using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Enumerates and switches Windows audio playback endpoints.
/// </summary>
public interface IAudioDeviceService : IDisposable
{
    event EventHandler? DevicesChanged;

    IReadOnlyList<AudioDeviceInfo> GetPlaybackDevices(bool includeDisabled, bool includeDisconnected);

    AudioDeviceInfo? GetDefaultPlaybackDevice();

    bool SetDefaultPlaybackDevice(string deviceId, bool includeCommunications);
}
