namespace GPN600_001_Testtool.Models.Device
{
    public class DeviceConnectionResult
    {
        public bool Success { get; set; }
        public uint ErrorCode { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string PortName { get; set; } = string.Empty;
        public DeviceInfo DeviceInfo { get; set; } = new DeviceInfo();
    }

    public class DeviceOperationResult
    {
        public bool Success { get; set; }
        public uint ErrorCode { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class DeviceCommandResult
    {
        public bool Success { get; set; }
        public uint ErrorCode { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public byte[] ResponseData { get; set; }
        public byte[] Data { get; set; }
    }
}
