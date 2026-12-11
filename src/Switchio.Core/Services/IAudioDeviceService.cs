using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Enumerates and switches Windows audio playback and capture (microphone) endpoints.
/// </summary>
public interface IAudioDeviceService : IDisposable
{
    event EventHandler? DevicesChanged;

    IReadOnlyList<AudioDeviceInfo> GetDevices(AudioDeviceFlow flow, bool includeDisabled, bool includeDisconnected);

    AudioDeviceInfo? GetDefaultDevice(AudioDeviceFlow flow);

    bool SetDefaultDevice(string deviceId, bool includeCommunications);
}
