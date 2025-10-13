using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HMI.models
{
    public class DeviceStatus
    {
        public bool LampOn { get; set; }
        public int FanSpeed { get; set; }
        public double CurrentTemp { get; set; }
        public System.DateTime LastUpdated { get; set; }
    }
}
