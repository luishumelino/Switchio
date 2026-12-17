using Switchio.Core.Models;
using Switchio.Core.Services;

namespace Switchio.Core.Tests.Fakes;

internal sealed class FakeAudioDeviceService : IAudioDeviceService
{
    private readonly List<AudioDeviceInfo> _devices = [];

    public List<(string DeviceId, bool IncludeCommunications)> SwitchCalls { get; } = [];

    public bool FailNextSwitch { get; set; }

    public bool IsDisposed { get; private set; }

    public event EventHandler? DevicesChanged;

    public void SetDevices(IEnumerable<AudioDeviceInfo> devices)
    {
        _devices.Clear();
        _devices.AddRange(devices);
    }

    public void RaiseDevicesChanged()
    {
        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<AudioDeviceInfo> GetDevices(AudioDeviceFlow flow, bool includeDisabled, bool includeDisconnected)
    {
        return _devices
            .Where(d => d.Flow == flow && d.State switch
            {
                AudioDeviceState.Active => true,
                AudioDeviceState.Disabled => includeDisabled,
                AudioDeviceState.Unplugged => includeDisconnected,
                AudioDeviceState.NotPresent => false,
                _ => false
            })
            .ToList();
    }

    public AudioDeviceInfo? GetDefaultDevice(AudioDeviceFlow flow)
    {
        return _devices.FirstOrDefault(d => d.Flow == flow && d.IsDefault && d.IsActive);
    }

    public bool SetDefaultDevice(string deviceId, bool includeCommunications)
    {
        SwitchCalls.Add((deviceId, includeCommunications));

        if (FailNextSwitch)
        {
            FailNextSwitch = false;
            return false;
        }

        int targetIndex = _devices.FindIndex(d =>
            string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase) && d.IsActive);

        if (targetIndex < 0)
        {
            return false;
        }

        AudioDeviceFlow targetFlow = _devices[targetIndex].Flow;

        for (int i = 0; i < _devices.Count; i++)
        {
            AudioDeviceInfo item = _devices[i];
            if (item.Flow != targetFlow)
            {
                continue;
            }

            bool isTarget = i == targetIndex;

            _devices[i] = item with
            {
                IsDefault = isTarget,
                IsDefaultCommunications = includeCommunications ? isTarget : item.IsDefaultCommunications
            };
        }

        return true;
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

internal sealed class FakeGlobalHotkeyService : IGlobalHotkeyService
{
    private readonly Dictionary<HotkeyGesture, int> _failingGestures = [];

    public Dictionary<int, HotkeyGesture> RegisteredHotkeys { get; } = [];

    public bool IsDisposed { get; private set; }

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public void SetFailingGesture(HotkeyGesture gesture, int errorCode)
    {
        _failingGestures[gesture] = errorCode;
    }

    public void ClearFailingGestures()
    {
        _failingGestures.Clear();
    }

    public HotkeyRegistrationResult Register(int id, HotkeyGesture gesture)
    {
        if (_failingGestures.TryGetValue(gesture, out int errorCode))
        {
            return new HotkeyRegistrationResult(false, errorCode);
        }

        RegisteredHotkeys[id] = gesture;
        return new HotkeyRegistrationResult(true, 0);
    }

    public void Unregister(int id)
    {
        RegisteredHotkeys.Remove(id);
    }

    public void UnregisterAll()
    {
        RegisteredHotkeys.Clear();
    }

    public void SimulateHotkeyPressed(HotkeyGesture gesture)
    {
        int id = RegisteredHotkeys.First(kvp => kvp.Value == gesture).Key;
        HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(id));
    }

    public void Dispose()
    {
        IsDisposed = true;
        RegisteredHotkeys.Clear();
    }
}

internal sealed class FakeStartupService : IStartupService
{
    public bool Enabled { get; set; }

    public List<bool> SetEnabledCalls { get; } = [];

    public bool IsEnabled() => Enabled;

    public void SetEnabled(bool enabled)
    {
        Enabled = enabled;
        SetEnabledCalls.Add(enabled);
    }
}
