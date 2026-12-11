using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Switchio.Core.Models;
using Switchio.Core.Services;

namespace Switchio.App.Controls;

public sealed class HotkeyRecordedEventArgs(HotkeyGesture gesture) : EventArgs
{
    public HotkeyGesture Gesture { get; } = gesture;
}

public partial class HotkeyRecorderBox : UserControl
{
    public static readonly DependencyProperty HotkeyProperty =
        DependencyProperty.Register(
            nameof(Hotkey),
            typeof(HotkeyGesture),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata(null, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty IsRecordingProperty =
        DependencyProperty.Register(
            nameof(IsRecording),
            typeof(bool),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata(false, OnIsRecordingChanged));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(
            nameof(PlaceholderText),
            typeof(string),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata("Click to record shortcut", OnVisualStatePropertyChanged));

    public static readonly DependencyProperty RecordingPromptTextProperty =
        DependencyProperty.Register(
            nameof(RecordingPromptText),
            typeof(string),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata("Press keys (Esc cancels)...", OnVisualStatePropertyChanged));

    public static readonly DependencyProperty ClearTooltipTextProperty =
        DependencyProperty.Register(
            nameof(ClearTooltipText),
            typeof(string),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata("Remove shortcut"));

    public static readonly DependencyProperty HasErrorProperty =
        DependencyProperty.Register(
            nameof(HasError),
            typeof(bool),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata(false));

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(
            nameof(DisplayText),
            typeof(string),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata("Click to record shortcut"));

    public static readonly DependencyProperty HasHotkeyProperty =
        DependencyProperty.Register(
            nameof(HasHotkey),
            typeof(bool),
            typeof(HotkeyRecorderBox),
            new PropertyMetadata(false));

    public HotkeyRecorderBox()
    {
        InitializeComponent();
        UpdateComputedProperties();
    }

    public event EventHandler<HotkeyRecordedEventArgs>? HotkeyCommitted;

    public event EventHandler? HotkeyCleared;

    public event EventHandler<bool>? RecordingChanged;

    public event EventHandler? InvalidHotkeyPressed;

    public HotkeyGesture? Hotkey
    {
        get => (HotkeyGesture?)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    public bool IsRecording
    {
        get => (bool)GetValue(IsRecordingProperty);
        set => SetValue(IsRecordingProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string RecordingPromptText
    {
        get => (string)GetValue(RecordingPromptTextProperty);
        set => SetValue(RecordingPromptTextProperty, value);
    }

    public string ClearTooltipText
    {
        get => (string)GetValue(ClearTooltipTextProperty);
        set => SetValue(ClearTooltipTextProperty, value);
    }

    public bool HasError
    {
        get => (bool)GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    public string DisplayText
    {
        get => (string)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextProperty, value);
    }

    public bool HasHotkey
    {
        get => (bool)GetValue(HasHotkeyProperty);
        private set => SetValue(HasHotkeyProperty, value);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        Key actualKey = UnwrapKey(e);
        if (actualKey == Key.None)
        {
            return;
        }

        ModifierKeys modifiers = Keyboard.Modifiers;

        if (!IsRecording)
        {
            if (actualKey is Key.Enter or Key.Space && modifiers == ModifierKeys.None)
            {
                IsRecording = true;
                e.Handled = true;
            }
            else if (actualKey is Key.Back or Key.Delete && modifiers == ModifierKeys.None && Hotkey is not null)
            {
                HotkeyCleared?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }

            return;
        }

        e.Handled = true;

        if (actualKey == Key.Escape && modifiers == ModifierKeys.None)
        {
            IsRecording = false;
            return;
        }

        if (actualKey is Key.Back or Key.Delete && modifiers == ModifierKeys.None)
        {
            IsRecording = false;
            HotkeyCleared?.Invoke(this, EventArgs.Empty);
            return;
        }

        int virtualKey = KeyInterop.VirtualKeyFromKey(actualKey);
        if (virtualKey <= 0 || VirtualKeyFormatter.IsModifierKey(virtualKey))
        {
            return;
        }

        HotkeyGesture gesture = new(ConvertModifiers(modifiers), virtualKey);
        if (!gesture.IsValid)
        {
            InvalidHotkeyPressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsRecording = false;
        HotkeyCommitted?.Invoke(this, new HotkeyRecordedEventArgs(gesture));
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (IsRecording)
        {
            IsRecording = false;
        }
    }

    private void OnBorderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ClearButton.IsMouseOver)
        {
            return;
        }

        Focus();
        Keyboard.Focus(this);
        IsRecording = true;
        e.Handled = true;
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        IsRecording = false;
        HotkeyCleared?.Invoke(this, EventArgs.Empty);
    }

    private static void OnIsRecordingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyRecorderBox control)
        {
            control.UpdateComputedProperties();
            control.RecordingChanged?.Invoke(control, (bool)e.NewValue);
        }
    }

    private static void OnVisualStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyRecorderBox control)
        {
            control.UpdateComputedProperties();
        }
    }

    private void UpdateComputedProperties()
    {
        if (IsRecording)
        {
            DisplayText = RecordingPromptText;
            HasHotkey = false;
        }
        else if (Hotkey is not null)
        {
            DisplayText = Hotkey.ToDisplayString();
            HasHotkey = true;
        }
        else
        {
            DisplayText = PlaceholderText;
            HasHotkey = false;
        }
    }

    private static Key UnwrapKey(KeyEventArgs e)
    {
        return e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };
    }

    private static HotkeyModifiers ConvertModifiers(ModifierKeys modifiers)
    {
        HotkeyModifiers result = HotkeyModifiers.None;

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            result |= HotkeyModifiers.Control;
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            result |= HotkeyModifiers.Alt;
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            result |= HotkeyModifiers.Shift;
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            result |= HotkeyModifiers.Win;
        }

        return result;
    }
}
