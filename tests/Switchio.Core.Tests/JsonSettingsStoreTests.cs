using Switchio.Core.Models;
using Switchio.Core.Services;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _settingsPath;

    public JsonSettingsStoreTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"SwitchioTests_{Guid.NewGuid():N}");
        _settingsPath = Path.Combine(_tempDirectory, "settings.json");
    }

    [Fact]
    public void Load_WhenFileDoesNotExist_ReturnsDefaultSettings()
    {
        JsonSettingsStore store = new(_settingsPath);

        AppSettings settings = store.Load();

        Assert.False(settings.StartWithWindows);
        Assert.False(settings.StartMinimized);
        Assert.False(settings.DisableHotkeys);
        Assert.False(settings.ShowDisabledDevices);
        Assert.False(settings.ShowDisconnectedDevices);
        Assert.Equal(CloseBehavior.MinimizeToTray, settings.CloseBehavior);
        Assert.True(settings.ShowSwitchNotification);
        Assert.True(settings.SwitchCommunicationsDevice);
        Assert.Equal(AppLanguage.Auto, settings.Language);
        Assert.Empty(settings.Hotkeys);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllPropertiesAndMixedPlaybackCaptureBindings()
    {
        JsonSettingsStore store = new(_settingsPath);
        AppSettings original = new()
        {
            StartWithWindows = true,
            StartMinimized = true,
            DisableHotkeys = true,
            ShowDisabledDevices = true,
            ShowDisconnectedDevices = true,
            CloseBehavior = CloseBehavior.ExitApplication,
            ShowSwitchNotification = false,
            SwitchCommunicationsDevice = false,
            Language = AppLanguage.PortugueseBrazil
        };

        for (int i = 0; i < 12; i++)
        {
            AudioDeviceFlow flow = i % 2 == 0 ? AudioDeviceFlow.Playback : AudioDeviceFlow.Capture;
            original.Hotkeys.Add(new DeviceHotkeyBinding(
                DeviceId: $"dev-{i}",
                LastKnownDeviceName: $"Audio Device {i}",
                Gesture: new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x30 + (i % 10) + (i >= 10 ? 0x11 : 0)),
                Flow: flow));
        }

        store.Save(original);
        AppSettings loaded = store.Load();

        Assert.True(loaded.StartWithWindows);
        Assert.True(loaded.StartMinimized);
        Assert.True(loaded.DisableHotkeys);
        Assert.True(loaded.ShowDisabledDevices);
        Assert.True(loaded.ShowDisconnectedDevices);
        Assert.Equal(CloseBehavior.ExitApplication, loaded.CloseBehavior);
        Assert.False(loaded.ShowSwitchNotification);
        Assert.False(loaded.SwitchCommunicationsDevice);
        Assert.Equal(AppLanguage.PortugueseBrazil, loaded.Language);
        Assert.Equal(12, loaded.Hotkeys.Count);
        Assert.Equal(AudioDeviceFlow.Playback, loaded.Hotkeys[0].Flow);
        Assert.Equal(AudioDeviceFlow.Capture, loaded.Hotkeys[1].Flow);
        Assert.Equal("Audio Device 11", loaded.Hotkeys[11].LastKnownDeviceName);

        // Verify no leftover temp files remain after atomic move.
        Assert.Empty(Directory.GetFiles(_tempDirectory, "*.tmp"));
    }

    [Fact]
    public void Load_LegacyV01JsonWithoutFlowProperty_DefaultsToPlaybackAndInfersCaptureEndpointIds()
    {
        Directory.CreateDirectory(_tempDirectory);
        string legacyJson = """
        {
          "closeBehavior": "minimizeToTray",
          "hotkeys": [
            {
              "deviceId": "{0.0.0.00000000}.{11111111-1111-1111-1111-111111111111}",
              "lastKnownDeviceName": "Headphones",
              "gesture": { "modifiers": "control", "virtualKey": 48 }
            },
            {
              "deviceId": "{0.0.1.00000000}.{22222222-2222-2222-2222-222222222222}",
              "lastKnownDeviceName": "USB Mic",
              "gesture": { "modifiers": "control", "virtualKey": 49 }
            }
          ]
        }
        """;
        File.WriteAllText(_settingsPath, legacyJson);

        JsonSettingsStore store = new(_settingsPath);
        AppSettings loaded = store.Load();

        Assert.Equal(2, loaded.Hotkeys.Count);
        Assert.Equal(AudioDeviceFlow.Playback, loaded.Hotkeys[0].Flow);
        Assert.Equal(AudioDeviceFlow.Capture, loaded.Hotkeys[1].Flow);
    }

    [Fact]
    public void Load_WhenJsonIsCorrupt_FallsBackToDefaults()
    {
        Directory.CreateDirectory(_tempDirectory);
        File.WriteAllText(_settingsPath, "{ not valid json !!!");

        JsonSettingsStore store = new(_settingsPath);
        AppSettings loaded = store.Load();

        Assert.Equal(CloseBehavior.MinimizeToTray, loaded.CloseBehavior);
        Assert.Empty(loaded.Hotkeys);
    }

    [Fact]
    public void Load_SanitizesInvalidAndDuplicateBindings()
    {
        Directory.CreateDirectory(_tempDirectory);
        JsonSettingsStore store = new(_settingsPath);

        AppSettings raw = new()
        {
            Hotkeys =
            [
                new DeviceHotkeyBinding("", "Empty ID", new HotkeyGesture(HotkeyModifiers.Control, 0x30)),
                new DeviceHotkeyBinding("dev-invalid", "Invalid Gesture", new HotkeyGesture(HotkeyModifiers.None, 0x41)),
                new DeviceHotkeyBinding("dev-1", "Device 1 Old", new HotkeyGesture(HotkeyModifiers.Control, 0x30)),
                new DeviceHotkeyBinding("dev-2", "Device 2", new HotkeyGesture(HotkeyModifiers.Control, 0x30)),
                new DeviceHotkeyBinding("dev-1", "Device 1 Updated", new HotkeyGesture(HotkeyModifiers.Control, 0x31))
            ]
        };

        store.Save(raw);
        AppSettings loaded = store.Load();

        Assert.Equal(2, loaded.Hotkeys.Count);
        Assert.Contains(loaded.Hotkeys, b => b.DeviceId == "dev-2" && b.Gesture == new HotkeyGesture(HotkeyModifiers.Control, 0x30));
        Assert.Contains(loaded.Hotkeys, b => b.DeviceId == "dev-1" && b.Gesture == new HotkeyGesture(HotkeyModifiers.Control, 0x31));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
