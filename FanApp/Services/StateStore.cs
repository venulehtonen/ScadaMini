using System.IO;
using FanApp.Models;
using Newtonsoft.Json;

namespace FanApp.Services
{
    public class StateStore
    {
        private readonly string _statePath = "state.json";
        private readonly string _settingsPath = "settings.json";

        public DeviceSettings LoadSettings()
        {
            if (File.Exists(_settingsPath))
            {
                var txt = File.ReadAllText(_settingsPath);
                var obj = JsonConvert.DeserializeObject<DeviceSettings>(txt);
                return obj ?? new DeviceSettings();
            }
            return new DeviceSettings();
        }

        public void SaveSettings(DeviceSettings s)
        {
            var txt = JsonConvert.SerializeObject(s, Formatting.Indented);
            File.WriteAllText(_settingsPath, txt);
        }

        public DeviceState LoadState()
        {
            if (File.Exists(_statePath))
            {
                var txt = File.ReadAllText(_statePath);
                var obj = JsonConvert.DeserializeObject<DeviceState>(txt);
                return obj ?? new DeviceState();
            }
            return new DeviceState();
        }

        public void SaveState(DeviceState s)
        {
            var txt = JsonConvert.SerializeObject(s, Formatting.Indented);
            File.WriteAllText(_statePath, txt);
        }
    }
}
