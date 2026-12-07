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
        private bool _speedWriteBusy;

        public HomeViewModel(IDeviceApi api)
        {
            _api = api;

            ToggleLampCommand = new AsyncRelayCommand(async () =>
            {
                if (!IsConnected || Status == null) return;
                await WriteAsync(() => _api.SetLampAsync(!Status.LampOn));
            });

            _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; // 0.5–1.0s
            _poll.Tick += async (_, __) => await RefreshAsync();
            _poll.Start();

            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _debounce.Tick += async (_, __) =>
            {
                if (_speedWriteBusy) return;
                _debounce.Stop();
                _speedWriteBusy = true;
                try
                {
                    await WriteAsync(() => _api.SetSpeedAsync(FanSpeed));
                }
                finally
                {
                    _speedWriteBusy = false;
                }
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
                if (!_debounce.IsEnabled && !_speedWriteBusy)
                    SetProperty(ref _fanSpeed, s.FanSpeed, nameof(FanSpeed));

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

        private async Task WriteAsync(Func<Task> write)
        {
            try
            {
                await write();
            }
            catch (Exception ex)
            {
                IsConnected = false;
                Error = ex.Message;
            }
        }
    }
}
