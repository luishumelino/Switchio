using Switchio.Core.Models;
using Switchio.Core.Services;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class DeviceFilterServiceTests
{
    private static readonly IReadOnlyList<AudioDeviceInfo> SampleDevices =
    [
        new("id-speakers", "Speakers", "Realtek High Definition Audio", AudioDeviceState.Active, AudioDeviceKind.Speakers, false, false),
        new("id-headphones", "Headphones", "HyperX Cloud II", AudioDeviceState.Active, AudioDeviceKind.Headphones, true, true),
        new("id-disabled", "Line Out", "Disabled Output", AudioDeviceState.Disabled, AudioDeviceKind.Speakers, false, false),
        new("id-unplugged", "Monitor Audio", "LG UltraGear HDMI", AudioDeviceState.Unplugged, AudioDeviceKind.Monitor, false, false)
    ];

    [Fact]
    public void FilterAndSort_DefaultSettings_HidesDisabledAndDisconnectedAndSortsDefaultFirst()
    {
        AppSettings settings = new();

        IReadOnlyList<AudioDeviceInfo> result = DeviceFilterService.FilterAndSort(SampleDevices, settings.Hotkeys, settings);

        Assert.Equal(2, result.Count);
        Assert.Equal("id-headphones", result[0].Id);
        Assert.Equal("id-speakers", result[1].Id);
    }

    [Fact]
    public void FilterAndSort_ShowDisabledDevices_IncludesDisabledAfterActive()
    {
        AppSettings settings = new() { ShowDisabledDevices = true };

        IReadOnlyList<AudioDeviceInfo> result = DeviceFilterService.FilterAndSort(SampleDevices, settings.Hotkeys, settings);

        Assert.Equal(3, result.Count);
        Assert.Equal("id-disabled", result[2].Id);
    }

    [Fact]
    public void FilterAndSort_ShowDisconnectedDevices_IncludesUnpluggedAndRememberedSavedDevices()
    {
        List<DeviceHotkeyBinding> savedBindings =
        [
            new("id-unplugged", "Monitor Audio", new HotkeyGesture(HotkeyModifiers.Control, 0x32)),
            new("id-remembered", "Sony WH-1000XM5", new HotkeyGesture(HotkeyModifiers.Control, 0x33))
        ];

        AppSettings settings = new()
        {
            ShowDisconnectedDevices = true,
            Hotkeys = savedBindings
        };

        IReadOnlyList<AudioDeviceInfo> result = DeviceFilterService.FilterAndSort(SampleDevices, savedBindings, settings);

        Assert.Equal(4, result.Count);
        Assert.Equal("id-unplugged", result[2].Id);
        Assert.Equal("id-remembered", result[3].Id);
        Assert.Equal(AudioDeviceState.NotPresent, result[3].State);
        Assert.Equal("Sony WH-1000XM5", result[3].Name);
    }

    [Fact]
    public void FilterAndSort_SearchQuery_MatchesNameDescriptionOrAssignedHotkey()
    {
        List<DeviceHotkeyBinding> savedBindings =
        [
            new("id-speakers", "Speakers", new HotkeyGesture(HotkeyModifiers.Control, 0x31)),
            new("id-headphones", "Headphones", new HotkeyGesture(HotkeyModifiers.Control, 0x30))
        ];

        AppSettings settings = new() { Hotkeys = savedBindings };

        IReadOnlyList<AudioDeviceInfo> byHotkey = DeviceFilterService.FilterAndSort(SampleDevices, savedBindings, settings, "Ctrl + 1");
        IReadOnlyList<AudioDeviceInfo> byDesc = DeviceFilterService.FilterAndSort(SampleDevices, savedBindings, settings, "HyperX");

        Assert.Single(byHotkey);
        Assert.Equal("id-speakers", byHotkey[0].Id);

        Assert.Single(byDesc);
        Assert.Equal("id-headphones", byDesc[0].Id);
    }
}
