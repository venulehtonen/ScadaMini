namespace ScadaMini.Client.Models;

public sealed record FaultEvent(string Code, bool Active, DateTime Timestamp)
{
    public string Summary => $"{Code} · {(Active ? "Aktiverat" : "Avslutat")} · {Timestamp.ToLocalTime():g}";
}

public sealed record FanTestStep(bool Running, int RequestedSpeed, int MeasuredSpeed, bool Passed)
{
    public string Summary =>
        $"{(Running ? $"Kör {RequestedSpeed} %" : "Stopp")} · Uppmätt {MeasuredSpeed} % · {(Passed ? "Godkänt" : "Underkänt")}";
}

public sealed record FanTestResult(Guid Id, DateTime Timestamp, FanTestStep[] Steps, bool Passed)
{
    public string Summary => $"{(Passed ? "Godkänt" : "Underkänt")} · {Timestamp.ToLocalTime():g}";
}

public sealed record FanDiagnostics(FaultEvent[] FaultHistory, FanTestResult? LatestTest);
