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
    public void AssignHotkey_SupportsUnlimitedDevicesAcrossPlaybackAndCapture()
    {
        List<AudioDeviceInfo> devices = [];
        for (int i = 0; i < 15; i++)
        {
            AudioDeviceFlow flow = i < 8 ? AudioDeviceFlow.Playback : AudioDeviceFlow.Capture;
            devices.Add(new AudioDeviceInfo(
                Id: $"dev-{i}",
                Name: $"Device {i}",
                Description: $"Driver {i}",
                State: AudioDeviceState.Active,
                Kind: flow == AudioDeviceFlow.Capture ? AudioDeviceKind.Microphone : AudioDeviceKind.Speakers,
                Flow: flow,
                IsDefault: i is 0 or 8,
                IsDefaultCommunications: i is 0 or 8));
        }

        _audioService.SetDevices(devices);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        for (int i = 0; i < 15; i++)
        {
            AudioDeviceFlow flow = i < 8 ? AudioDeviceFlow.Playback : AudioDeviceFlow.Capture;
            HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x41 + i); // Ctrl+A .. Ctrl+O
            HotkeyAssignmentResult result = coordinator.AssignHotkey($"dev-{i}", $"Device {i}", flow, gesture);
            Assert.Equal(HotkeyAssignmentStatus.Success, result.Status);
        }

        Assert.Equal(15, _hotkeyService.RegisteredHotkeys.Count);

        // Switch playback device via hotkey
        _hotkeyService.SimulateHotkeyPressed(new HotkeyGesture(HotkeyModifiers.Control, 0x41 + 5));
        // Switch microphone via hotkey
        _hotkeyService.SimulateHotkeyPressed(new HotkeyGesture(HotkeyModifiers.Control, 0x41 + 12));

        AudioDeviceInfo? currentOutput = coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Playback);
        AudioDeviceInfo? currentMic = coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Capture);
        Assert.NotNull(currentOutput);
        Assert.NotNull(currentMic);
        Assert.Equal("dev-5", currentOutput.Id);
        Assert.Equal("dev-12", currentMic.Id);
    }

    [Fact]
    public void SwitchMicrophone_DoesNotAffectDefaultPlaybackDeviceAndViceVersa()
    {
        _audioService.SetDevices(
        [
            new("out-1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, true, true),
            new("out-2", "Headphones", "", AudioDeviceState.Active, AudioDeviceKind.Headphones, AudioDeviceFlow.Playback, false, false),
            new("mic-1", "Built-in Mic", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, true, true),
            new("mic-2", "Blue Yeti", "", AudioDeviceState.Active, AudioDeviceKind.Usb, AudioDeviceFlow.Capture, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        DeviceSwitchedEventArgs? switchedArgs = null;
        coordinator.DeviceSwitched += (_, args) => switchedArgs = args;

        HotkeyGesture micHotkey = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x4D);
        coordinator.AssignHotkey("mic-2", "Blue Yeti", AudioDeviceFlow.Capture, micHotkey);

        _hotkeyService.SimulateHotkeyPressed(micHotkey);

        Assert.Equal("mic-2", coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Capture)?.Id);
        Assert.Equal("out-1", coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Playback)?.Id);
        Assert.NotNull(switchedArgs);
        Assert.Equal(AudioDeviceFlow.Capture, switchedArgs.Device.Flow);
        Assert.Equal("mic-2", switchedArgs.Device.Id);
    }

    [Fact]
    public void AssignHotkey_WhenUsedByOutputOrMicrophone_ReturnsConflictWithoutOverwriting()
    {
        _audioService.SetDevices(
        [
            new("headset-out", "Headset Output", "", AudioDeviceState.Active, AudioDeviceKind.Headset, AudioDeviceFlow.Playback, true, true),
            new("yeti-mic", "Blue Yeti", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, true, true)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture ctrlZero = new(HotkeyModifiers.Control, 0x30);
        Assert.Equal(
            HotkeyAssignmentStatus.Success,
            coordinator.AssignHotkey("headset-out", "Headset Output", AudioDeviceFlow.Playback, ctrlZero).Status);

        HotkeyAssignmentResult crossFlowConflict = coordinator.AssignHotkey(
            "yeti-mic",
            "Blue Yeti",
            AudioDeviceFlow.Capture,
            ctrlZero);

        Assert.Equal(HotkeyAssignmentStatus.ConflictWithOtherDevice, crossFlowConflict.Status);
        Assert.Equal("headset-out", crossFlowConflict.ConflictingDeviceId);
        Assert.Equal("Headset Output", crossFlowConflict.ConflictingDeviceName);
        Assert.Equal(ctrlZero, coordinator.GetHotkeyForDevice("headset-out"));
        Assert.Null(coordinator.GetHotkeyForDevice("yeti-mic"));
    }

    [Fact]
    public void DisableHotkeysAndTemporaryPause_UnregistersAndRestoresHotkeys()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, true, true),
            new("m1", "USB Mic", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, true, true)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        coordinator.AssignHotkey("d1", "Speakers", AudioDeviceFlow.Playback, new HotkeyGesture(HotkeyModifiers.Control, 0x30));
        coordinator.AssignHotkey("m1", "USB Mic", AudioDeviceFlow.Capture, new HotkeyGesture(HotkeyModifiers.Control, 0x31));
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
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, true, true)
        ]);

        HotkeyGesture occupied = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x30);
        _hotkeyService.SetFailingGesture(occupied, 1409);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyAssignmentResult result = coordinator.AssignHotkey("d1", "Speakers", AudioDeviceFlow.Playback, occupied);

        Assert.Equal(HotkeyAssignmentStatus.SystemRegistrationFailed, result.Status);
        Assert.Equal(1409, result.SystemErrorCode);
        Assert.Equal(1409, coordinator.GetRegistrationErrorForDevice("d1"));
    }

    [Fact]
    public void SwitchToDevice_RespectsSwitchCommunicationsDeviceSetting()
    {
        _audioService.SetDevices(
        [
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, true, true),
            new("d2", "Headphones", "", AudioDeviceState.Active, AudioDeviceKind.Headphones, AudioDeviceFlow.Playback, false, false),
            new("m1", "Built-in Mic", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, true, true),
            new("m2", "USB Mic", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        coordinator.SwitchToDevice("d2");
        Assert.Single(_audioService.SwitchCalls);
        Assert.Equal(("d2", true), _audioService.SwitchCalls[0]);

        coordinator.UpdateSettings(s => s.SwitchCommunicationsDevice = false);
        coordinator.SwitchToDevice("m2");
        Assert.Equal(2, _audioService.SwitchCalls.Count);
        Assert.Equal(("m2", false), _audioService.SwitchCalls[1]);
    }

    [Fact]
    public void HotkeyPressed_ForUnavailableMicrophone_RaisesSwitchFailedWithCaptureFlow()
    {
        _audioService.SetDevices(
        [
            new("m1", "Built-in Mic", "", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, true, true),
            new("m2", "USB Headset Mic", "", AudioDeviceState.Unplugged, AudioDeviceKind.Headset, AudioDeviceFlow.Capture, false, false)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x35);
        coordinator.AssignHotkey("m2", "USB Headset Mic", AudioDeviceFlow.Capture, gesture);

        DeviceSwitchFailedEventArgs? failedArgs = null;
        coordinator.DeviceSwitchFailed += (_, args) => failedArgs = args;

        _hotkeyService.SimulateHotkeyPressed(gesture);

        Assert.NotNull(failedArgs);
        Assert.Equal("m2", failedArgs.DeviceId);
        Assert.Equal("USB Headset Mic", failedArgs.DeviceName);
        Assert.Equal(AudioDeviceFlow.Capture, failedArgs.Flow);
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
            new("d1", "Speakers", "", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, true, true)
        ]);

        using SwitchioCoordinator coordinator = CreateCoordinator();
        coordinator.Initialize();

        HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x39);
        coordinator.AssignHotkey("d1", "Speakers", AudioDeviceFlow.Playback, gesture);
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
