using System;
using System.Globalization;
using System.Windows.Data;
using Switchio.Core.Models;
using Wpf.Ui.Controls;

namespace Switchio.App.Converters;

public sealed class AudioDeviceKindToSymbolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is AudioDeviceInfo info)
        {
            return Resolve(info.Kind, info.State);
        }

        if (value is AudioDeviceKind kind)
        {
            return Resolve(kind, AudioDeviceState.Active);
        }

        return SymbolRegular.Speaker224;
    }

    public static SymbolRegular Resolve(AudioDeviceKind kind, AudioDeviceState state)
    {
        if (state == AudioDeviceState.Disabled)
        {
            return SymbolRegular.SpeakerOff24;
        }

        if (state is AudioDeviceState.Unplugged or AudioDeviceState.NotPresent)
        {
            return SymbolRegular.PlugDisconnected24;
        }

        return kind switch
        {
            AudioDeviceKind.Headphones => SymbolRegular.Headphones24,
            AudioDeviceKind.Headset => SymbolRegular.HeadphonesSoundWave24,
            AudioDeviceKind.Monitor => SymbolRegular.Desktop24,
            AudioDeviceKind.Bluetooth => SymbolRegular.Bluetooth24,
            AudioDeviceKind.Usb => SymbolRegular.UsbPlug24,
            AudioDeviceKind.Spdif => SymbolRegular.Speaker224,
            AudioDeviceKind.Speakers => SymbolRegular.Speaker224,
            _ => SymbolRegular.Speaker224
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
