namespace Switchio.Core.Models;

/// <summary>
/// Modifier flags matching Win32 RegisterHotKey MOD_* constants.
/// </summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008
}
