using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Switchio.App.Converters;
using Switchio.Core.Models;
using Switchio.Windows.Interop;
using Wpf.Ui.Controls;

namespace Switchio.App.Views;

public partial class SwitchOsdWindow : Window
{
    private readonly DispatcherTimer _hideTimer;

    public SwitchOsdWindow()
    {
        InitializeComponent();

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1800)
        };
        _hideTimer.Tick += OnHideTimerTick;
    }

    public void ShowSuccess(
        string title,
        string deviceName,
        string hotkeyLabel,
        AudioDeviceKind deviceKind,
        AudioDeviceFlow deviceFlow = AudioDeviceFlow.Playback)
    {
        TitleText.Text = title;
        BodyText.Text = deviceName;
        OsdIcon.Symbol = AudioDeviceKindToSymbolConverter.Resolve(deviceKind, AudioDeviceState.Active, deviceFlow);

        if (TryFindResource("AccentFillColorDefaultBrush") is Brush accentBrush)
        {
            IconBadge.Background = accentBrush;
        }

        ShowWithHotkey(hotkeyLabel);
    }

    public void ShowError(string title, string message, string hotkeyLabel)
    {
        TitleText.Text = title;
        BodyText.Text = message;
        OsdIcon.Symbol = SymbolRegular.ErrorCircle24;

        if (TryFindResource("SystemFillColorCriticalBrush") is Brush criticalBrush)
        {
            IconBadge.Background = criticalBrush;
        }

        ShowWithHotkey(hotkeyLabel);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            nint exStyle = Win32Interop.GetWindowLongPtr(hwnd, Win32Interop.GWL_EXSTYLE);
            nint updated = exStyle |
                           Win32Interop.WS_EX_NOACTIVATE |
                           Win32Interop.WS_EX_TOOLWINDOW |
                           Win32Interop.WS_EX_TRANSPARENT;
            Win32Interop.SetWindowLongPtr(hwnd, Win32Interop.GWL_EXSTYLE, updated);
        }
    }

    private void ShowWithHotkey(string hotkeyLabel)
    {
        HotkeyText.Text = hotkeyLabel;
        HotkeyPill.Visibility = string.IsNullOrWhiteSpace(hotkeyLabel)
            ? Visibility.Collapsed
            : Visibility.Visible;

        BeginAnimation(OpacityProperty, null);

        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }

        UpdateLayout();
        PositionBottomRight();

        DoubleAnimation fadeIn = new(Opacity, 1.0, TimeSpan.FromMilliseconds(140));
        BeginAnimation(OpacityProperty, fadeIn);

        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void PositionBottomRight()
    {
        Rect workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 8;
        Top = workArea.Bottom - ActualHeight - 8;
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();

        DoubleAnimation fadeOut = new(Opacity, 0.0, TimeSpan.FromMilliseconds(240));
        fadeOut.Completed += (_, _) =>
        {
            if (Opacity <= 0.05)
            {
                Hide();
            }
        };
        BeginAnimation(OpacityProperty, fadeOut);
    }
}
