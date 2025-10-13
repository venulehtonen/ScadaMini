using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HMI.models;
using HMI.Services;


namespace HMI.ViewModels
{
    public class HomeViewModel : ObservableObject
    {
        private readonly IDeviceApi _api;
        private readonly DispatcherTimer _poll;
        private readonly DispatcherTimer _debounce;
        private bool _refreshBusy;

        public HomeViewModel(IDeviceApi api)
        {
            _api = api;

            ToggleLampCommand = new AsyncRelayCommand(async () =>
            {
                if (Status == null) return;
                await _api.SetLampAsync(!Status.LampOn);
                // Ingen extra Refresh – pollen tar uppdateringen strax
            });

            _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; // 0.5–1.0s
            _poll.Tick += async (_, __) => await RefreshAsync();
            _poll.Start();

            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _debounce.Tick += async (_, __) =>
            {
                _debounce.Stop();
                await _api.SetSpeedAsync(FanSpeed);
                // Ingen extra Refresh – pollen tar det
            };
        }

        // ---- Properties ----
        private string _title = "Home";
        public string Title { get => _title; set => SetProperty(ref _title, value); }

        private DeviceStatus _status;
        public DeviceStatus Status { get => _status; set => SetProperty(ref _status, value); }

        private int _fanSpeed;
        public int FanSpeed
        {
            get => _fanSpeed;
            set
            {
                if (SetProperty(ref _fanSpeed, value))
                {
                    _debounce.Stop();
                    _debounce.Start();
                }
            }
        }

        private bool _isConnected;
        public bool IsConnected { get => _isConnected; set => SetProperty(ref _isConnected, value); }

        private string _error;
        public string Error { get => _error; set => SetProperty(ref _error, value); }

        // ---- Commands ----
        public IAsyncRelayCommand ToggleLampCommand { get; }

        public async Task RefreshAsync()
        {
            if (_refreshBusy) return;
            _refreshBusy = true;
            try
            {
                var s = await _api.GetStatusAsync();
                Status = s;
                // spegla ned fan speed från API:t, men bara om slidern inte just nu skickar
                if (!_debounce.IsEnabled) FanSpeed = s.FanSpeed;

                IsConnected = true;
                Error = null;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                Error = ex.Message;
            }
            finally
            {
                _refreshBusy = false;
            }
        }
    }
}
