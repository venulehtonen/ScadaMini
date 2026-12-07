namespace FanApp.Models;

internal sealed class SimulatedTemperatureSensor(SimulatedMotor motor)
{
    public double ReadCelsius() => motor.TemperatureCelsius;
}
