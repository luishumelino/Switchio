using Switchio.Core.Models;
using Switchio.Core.Services;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class DeviceFilterServiceTests
{
    private static readonly IReadOnlyList<AudioDeviceInfo> SampleDevices =
    [
        new("id-speakers", "Speakers", "Realtek High Definition Audio", AudioDeviceState.Active, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, false, false),
        new("id-headphones", "Headphones", "HyperX Cloud II", AudioDeviceState.Active, AudioDeviceKind.Headphones, AudioDeviceFlow.Playback, true, true),
        new("id-disabled", "Line Out", "Disabled Output", AudioDeviceState.Disabled, AudioDeviceKind.Speakers, AudioDeviceFlow.Playback, false, false),
        new("id-unplugged", "Monitor Audio", "LG UltraGear HDMI", AudioDeviceState.Unplugged, AudioDeviceKind.Monitor, AudioDeviceFlow.Playback, false, false),
        new("mic-desk", "Blue Yeti", "USB Condenser Microphone", AudioDeviceState.Active, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, false, false),
        new("mic-headset", "Headset Microphone", "HyperX Cloud II", AudioDeviceState.Active, AudioDeviceKind.Headset, AudioDeviceFlow.Capture, true, true),
        new("mic-disabled", "Line In", "Disabled Mic", AudioDeviceState.Disabled, AudioDeviceKind.Microphone, AudioDeviceFlow.Capture, false, false)
    ];

    [Fact]
    public void FilterAndSort_DefaultSettings_HidesDisabledAndDisconnectedAndSortsDefaultFirst()
    {
        AppSettings settings = new();

        IReadOnlyList<AudioDeviceInfo> result = DeviceFilterService.FilterAndSort(
            SampleDevices,
            settings.Hotkeys,
            settings,
            AudioDeviceFlow.Playback);

        Assert.Equal(2, result.Count);
        Assert.Equal("id-headphones", result[0].Id);
        Assert.Equal("id-speakers", result[1].Id);
    }

    [Fact]
    public void FilterAndSort_ShowDisabledDevices_IncludesDisabledAfterActive()
    {
        AppSettings settings = new() { ShowDisabledDevices = true };

        IReadOnlyList<AudioDeviceInfo> result = DeviceFilterService.FilterAndSort(
            SampleDevices,
            settings.Hotkeys,
            settings,
            AudioDeviceFlow.Playback);

        Assert.Equal(3, result.Count);
        Assert.Equal("id-disabled", result[2].Id);
    }

    [Fact]
    public void FilterAndSort_ShowDisconnectedDevices_SeparatesPlaybackAndCaptureRememberedDevices()
    {
        List<DeviceHotkeyBinding> savedBindings =
        [
            new("id-unplugged", "Monitor Audio", new HotkeyGesture(HotkeyModifiers.Control, 0x32), AudioDeviceFlow.Playback),
            new("id-remembered", "Sony WH-1000XM5", new HotkeyGesture(HotkeyModifiers.Control, 0x33), AudioDeviceFlow.Playback),
            new("mic-remembered", "Shure MV7", new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x31), AudioDeviceFlow.Capture)
        ];

        AppSettings settings = new()
        {
            ShowDisconnectedDevices = true,
            Hotkeys = savedBindings
        };

        IReadOnlyList<AudioDeviceInfo> playback = DeviceFilterService.FilterAndSort(
            SampleDevices,
            savedBindings,
            settings,
            AudioDeviceFlow.Playback);

        IReadOnlyList<AudioDeviceInfo> capture = DeviceFilterService.FilterAndSort(
            SampleDevices,
            savedBindings,
            settings,
            AudioDeviceFlow.Capture);

        Assert.Equal(4, playback.Count);
        Assert.Equal("id-unplugged", playback[2].Id);
        Assert.Equal("id-remembered", playback[3].Id);
        Assert.Equal(AudioDeviceState.NotPresent, playback[3].State);
        Assert.DoesNotContain(playback, d => d.Id == "mic-remembered");

        Assert.Equal(3, capture.Count);
        Assert.Equal("mic-headset", capture[0].Id);
        Assert.Equal("mic-desk", capture[1].Id);
        Assert.Equal("mic-remembered", capture[2].Id);
        Assert.Equal(AudioDeviceFlow.Capture, capture[2].Flow);
        Assert.Equal(AudioDeviceKind.Microphone, capture[2].Kind);
        Assert.Equal("Shure MV7", capture[2].Name);
    }

    [Fact]
    public void FilterAndSort_SearchQuery_MatchesNameDescriptionOrAssignedHotkeyForFlow()
    {
        List<DeviceHotkeyBinding> savedBindings =
        [
            new("id-speakers", "Speakers", new HotkeyGesture(HotkeyModifiers.Control, 0x31), AudioDeviceFlow.Playback),
            new("id-headphones", "Headphones", new HotkeyGesture(HotkeyModifiers.Control, 0x30), AudioDeviceFlow.Playback),
            new("mic-desk", "Blue Yeti", new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x4D), AudioDeviceFlow.Capture)
        ];

        AppSettings settings = new() { Hotkeys = savedBindings };

        IReadOnlyList<AudioDeviceInfo> byHotkey = DeviceFilterService.FilterAndSort(
            SampleDevices,
            savedBindings,
            settings,
            AudioDeviceFlow.Playback,
            "Ctrl + 1");

        IReadOnlyList<AudioDeviceInfo> micByHotkey = DeviceFilterService.FilterAndSort(
            SampleDevices,
            savedBindings,
            settings,
            AudioDeviceFlow.Capture,
            "Ctrl + Alt + M");

        IReadOnlyList<AudioDeviceInfo> byDesc = DeviceFilterService.FilterAndSort(
            SampleDevices,
            savedBindings,
            settings,
            AudioDeviceFlow.Playback,
            "HyperX");

        Assert.Single(byHotkey);
        Assert.Equal("id-speakers", byHotkey[0].Id);

        Assert.Single(micByHotkey);
        Assert.Equal("mic-desk", micByHotkey[0].Id);

        Assert.Single(byDesc);
        Assert.Equal("id-headphones", byDesc[0].Id);
    }
}
