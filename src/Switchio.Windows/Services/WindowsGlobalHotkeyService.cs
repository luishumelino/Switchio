using System.ComponentModel;
using System.Runtime.InteropServices;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Switchio.Windows.Interop;

namespace Switchio.Windows.Services;

/// <summary>
/// Registers and listens for system-wide Win32 hotkeys using a dedicated message-only window.
/// Must be constructed on the UI thread whose message loop pumps WM_HOTKEY.
/// </summary>
public sealed class WindowsGlobalHotkeyService : IGlobalHotkeyService
{
    private readonly HashSet<int> _registeredIds = [];
    private readonly string _className;
    private readonly IntPtr _moduleHandle;
    private readonly Win32Interop.WndProcDelegate _wndProcDelegate;
    private IntPtr _hwnd;
    private bool _disposed;

    public WindowsGlobalHotkeyService()
    {
        _className = $"SwitchioHotkeyWindow_{Guid.NewGuid():N}";
        _moduleHandle = Win32Interop.GetModuleHandleW(null);
        _wndProcDelegate = WndProc;

        Win32Interop.WNDCLASSEXW wndClass = new()
        {
            cbSize = (uint)Marshal.SizeOf<Win32Interop.WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcDelegate),
            hInstance = _moduleHandle,
            lpszClassName = _className
        };

        ushort atom = Win32Interop.RegisterClassExW(ref wndClass);
        if (atom == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to register hotkey window class.");
        }

        _hwnd = Win32Interop.CreateWindowExW(
            dwExStyle: 0,
            lpClassName: _className,
            lpWindowName: "SwitchioHotkeyListener",
            dwStyle: 0,
            x: 0,
            y: 0,
            nWidth: 0,
            nHeight: 0,
            hWndParent: Win32Interop.HWND_MESSAGE,
            hMenu: IntPtr.Zero,
            hInstance: _moduleHandle,
            lpParam: IntPtr.Zero);

        if (_hwnd == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            Win32Interop.UnregisterClassW(_className, _moduleHandle);
            throw new Win32Exception(error, "Failed to create hotkey message-only window.");
        }
    }

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public HotkeyRegistrationResult Register(int id, HotkeyGesture gesture)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(gesture);

        if (_hwnd == IntPtr.Zero || !gesture.IsValid)
        {
            return new HotkeyRegistrationResult(false, -1);
        }

        if (_registeredIds.Contains(id))
        {
            Unregister(id);
        }

        uint modifiers = (uint)gesture.Modifiers | Win32Interop.MOD_NOREPEAT;
        bool ok = Win32Interop.RegisterHotKey(_hwnd, id, modifiers, (uint)gesture.VirtualKey);

        if (ok)
        {
            _registeredIds.Add(id);
            return new HotkeyRegistrationResult(true, 0);
        }

        int errorCode = Marshal.GetLastWin32Error();
        return new HotkeyRegistrationResult(false, errorCode);
    }

    public void Unregister(int id)
    {
        if (_disposed || _hwnd == IntPtr.Zero)
        {
            return;
        }

        if (_registeredIds.Remove(id))
        {
            Win32Interop.UnregisterHotKey(_hwnd, id);
        }
    }

    public void UnregisterAll()
    {
        if (_hwnd == IntPtr.Zero)
        {
            _registeredIds.Clear();
            return;
        }

        foreach (int id in _registeredIds.ToArray())
        {
            Win32Interop.UnregisterHotKey(_hwnd, id);
        }

        _registeredIds.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        UnregisterAll();
        _disposed = true;

        if (_hwnd != IntPtr.Zero)
        {
            Win32Interop.DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }

        Win32Interop.UnregisterClassW(_className, _moduleHandle);
        GC.KeepAlive(_wndProcDelegate);
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == Win32Interop.WM_HOTKEY && !_disposed)
        {
            int hotkeyId = wParam.ToInt32();
            HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(hotkeyId));
            return IntPtr.Zero;
        }

        return Win32Interop.DefWindowProcW(hWnd, msg, wParam, lParam);
    }
}
