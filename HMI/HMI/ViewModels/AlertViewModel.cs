using ScadaMini.Client.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HMI.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Windows.Documents;

namespace HMI.ViewModels
{

    public partial class AlertViewModel : ObservableObject
    {
        private readonly IServiceProvider _serviceProvider;
        private HubConnection? _hub;
        private bool _started;


        public AlertViewModel(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        [ObservableProperty]
        private string _title = "Alerts";
        [ObservableProperty]
        
        private ObservableCollection<Alert> _alertItems = [];


        [RelayCommand]
        private void NavigateToHome()
        {
            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            mainViewModel.CurrentViewModel = _serviceProvider.GetRequiredService<HomeViewModel>();
        }
        public async Task StartAsync()
        {
            if (_started) return;
            _started = true;

            var clientId = $"hmi:{Environment.MachineName}";

            _hub = new HubConnectionBuilder()
                .WithUrl($"http://localhost:5080/hmi?clientId={clientId}")
                .WithAutomaticReconnect()
                .Build();
            _hub.On<string?, string?, Alert>("Alert", (site, machine, alert) =>
            {
                App.Current.Dispatcher.Invoke(() => AlertItems.Insert(0, alert));

            });

            if (_hub is not null)
                await _hub.StartAsync();


        }
        public async Task StopAsync()
        {
            if (_hub is null) return;

            try
            {
                await _hub.StopAsync();
            }
            finally
            {
                await _hub.DisposeAsync();
                _hub = null;
                _started = false;
            }
        }

        public async ValueTask DisposeAsync() => await StopAsync();


    }
}






