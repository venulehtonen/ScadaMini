using FanApp.Models;
using FanApp.Services;
using Xunit;

namespace FanApp.Tests;

public class FanControllerTests
{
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
