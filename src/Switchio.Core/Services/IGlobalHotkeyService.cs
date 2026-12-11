using Switchio.Core.Models;

namespace Switchio.Core.Services;

public sealed record HotkeyRegistrationResult(bool Succeeded, int ErrorCode = 0);

public sealed class HotkeyPressedEventArgs(int hotkeyId) : EventArgs
{
    public int HotkeyId { get; } = hotkeyId;
}

/// <summary>
/// Registers and listens for OS-wide global keyboard shortcuts.
/// </summary>
public interface IGlobalHotkeyService : IDisposable
{
    event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    HotkeyRegistrationResult Register(int id, HotkeyGesture gesture);

    void Unregister(int id);

    void UnregisterAll();
}
