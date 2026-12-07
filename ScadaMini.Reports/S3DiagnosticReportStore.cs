using System.Net;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;

internal sealed class S3DiagnosticReportStore(IAmazonS3 s3, string bucket) : IDiagnosticReportStore
{
    private const string Prefix = "diagnostics/";

    public async Task SaveAsync(FanTestResult report)
    {
        try
        {
            await s3.PutObjectAsync(new PutObjectRequest
            {
                BucketName = bucket,
                Key = $"{Prefix}{DiagnosticReportKey.For(report)}.json",
                ContentType = "application/json",
                ContentBody = JsonSerializer.Serialize(report),
                IfNoneMatch = "*"
            });
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            // An earlier upload already stored this immutable report.
        }
    }

    public async Task<FanTestResult[]> ReadAllAsync(CancellationToken cancellationToken)
    {
        var request = new ListObjectsV2Request { BucketName = bucket, Prefix = Prefix };
        var reports = new List<FanTestResult>();
        do
        {
            var page = await s3.ListObjectsV2Async(request, cancellationToken);
            foreach (var item in page.S3Objects ?? [])
            {
                if (!item.Key.EndsWith(".json", StringComparison.Ordinal))
                    continue;

                using var response = await s3.GetObjectAsync(bucket, item.Key, cancellationToken);
                var report = await JsonSerializer.DeserializeAsync<FanTestResult>(
                    response.ResponseStream, cancellationToken: cancellationToken);
                if (report is not null)
                    reports.Add(report);
            }

            request.ContinuationToken = page.NextContinuationToken;
        } while (request.ContinuationToken is not null);

        return reports.OrderByDescending(report => report.Timestamp).ToArray();
    }
}
