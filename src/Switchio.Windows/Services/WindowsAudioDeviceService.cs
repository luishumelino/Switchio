using System.Runtime.InteropServices;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Switchio.Windows.Interop;

namespace Switchio.Windows.Services;

/// <summary>
/// Windows Core Audio implementation of <see cref="IAudioDeviceService"/>.
/// Enumerates playback and capture (microphone) devices, watches endpoint changes in real time,
/// and switches defaults via IPolicyConfig.
/// </summary>
public sealed class WindowsAudioDeviceService : IAudioDeviceService
{
    private readonly object _syncRoot = new();
    private readonly IMMDeviceEnumerator? _enumerator;
    private readonly NotificationClient? _notificationClient;
    private readonly Timer _debounceTimer;
    private bool _disposed;

    public WindowsAudioDeviceService()
    {
        _debounceTimer = new Timer(_ => OnDebounceElapsed(), null, Timeout.Infinite, Timeout.Infinite);

        try
        {
            _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            _notificationClient = new NotificationClient(this);
            _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
        }
        catch
        {
            _enumerator = null;
            _notificationClient = null;
        }
    }

    public event EventHandler? DevicesChanged;

    public IReadOnlyList<AudioDeviceInfo> GetDevices(AudioDeviceFlow flow, bool includeDisabled, bool includeDisconnected)
    {
        if (_disposed || _enumerator is null)
        {
            return [];
        }

        EDataFlow nativeFlow = flow == AudioDeviceFlow.Capture ? EDataFlow.eCapture : EDataFlow.eRender;

        uint stateMask = CoreAudioConstants.DEVICE_STATE_ACTIVE;
        if (includeDisabled)
        {
            stateMask |= CoreAudioConstants.DEVICE_STATE_DISABLED;
        }

        if (includeDisconnected)
        {
            stateMask |= CoreAudioConstants.DEVICE_STATE_UNPLUGGED | CoreAudioConstants.DEVICE_STATE_NOTPRESENT;
        }

        string? defaultDeviceId = GetDefaultEndpointId(_enumerator, nativeFlow, ERole.eConsole);
        string? defaultCommunicationsId = GetDefaultEndpointId(_enumerator, nativeFlow, ERole.eCommunications);

        List<AudioDeviceInfo> devices = [];
        IMMDeviceCollection? collection = null;

        try
        {
            int hr = _enumerator.EnumAudioEndpoints(nativeFlow, stateMask, out collection);
            if (hr != CoreAudioConstants.S_OK || collection is null)
            {
                return devices;
            }

            if (collection.GetCount(out uint count) != CoreAudioConstants.S_OK)
            {
                return devices;
            }

            for (uint i = 0; i < count; i++)
            {
                IMMDevice? device = null;
                IPropertyStore? propertyStore = null;

                try
                {
                    if (collection.Item(i, out device) != CoreAudioConstants.S_OK || device is null)
                    {
                        continue;
                    }

                    if (device.GetId(out string id) != CoreAudioConstants.S_OK || string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    if (device.GetState(out uint rawState) != CoreAudioConstants.S_OK)
                    {
                        rawState = CoreAudioConstants.DEVICE_STATE_NOTPRESENT;
                    }

                    AudioDeviceState state = MapDeviceState(rawState);
                    string? friendlyName = null;
                    string? interfaceName = null;
                    string? deviceDesc = null;
                    EndpointFormFactor formFactor = EndpointFormFactor.UnknownFormFactor;

                    if (device.OpenPropertyStore(CoreAudioConstants.STGM_READ, out propertyStore) == CoreAudioConstants.S_OK &&
                        propertyStore is not null)
                    {
                        friendlyName = ReadStringProperty(propertyStore, PropertyKey.PKEY_Device_FriendlyName);
                        interfaceName = ReadStringProperty(propertyStore, PropertyKey.PKEY_DeviceInterface_FriendlyName);
                        deviceDesc = ReadStringProperty(propertyStore, PropertyKey.PKEY_Device_DeviceDesc);

                        uint? rawFormFactor = ReadUIntProperty(propertyStore, PropertyKey.PKEY_AudioEndpoint_FormFactor);
                        if (rawFormFactor.HasValue && Enum.IsDefined(typeof(EndpointFormFactor), (int)rawFormFactor.Value))
                        {
                            formFactor = (EndpointFormFactor)rawFormFactor.Value;
                        }
                    }

                    string name = string.IsNullOrWhiteSpace(friendlyName)
                        ? (string.IsNullOrWhiteSpace(deviceDesc) ? id : deviceDesc)
                        : friendlyName.Trim();

                    string description = BuildDescription(name, interfaceName, deviceDesc);
                    AudioDeviceKind kind = InferDeviceKind(flow, formFactor, name, description);

                    bool isDefault = string.Equals(id, defaultDeviceId, StringComparison.OrdinalIgnoreCase);
                    bool isDefaultComms = string.Equals(id, defaultCommunicationsId, StringComparison.OrdinalIgnoreCase);

                    devices.Add(new AudioDeviceInfo(
                        Id: id,
                        Name: name,
                        Description: description,
                        State: state,
                        Kind: kind,
                        Flow: flow,
                        IsDefault: isDefault,
                        IsDefaultCommunications: isDefaultComms));
                }
                catch
                {
                    // Skip endpoints whose property store is inaccessible during state transitions.
                }
                finally
                {
                    ReleaseComObject(propertyStore);
                    ReleaseComObject(device);
                }
            }
        }
        finally
        {
            ReleaseComObject(collection);
        }

        return devices;
    }

    public AudioDeviceInfo? GetDefaultDevice(AudioDeviceFlow flow)
    {
        return GetDevices(flow, includeDisabled: false, includeDisconnected: false)
            .FirstOrDefault(d => d.IsDefault);
    }

    public bool SetDefaultDevice(string deviceId, bool includeCommunications)
    {
        if (_disposed || string.IsNullOrWhiteSpace(deviceId))
        {
            return false;
        }

        object? rawPolicyClient = null;

        try
        {
            rawPolicyClient = new PolicyConfigClientComObject();

            if (rawPolicyClient is IPolicyConfig policyConfig)
            {
                int hrConsole = policyConfig.SetDefaultEndpoint(deviceId, ERole.eConsole);
                int hrMultimedia = policyConfig.SetDefaultEndpoint(deviceId, ERole.eMultimedia);
                int hrComms = includeCommunications
                    ? policyConfig.SetDefaultEndpoint(deviceId, ERole.eCommunications)
                    : CoreAudioConstants.S_OK;

                return hrConsole == CoreAudioConstants.S_OK &&
                       hrMultimedia == CoreAudioConstants.S_OK &&
                       hrComms == CoreAudioConstants.S_OK;
            }

            if (rawPolicyClient is IPolicyConfigVista policyConfigVista)
            {
                int hrConsole = policyConfigVista.SetDefaultEndpoint(deviceId, ERole.eConsole);
                int hrMultimedia = policyConfigVista.SetDefaultEndpoint(deviceId, ERole.eMultimedia);
                int hrComms = includeCommunications
                    ? policyConfigVista.SetDefaultEndpoint(deviceId, ERole.eCommunications)
                    : CoreAudioConstants.S_OK;

                return hrConsole == CoreAudioConstants.S_OK &&
                       hrMultimedia == CoreAudioConstants.S_OK &&
                       hrComms == CoreAudioConstants.S_OK;
            }

            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            ReleaseComObject(rawPolicyClient);
        }
    }

    public void Dispose()
    {
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        _debounceTimer.Dispose();

        if (_enumerator is not null && _notificationClient is not null)
        {
            try
            {
                _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
            }
            catch
            {
                // Ignore COM teardown errors.
            }
        }

        ReleaseComObject(_enumerator);
    }

    private void ScheduleNotification()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            // Never re-enter Core Audio synchronously inside IMMNotificationClient callbacks.
            _debounceTimer.Change(120, Timeout.Infinite);
        }
        catch (ObjectDisposedException)
        {
            // Already disposing.
        }
    }

    private void OnDebounceElapsed()
    {
        if (_disposed)
        {
            return;
        }

        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string? GetDefaultEndpointId(IMMDeviceEnumerator enumerator, EDataFlow dataFlow, ERole role)
    {
        IMMDevice? endpoint = null;
        try
        {
            int hr = enumerator.GetDefaultAudioEndpoint(dataFlow, role, out endpoint);
            if (hr != CoreAudioConstants.S_OK || endpoint is null)
            {
                return null;
            }

            return endpoint.GetId(out string id) == CoreAudioConstants.S_OK ? id : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            ReleaseComObject(endpoint);
        }
    }

    private static string? ReadStringProperty(IPropertyStore store, PropertyKey key)
    {
        PropVariant pv = default;
        try
        {
            PropertyKey localKey = key;
            if (store.GetValue(ref localKey, out pv) != CoreAudioConstants.S_OK)
            {
                return null;
            }

            return pv.GetStringValue();
        }
        finally
        {
            CoreAudioConstants.PropVariantClear(ref pv);
        }
    }

    private static uint? ReadUIntProperty(IPropertyStore store, PropertyKey key)
    {
        PropVariant pv = default;
        try
        {
            PropertyKey localKey = key;
            if (store.GetValue(ref localKey, out pv) != CoreAudioConstants.S_OK)
            {
                return null;
            }

            return pv.GetUIntValue();
        }
        finally
        {
            CoreAudioConstants.PropVariantClear(ref pv);
        }
    }

    private static AudioDeviceState MapDeviceState(uint rawState)
    {
        return rawState switch
        {
            CoreAudioConstants.DEVICE_STATE_ACTIVE => AudioDeviceState.Active,
            CoreAudioConstants.DEVICE_STATE_DISABLED => AudioDeviceState.Disabled,
            CoreAudioConstants.DEVICE_STATE_UNPLUGGED => AudioDeviceState.Unplugged,
            CoreAudioConstants.DEVICE_STATE_NOTPRESENT => AudioDeviceState.NotPresent,
            _ => AudioDeviceState.NotPresent
        };
    }

    private static string BuildDescription(string primaryName, string? interfaceName, string? deviceDesc)
    {
        if (!string.IsNullOrWhiteSpace(interfaceName) &&
            !string.Equals(interfaceName.Trim(), primaryName, StringComparison.OrdinalIgnoreCase))
        {
            return interfaceName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(deviceDesc) &&
            !string.Equals(deviceDesc.Trim(), primaryName, StringComparison.OrdinalIgnoreCase))
        {
            return deviceDesc.Trim();
        }

        return string.Empty;
    }

    private static AudioDeviceKind InferDeviceKind(
        AudioDeviceFlow flow,
        EndpointFormFactor formFactor,
        string name,
        string description)
    {
        string combined = $"{name} {description}";

        if (combined.Contains("bluetooth", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("a2dp", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("hands-free", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("airpods", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("buds", StringComparison.OrdinalIgnoreCase))
        {
            return AudioDeviceKind.Bluetooth;
        }

        if (flow == AudioDeviceFlow.Capture)
        {
            if (formFactor is EndpointFormFactor.Headset or EndpointFormFactor.Handset ||
                combined.Contains("headset", StringComparison.OrdinalIgnoreCase))
            {
                return AudioDeviceKind.Headset;
            }

            if (combined.Contains("usb", StringComparison.OrdinalIgnoreCase))
            {
                return AudioDeviceKind.Usb;
            }

            return AudioDeviceKind.Microphone;
        }

        switch (formFactor)
        {
            case EndpointFormFactor.Headphones:
                return AudioDeviceKind.Headphones;
            case EndpointFormFactor.Headset:
            case EndpointFormFactor.Handset:
                return AudioDeviceKind.Headset;
            case EndpointFormFactor.DigitalAudioDisplayDevice:
                return AudioDeviceKind.Monitor;
            case EndpointFormFactor.SPDIF:
            case EndpointFormFactor.UnknownDigitalPassthrough:
                return AudioDeviceKind.Spdif;
        }

        if (combined.Contains("headset", StringComparison.OrdinalIgnoreCase))
        {
            return AudioDeviceKind.Headset;
        }

        if (combined.Contains("headphone", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("fone", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("earphone", StringComparison.OrdinalIgnoreCase))
        {
            return AudioDeviceKind.Headphones;
        }

        if (combined.Contains("hdmi", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("displayport", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("monitor", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("nvidia high definition", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("amd high definition", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("intel(r) display", StringComparison.OrdinalIgnoreCase))
        {
            return AudioDeviceKind.Monitor;
        }

        if (combined.Contains("usb", StringComparison.OrdinalIgnoreCase))
        {
            return AudioDeviceKind.Usb;
        }

        return formFactor is EndpointFormFactor.Speakers or EndpointFormFactor.LineLevel
            ? AudioDeviceKind.Speakers
            : AudioDeviceKind.Unknown;
    }

    private static void ReleaseComObject(object? obj)
    {
        if (obj is not null && Marshal.IsComObject(obj))
        {
            Marshal.ReleaseComObject(obj);
        }
    }

    private sealed class NotificationClient(WindowsAudioDeviceService owner) : IMMNotificationClient
    {
        public void OnDeviceStateChanged(string pwstrDeviceId, uint dwNewState) => owner.ScheduleNotification();

        public void OnDeviceAdded(string pwstrDeviceId) => owner.ScheduleNotification();

        public void OnDeviceRemoved(string pwstrDeviceId) => owner.ScheduleNotification();

        public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string pwstrDefaultDeviceId)
        {
            if (flow is EDataFlow.eRender or EDataFlow.eCapture)
            {
                owner.ScheduleNotification();
            }
        }

        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
        {
            if (key.fmtid == PropertyKey.PKEY_Device_FriendlyName.fmtid ||
                key.fmtid == PropertyKey.PKEY_AudioEndpoint_FormFactor.fmtid)
            {
                owner.ScheduleNotification();
            }
        }
    }
}
