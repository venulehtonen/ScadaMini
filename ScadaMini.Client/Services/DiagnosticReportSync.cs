using System.Diagnostics;
using System.Net.Http.Json;

namespace ScadaMini.Client.Services;

public sealed class DiagnosticReportSync(
    IDiagnosticReportStore reports, HttpClient http, TimeSpan? retryInterval = null)
{
    private readonly HashSet<string> _uploaded = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(retryInterval ?? TimeSpan.FromSeconds(10));
        try
        {
            do
            {
                try
                {
                    await UploadPendingAsync(cancellationToken);
                }
                catch (Exception exception) when (exception is HttpRequestException or
                    OperationCanceledException or Microsoft.Data.Sqlite.SqliteException)
                {
                    Debug.WriteLine($"Report sync will retry: {exception.Message}");
                }
            } while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task UploadPendingAsync(CancellationToken cancellationToken)
    {
        var saved = await reports.ReadAllAsync(cancellationToken);
        foreach (var report in saved.Reverse())
        {
            var key = DiagnosticReportKey.For(report);
            if (_uploaded.Contains(key))
                continue;

            using var response = await http.PutAsJsonAsync($"api/reports/{key}", report, cancellationToken);
            if (response.IsSuccessStatusCode)
                _uploaded.Add(key);
            else
                Debug.WriteLine($"Report {key} upload failed: {response.StatusCode}");
        }
    }
}
