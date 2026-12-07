namespace FanApp.Models;

internal sealed class SimulatedMotor
{
    private const int DefaultStartSpeed = 30;
    private const double TemperatureWithoutCooling = 95;
    private const double TemperatureWithFullCooling = 35;
    private const double ThermalTimeConstantSeconds = 120;

    public SimulatedMotor(bool isRunning, int speed, double temperatureCelsius)
    {
        IsRunning = isRunning;
        Speed = speed;
        TemperatureCelsius = temperatureCelsius;
    }

    public bool IsRunning { get; private set; }
    public int Speed { get; private set; }
    public int MeasuredSpeed => IsRunning ? Speed : 0;
    public double TemperatureCelsius { get; private set; }

    public void SetRunning(bool running)
    {
        if (running && !IsRunning && Speed <= 0)
            Speed = DefaultStartSpeed;

        IsRunning = running;
    }

    public void SetSpeed(int speed) => Speed = Math.Clamp(speed, 0, 100);

    public void AdvanceTemperature(TimeSpan elapsed)
    {
        var cooling = IsRunning ? Math.Clamp(Speed, 0, 100) / 100.0 : 0;
        var target = TemperatureWithoutCooling -
            (TemperatureWithoutCooling - TemperatureWithFullCooling) * cooling;
        var remaining = Math.Exp(-elapsed.TotalSeconds / ThermalTimeConstantSeconds);
        TemperatureCelsius = target + (TemperatureCelsius - target) * remaining;
    }
}
