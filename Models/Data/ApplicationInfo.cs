using System;

namespace GPN600_001_Testtool.Models.Data
{
    /// <summary>
    /// EMV Application info from a CnA response (one entry per AID on the card).
    /// </summary>
    public class ApplicationInfo
    {
        public byte[] AID { get; set; }
        public ushort AIDTag { get; set; }       // 0x0084 or 0x004F
        public string Label { get; set; }
        public byte PriorityIndicator { get; set; }

        public string AIDHex => (AID == null || AID.Length == 0)
            ? string.Empty
            : BitConverter.ToString(AID).Replace("-", "");

        public override string ToString()
            => $"AID: {AIDHex}, Tag: 0x{AIDTag:X4}, Label: {Label ?? "N/A"}, Priority: {PriorityIndicator}";
    }
}
