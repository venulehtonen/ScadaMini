using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FanApp.Models
{
    public class DeviceSettings
    {
        public string DeviceId { get; set; } = "fan-001";
        public int Port { get; set; } = 5001;  // byt om något krockar
    }
}
