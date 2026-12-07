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
        private readonly IFanController _fan;
        private bool _isRunning;
        private Storyboard _rotatingFan = null!;
        private string _logFilePath = "";
        private double _pendingSpeed;
        private DispatcherTimer _speedTimer = null!;
        private ObservableCollection<string> _eventLog = null!;
        private bool _updatingFromState;

        private static double ToRatio(double speed) => Math.Max(0.05, speed / 50.0);

        public MainWindow(IFanController fan)
        {
            _fan = fan;

            InitializeComponent();
            InitializeFeatures();

            ApplyStateToUi();
            _fan.StateChanged += OnFanStateChanged;
            Closed += (_, _) =>
            {
                _fan.StateChanged -= OnFanStateChanged;
                _speedTimer.Stop();
            };
        }

        private void Btn_OnOff_Click(object sender, RoutedEventArgs e) =>
            _fan.ToggleRunning();

        private void Slider_Speed_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_updatingFromState || _speedTimer is null) return;

            _pendingSpeed = e.NewValue;
            _speedTimer.Stop();
            _speedTimer.Start();
            _fan.SetSpeed((int)Math.Round(e.NewValue));
        }

        private void OnFanStateChanged()
        {
            if (Dispatcher.CheckAccess())
                ApplyStateToUi();
            else
                Dispatcher.InvokeAsync(ApplyStateToUi);
        }

        private void ApplyStateToUi()
        {
            var status = _fan.GetStatus();
            _updatingFromState = true;
            try
            {
                Slider_Speed.Value = status.FanSpeed;
                Btn_OnOff.Content = status.LampOn ? "STOP" : "START";

                var shouldAnimate = status.LampOn && status.FanSpeed > 0;
                if (shouldAnimate != _isRunning)
                {
                    if (shouldAnimate)
                        _rotatingFan.Begin(this, true);
                    else
                        _rotatingFan.Stop(this);

                    _isRunning = shouldAnimate;
                }

                if (_isRunning)
                    _rotatingFan.SetSpeedRatio(this, ToRatio(status.FanSpeed));
            }
            finally
            {
                _updatingFromState = false;
            }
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

            _eventLog = new ObservableCollection<string>();
            if (FindName("LB_EventLog") is ListBox lb) lb.ItemsSource = _eventLog;

            var appDir = IOPath.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FanApp");
            Directory.CreateDirectory(appDir);
            _logFilePath = IOPath.Combine(appDir, "eventlog.log");
        }
    }
}
