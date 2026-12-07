using Amazon;
using Amazon.S3;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;

var builder = WebApplication.CreateBuilder(args);
var bucket = builder.Configuration["Reports:Bucket"];
if (string.IsNullOrWhiteSpace(bucket))
{
    var database = builder.Configuration["Reports:Database"] ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ScadaMini", "web-reports.db");
    builder.Services.AddSingleton<IDiagnosticReportStore>(new SqliteDiagnosticReportStore(database));
}
else
{
    var region = builder.Configuration["Reports:Region"]
        ?? throw new InvalidOperationException("Set Reports__Region when using S3.");
    builder.Services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(RegionEndpoint.GetBySystemName(region)));
    builder.Services.AddSingleton<IDiagnosticReportStore>(services =>
        new S3DiagnosticReportStore(services.GetRequiredService<IAmazonS3>(), bucket));
}

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/reports", async (IDiagnosticReportStore store, CancellationToken cancellationToken) =>
    await store.ReadAllAsync(cancellationToken));

app.MapPut("/api/reports/{key}", async (string key, FanTestResult report, IDiagnosticReportStore store) =>
{
    if (report.Timestamp == default || report.Steps is not { Length: 4 } ||
        report.Steps.Any(step => step is null || step.MeasuredSpeed is < 0 or > 100 ||
            step.RequestedSpeed is < 0 or > 100) || key != DiagnosticReportKey.For(report))
        return Results.BadRequest();

    await store.SaveAsync(report);
    return Results.NoContent();
});

app.Run();
