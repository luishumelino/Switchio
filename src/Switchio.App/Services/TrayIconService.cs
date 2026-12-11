using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using System.Windows.Threading;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Switchio.App.Services;

/// <summary>
/// Manages the Windows notification area (system tray) icon and its dynamic quick-switch context menu
/// for both Audio Outputs and Microphones.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private const int MaxTooltipLength = 63;

    private readonly SwitchioCoordinator _coordinator;
    private readonly LocalizationService _loc;
    private readonly Dispatcher _dispatcher;
    private readonly Drawing.Icon _trayIcon;
    private readonly Forms.ContextMenuStrip _contextMenu;
    private readonly Forms.NotifyIcon _notifyIcon;
    private bool _disposed;

    public TrayIconService(SwitchioCoordinator coordinator, LocalizationService loc, Dispatcher dispatcher)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;

        _trayIcon = LoadTrayIcon();
        _contextMenu = new Forms.ContextMenuStrip();
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Visible = true,
            ContextMenuStrip = _contextMenu
        };

        _notifyIcon.DoubleClick += OnNotifyIconDoubleClick;
        _coordinator.DevicesChanged += OnStateChanged;
        _coordinator.SettingsChanged += OnStateChanged;
        _loc.LanguageChanged += OnStateChanged;

        RebuildMenuAndTooltip();
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _notifyIcon.DoubleClick -= OnNotifyIconDoubleClick;
        _coordinator.DevicesChanged -= OnStateChanged;
        _coordinator.SettingsChanged -= OnStateChanged;
        _loc.LanguageChanged -= OnStateChanged;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _trayIcon.Dispose();
    }

    private void OnNotifyIconDoubleClick(object? sender, EventArgs e)
    {
        OpenRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(RebuildMenuAndTooltip);
    }

    private void RebuildMenuAndTooltip()
    {
        if (_disposed)
        {
            return;
        }

        IReadOnlyList<AudioDeviceInfo> activeOutputs = _coordinator.GetActiveDevices(AudioDeviceFlow.Playback);
        IReadOnlyList<AudioDeviceInfo> activeInputs = _coordinator.GetActiveDevices(AudioDeviceFlow.Capture);
        AudioDeviceInfo? currentOutput = _coordinator.GetCurrentDefaultDevice(AudioDeviceFlow.Playback);
        bool hotkeysDisabled = _coordinator.Settings.DisableHotkeys;

        string tooltip = currentOutput is not null
            ? _loc.Format("Tray.TooltipCurrent", currentOutput.Name)
            : _loc["Tray.Tooltip"];

        _notifyIcon.Text = TruncateTooltip(tooltip);

        _contextMenu.SuspendLayout();
        try
        {
            _contextMenu.Items.Clear();

            AddFlowSection(_loc["Tray.SectionOutputs"], _loc["Tray.NoActiveOutputs"], activeOutputs);

            _contextMenu.Items.Add(new Forms.ToolStripSeparator());

            AddFlowSection(_loc["Tray.SectionMicrophones"], _loc["Tray.NoActiveMicrophones"], activeInputs);

            _contextMenu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem disableHotkeysItem = new(_loc["Tray.DisableHotkeys"])
            {
                Checked = hotkeysDisabled
            };
            disableHotkeysItem.Click += (_, _) =>
                _coordinator.UpdateSettings(s => s.DisableHotkeys = !s.DisableHotkeys);
            _contextMenu.Items.Add(disableHotkeysItem);

            Forms.ToolStripMenuItem openItem = new(_loc["Tray.Open"])
            {
                Font = new Drawing.Font(_contextMenu.Font, Drawing.FontStyle.Bold)
            };
            openItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
            _contextMenu.Items.Add(openItem);

            Forms.ToolStripMenuItem exitItem = new(_loc["Tray.Exit"]);
            exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
            _contextMenu.Items.Add(exitItem);
        }
        finally
        {
            _contextMenu.ResumeLayout();
        }
    }

    private void AddFlowSection(string sectionTitle, string emptyLabel, IReadOnlyList<AudioDeviceInfo> devices)
    {
        Forms.ToolStripMenuItem headerItem = new(sectionTitle)
        {
            Enabled = false
        };
        _contextMenu.Items.Add(headerItem);

        if (devices.Count == 0)
        {
            Forms.ToolStripMenuItem emptyItem = new(emptyLabel)
            {
                Enabled = false
            };
            _contextMenu.Items.Add(emptyItem);
            return;
        }

        foreach (AudioDeviceInfo device in devices)
        {
            HotkeyGesture? hotkey = _coordinator.GetHotkeyForDevice(device.Id);
            string label = hotkey is not null
                ? $"{device.Name}   [{hotkey.ToDisplayString()}]"
                : device.Name;

            string capturedId = device.Id;
            Forms.ToolStripMenuItem deviceItem = new(label)
            {
                Checked = device.IsDefault
            };
            deviceItem.Click += (_, _) => _coordinator.SwitchToDevice(capturedId);
            _contextMenu.Items.Add(deviceItem);
        }
    }

    private static string TruncateTooltip(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "Switchio";
        }

        return text.Length <= MaxTooltipLength
            ? text
            : string.Concat(text.AsSpan(0, MaxTooltipLength - 1), "…");
    }

    private static Drawing.Icon LoadTrayIcon()
    {
        try
        {
            Uri uri = new("pack://application:,,,/Assets/switchio.ico", UriKind.Absolute);
            StreamResourceInfo? resourceInfo = Application.GetResourceStream(uri);
            if (resourceInfo?.Stream is not null)
            {
                using Stream stream = resourceInfo.Stream;
                return new Drawing.Icon(stream, new Drawing.Size(32, 32));
            }
        }
        catch
        {
            // Fall back to executable associated icon or system default.
        }

        try
        {
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exePath))
            {
                Drawing.Icon? extracted = Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (extracted is not null)
                {
                    return extracted;
                }
            }
        }
        catch
        {
            // Ignore extraction error.
        }

        return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
    }
}
