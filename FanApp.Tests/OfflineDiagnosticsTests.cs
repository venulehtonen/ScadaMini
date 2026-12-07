using System.Net;
using System.Net.Sockets;
using FanApp.Models;
using FanApp.Services;
using ScadaMini.Client.Services;
using ScadaMini.Client.ViewModels;
using Xunit;

namespace FanApp.Tests;

public sealed class OfflineDiagnosticsTests
{
    [Fact]
    public async Task Diagnostics_RetainsSavedReportAcrossConnectionLossAndRestoresAccess()
    {
        var directory = Directory.CreateTempSubdirectory("ScadaMini-");
        var databasePath = Path.Combine(directory.FullName, "diagnostics.db");
        var port = FindAvailablePort();
        using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://localhost:{port}"),
            Timeout = TimeSpan.FromSeconds(5)
        };
        var api = new DeviceApi(http);
        var controller = new FanController(new DeviceState());
        var settings = new DeviceSettings { Port = port };

        try
        {
            var connected = new DiagnosticsViewModel(api, new SqliteDiagnosticReportStore(databasePath));
            using (var server = new RestServer(settings, controller))
            {
                await server.StartAsync();
                await connected.RunFanTestCommand.ExecuteAsync(null);
                Assert.Null(connected.Error);
                var report = Assert.Single(connected.SavedReports);
                Assert.True(report.Passed);
                Assert.Equal(new[] { 30, 65, 100, 0 }, report.Steps.Select(step => step.MeasuredSpeed));

                await connected.RefreshCommand.ExecuteAsync(null);
                Assert.Single(connected.SavedReports);
            }

            var reopened = new DiagnosticsViewModel(api, new SqliteDiagnosticReportStore(databasePath));
            await reopened.RefreshCommand.ExecuteAsync(null);
            Assert.NotNull(reopened.Error);
            var offlineReport = Assert.Single(reopened.SavedReports);
            Assert.Equal(connected.SelectedReport!.Id, offlineReport.Id);
            Assert.Equal(offlineReport, reopened.SelectedReport);
            Assert.True(offlineReport.Passed);

            using var restarted = new RestServer(settings, new FanController(new DeviceState()));
            await restarted.StartAsync();
            await reopened.RefreshCommand.ExecuteAsync(null);
            Assert.Null(reopened.Error);
            Assert.Equal(offlineReport.Id, Assert.Single(reopened.SavedReports).Id);

            await reopened.RunFanTestCommand.ExecuteAsync(null);
            Assert.Null(reopened.Error);
            Assert.Equal(2, reopened.SavedReports.Length);
            Assert.NotEqual(offlineReport.Id, reopened.SelectedReport!.Id);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task SqliteReportStore_OrdersReportsAndKeepsLegacyImportIdempotent()
    {
        var directory = Directory.CreateTempSubdirectory("ScadaMini-");
        try
        {
            var path = Path.Combine(directory.FullName, "diagnostics.db");
            var store = new SqliteDiagnosticReportStore(path);
            var older = new ScadaMini.Client.Models.FanTestResult(
                Guid.Empty, DateTime.UnixEpoch, [], true);
            var newer = older with { Id = Guid.NewGuid(), Timestamp = older.Timestamp.AddSeconds(1) };

            await store.SaveAsync(newer);
            await store.SaveAsync(older);
            await store.SaveAsync(older);

            var reopened = new SqliteDiagnosticReportStore(path);
            var reports = await reopened.ReadAllAsync(CancellationToken.None);
            Assert.Equal(new[] { newer.Id, older.Id }, reports.Select(report => report.Id));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static int FindAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
