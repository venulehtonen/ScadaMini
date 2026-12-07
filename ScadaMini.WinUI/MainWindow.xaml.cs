using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ScadaMini.Client.ViewModels;

namespace ScadaMini.WinUI;

public sealed partial class MainWindow : Window
{
    private readonly CancellationTokenSource _lifetime = new();

    public MainWindow(HomeViewModel viewModel, string address)
    {
        InitializeComponent();
        Navigation.DataContext = viewModel;
        AddressText.Text = address;
        Navigation.SelectedItem = DashboardItem;
        Closed += (_, _) =>
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        };
        _ = viewModel.WatchAsync(_lifetime.Token);
    }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var showConnection = ReferenceEquals(args.SelectedItem, ConnectionItem);
        DashboardPanel.Visibility = showConnection ? Visibility.Collapsed : Visibility.Visible;
        ConnectionPanel.Visibility = showConnection ? Visibility.Visible : Visibility.Collapsed;
    }
}
