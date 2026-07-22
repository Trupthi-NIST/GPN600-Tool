using System;

namespace GPN600_001_Testtool.Models.Device
{
    public class DeviceInfo
    {
        public string DeviceType { get; set; } = string.Empty;
        public string PID { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string PortName { get; set; } = string.Empty;
        public DateTime ConnectionTime { get; set; } = DateTime.MinValue;

        public string DisplayName =>
            DeviceType == "USB"
                ? $"USB Device (PID: {PID}) — Serial: {SerialNumber}"
                : $"{DeviceType} Device — {PortName}";

        public TimeSpan ConnectionDuration =>
            ConnectionTime == DateTime.MinValue ? TimeSpan.Zero : DateTime.Now - ConnectionTime;

        public override string ToString() => DisplayName;
    }
}
