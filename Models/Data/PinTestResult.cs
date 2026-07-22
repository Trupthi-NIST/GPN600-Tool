using System;
using System.Collections.Generic;

namespace GPN600_001_Testtool.Models.Data
{
    /// <summary>
    /// Aggregated result of a PIN test (offline or online).
    /// </summary>
    public class PinTestResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string PinBlock { get; set; }
        public string Pin { get; set; }
        public List<ApplicationInfo> Applications { get; set; }
        public ApplicationInfo SelectedApplication { get; set; }
        public TransactionInfo Transaction { get; set; }

        public PinTestResult()
        {
            Success = false;
            Message = string.Empty;
            PinBlock = string.Empty;
            Pin = string.Empty;
            Applications = new List<ApplicationInfo>();
        }
    }

    /// <summary>
    /// Transaction info parsed from CnQ response.
    /// </summary>
    public class TransactionInfo
    {
        public byte[] TVR { get; set; } = new byte[5];
        public byte[] TSI { get; set; } = new byte[2];
        public byte PinTriesRemaining { get; set; }

        /// <summary>
        /// Spec ASL-NP-37625-01 §8.17.11: 0x00 = No request, 0x01 = Requested (offline PIN).
        /// No other value is defined for GPN600 (0x03 "online PIN" was MPT200-only, D5).
        /// </summary>
        public byte PinRequired { get; set; }

        public string TVRHex => BitConverter.ToString(TVR).Replace("-", "");
        public string TSIHex => BitConverter.ToString(TSI).Replace("-", "");

        public string PinRequiredStatus
        {
            get
            {
                switch (PinRequired)
                {
                    case 0x00: return "No PIN required";
                    case 0x01: return "Offline PIN required";
                    default:   return $"Undefined (0x{PinRequired:X2}) — spec §8.17.11 defines only 0x00/0x01";
                }
            }
        }

        public override string ToString()
            => $"TVR: {TVRHex}, TSI: {TSIHex}, PIN Tries: {PinTriesRemaining}, PIN Req: {PinRequiredStatus}";
    }
}
