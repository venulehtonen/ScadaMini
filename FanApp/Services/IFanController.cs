using FanApp.Models;

namespace FanApp.Services;

public interface IFanController
{
    event Action? StateChanged;

    DeviceState GetStatus();
    DeviceState SetRunning(bool running);
    void ToggleRunning();
    DeviceState SetSpeed(int speed);
    FanDiagnostics GetDiagnostics();
    FanTestResult RunComponentTest();
}
