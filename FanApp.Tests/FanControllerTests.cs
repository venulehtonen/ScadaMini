using FanApp.Models;
using FanApp.Services;
using Xunit;

namespace FanApp.Tests;

public class FanControllerTests
{
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 65)]
    public void RunComponentTest_ReportsRotationAndRestoresFan(bool running, int speed)
    {
        var fan = new FanController(new DeviceState { LampOn = running, FanSpeed = speed });
        var history = fan.GetDiagnostics().FaultHistory.ToArray();

        var result = fan.RunComponentTest();

        Assert.True(result.Passed);
        Assert.Equal(new[] { 30, 65, 100, 0 }, result.Steps.Select(step => step.MeasuredSpeed));
        Assert.Equal(running, fan.GetStatus().LampOn);
        Assert.Equal(speed, fan.GetStatus().FanSpeed);
        var diagnostics = fan.GetDiagnostics();
        Assert.Equal(result, diagnostics.LatestTest);
        Assert.Equal(history, diagnostics.FaultHistory);
    }

    [Fact]
    public void GetDiagnostics_RecordsFaultTransitionsOnceAndShowsNewestFirst()
    {
        var fan = new FanController(new DeviceState { LampOn = true, FanSpeed = 30 });

        fan.SetSpeed(0);
        fan.SetSpeed(0);
        fan.SetSpeed(65);

        Assert.Collection(fan.GetDiagnostics().FaultHistory,
            cleared =>
            {
                Assert.Equal("SIM-002", cleared.Code);
                Assert.False(cleared.Active);
            },
            activated =>
            {
                Assert.Equal("SIM-002", activated.Code);
                Assert.True(activated.Active);
            });
    }

    [Theory]
    [InlineData(84.9, false)]
    [InlineData(85, true)]
    public void GetStatus_ReportsOvertemperatureAtThreshold(double temperature, bool expected)
    {
        var fan = new FanController(new DeviceState { CurrentTemp = temperature });

        Assert.Equal(expected, fan.GetStatus().ActiveFaultCodes.Contains("SIM-001"));
    }

    [Fact]
    public void ActiveFaultCodes_ClearWhenCoolingAndRotationResume()
    {
        var fan = new FanController(new DeviceState { CurrentTemp = 85, LampOn = true, FanSpeed = 0 });

        Assert.Equal(new[] { "SIM-001", "SIM-002" }, fan.GetStatus().ActiveFaultCodes);
        Assert.Equal(new[] { "SIM-001" }, fan.SetSpeed(100).ActiveFaultCodes);

        fan.AdvanceSimulation(TimeSpan.FromSeconds(1));

        Assert.Empty(fan.GetStatus().ActiveFaultCodes);
    }

    [Fact]
    public void GetStatus_ReportsSimulatedMotorTemperatureFromInitialState()
    {
        var fan = new FanController(new DeviceState { CurrentTemp = 37.5 });

        fan.SetRunning(true);

        Assert.Equal(37.5, fan.GetStatus().CurrentTemp);
    }

    [Fact]
    public void AdvanceSimulation_WithFanStopped_WarmsEvenWithSpeedSet()
    {
        var fan = new FanController(new DeviceState { CurrentTemp = 37.5, FanSpeed = 100 });

        fan.AdvanceSimulation(TimeSpan.FromMinutes(2));

        Assert.InRange(fan.GetStatus().CurrentTemp, 37.6, 94.9);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(100)]
    public void AdvanceSimulation_WithFanRunning_CoolsTowardSpeedDependentTarget(int speed)
    {
        var fan = new FanController(new DeviceState { CurrentTemp = 90, LampOn = true, FanSpeed = speed });
        var target = 95 - 0.6 * speed;

        fan.AdvanceSimulation(TimeSpan.FromMinutes(2));
        var firstReading = fan.GetStatus().CurrentTemp;
        fan.AdvanceSimulation(TimeSpan.FromMinutes(20));

        Assert.InRange(firstReading, target, 89.9);
        Assert.Equal(target, fan.GetStatus().CurrentTemp, precision: 2);
    }

    [Fact]
    public void SetRunning_FromZero_StartsAtDefaultSpeed()
    {
        var fan = new FanController(new DeviceState());

        var status = fan.SetRunning(true);

        Assert.True(status.LampOn);
        Assert.Equal(30, status.FanSpeed);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(65, 65)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public void SetSpeed_StoresValueWithinSupportedRange(int requested, int expected)
    {
        var fan = new FanController(new DeviceState());

        fan.SetSpeed(requested);

        Assert.Equal(expected, fan.GetStatus().FanSpeed);
    }

    [Fact]
    public void ToggleRunning_WhenRunning_StopsAndPreservesSpeed()
    {
        var fan = new FanController(new DeviceState { LampOn = true, FanSpeed = 65 });

        fan.ToggleRunning();

        var status = fan.GetStatus();
        Assert.False(status.LampOn);
        Assert.Equal(65, status.FanSpeed);
    }
}
