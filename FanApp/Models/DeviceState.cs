using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FanApp.Models
{
    public class DeviceState
    {
        public bool LampOn { get; set; }           // kan vara din “Start/Stop”
        public int FanSpeed { get; set; }          // 0..100
        public double CurrentTemp { get; set; } = 22.3;
        public string[] ActiveFaultCodes { get; set; } = Array.Empty<string>();
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}
