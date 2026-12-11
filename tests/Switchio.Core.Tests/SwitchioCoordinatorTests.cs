using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Switchio.Core.Tests.Fakes;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class SwitchioCoordinatorTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _settingsPath;
    private readonly FakeAudioDeviceService _audioService = new();
    private readonly FakeGlobalHotkeyService _hotkeyService = new();
    private readonly FakeStartupService _startupService = new();
    private readonly LocalizationService _localization = new(AppLanguage.English);
    private readonly JsonSettingsStore _settingsStore;

    public SwitchioCoordinatorTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"SwitchioCoordTests_{Guid.NewGuid():N}");
        _settingsPath = Path.Combine(_tempDirectory, "settings.json");
        _settingsStore = new JsonSettingsStore(_settingsPath);
    }

    [Fact]
    public void AssignHotkey_SupportsUnlimitedDevicesAndSwitchesToEachTarget()
    {
        List<AudioDeviceInfo> devices = [];
        for (int i = 0; i < 15; i++)
        {
            devices.Add(new AudioDeviceInfo(
                Id: $"dev-{i}",
                Name: $"Output {i}",
                Description: $"Driver {i}",
                State: AudioDeviceState.Active,
                Kind: AudioDeviceKind.Speakers,
                IsDefaultPlayback: i == 0,
                IsDefaultCommunications: i == 0));
        }

        _audioService.SetDevices(devices);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        for (int i = 0; i < 15; i++)
        {
            HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x41 + i); // Ctrl+A .. Ctrl+O
            HotkeyAssignmentResult result = coordinator.AssignHotkey($"dev-{i}", $"Output {i}", gesture);
            Assert.Equal(HotkeyAssignmentStatus.Success, result.Status);
        }

        Assert.Equal(15, _hotkeyService.RegisteredHotkeys.Count);

        HotkeyGesture targetGesture = new(HotkeyModifiers.Control, 0x41 + 12);
        _hotkeyService.SimulateHotkeyPressed(targetGesture);

        AudioDeviceInfo? current = coordinator.GetCurrentDefaultPlaybackDevice();
        Assert.NotNull(current);
        Assert.Equal("dev-12", current.Id);
    }

    [Fact]
    public void AssignHotkey_WhenUsedByAnotherDevice_ReturnsConflictWithoutOverwriting()
    {
        _audioService.SetDevices(
        [
            new("headset", "Headset", "", AudioDeviceState.Active, AudioDeviceKind.Headset, true, true),
            new("monitor", "Monitor", "", AudioDeviceState.Active, AudioDeviceKind.Monitor, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture ctrlZero = new(HotkeyModifiers.Control, 0x30);
        Assert.Equal(HotkeyAssignmentStatus.Success, coordinator.AssignHotkey("headset", "Headset", ctrlZero).Status);

        HotkeyAssignmentResult conflict = coordinator.AssignHotkey("monitor", "Monitor", ctrlZero);

        Assert.Equal(HotkeyAssignmentStatus.ConflictWithOtherDevice, conflict.Status);
        Assert.Equal("headset", conflict.ConflictingDeviceId);
        Assert.Equal("Headset", conflict.ConflictingDeviceName);
        Assert.Equal(ctrlZero, coordinator.GetHotkeyForDevice("headset"));
        Assert.Null(coordinator.GetHotkeyForDevice("monitor"));
    }

    [Fact]
    public void DisableHotkeysAndTemporaryPause_UnregistersAndRestoresHotkeys()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, true, true),
            new("d2", "Headphones", "", AudioDeviceState.Active, AudioDeviceKind.Headphones, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        coordinator.AssignHotkey("d1", "Speakers", new HotkeyGesture(HotkeyModifiers.Control, 0x30));
        coordinator.AssignHotkey("d2", "Headphones", new HotkeyGesture(HotkeyModifiers.Control, 0x31));
        Assert.Equal(2, _hotkeyService.RegisteredHotkeys.Count);

        coordinator.SetHotkeysTemporarilyPaused(true);
        Assert.Empty(_hotkeyService.RegisteredHotkeys);

        coordinator.SetHotkeysTemporarilyPaused(false);
        Assert.Equal(2, _hotkeyService.RegisteredHotkeys.Count);

        coordinator.UpdateSettings(s => s.DisableHotkeys = true);
        Assert.Empty(_hotkeyService.RegisteredHotkeys);

        coordinator.UpdateSettings(s => s.DisableHotkeys = false);
        Assert.Equal(2, _hotkeyService.RegisteredHotkeys.Count);
    }

    [Fact]
    public void AssignHotkey_WhenOsRegistrationFails_RecordsErrorCode()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, true, true)
        ]);

        HotkeyGesture occupied = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x30);
        _hotkeyService.SetFailingGesture(occupied, 1409);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyAssignmentResult result = coordinator.AssignHotkey("d1", "Speakers", occupied);

        Assert.Equal(HotkeyAssignmentStatus.SystemRegistrationFailed, result.Status);
        Assert.Equal(1409, result.SystemErrorCode);
        Assert.Equal(1409, coordinator.GetRegistrationErrorForDevice("d1"));
    }

    [Fact]
    public void SwitchToDevice_RespectsSwitchCommunicationsDeviceSetting()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, true, true),
            new("d2", "Headphones", "", AudioDeviceState.Active, AudioDeviceKind.Headphones, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        coordinator.SwitchToDevice("d2");
        Assert.Single(_audioService.SwitchCalls);
        Assert.Equal(("d2", true), _audioService.SwitchCalls[0]);

        coordinator.UpdateSettings(s => s.SwitchCommunicationsDevice = false);
        coordinator.SwitchToDevice("d1");
        Assert.Equal(2, _audioService.SwitchCalls.Count);
        Assert.Equal(("d1", false), _audioService.SwitchCalls[1]);
    }

    [Fact]
    public void HotkeyPressed_ForUnavailableDevice_RaisesSwitchFailedWithoutSwitching()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, true, true),
            new("d2", "USB Headset", "", AudioDeviceState.Unplugged, AudioDeviceKind.Headset, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x35);
        coordinator.AssignHotkey("d2", "USB Headset", gesture);

        DeviceSwitchFailedEventArgs? failedArgs = null;
        coordinator.DeviceSwitchFailed += (_, args) => failedArgs = args;

        _hotkeyService.SimulateHotkeyPressed(gesture);

        Assert.NotNull(failedArgs);
        Assert.Equal("d2", failedArgs.DeviceId);
        Assert.Equal("USB Headset", failedArgs.DeviceName);
        Assert.Empty(_audioService.SwitchCalls);
    }

    [Fact]
    public void UpdateSettings_SyncsStartupRegistryAndLanguageLive()
    {
        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        coordinator.UpdateSettings(s =>
        {
            s.StartWithWindows = true;
            s.Language = AppLanguage.PortugueseBrazil;
        });

        Assert.True(_startupService.Enabled);
        Assert.Equal(LocalizationCatalog.PortugueseBrazilCulture, _localization.ActiveCultureCode);

        coordinator.UpdateSettings(s =>
        {
            s.StartWithWindows = false;
            s.Language = AppLanguage.English;
        });

        Assert.False(_startupService.Enabled);
        Assert.Equal(LocalizationCatalog.EnglishCulture, _localization.ActiveCultureCode);
    }

    [Fact]
    public void RemoveHotkey_UnregistersAndPersistsRemoval()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, true, true)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x39);
        coordinator.AssignHotkey("d1", "Speakers", gesture);
        Assert.Single(_hotkeyService.RegisteredHotkeys);

        coordinator.RemoveHotkey("d1");

        Assert.Empty(_hotkeyService.RegisteredHotkeys);
        Assert.Null(coordinator.GetHotkeyForDevice("d1"));
        Assert.Empty(_settingsStore.Load().Hotkeys);
    }

    private SwitchioCoordinator CreateCoordinator()
    {
        return new SwitchioCoordinator(
            _audioService,
            _hotkeyService,
            _settingsStore,
            _startupService,
            _localization);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
