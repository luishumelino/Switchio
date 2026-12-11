using Switchio.Core.Localization;
using Switchio.Core.Models;

namespace Switchio.Core.Services;

public enum HotkeyAssignmentStatus
{
    Success,
    InvalidGesture,
    ConflictWithOtherDevice,
    SystemRegistrationFailed
}

public sealed record HotkeyAssignmentResult(
    HotkeyAssignmentStatus Status,
    string? ConflictingDeviceId = null,
    string? ConflictingDeviceName = null,
    int SystemErrorCode = 0);

public enum SwitchStatus
{
    Succeeded,
    DeviceUnavailable,
    Failed
}

public sealed record SwitchResult(SwitchStatus Status, AudioDeviceInfo? Device = null);

public sealed class DeviceSwitchedEventArgs(AudioDeviceInfo device, HotkeyGesture? triggeredBy) : EventArgs
{
    public AudioDeviceInfo Device { get; } = device;
    public HotkeyGesture? TriggeredBy { get; } = triggeredBy;
}

public sealed class DeviceSwitchFailedEventArgs(
    string deviceId,
    string deviceName,
    AudioDeviceFlow flow,
    HotkeyGesture? triggeredBy) : EventArgs
{
    public string DeviceId { get; } = deviceId;
    public string DeviceName { get; } = deviceName;
    public AudioDeviceFlow Flow { get; } = flow;
    public HotkeyGesture? TriggeredBy { get; } = triggeredBy;
}

/// <summary>
/// Coordinates audio playback and capture device enumeration, global hotkeys, switching, settings, and localization.
/// </summary>
public sealed class SwitchioCoordinator : IDisposable
{
    private readonly IAudioDeviceService _audioDeviceService;
    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly ISettingsStore _settingsStore;
    private readonly IStartupService _startupService;
    private readonly LocalizationService _localizationService;
    private readonly object _syncRoot = new();

    private readonly Dictionary<int, string> _hotkeyIdToDeviceId = [];
    private readonly Dictionary<string, int> _registrationErrorsByDeviceId = new(StringComparer.OrdinalIgnoreCase);

    private IReadOnlyList<AudioDeviceInfo> _enumeratedDevices = [];
    private AppSettings _settings = new();
    private bool _temporarilyPaused;
    private bool _initialized;
    private bool _disposed;

    public SwitchioCoordinator(
        IAudioDeviceService audioDeviceService,
        IGlobalHotkeyService hotkeyService,
        ISettingsStore settingsStore,
        IStartupService startupService,
        LocalizationService localizationService)
    {
        _audioDeviceService = audioDeviceService ?? throw new ArgumentNullException(nameof(audioDeviceService));
        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
    }

    public event EventHandler? DevicesChanged;

    public event EventHandler? SettingsChanged;

    public event EventHandler<DeviceSwitchedEventArgs>? DeviceSwitched;

    public event EventHandler<DeviceSwitchFailedEventArgs>? DeviceSwitchFailed;

    public AppSettings Settings
    {
        get
        {
            lock (_syncRoot)
            {
                return _settings.Clone();
            }
        }
    }

    public string SettingsFilePath => _settingsStore.FilePath;

    public void Initialize()
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            if (_initialized)
            {
                return;
            }

            _settings = _settingsStore.Load();
            _localizationService.SetLanguage(_settings.Language);
            SyncStartupRegistry(_settings.StartWithWindows);

            _audioDeviceService.DevicesChanged += OnAudioDevicesChanged;
            _hotkeyService.HotkeyPressed += OnHotkeyPressed;

