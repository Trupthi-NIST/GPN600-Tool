using System;
using System.Runtime.InteropServices;
using System.Text;

namespace GPN600_001_Testtool.Models.Communication
{
    /// <summary>
    /// P/Invoke wrapper for NidecLib.dll — USB transport for the GPN600-001 ICCR.
    /// Trimmed to the surface needed for connect/disconnect/version/trace.
    /// </summary>
    public static class NidecLibWrapper
    {
        private const string NIDEC_LIB_DLL = "NidecLib.dll";

        public const int MAX_PORT_NAME_SIZE = 256;
        public const int MAX_DATA_ARRAY_SIZE = 8192;

        public const uint NO_ERROR = 0x0000;
        public const uint CANNOT_CREATE_OBJECT_ERROR = 0x0001;
        public const uint CANNOT_OPEN_PORT_ERROR = 0x0002;
        public const uint DEVICE_NOT_CONNECTED_ERROR = 0x0003;
        public const uint DEVICE_ALREADY_CONNECTED_ERROR = 0x0004;
        public const uint REPLY_TIMEOUT = 0x0009;
        public const uint TRACE_FILE_OPEN_ERROR = 0x000C;
        public const uint ACCESS_VIOLATION_ERROR = 0x000D;
        public const uint INVALID_DEVICE_TYPE_ERROR = 0x000E;
        public const uint INVALID_PARAMETER_ERROR = 0x0012;
        public const uint CANNOT_OPEN_DRIVER_ERROR = 0x0015;
        public const uint INVALID_DATA_ERROR = 0x0017;
        public const uint UNKNOWN_ERROR = 0x0018;
        public const uint NEGATIVE_RESPONSE_ERROR = 0x0100;

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint ConnectDevice(
            [MarshalAs(UnmanagedType.LPStr)] string deviceType,
            [MarshalAs(UnmanagedType.LPStr)] string portNameIn,
            uint connectionParam,
            [MarshalAs(UnmanagedType.LPStr)] StringBuilder portNameOut
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint DisconnectDevice(
            [MarshalAs(UnmanagedType.LPStr)] string portName
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CheckConnection(
            [MarshalAs(UnmanagedType.LPStr)] string portName
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.LPStr)]
        public static extern string GetDllRevision();

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint TraceOpen(
            [MarshalAs(UnmanagedType.LPStr)] string portName,
            [MarshalAs(UnmanagedType.LPStr)] string filePath
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint TraceClose(
            [MarshalAs(UnmanagedType.LPStr)] string portName
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint TraceWrite(
            [MarshalAs(UnmanagedType.LPStr)] string portName,
            [MarshalAs(UnmanagedType.LPStr)] string message
        );

        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall)]
        public static extern uint ExecuteCommand(
            [MarshalAs(UnmanagedType.LPStr)] string portName,
            [MarshalAs(UnmanagedType.LPArray)] byte[] sendData,
            uint sendDataLen,
            [MarshalAs(UnmanagedType.LPArray)] byte[] receiveBuffer,
            uint receiveBufferLen,
            out uint receivedLen,
            uint timeoutMs
        );

        // Aborts whatever command is currently in flight on the device. Useful for unblocking
        // long polls (C22 swipe wait), PINPAD entry, and any command that's hanging.
        [DllImport(NIDEC_LIB_DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        public static extern uint CancelCommand(
            [MarshalAs(UnmanagedType.LPStr)] string portName
        );

        public static string GetErrorMessage(uint errorCode)
        {
            switch (errorCode)
            {
                case NO_ERROR: return "Success";
                case CANNOT_CREATE_OBJECT_ERROR: return "Cannot create object";
                case CANNOT_OPEN_PORT_ERROR: return "Cannot open port";
                case DEVICE_NOT_CONNECTED_ERROR: return "Device not connected";
                case DEVICE_ALREADY_CONNECTED_ERROR: return "Device already connected";
                case REPLY_TIMEOUT: return "Reply timeout";
                case TRACE_FILE_OPEN_ERROR: return "Trace file open error";
                case ACCESS_VIOLATION_ERROR: return "Access violation error";
                case INVALID_DEVICE_TYPE_ERROR: return "Invalid device type";
                case INVALID_PARAMETER_ERROR: return "Invalid parameter";
                case CANNOT_OPEN_DRIVER_ERROR: return "Cannot open driver";
                case INVALID_DATA_ERROR: return "Invalid data";
                case NEGATIVE_RESPONSE_ERROR: return "Device returned negative response";
                default: return $"Unknown error (0x{errorCode:X4})";
            }
        }

        // Spec ASL-NP-37625-03 §5: every response begins with 'P' (positive) or 'N' (negative).
        // Negative response layout: 'N' cm pm e1 e0 (5 bytes); e1 e0 is ASCII error code.
        public static bool IsNegativeResponse(byte[] responseData)
            => responseData != null && responseData.Length >= 1 && responseData[0] == (byte)'N';

        public static string GetNegativeResponseMessage(byte[] responseData)
        {
            if (responseData == null || responseData.Length < 5)
                return "Negative response (malformed: expected 'N' cm pm e1 e0, got too few bytes)";

            // Layout per spec §5: 'N' cm pm e1 e0. cm/pm echo the failed command;
            // e1 e0 is the 2-char ASCII error code.
            char cm = (char)responseData[1];
            char pm = (char)responseData[2];
            string code = Encoding.ASCII.GetString(responseData, 3, 2);
            string meaning = DescribeErrorCode(code);

            // C8 (EMV transaction error) carries a 2-byte kernel error code after the
            // 5-byte header (ASL-NP-37625-01 §8.17 Table 8-1 / §9.7).
            string extra = string.Empty;
            if (code == "C8" && responseData.Length >= 7)
                extra = $", EMV kernel error 0x{responseData[5]:X2}{responseData[6]:X2}";

            return $"Negative response (cm='{cm}' pm='{pm}'): error {code} — {meaning}{extra}";
        }

        /// <summary>
        /// Maps a 2-char ASCII error code to its meaning. Full catalog from
        /// ASL-NP-37625-01 §7.3 (Tables 7-7..7-11) and §9 (Explanation of error code).
        /// </summary>
        public static string DescribeErrorCode(string code)
        {
            switch (code)
            {
                // §9.1 communication / §7-7
                case "00": return "No error";
                case "01": return "Undefined command";
                case "02": return "Command execution impossible (prerequisite not met / wrong state)";
                case "03": return "Hardware not present";
                case "04": return "Command data error";
                case "07": return "Incomplete at intake/withdraw";
                case "08": return "Time-out at intake (at least one magnetic track read)";
                case "09": return "Time-out at intake/withdraw";
                // §9.2 reading / §7-8
                case "20": return "Card not read yet (or read buffer cleared)";
                case "21": return "No start sentinel";
                case "22": return "VRC (parity) error on read data";
                case "23": return "No end sentinel / too many data";
                case "24": return "LRC error";
                case "25": return "Requested track has no magnetic data";
                case "27": return "Start/end sentinel + LRC only (no data block)";
                // §9.3 power
                case "30": return "Power failure detected";
                // §9.4 ICC / §7-9
                case "60": return "ICC Vcc (power line) abnormal — card disconnected";
                case "61": return "ATR receiving error";
                case "63": return "IC card communication error (no response / timeout)";
                case "64": return "IC card communication error (protocol)";
                case "65": return "IC command sent before ATR (activate ICC first)";
                case "66": return "IC card ATR not supported by ICRW";
                case "69": return "IC card ATR does not match EMV";
                // §9.5 / §9.6 / security
                case "70": return "Flash ROM write/erase error";
                case "71": return "User program area CRC error";
                case "72": return "EEPROM operation error";
                case "74": return "Security error — device may be in terminal state; restart required";
                // NFC / §7-11
                case "A2": return "NFC module non-response";
                case "A3": return "NFC module communication (no ACK)";
                // PIN / EMV L2 / §9.7 / §7-11
                case "C0": return "PIN verification failed";
                case "C4": return "PIN entry timeout";
                case "C5": return "Invalid parameter for EMV processing";
                case "C6": return "Out of memory for EMV processing";
                case "C7": return "Processing error (non-EMV-L2, e.g. IC communication)";
                case "C8": return "EMV transaction error (see kernel error code)";
                case "C9": return "DUKPT transaction counter overflow — inject a new key";
                case "CA": return "DUKPT encryption error / IPEK not injected";
                case "CD": return "Unexecutable application selected on ReadRecord";
                case "E3": return "PIN value is all zero";
                case "E4": return "PIN verification failed (reason other than PIN mismatch)";
                case "E5": return "AID error — card blocked";
                // QR
                case "D0": return "Device error (QR code reading)";
                case "D1": return "QR code buffer overflow";
                default: return "Unknown error code (not defined in ASL-NP-37625-01 §7.3)";
            }
        }

        public static string BytesToHexString(byte[] bytes, bool withSpaces = true)
        {
            if (bytes == null) return string.Empty;
            return withSpaces
                ? BitConverter.ToString(bytes).Replace("-", " ")
                : BitConverter.ToString(bytes).Replace("-", "");
        }

        public static byte[] HexStringToBytes(string hexString)
        {
            if (string.IsNullOrEmpty(hexString))
                throw new ArgumentException("Hex string cannot be null or empty", nameof(hexString));
            string clean = hexString.Replace(" ", "").Replace("-", "");
            if (clean.Length % 2 != 0)
                throw new ArgumentException("Hex string must have even number of characters", nameof(hexString));
            byte[] result = new byte[clean.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result[i] = Convert.ToByte(clean.Substring(i * 2, 2), 16);
            return result;
        }

        public static bool IsDllAvailable()
        {
            try
            {
                string version = GetDllRevision();
                return !string.IsNullOrEmpty(version);
            }
            catch (DllNotFoundException) { return false; }
            catch (Exception) { return false; }
        }
    }
}
