using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HMI.models;

namespace HMI.Services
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
        private readonly string _baseUrl = "http://localhost:5001"; // byt om din MainApp använder annan port
        private static readonly JsonSerializerOptions _json =
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        public DeviceApi(HttpClient http) { _http = http; }

        public async Task<DeviceStatus> GetStatusAsync(CancellationToken ct = default)
        {
            using var resp = await _http.GetAsync($"{_baseUrl}/status", ct);
            resp.EnsureSuccessStatusCode();
            await using var s = await resp.Content.ReadAsStreamAsync(ct);
            var data = await JsonSerializer.DeserializeAsync<DeviceStatus>(s, _json, ct);
            return data ?? new DeviceStatus();
        }

        public Task SetLampAsync(bool on, CancellationToken ct = default)
        {
            var body = JsonSerializer.Serialize(new { on });
            return _http.PostAsync($"{_baseUrl}/lamp",
                new StringContent(body, Encoding.UTF8, "application/json"), ct);
        }

        public Task SetSpeedAsync(int value, CancellationToken ct = default)
        {
            var body = JsonSerializer.Serialize(new { value });
            return _http.PostAsync($"{_baseUrl}/fan/speed",
                new StringContent(body, Encoding.UTF8, "application/json"), ct);
        }
    }
}
