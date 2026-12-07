using ScadaMini.Client.ViewModels;
using ScadaMini.Client.Services;
using HMI.ViewModels;
using HMI.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Configuration;
using System.Data;
using System.Windows;

namespace HMI
{

    public partial class App : Application
    {
        private IHost? _host;
        private readonly CancellationTokenSource _lifetime = new();

        public App()
        {
            var builder = Host.CreateApplicationBuilder();

            builder.Services.AddHttpClient<IDeviceApi, DeviceApi>(http =>
            {
                var address = builder.Configuration["FanApp:BaseUrl"] ?? "http://localhost:5001";
                http.BaseAddress = new Uri(address);
                http.Timeout = TimeSpan.FromSeconds(5);
            });


            builder.Services.AddSingleton<AlertViewModel>();
            builder.Services.AddTransient<AlertView>();

            builder.Services.AddSingleton<HomeViewModel>();
            builder.Services.AddTransient<HomeView>();

            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<MainWindow>();

              


            _host = builder.Build();

        }
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var alertViewModel = _host!.Services.GetRequiredService<AlertViewModel>();
            _ = alertViewModel.StartAsync();


            var mainWindow = _host!.Services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _host.Services.GetRequiredService<MainViewModel>();

            mainWindow.Show();
            _ = _host.Services.GetRequiredService<HomeViewModel>().WatchAsync(_lifetime.Token);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _host?.Dispose();
            base.OnExit(e);
        }

    }


}
