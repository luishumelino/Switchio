using System.Text.Json;
using System.Text.Json.Serialization;
using Switchio.Core.Models;

namespace Switchio.Core.Services;

/// <summary>
/// Persists <see cref="AppSettings"/> as indented JSON using atomic temporary-file writes.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public JsonSettingsStore()
        : this(GetDefaultPath())
    {
    }

    public JsonSettingsStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Settings file path cannot be empty.", nameof(filePath));
        }

        FilePath = filePath;
    }

    public string FilePath { get; }

    public static string GetDefaultPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "Switchio", "settings.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(FilePath))
        {
            return new AppSettings();
        }

        try
        {
            string json = File.ReadAllText(FilePath);
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            return Sanitize(loaded);
        }
        catch (Exception) when (File.Exists(FilePath))
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        AppSettings sanitized = Sanitize(settings);
        string json = JsonSerializer.Serialize(sanitized, SerializerOptions);
        string tempPath = $"{FilePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Ignore best-effort temp cleanup failure.
                }
            }
        }
    }

    private static AppSettings Sanitize(AppSettings? raw)
    {
        if (raw is null)
        {
            return new AppSettings();
        }

        AppSettings copy = raw.Clone();
        copy.Hotkeys ??= [];

        // Keep last valid entry per device ID, then deduplicate duplicate gestures keeping first occurrence.
        Dictionary<string, DeviceHotkeyBinding> byDevice = new(StringComparer.OrdinalIgnoreCase);
        foreach (DeviceHotkeyBinding? binding in copy.Hotkeys)
        {
            if (binding is null || string.IsNullOrWhiteSpace(binding.DeviceId) || binding.Gesture is null || !binding.Gesture.IsValid)
            {
                continue;
            }

            byDevice[binding.DeviceId] = NormalizeBinding(binding);
        }

        HashSet<HotkeyGesture> seenGestures = [];
        List<DeviceHotkeyBinding> cleaned = [];

        foreach (DeviceHotkeyBinding? binding in copy.Hotkeys)
        {
            if (binding is null || string.IsNullOrWhiteSpace(binding.DeviceId) || binding.Gesture is null || !binding.Gesture.IsValid)
            {
                continue;
            }

            DeviceHotkeyBinding normalized = NormalizeBinding(binding);
            if (byDevice.TryGetValue(binding.DeviceId, out DeviceHotkeyBinding? latest) &&
                latest == normalized &&
                seenGestures.Add(latest.Gesture))
            {
                cleaned.Add(latest);
            }
        }

        copy.Hotkeys = cleaned;
        return copy;
    }

    private static DeviceHotkeyBinding NormalizeBinding(DeviceHotkeyBinding binding)
    {
        string normalizedName = string.IsNullOrWhiteSpace(binding.LastKnownDeviceName)
            ? binding.DeviceId
            : binding.LastKnownDeviceName.Trim();

        AudioDeviceFlow flow = binding.Flow;
        if (flow == AudioDeviceFlow.Playback &&
            binding.DeviceId.StartsWith("{0.0.1.", StringComparison.OrdinalIgnoreCase))
        {
            flow = AudioDeviceFlow.Capture;
        }

        return binding with
        {
            LastKnownDeviceName = normalizedName,
            Flow = flow
        };
    }
}
