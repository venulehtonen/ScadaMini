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
    }

    public sealed class DeviceApi : IDeviceApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json =
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        public DeviceApi(HttpClient http) { _http = http; }

        public async Task<DeviceStatus> GetStatusAsync(CancellationToken ct = default)
        {
            using var resp = await _http.GetAsync("/status", ct);
            resp.EnsureSuccessStatusCode();
            await using var s = await resp.Content.ReadAsStreamAsync(ct);
            var data = await JsonSerializer.DeserializeAsync<DeviceStatus>(s, _json, ct);
            return data ?? throw new JsonException("FanApp returned an empty status.");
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
