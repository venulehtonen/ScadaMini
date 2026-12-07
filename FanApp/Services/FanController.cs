using FanApp.Models;

namespace FanApp.Services;

public sealed class FanController : IFanController
{
    private const int DefaultStartSpeed = 30;
    private readonly object _gate = new();
    private readonly DeviceState _state;

    public FanController(DeviceState initialState)
    {
        _state = Copy(initialState);
    }

    public event Action? StateChanged;

    public DeviceState GetStatus()
    {
        lock (_gate)
        {
            return Copy(_state);
        }
    }

    public DeviceState SetRunning(bool running) =>
        Update(state => ApplyRunning(state, running));

    public void ToggleRunning() =>
        Update(state => ApplyRunning(state, !state.LampOn));

    public DeviceState SetSpeed(int speed) =>
        Update(state => state.FanSpeed = Math.Clamp(speed, 0, 100));

    private DeviceState Update(Action<DeviceState> change)
    {
        DeviceState status;
        lock (_gate)
        {
            change(_state);
            _state.LastUpdated = DateTime.UtcNow;
            status = Copy(_state);
        }

        StateChanged?.Invoke();
        return status;
    }

    private static void ApplyRunning(DeviceState state, bool running)
    {
        if (running && !state.LampOn && state.FanSpeed <= 0)
            state.FanSpeed = DefaultStartSpeed;

        state.LampOn = running;
    }

    private static DeviceState Copy(DeviceState state) => new()
    {
        LampOn = state.LampOn,
        FanSpeed = state.FanSpeed,
        CurrentTemp = state.CurrentTemp,
        LastUpdated = state.LastUpdated
    };
}
