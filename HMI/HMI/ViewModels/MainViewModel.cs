using ScadaMini.Client.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HMI.ViewModels
{

    public partial class MainViewModel : ObservableObject
    {
        private readonly IServiceProvider _serviceProvider;

        public MainViewModel(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            CurrentViewModel = _serviceProvider.GetRequiredService<HomeViewModel>();

        }

        [ObservableProperty]
        private ObservableObject _currentViewModel = null;

        [RelayCommand]
        private void NavigateToHomePage()
        {
            CurrentViewModel = _serviceProvider.GetRequiredService<HomeViewModel>();
        }


        [RelayCommand]
        private void NavigateToAlertPage()
        {
            CurrentViewModel = _serviceProvider.GetRequiredService<AlertViewModel>();
        }



    }
}



