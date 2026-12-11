using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Switchio.Core.Localization;
using Switchio.Core.Models;
using Switchio.Core.Services;

namespace Switchio.App.ViewModels;

public sealed record OptionItem<T>(T Value, string Label);

public sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly SwitchioCoordinator _coordinator;
    private readonly LocalizationService _loc;
    private readonly Dispatcher _dispatcher;
    private bool _isLoading;

    private bool _startWithWindows;
    private bool _startMinimized;
    private bool _disableHotkeys;
    private bool _showDisabledDevices;
    private bool _showDisconnectedDevices;
    private bool _showSwitchNotification;
    private bool _switchCommunicationsDevice;
    private CloseBehavior _selectedCloseBehavior;
    private AppLanguage _selectedLanguage;

    public SettingsViewModel(SwitchioCoordinator coordinator, LocalizationService loc, Dispatcher dispatcher)
    {
        _coordinator = coordinator;
        _loc = loc;
        _dispatcher = dispatcher;

        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        AppVersion = version is not null ? $"{version.Major}.{version.Minor}.{version.Build}" : "0.1.0";
        SettingsFilePath = _coordinator.SettingsFilePath;

        _coordinator.SettingsChanged += OnSettingsChanged;
        _loc.LanguageChanged += OnLanguageChanged;

        RebuildLocalizedOptions();
        LoadFromSettings(_coordinator.Settings);
    }

    public string AppVersion { get; }

    public string SettingsFilePath { get; }

    public string AboutTitleText => _loc.Format("Settings.AboutTitle", AppVersion);

    public string AboutDescriptionText => _loc.Format("Settings.AboutDesc", SettingsFilePath);

    public ObservableCollection<OptionItem<CloseBehavior>> CloseBehaviorOptions { get; } = [];

    public ObservableCollection<OptionItem<AppLanguage>> LanguageOptions { get; } = [];

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (SetProperty(ref _startWithWindows, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.StartWithWindows = value);
            }
        }
    }

    public bool StartMinimized
    {
        get => _startMinimized;
        set
        {
            if (SetProperty(ref _startMinimized, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.StartMinimized = value);
            }
        }
    }

    public bool DisableHotkeys
    {
        get => _disableHotkeys;
        set
        {
            if (SetProperty(ref _disableHotkeys, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.DisableHotkeys = value);
            }
        }
    }

    public bool ShowDisabledDevices
    {
        get => _showDisabledDevices;
        set
        {
            if (SetProperty(ref _showDisabledDevices, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.ShowDisabledDevices = value);
            }
        }
    }

    public bool ShowDisconnectedDevices
    {
        get => _showDisconnectedDevices;
        set
        {
            if (SetProperty(ref _showDisconnectedDevices, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.ShowDisconnectedDevices = value);
            }
        }
    }

    public bool ShowSwitchNotification
    {
        get => _showSwitchNotification;
        set
        {
            if (SetProperty(ref _showSwitchNotification, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.ShowSwitchNotification = value);
            }
        }
    }

    public bool SwitchCommunicationsDevice
    {
        get => _switchCommunicationsDevice;
        set
        {
            if (SetProperty(ref _switchCommunicationsDevice, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.SwitchCommunicationsDevice = value);
            }
        }
    }

    public CloseBehavior SelectedCloseBehavior
    {
        get => _selectedCloseBehavior;
        set
        {
            if (SetProperty(ref _selectedCloseBehavior, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.CloseBehavior = value);
            }
        }
    }

    public AppLanguage SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value) && !_isLoading)
            {
                _coordinator.UpdateSettings(s => s.Language = value);
            }
        }
    }

    [RelayCommand]
    private void OpenConfigFolder()
    {
        string? directory = Path.GetDirectoryName(SettingsFilePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        Directory.CreateDirectory(directory);
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{directory}\"",
            UseShellExecute = true
        });
    }

    public void Dispose()
    {
        _coordinator.SettingsChanged -= OnSettingsChanged;
        _loc.LanguageChanged -= OnLanguageChanged;
    }

    private void LoadFromSettings(AppSettings settings)
    {
        _isLoading = true;
        try
        {
            StartWithWindows = settings.StartWithWindows;
            StartMinimized = settings.StartMinimized;
            DisableHotkeys = settings.DisableHotkeys;
            ShowDisabledDevices = settings.ShowDisabledDevices;
            ShowDisconnectedDevices = settings.ShowDisconnectedDevices;
            ShowSwitchNotification = settings.ShowSwitchNotification;
            SwitchCommunicationsDevice = settings.SwitchCommunicationsDevice;
            SelectedCloseBehavior = settings.CloseBehavior;
            SelectedLanguage = settings.Language;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RebuildLocalizedOptions()
    {
        _isLoading = true;
        try
        {
            CloseBehavior currentClose = _selectedCloseBehavior;
            AppLanguage currentLanguage = _selectedLanguage;

            CloseBehaviorOptions.Clear();
            CloseBehaviorOptions.Add(new OptionItem<CloseBehavior>(CloseBehavior.MinimizeToTray, _loc["Settings.CloseMinimizeToTray"]));
            CloseBehaviorOptions.Add(new OptionItem<CloseBehavior>(CloseBehavior.ExitApplication, _loc["Settings.CloseExitApp"]));

            LanguageOptions.Clear();
            LanguageOptions.Add(new OptionItem<AppLanguage>(AppLanguage.Auto, _loc["Settings.LanguageAuto"]));
            LanguageOptions.Add(new OptionItem<AppLanguage>(AppLanguage.PortugueseBrazil, _loc["Settings.LanguagePortuguese"]));
            LanguageOptions.Add(new OptionItem<AppLanguage>(AppLanguage.English, _loc["Settings.LanguageEnglish"]));

            _selectedCloseBehavior = currentClose;
            _selectedLanguage = currentLanguage;
            OnPropertyChanged(nameof(SelectedCloseBehavior));
            OnPropertyChanged(nameof(SelectedLanguage));
            OnPropertyChanged(nameof(AboutTitleText));
            OnPropertyChanged(nameof(AboutDescriptionText));
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(() => LoadFromSettings(_coordinator.Settings));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        _dispatcher.BeginInvoke(RebuildLocalizedOptions);
    }
}
