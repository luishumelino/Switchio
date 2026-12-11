using Switchio.Core.Services;

namespace Switchio.Core.Models;

/// <summary>
/// Represents a global keyboard shortcut consisting of modifier flags and a Win32 virtual key code.
/// </summary>
public sealed record HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    private const int VkF13 = 0x7C;
    private const int VkF24 = 0x87;

    /// <summary>
    /// Gets whether the gesture is valid for global registration.
    /// Requires a non-modifier virtual key and at least one modifier key,
    /// except for extended function keys (F13-F24) which may be bound standalone.
    /// </summary>
    public bool IsValid
    {
        get
        {
            if (VirtualKey <= 0 || VirtualKeyFormatter.IsModifierKey(VirtualKey))
            {
                return false;
            }

            if (Modifiers != HotkeyModifiers.None)
            {
                return true;
            }

            return VirtualKey is >= VkF13 and <= VkF24;
        }
    }

    public string ToDisplayString() => VirtualKeyFormatter.Format(Modifiers, VirtualKey);

    public override string ToString() => ToDisplayString();
}
