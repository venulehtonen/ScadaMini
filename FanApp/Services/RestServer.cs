using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FanApp.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FanApp.Services
{
    public class RestServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        public DeviceSettings Settings { get; private set; }
        public DeviceState State { get; private set; }

        // C# 7.3: ingen nullable-operator på eventet
        public event Action<DeviceState> StateChanged;

        private void Notify()
        {
            var handler = StateChanged;
            if (handler != null) handler(State);
        }

        public RestServer(DeviceSettings settings = null, DeviceState state = null)
        {
            Settings = settings ?? new DeviceSettings { Port = 5001 };
            State = state ?? new DeviceState();

            var prefix = "http://localhost:" + Settings.Port + "/";
            _listener.Prefixes.Add(prefix);
        }

        public Task<DeviceState> SetLampAsync(bool on)
        {
            State.LampOn = on;
            State.LastUpdated = DateTime.UtcNow;
            Notify();
            return Task.FromResult(State);
        }

        public Task<DeviceState> SetSpeedAsync(int value)
        {
            if (value < 0) value = 0;
            if (value > 100) value = 100;
            State.FanSpeed = value;
            State.LastUpdated = DateTime.UtcNow;
            Notify();
            return Task.FromResult(State);
        }

        public async Task StartAsync()
        {
            _listener.Start();
            Task.Run(() => AcceptLoop(_cts.Token));
            await Task.CompletedTask;
        }

        private async Task AcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var ctx = await _listener.GetContextAsync();
                    Task.Run(() => Handle(ctx));
                }
                catch (ObjectDisposedException) { break; }
                catch (HttpListenerException) { break; }
                catch { /* ignore */ }
            }
        }

        private async Task Handle(HttpListenerContext ctx)
        {
            try
            {
                var req = ctx.Request;
                var res = ctx.Response;

                if (req.HttpMethod == "GET" && req.Url != null && req.Url.AbsolutePath == "/status")
                {
                    await WriteJson(res, State);
                    return;
                }

                if (req.HttpMethod == "POST" && req.Url != null && req.Url.AbsolutePath == "/lamp")
                {
                    string body;
                    using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                        body = await reader.ReadToEndAsync();

                    var on = JObject.Parse(body)["on"].Value<bool>();
                    var st = await SetLampAsync(on);
                    await WriteJson(res, st);
                    return;
                }

                if (req.HttpMethod == "POST" && req.Url != null && req.Url.AbsolutePath == "/fan/speed")
                {
                    string body;
                    using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                        body = await reader.ReadToEndAsync();

                    var v = JObject.Parse(body)["value"].Value<int>();
                    var st = await SetSpeedAsync(v);
                    await WriteJson(res, st);
                    return;
                }

                res.StatusCode = 404;
                res.Close();
            }
            catch
            {
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
            }
        }

        private static async Task WriteJson(HttpListenerResponse res, object data)
        {
            var json = JsonConvert.SerializeObject(data);
            var buf = Encoding.UTF8.GetBytes(json);
            res.ContentType = "application/json";
            res.ContentEncoding = Encoding.UTF8;
            res.StatusCode = 200;
            res.ContentLength64 = buf.Length;
            await res.OutputStream.WriteAsync(buf, 0, buf.Length);
            res.Close();
        }

        public void Dispose()
        {
            _cts.Cancel();
            try { _listener.Stop(); } catch { }
            _listener.Close();
            _cts.Dispose();
        }
    }
}
