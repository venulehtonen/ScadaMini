using System.Windows;
using FanApp.Services;
using FanApp.Models;

namespace FanApp
{
    public partial class App : Application
    {
        private RestServer? _rest;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Ladda ev. state/settings – du har redan StateStore i projektet
            var store = new StateStore();
            var settings = store.LoadSettings();
            var state = store.LoadState();

            _rest = new RestServer(settings, state);
            await _rest.StartAsync();

            var win = new MainWindow(_rest);
            win.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _rest?.Dispose();
            base.OnExit(e);
        }
    }
}
