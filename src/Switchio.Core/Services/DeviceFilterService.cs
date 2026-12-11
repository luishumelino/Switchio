using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Filters, enriches with remembered disconnected devices, and sorts playback devices for UI presentation.
/// </summary>
public static class DeviceFilterService
{
    public static IReadOnlyList<AudioDeviceInfo> FilterAndSort(
        IReadOnlyList<AudioDeviceInfo> enumeratedDevices,
        IReadOnlyList<DeviceHotkeyBinding> savedBindings,
        AppSettings settings,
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
            knownIds.Add(device.Id);

            if (ShouldIncludeState(device.State, settings))
            {
                result.Add(device);
            }
        }

        if (settings.ShowDisconnectedDevices)
        {
            foreach (DeviceHotkeyBinding binding in savedBindings)
            {
                if (knownIds.Contains(binding.DeviceId))
                {
                    continue;
                }

                knownIds.Add(binding.DeviceId);
                result.Add(new AudioDeviceInfo(
                    Id: binding.DeviceId,
                    Name: binding.LastKnownDeviceName,
                    Description: string.Empty,
                    State: AudioDeviceState.NotPresent,
                    Kind: AudioDeviceKind.Unknown,
                    IsDefaultPlayback: false,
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
            .OrderByDescending(d => d.IsDefaultPlayback)
            .ThenBy(d => GetStateSortOrder(d.State))
            .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool ShouldIncludeState(AudioDeviceState state, AppSettings settings)
    {
        return state switch
        {
            AudioDeviceState.Active => true,
            AudioDeviceState.Disabled => settings.ShowDisabledDevices,
            AudioDeviceState.Unplugged or AudioDeviceState.NotPresent => settings.ShowDisconnectedDevices,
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
