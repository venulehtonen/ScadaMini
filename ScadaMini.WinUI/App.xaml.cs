using System;
using System.IO;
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
        var api = new DeviceApi(http);
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScadaMini");
        var reports = new SqliteDiagnosticReportStore(Path.Combine(dataDirectory, "diagnostics.db"));
        var window = new MainWindow(new HomeViewModel(api), new DiagnosticsViewModel(api, reports), address);
        window.Closed += (_, _) => http.Dispose();
        _window = window;
        _window.Activate();
    }
}
