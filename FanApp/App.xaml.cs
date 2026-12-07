using System.Windows;
using FanApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FanApp
{
    public partial class App : Application
    {
        private ServiceProvider? _services;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var store = new StateStore();
            var services = new ServiceCollection();
            services.AddSingleton(_ => store.LoadSettings());
            services.AddSingleton<IFanController>(_ => new FanController(store.LoadState()));
            services.AddSingleton<RestServer>();
            services.AddSingleton<MainWindow>();

            _services = services.BuildServiceProvider();
            await _services.GetRequiredService<RestServer>().StartAsync();
            _services.GetRequiredService<MainWindow>().Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _services?.Dispose();
            base.OnExit(e);
        }
    }
}
