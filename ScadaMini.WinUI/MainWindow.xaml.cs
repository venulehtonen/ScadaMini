using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ScadaMini.Client.ViewModels;

namespace ScadaMini.WinUI;

public sealed partial class MainWindow : Window
{
    private readonly CancellationTokenSource _lifetime = new();
    private readonly DiagnosticsViewModel _diagnostics;

    public MainWindow(HomeViewModel viewModel, DiagnosticsViewModel diagnostics, string address)
    {
        _diagnostics = diagnostics;
        InitializeComponent();
        Navigation.DataContext = viewModel;
        DiagnosticsPanel.DataContext = diagnostics;
        AddressText.Text = address;
        Navigation.SelectedItem = DashboardItem;
        Closed += (_, _) =>
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            diagnostics.RefreshCommand.Cancel();
            diagnostics.RunFanTestCommand.Cancel();
        };
        _ = viewModel.WatchAsync(_lifetime.Token);
    }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var showConnection = ReferenceEquals(args.SelectedItem, ConnectionItem);
        var showDiagnostics = ReferenceEquals(args.SelectedItem, DiagnosticsItem);
        DashboardPanel.Visibility = showConnection || showDiagnostics ? Visibility.Collapsed : Visibility.Visible;
        ConnectionPanel.Visibility = showConnection ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticsPanel.Visibility = showDiagnostics ? Visibility.Visible : Visibility.Collapsed;
        if (showDiagnostics && _diagnostics.RefreshCommand.CanExecute(null))
            _diagnostics.RefreshCommand.Execute(null);
    }
}
