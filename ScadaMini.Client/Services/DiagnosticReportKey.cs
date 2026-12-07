using ScadaMini.Client.Models;

namespace ScadaMini.Client.Services;

public static class DiagnosticReportKey
{
    public static string For(FanTestResult report) =>
        report.Id == Guid.Empty
            ? $"legacy-{report.Timestamp.ToUniversalTime().Ticks}"
            : report.Id.ToString("D");
}
