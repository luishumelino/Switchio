using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Filters by flow and visibility settings, enriches with remembered disconnected devices, and sorts endpoints.
/// </summary>
public static class DeviceFilterService
{
    public static IReadOnlyList<AudioDeviceInfo> FilterAndSort(
        IReadOnlyList<AudioDeviceInfo> enumeratedDevices,
        IReadOnlyList<DeviceHotkeyBinding> savedBindings,
        AppSettings settings,
        AudioDeviceFlow flow,
        string? searchQuery = null)
    {
        ArgumentNullException.ThrowIfNull(enumeratedDevices);
        ArgumentNullException.ThrowIfNull(savedBindings);
        ArgumentNullException.ThrowIfNull(settings);

        Dictionary<string, HotkeyGesture> bindingMap = new(StringComparer.OrdinalIgnoreCase);
        foreach (DeviceHotkeyBinding binding in savedBindings)
        {
            bindingMap[binding.DeviceId] = binding.Gesture;
        }

        List<AudioDeviceInfo> result = new(enumeratedDevices.Count + savedBindings.Count);
        HashSet<string> knownIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (AudioDeviceInfo device in enumeratedDevices)
        {
            if (device.Flow != flow)
            {
                continue;
            }

            knownIds.Add(device.Id);

            if (ShouldIncludeState(device.State, bindingMap.ContainsKey(device.Id), settings))
            {
                result.Add(device);
            }
        }

        if (settings.ShowDisconnectedDevices)
        {
            foreach (DeviceHotkeyBinding binding in savedBindings)
            {
                if (binding.Flow != flow || knownIds.Contains(binding.DeviceId))
                {
                    continue;
                }

                knownIds.Add(binding.DeviceId);
                result.Add(new AudioDeviceInfo(
                    Id: binding.DeviceId,
                    Name: binding.LastKnownDeviceName,
                    Description: string.Empty,
                    State: AudioDeviceState.NotPresent,
                    Kind: flow == AudioDeviceFlow.Capture ? AudioDeviceKind.Microphone : AudioDeviceKind.Unknown,
                    Flow: flow,
                    IsDefault: false,
                    IsDefaultCommunications: false));
            }
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string query = searchQuery.Trim();
            result = result
                .Where(device => MatchesQuery(device, bindingMap.GetValueOrDefault(device.Id), query))
                .ToList();
        }

        return result
            .OrderByDescending(d => d.IsDefault)
            .ThenBy(d => GetStateSortOrder(d.State))
            .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool ShouldIncludeState(AudioDeviceState state, bool hasSavedHotkey, AppSettings settings)
    {
        return state switch
        {
            AudioDeviceState.Active => true,
            AudioDeviceState.Disabled => settings.ShowDisabledDevices,
            AudioDeviceState.Unplugged => settings.ShowDisconnectedDevices,
            AudioDeviceState.NotPresent => settings.ShowDisconnectedDevices && hasSavedHotkey,
            _ => false
        };
    }

    private static bool MatchesQuery(AudioDeviceInfo device, HotkeyGesture? gesture, string query)
    {
        if (device.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(device.Description) &&
            device.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (gesture is not null &&
            gesture.ToDisplayString().Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static int GetStateSortOrder(AudioDeviceState state)
    {
        return state switch
        {
            AudioDeviceState.Active => 0,
            AudioDeviceState.Disabled => 1,
            AudioDeviceState.Unplugged => 2,
            AudioDeviceState.NotPresent => 3,
            _ => 4
        };
    }
}
