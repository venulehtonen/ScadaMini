using System.Windows;
using FanApp.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows.Threading;

namespace FanApp
{
    public partial class App : Application
    {
        private ServiceProvider? _services;
        private DispatcherTimer? _simulationTimer;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var store = new StateStore();
            var services = new ServiceCollection();
            services.AddSingleton(_ => store.LoadSettings());
            services.AddSingleton(_ => new FanController(store.LoadState()));
            services.AddSingleton<IFanController>(provider => provider.GetRequiredService<FanController>());
            services.AddSingleton<RestServer>();
            services.AddSingleton<MainWindow>();

            _services = services.BuildServiceProvider();
            await _services.GetRequiredService<RestServer>().StartAsync();
            _services.GetRequiredService<MainWindow>().Show();

            var fan = _services.GetRequiredService<FanController>();
            var lastTick = Stopwatch.GetTimestamp();
            _simulationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _simulationTimer.Tick += (_, _) =>
            {
                var now = Stopwatch.GetTimestamp();
                fan.AdvanceSimulation(Stopwatch.GetElapsedTime(lastTick, now));
                lastTick = now;
            };
            _simulationTimer.Start();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _simulationTimer?.Stop();
            _services?.Dispose();
            base.OnExit(e);
        }
    }
}
