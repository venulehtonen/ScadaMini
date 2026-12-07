using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ScadaMini.Client.Models;

namespace ScadaMini.Client.Services
{
    public interface IDeviceApi
    {
        Task<DeviceStatus> GetStatusAsync(CancellationToken ct = default);
        Task SetLampAsync(bool on, CancellationToken ct = default);
        Task SetSpeedAsync(int value, CancellationToken ct = default);
        Task<FanDiagnostics> GetDiagnosticsAsync(CancellationToken ct = default);
        Task<FanTestResult> RunFanTestAsync(CancellationToken ct = default);
    }

    public sealed class DeviceApi : IDeviceApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json =
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        public DeviceApi(HttpClient http) { _http = http; }

        public Task<DeviceStatus> GetStatusAsync(CancellationToken ct = default) =>
            GetAsync<DeviceStatus>("/status", ct);

        public Task<FanDiagnostics> GetDiagnosticsAsync(CancellationToken ct = default) =>
            GetAsync<FanDiagnostics>("/diagnostics", ct);

        public async Task<FanTestResult> RunFanTestAsync(CancellationToken ct = default)
        {
            using var response = await _http.PostAsync("/diagnostics/fan-test", null, ct);
            return await ReadAsync<FanTestResult>(response, ct);
        }

        private async Task<T> GetAsync<T>(string path, CancellationToken ct) where T : class
        {
            using var response = await _http.GetAsync(path, ct);
            return await ReadAsync<T>(response, ct);
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct) where T : class
        {
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await JsonSerializer.DeserializeAsync<T>(stream, _json, ct)
                ?? throw new JsonException("FanApp returned an empty response.");
        }

        public Task SetLampAsync(bool on, CancellationToken ct = default) =>
            PostAsync("/lamp", new { on }, ct);

        public Task SetSpeedAsync(int value, CancellationToken ct = default) =>
            PostAsync("/fan/speed", new { value }, ct);

        private async Task PostAsync(string path, object payload, CancellationToken ct)
        {
            using var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var response = await _http.PostAsync(path, body, ct);
            response.EnsureSuccessStatusCode();
        }
    }
}
