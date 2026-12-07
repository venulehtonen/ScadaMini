using System.Net;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;
using Xunit;

namespace FanApp.Tests;

public sealed class ReportSyncTests
{
    [Fact]
    public async Task Sync_RetriesAfterConnectionLossWithTheSameKey()
    {
        var directory = Directory.CreateTempSubdirectory("ScadaMini-sync-");
        try
        {
            var databasePath = Path.Combine(directory.FullName, "diagnostics.db");
            var report = new FanTestResult(Guid.Empty, DateTime.UnixEpoch, [], true);
            await new SqliteDiagnosticReportStore(databasePath).SaveAsync(report);
            var reopened = new SqliteDiagnosticReportStore(databasePath);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var network = new InterruptedConnection(timeout);
            using var http = new HttpClient(network) { BaseAddress = new Uri("http://localhost/") };
            var sync = new DiagnosticReportSync(reopened, http, TimeSpan.FromMilliseconds(20));

            await sync.RunAsync(timeout.Token);

            var expected = $"/api/reports/legacy-{DateTime.UnixEpoch.Ticks}";
            Assert.Equal(new[] { expected, expected }, network.Requests);
            Assert.Single(await reopened.ReadAllAsync(CancellationToken.None));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class InterruptedConnection(CancellationTokenSource lifetime) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsolutePath);
            if (Requests.Count == 1)
                throw new HttpRequestException("Simulated connection loss.");

            lifetime.Cancel();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
