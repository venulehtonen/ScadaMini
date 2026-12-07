using ScadaMini.Client.Models;

namespace ScadaMini.Client.Services;

public interface IDiagnosticReportStore
{
    Task SaveAsync(FanTestResult report);
    Task<FanTestResult[]> ReadAllAsync(CancellationToken cancellationToken);
}
