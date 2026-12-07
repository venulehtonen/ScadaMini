using System;
using System.Net.Http;
using Microsoft.UI.Xaml;
using ScadaMini.Client.Services;
using ScadaMini.Client.ViewModels;

namespace ScadaMini.WinUI;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var address = Environment.GetEnvironmentVariable("FanApp__BaseUrl") ?? "http://localhost:5001";
        var http = new HttpClient
        {
            BaseAddress = new Uri(address),
            Timeout = TimeSpan.FromSeconds(5)
        };
        var window = new MainWindow(new HomeViewModel(new DeviceApi(http)), address);
        window.Closed += (_, _) => http.Dispose();
        _window = window;
        _window.Activate();
    }
}
