using System;
using System.Windows;
using System.Windows.Controls;
using Switchio.App.Controls;
using Switchio.App.ViewModels;

namespace Switchio.App.Views;

public partial class DevicesView : UserControl
{
    public DevicesView()
    {
        InitializeComponent();
    }

    private DevicesViewModel? ViewModel => DataContext as DevicesViewModel;

    private void OnHotkeyCommitted(object sender, HotkeyRecordedEventArgs e)
    {
        if (ViewModel is null || sender is not FrameworkElement element || element.DataContext is not DeviceItemViewModel item)
        {
            return;
        }

        ViewModel.AssignHotkey(item, e.Gesture);
    }

    private void OnHotkeyCleared(object? sender, EventArgs e)
    {
        if (ViewModel is null || sender is not FrameworkElement element || element.DataContext is not DeviceItemViewModel item)
        {
            return;
        }

        ViewModel.ClearHotkey(item);
    }

    private void OnHotkeyRecordingChanged(object? sender, bool isRecording)
    {
        ViewModel?.SetRecordingState(isRecording);
    }

    private void OnInvalidHotkeyPressed(object? sender, EventArgs e)
    {
        ViewModel?.NotifyInvalidHotkey();
    }

    private void OnSwitchDeviceButtonClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null || sender is not FrameworkElement element || element.DataContext is not DeviceItemViewModel item)
        {
            return;
        }

        ViewModel.SwitchDeviceCommand.Execute(item);
    }
}
