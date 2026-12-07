using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScadaMini.Client.Models
{
    public class DeviceStatus
    {
        public bool LampOn { get; set; }
        public int FanSpeed { get; set; }
        public double CurrentTemp { get; set; }
        public string[] ActiveFaultCodes { get; set; } = Array.Empty<string>();
        public System.DateTime LastUpdated { get; set; }
    }
}
