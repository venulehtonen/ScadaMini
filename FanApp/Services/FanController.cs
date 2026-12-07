using FanApp.Models;

namespace FanApp.Services;

public sealed class FanController : IFanController
{
    private const double OvertemperatureThreshold = 85;
    private const string OvertemperatureCode = "SIM-001";
    private const string FanNotRotatingCode = "SIM-002";
    private const int FaultHistoryLimit = 100;

    private readonly object _gate = new();
    private readonly SimulatedMotor _motor;
    private readonly SimulatedTemperatureSensor _temperatureSensor;
    private DateTime _lastUpdated;
    private string[] _activeFaultCodes = [];
    private readonly Queue<FaultEvent> _faultHistory = new();
    private FanTestResult? _latestTest;

    public FanController(DeviceState initialState)
    {
        _motor = new SimulatedMotor(initialState.LampOn, initialState.FanSpeed, initialState.CurrentTemp);
        _temperatureSensor = new SimulatedTemperatureSensor(_motor);
        _lastUpdated = initialState.LastUpdated;
        UpdateFaultHistory(DateTime.UtcNow);
    }

    public event Action? StateChanged;

    public DeviceState GetStatus()
    {
        lock (_gate)
        {
            return ReadStatus();
        }
    }

    public DeviceState SetRunning(bool running) =>
        Update(motor => motor.SetRunning(running));

    public void ToggleRunning() =>
        Update(motor => motor.SetRunning(!motor.IsRunning));

    public DeviceState SetSpeed(int speed) =>
        Update(motor => motor.SetSpeed(speed));

    public void AdvanceSimulation(TimeSpan elapsed)
    {
        if (elapsed > TimeSpan.Zero)
            Update(motor => motor.AdvanceTemperature(elapsed));
    }

    public FanDiagnostics GetDiagnostics()
    {
        lock (_gate)
        {
            return new FanDiagnostics(_faultHistory.Reverse().ToArray(), _latestTest);
        }
    }

    public FanTestResult RunComponentTest()
    {
        lock (_gate)
        {
            var wasRunning = _motor.IsRunning;
            var previousSpeed = _motor.Speed;
            try
            {
                FanTestStep[] steps =
                [
                    MeasureTestStep(true, 30),
                    MeasureTestStep(true, 65),
                    MeasureTestStep(true, 100),
                    MeasureTestStep(false, 100)
                ];
                _latestTest = new FanTestResult(Guid.NewGuid(), DateTime.UtcNow, Array.AsReadOnly(steps));
                return _latestTest;
            }
            finally
            {
                _motor.SetRunning(wasRunning);
                _motor.SetSpeed(previousSpeed);
            }
        }
    }

    private FanTestStep MeasureTestStep(bool running, int requestedSpeed)
    {
        _motor.SetRunning(running);
        _motor.SetSpeed(requestedSpeed);
        return new FanTestStep(running, requestedSpeed, _motor.MeasuredSpeed);
    }

    private DeviceState Update(Action<SimulatedMotor> change)
    {
        DeviceState status;
        lock (_gate)
        {
            change(_motor);
            _lastUpdated = DateTime.UtcNow;
            UpdateFaultHistory(_lastUpdated);
            status = ReadStatus();
        }

        StateChanged?.Invoke();
        return status;
    }

    private DeviceState ReadStatus()
    {
        var temperature = _temperatureSensor.ReadCelsius();
        return new DeviceState
        {
            LampOn = _motor.IsRunning,
            FanSpeed = _motor.Speed,
            CurrentTemp = temperature,
            ActiveFaultCodes = (string[])_activeFaultCodes.Clone(),
            LastUpdated = _lastUpdated
        };
    }

    private void UpdateFaultHistory(DateTime timestamp)
    {
        var current = ReadActiveFaultCodes(_temperatureSensor.ReadCelsius());
        foreach (var code in current.Except(_activeFaultCodes))
            _faultHistory.Enqueue(new FaultEvent(code, true, timestamp));
        foreach (var code in _activeFaultCodes.Except(current))
            _faultHistory.Enqueue(new FaultEvent(code, false, timestamp));

        while (_faultHistory.Count > FaultHistoryLimit)
            _faultHistory.Dequeue();

        _activeFaultCodes = current;
    }

    private string[] ReadActiveFaultCodes(double temperature)
    {
        List<string> codes = [];
        if (temperature >= OvertemperatureThreshold)
            codes.Add(OvertemperatureCode);
        if (_motor.IsRunning && _motor.MeasuredSpeed == 0)
            codes.Add(FanNotRotatingCode);

        return codes.ToArray();
    }
}
