using FanApp.Models;
using FanApp.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using IOPath = System.IO.Path;

namespace FanApp
{
    public partial class MainWindow : Window
    {
        private readonly RestServer _rest;
        private bool _isRunning;
        private Storyboard _rotatingFan = null!;
        private string _logFilePath = "";
        private double _pendingSpeed;
        private DispatcherTimer _speedTimer = null!;
        private DispatcherTimer _syncTimer = null!;
        private ObservableCollection<string> _eventLog = null!;
        private bool _updatingFromState;

        // Tuning
        private const int DefaultStartSpeed = 30;              // 0–100
        private static double ToRatio(double v) => Math.Max(0.05, v / 66.0); // aldrig 0

        public MainWindow(RestServer rest)
        {
            _rest = rest;

            InitializeComponent();
            InitializeFeatures();

            if (Slider_Speed.Value <= 0) Slider_Speed.Value = DefaultStartSpeed;

            ApplyStateToUi(_rest.State);

            _rest.StateChanged += s => Dispatcher.Invoke(() => ApplyStateToUi(s));

            _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _syncTimer.Tick += (_, __) => ApplyStateToUi(_rest.State);
            _syncTimer.Start();
        }

        private async void Btn_OnOff_Click(object sender, RoutedEventArgs e)
        {
            if (!_rest.State.LampOn && Slider_Speed.Value <= 0)
            {
                Slider_Speed.Value = DefaultStartSpeed;
                await _rest.SetSpeedAsync(DefaultStartSpeed);
            }

            await _rest.SetLampAsync(!_rest.State.LampOn);
        }

        private async void Slider_Speed_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_updatingFromState) return;

            var v = e.NewValue;
            var ratio = ToRatio(v);

            if (_isRunning)
                _rotatingFan.SetSpeedRatio(this, ratio); // 🔑 ändra hastighet live
            else
                _rotatingFan.SpeedRatio = ratio;         // förinställning innan start

            _pendingSpeed = v;
            _speedTimer.Stop();
            _speedTimer.Start();

            await _rest.SetSpeedAsync((int)Math.Round(v));
        }

        private void ToggleRunningStateLocal(bool running)
        {
            _isRunning = running;
            Btn_OnOff.Content = _isRunning ? "STOP" : "START";

            if (_isRunning)
            {
                if (Slider_Speed.Value <= 0) Slider_Speed.Value = DefaultStartSpeed;

                // måste vara kontrollerbar för SetSpeedRatio
                _rotatingFan.Begin(this, true);
                _rotatingFan.SetSpeedRatio(this, ToRatio(Slider_Speed.Value));
            }
            else
            {
                _rotatingFan.Stop(this);
            }
        }

        private void ApplyStateToUi(DeviceState s)
        {
            _updatingFromState = true;

            if (_isRunning != s.LampOn)
                ToggleRunningStateLocal(s.LampOn);

            var desired = s.FanSpeed;
            if (s.LampOn && desired <= 0) desired = DefaultStartSpeed;

            if ((int)Math.Round(Slider_Speed.Value) != desired)
            {
                Slider_Speed.Value = desired; // triggar ValueChanged → sätter speed
            }
            else
            {
                var ratio = ToRatio(desired);
                if (_isRunning)
                    _rotatingFan.SetSpeedRatio(this, ratio);
                else
                    _rotatingFan.SpeedRatio = ratio;
            }

            if (!s.LampOn && _isRunning)
                ToggleRunningStateLocal(false);

            _updatingFromState = false;
        }

        private void LogMessage(string message)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} : {message}";
            _eventLog.Add(line);
            try { File.AppendAllText(_logFilePath, line + Environment.NewLine); } catch { }
        }

        private void InitializeFeatures()
        {
            _rotatingFan = ((BeginStoryboard)FindResource("sb-rotate-fan")).Storyboard;

            _speedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _speedTimer.Tick += (_, __) =>
            {
                _speedTimer.Stop();
                LogMessage($"Speed set to {_pendingSpeed:0.00}");
            };

            _eventLog = new ObservableCollection<string>(); // “simplify init” är bara en stil-varning, kan ignoreras
            if (FindName("LB_EventLog") is ListBox lb) lb.ItemsSource = _eventLog;

            var appDir = IOPath.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FanApp");
            Directory.CreateDirectory(appDir);
            _logFilePath = IOPath.Combine(appDir, "eventlog.log");
            // Loggen sparas här (per användare):
            // %LOCALAPPDATA%\FanApp\eventlog.log
            // Exempel: C:\Users\<DittNamn>\AppData\Local\FanApp\eventlog.log

        }
    }
}
