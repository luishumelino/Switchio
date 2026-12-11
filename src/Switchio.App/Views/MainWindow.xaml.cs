using System.ComponentModel;
using System.Windows;
using Switchio.App.ViewModels;
using Switchio.Core.Models;
using Switchio.Core.Services;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Switchio.App.Views;

public partial class MainWindow : FluentWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly SwitchioCoordinator _coordinator;
    private bool _allowExit;

    public MainWindow(MainWindowViewModel viewModel, SwitchioCoordinator coordinator)
    {
        _viewModel = viewModel;
        _coordinator = coordinator;
        DataContext = viewModel;

        InitializeComponent();
        Loaded += OnWindowLoaded;
    }

    public void AllowExitAndClose()
    {
        _allowExit = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowExit && _coordinator.Settings.CloseBehavior == CloseBehavior.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);

        if (!_allowExit)
        {
            Application.Current.Shutdown();
        }
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        SystemThemeWatcher.Watch(this, WindowBackdropType.Mica, true);
    }

    private void OnPlaybackNavClick(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectTab(0);
    }

    private void OnCaptureNavClick(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectTab(1);
    }

    private void OnSettingsNavClick(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectTab(2);
    }
}
