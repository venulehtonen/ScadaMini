namespace FanApp.Models;

public sealed record FaultEvent(string Code, bool Active, DateTime Timestamp);

public sealed record FanTestStep(bool Running, int RequestedSpeed, int MeasuredSpeed)
{
    public bool Passed => MeasuredSpeed == (Running ? RequestedSpeed : 0);
}

public sealed record FanTestResult(Guid Id, DateTime Timestamp, IReadOnlyList<FanTestStep> Steps)
{
    public bool Passed => Steps.All(step => step.Passed);
}

public sealed record FanDiagnostics(IReadOnlyList<FaultEvent> FaultHistory, FanTestResult? LatestTest);