            RefreshDevicesCore();
            SyncHotkeysCore();
            _initialized = true;
        }
    }

    public void RefreshDevices()
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            RefreshDevicesCore();
        }

        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<AudioDeviceInfo> GetVisibleDevices(AudioDeviceFlow flow, string? searchQuery = null)
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            return DeviceFilterService.FilterAndSort(_enumeratedDevices, _settings.Hotkeys, _settings, flow, searchQuery);
        }
    }

    public IReadOnlyList<AudioDeviceInfo> GetActiveDevices(AudioDeviceFlow flow)
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            return _enumeratedDevices
                .Where(d => d.Flow == flow && d.IsActive)
                .OrderByDescending(d => d.IsDefault)
                .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    public AudioDeviceInfo? GetCurrentDefaultDevice(AudioDeviceFlow flow)
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            return _enumeratedDevices.FirstOrDefault(d => d.Flow == flow && d.IsDefault && d.IsActive)
                ?? _audioDeviceService.GetDefaultDevice(flow);
        }
    }

    public HotkeyGesture? GetHotkeyForDevice(string deviceId)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        lock (_syncRoot)
        {
            return _settings.Hotkeys
                .FirstOrDefault(b => string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                ?.Gesture;
        }
    }

    public int? GetRegistrationErrorForDevice(string deviceId)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return null;
        }

        lock (_syncRoot)
        {
            return _registrationErrorsByDeviceId.TryGetValue(deviceId, out int errorCode)
                ? errorCode
                : null;
        }
    }

    public HotkeyAssignmentResult AssignHotkey(
        string deviceId,
        string deviceName,
        AudioDeviceFlow flow,
        HotkeyGesture gesture)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentNullException.ThrowIfNull(gesture);

        if (!gesture.IsValid)
        {
            return new HotkeyAssignmentResult(HotkeyAssignmentStatus.InvalidGesture);
        }

        HotkeyAssignmentResult result;

        lock (_syncRoot)
        {
            DeviceHotkeyBinding? conflict = _settings.Hotkeys.FirstOrDefault(b =>
                !string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase) &&
                b.Gesture == gesture);

            if (conflict is not null)
            {
                string conflictingDisplayName = ResolveDeviceDisplayNameCore(conflict.DeviceId, conflict.LastKnownDeviceName);
                return new HotkeyAssignmentResult(
                    HotkeyAssignmentStatus.ConflictWithOtherDevice,
                    conflict.DeviceId,
                    conflictingDisplayName);
            }

            string normalizedName = string.IsNullOrWhiteSpace(deviceName)
                ? ResolveDeviceDisplayNameCore(deviceId, deviceId)
                : deviceName.Trim();

            int existingIndex = _settings.Hotkeys.FindIndex(b =>
                string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

            DeviceHotkeyBinding updatedBinding = new(deviceId, normalizedName, gesture, flow);
            if (existingIndex >= 0)
            {
                _settings.Hotkeys[existingIndex] = updatedBinding;
            }
            else
            {
                _settings.Hotkeys.Add(updatedBinding);
            }

            _settingsStore.Save(_settings);
            SyncHotkeysCore();

            if (_registrationErrorsByDeviceId.TryGetValue(deviceId, out int systemError))
            {
                result = new HotkeyAssignmentResult(
                    HotkeyAssignmentStatus.SystemRegistrationFailed,
                    SystemErrorCode: systemError);
            }
            else
            {
                result = new HotkeyAssignmentResult(HotkeyAssignmentStatus.Success);
            }
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    public void RemoveHotkey(string deviceId)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return;
        }

        bool removed;

        lock (_syncRoot)
        {
            int countRemoved = _settings.Hotkeys.RemoveAll(b =>
                string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

            removed = countRemoved > 0;
            if (removed)
            {
                _settingsStore.Save(_settings);
                SyncHotkeysCore();
            }
        }

        if (removed)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetHotkeysTemporarilyPaused(bool paused)
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            if (_temporarilyPaused == paused)
            {
                return;
            }

            _temporarilyPaused = paused;
            SyncHotkeysCore();
        }
    }

    public void SyncHotkeys()
    {
        ThrowIfDisposed();

        lock (_syncRoot)
        {
            SyncHotkeysCore();
        }
    }

    public SwitchResult SwitchToDevice(string deviceId, HotkeyGesture? triggeredBy = null)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return new SwitchResult(SwitchStatus.Failed);
        }

        AudioDeviceInfo? targetDevice;
        bool includeCommunications;
        string fallbackName;
        AudioDeviceFlow fallbackFlow;

        lock (_syncRoot)
        {
            RefreshDevicesCore();
            targetDevice = _enumeratedDevices.FirstOrDefault(d =>
                string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase));
            includeCommunications = _settings.SwitchCommunicationsDevice;
            fallbackName = ResolveDeviceDisplayNameCore(deviceId, deviceId);
            fallbackFlow = ResolveDeviceFlowCore(deviceId);
        }

        if (targetDevice is null || !targetDevice.IsActive)
        {
            string unavailableName = targetDevice?.Name ?? fallbackName;
            AudioDeviceFlow unavailableFlow = targetDevice?.Flow ?? fallbackFlow;
            DeviceSwitchFailed?.Invoke(
                this,
                new DeviceSwitchFailedEventArgs(deviceId, unavailableName, unavailableFlow, triggeredBy));
            return new SwitchResult(SwitchStatus.DeviceUnavailable, targetDevice);
        }

        bool switched = _audioDeviceService.SetDefaultDevice(targetDevice.Id, includeCommunications);
        if (!switched)
        {
            DeviceSwitchFailed?.Invoke(
                this,
                new DeviceSwitchFailedEventArgs(targetDevice.Id, targetDevice.Name, targetDevice.Flow, triggeredBy));
            return new SwitchResult(SwitchStatus.Failed, targetDevice);
        }

        AudioDeviceInfo updatedTarget;
        lock (_syncRoot)
        {
            RefreshDevicesCore();
            updatedTarget = _enumeratedDevices.FirstOrDefault(d =>
                string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase))
                ?? targetDevice with
                {
                    IsDefault = true,
                    IsDefaultCommunications = includeCommunications || targetDevice.IsDefaultCommunications
                };
        }

        DevicesChanged?.Invoke(this, EventArgs.Empty);
        DeviceSwitched?.Invoke(this, new DeviceSwitchedEventArgs(updatedTarget, triggeredBy));
        return new SwitchResult(SwitchStatus.Succeeded, updatedTarget);
    }

    public void UpdateSettings(Action<AppSettings> mutate)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(mutate);

        bool visibilityChanged;
        bool languageChanged;
        bool disableHotkeysChanged;
        bool startWithWindowsChanged;
        AppLanguage newLanguage;
        bool newStartWithWindows;

        lock (_syncRoot)
        {
            AppSettings previous = _settings.Clone();
            mutate(_settings);

            visibilityChanged =
                previous.ShowDisabledDevices != _settings.ShowDisabledDevices ||
                previous.ShowDisconnectedDevices != _settings.ShowDisconnectedDevices;

            languageChanged = previous.Language != _settings.Language;
            disableHotkeysChanged = previous.DisableHotkeys != _settings.DisableHotkeys;
            startWithWindowsChanged = previous.StartWithWindows != _settings.StartWithWindows;

            newLanguage = _settings.Language;
            newStartWithWindows = _settings.StartWithWindows;

            _settingsStore.Save(_settings);

            if (visibilityChanged)
            {
                RefreshDevicesCore();
            }

            if (disableHotkeysChanged)
            {
                SyncHotkeysCore();
            }
        }

        if (startWithWindowsChanged)
        {
            SyncStartupRegistry(newStartWithWindows);
        }

        if (languageChanged)
        {
            _localizationService.SetLanguage(newLanguage);
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);

        if (visibilityChanged)
        {
            DevicesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _audioDeviceService.DevicesChanged -= OnAudioDevicesChanged;
        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;

        try
        {
            _hotkeyService.UnregisterAll();
        }
        catch
        {
            // Ignore shutdown unregister failures.
        }

        _hotkeyService.Dispose();
        _audioDeviceService.Dispose();
    }

    private void OnAudioDevicesChanged(object? sender, EventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        lock (_syncRoot)
        {
            RefreshDevicesCore();
        }

        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        string? deviceId;
        HotkeyGesture? gesture;

        lock (_syncRoot)
        {
            if (_settings.DisableHotkeys || _temporarilyPaused)
            {
                return;
            }

            if (!_hotkeyIdToDeviceId.TryGetValue(e.HotkeyId, out deviceId))
            {
                return;
            }

            gesture = _settings.Hotkeys
                .FirstOrDefault(b => string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                ?.Gesture;
        }

        SwitchToDevice(deviceId, gesture);
    }

    private void RefreshDevicesCore()
    {
        IReadOnlyList<AudioDeviceInfo> playback = _audioDeviceService.GetDevices(
            AudioDeviceFlow.Playback,
            includeDisabled: _settings.ShowDisabledDevices,
            includeDisconnected: _settings.ShowDisconnectedDevices);

        IReadOnlyList<AudioDeviceInfo> capture = _audioDeviceService.GetDevices(
            AudioDeviceFlow.Capture,
            includeDisabled: _settings.ShowDisabledDevices,
            includeDisconnected: _settings.ShowDisconnectedDevices);

        List<AudioDeviceInfo> combined = new(playback.Count + capture.Count);
        combined.AddRange(playback);
        combined.AddRange(capture);
        _enumeratedDevices = combined;

        // Keep LastKnownDeviceName and Flow up to date when the device is currently enumerated.
        bool bindingsUpdated = false;
        for (int i = 0; i < _settings.Hotkeys.Count; i++)
        {
            DeviceHotkeyBinding binding = _settings.Hotkeys[i];
            AudioDeviceInfo? match = _enumeratedDevices.FirstOrDefault(d =>
                string.Equals(d.Id, binding.DeviceId, StringComparison.OrdinalIgnoreCase));

            if (match is not null &&
                (!string.Equals(binding.LastKnownDeviceName, match.Name, StringComparison.Ordinal) ||
                 binding.Flow != match.Flow))
            {
                _settings.Hotkeys[i] = binding with
                {
                    LastKnownDeviceName = match.Name,
                    Flow = match.Flow
                };
                bindingsUpdated = true;
            }
        }

        if (bindingsUpdated)
        {
            _settingsStore.Save(_settings);
        }
    }

    private void SyncHotkeysCore()
    {
        _hotkeyService.UnregisterAll();
        _hotkeyIdToDeviceId.Clear();
        _registrationErrorsByDeviceId.Clear();

        if (_settings.DisableHotkeys || _temporarilyPaused)
        {
            return;
        }

        int nextId = 1;
        foreach (DeviceHotkeyBinding binding in _settings.Hotkeys)
        {
            if (!binding.Gesture.IsValid)
            {
                continue;
            }

            int id = nextId++;
            HotkeyRegistrationResult registration = _hotkeyService.Register(id, binding.Gesture);

            if (registration.Succeeded)
            {
                _hotkeyIdToDeviceId[id] = binding.DeviceId;
            }
            else
            {
                _registrationErrorsByDeviceId[binding.DeviceId] = registration.ErrorCode;
            }
        }
    }

    private string ResolveDeviceDisplayNameCore(string deviceId, string fallback)
    {
        AudioDeviceInfo? active = _enumeratedDevices.FirstOrDefault(d =>
            string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase));

        if (active is not null)
        {
            return active.Name;
        }

        DeviceHotkeyBinding? saved = _settings.Hotkeys.FirstOrDefault(b =>
            string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

        return saved?.LastKnownDeviceName ?? fallback;
    }

    private AudioDeviceFlow ResolveDeviceFlowCore(string deviceId)
    {
        AudioDeviceInfo? enumerated = _enumeratedDevices.FirstOrDefault(d =>
            string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase));

        if (enumerated is not null)
        {
            return enumerated.Flow;
        }

        DeviceHotkeyBinding? saved = _settings.Hotkeys.FirstOrDefault(b =>
            string.Equals(b.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

        if (saved is not null)
        {
            return saved.Flow;
        }

        return deviceId.StartsWith("{0.0.1.", StringComparison.OrdinalIgnoreCase)
            ? AudioDeviceFlow.Capture
            : AudioDeviceFlow.Playback;
    }

    private void SyncStartupRegistry(bool enabled)
    {
        try
        {
            if (_startupService.IsEnabled() != enabled)
            {
                _startupService.SetEnabled(enabled);
            }
        }
        catch
        {
            // Ignore registry permission errors gracefully so app startup never crashes.
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
