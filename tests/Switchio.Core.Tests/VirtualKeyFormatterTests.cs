using Switchio.Core.Models;
using Switchio.Core.Services;
using Xunit;

namespace Switchio.Core.Tests;

public sealed class VirtualKeyFormatterTests
{
    [Fact]
    public void Format_CtrlZero_ReturnsExpectedLabel()
    {
        HotkeyGesture gesture = new(HotkeyModifiers.Control, 0x30);

        Assert.Equal("Ctrl + 0", gesture.ToDisplayString());
    }

    [Fact]
    public void Format_AllModifiersAndFunctionKey_PreservesStandardOrder()
    {
        HotkeyGesture gesture = new(
            HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift | HotkeyModifiers.Win,
            0x70);

        Assert.Equal("Ctrl + Alt + Shift + Win + F1", gesture.ToDisplayString());
    }

    [Fact]
    public void Format_NumpadKeys_FormatsReadableNames()
    {
        HotkeyGesture gesture = new(HotkeyModifiers.Alt, 0x61);

        Assert.Equal("Alt + Num 1", gesture.ToDisplayString());
    }

    [Theory]
    [InlineData(0x10, true)]
    [InlineData(0x11, true)]
    [InlineData(0x12, true)]
    [InlineData(0x5B, true)]
    [InlineData(0x5C, true)]
    [InlineData(0xA0, true)]
    [InlineData(0xA5, true)]
    [InlineData(0x30, false)]
    [InlineData(0x41, false)]
    [InlineData(0x70, false)]
    public void IsModifierKey_DetectsModifierVirtualKeys(int virtualKey, bool expected)
    {
        Assert.Equal(expected, VirtualKeyFormatter.IsModifierKey(virtualKey));
    }

    [Fact]
    public void HotkeyGesture_IsValid_ValidatesModifiersAndKeysCorrectly()
    {
        Assert.True(new HotkeyGesture(HotkeyModifiers.Control, 0x30).IsValid);
        Assert.True(new HotkeyGesture(HotkeyModifiers.None, 0x7C).IsValid); // F13 allowed standalone
        Assert.True(new HotkeyGesture(HotkeyModifiers.None, 0x87).IsValid); // F24 allowed standalone

        Assert.False(new HotkeyGesture(HotkeyModifiers.None, 0x30).IsValid);
        Assert.False(new HotkeyGesture(HotkeyModifiers.None, 0x41).IsValid);
        Assert.False(new HotkeyGesture(HotkeyModifiers.Control, 0x11).IsValid); // Modifier only
        Assert.False(new HotkeyGesture(HotkeyModifiers.Control, 0).IsValid);
    }
}
