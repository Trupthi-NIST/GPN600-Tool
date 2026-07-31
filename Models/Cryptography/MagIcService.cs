using System;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// Magnetic-stripe read and IC Card (ICC) control service.
    /// ASL-NP-37625-01 §8.4 (Mag-Track Read), §8.7 (SwipeRead), §8.9 (ICC control).
    /// </summary>
    public class MagIcService
    {
        private readonly DeviceManager _deviceManager;
        private const uint DefaultTimeoutMs = 10000;
        private const uint IccTimeoutMs = 30000;

        public MagIcService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── §8.7 SwipeRead Enable/Disable ──

        /// <summary>
        /// Enable magnetic-stripe swipe read (C90 = 'C' 0x39 0x30, §8.7).
        /// Must be called before Mag-Track Read commands.
        /// </summary>
        public async Task<DeviceCommandResult> EnableSwipeReadAsync()
        {
            byte[] cmd = { (byte)'C', 0x39, 0x30 };
            _deviceManager.Log(LogLevel.INFO, "Sending C90 (Enable Swipe Read, §8.7)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "C90 OK — swipe read enabled. Swipe card now.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"C90 failed: {result.ErrorMessage}");

            return result;
        }

        /// <summary>
        /// Disable magnetic-stripe swipe read (C9A = 'C' 0x39 0x41, §8.7.2).
        /// </summary>
        public async Task<DeviceCommandResult> DisableSwipeReadAsync()
        {
            byte[] cmd = { (byte)'C', 0x39, 0x41 };
            _deviceManager.Log(LogLevel.INFO, "Sending C9A (Disable Swipe Read, §8.7.2)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "C9A OK — swipe read disabled.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"C9A failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── §8.4 Mag-Track Read ──

        /// <summary>
        /// Read magnetic track data (C2x = 'C' 0x32 pm, §8.4).
        /// pm=0x31: Track 1, pm=0x32: Track 2, pm=0x33: Track 3.
        /// SwipeRead must be enabled first (C90).
        /// Note: Plain text read is evaluation firmware only.
        /// </summary>
        public async Task<DeviceCommandResult> ReadMagTrackAsync(byte trackNumber)
        {
            if (trackNumber < 1 || trackNumber > 3)
                return Fail("Track number must be 1, 2, or 3.");

            byte pm = (byte)(0x30 + trackNumber); // 0x31, 0x32, 0x33
            byte[] cmd = { (byte)'C', 0x32, pm };

            _deviceManager.Log(LogLevel.INFO,
                $"Sending C2{trackNumber} (Read Mag Track {trackNumber}, §8.4)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length > 0)
                {
                    string trackData = Encoding.ASCII.GetString(payload);
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C2{trackNumber} OK — Track {trackNumber}: {trackData}");
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C2{trackNumber} OK — no data (track may be empty).");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR,
                    $"C2{trackNumber} failed: {result.ErrorMessage}");
            }

            return result;
        }

        /// <summary>
        /// Clear mag reading data buffer (C26 = 'C' 0x32 0x36, §8.4).
        /// </summary>
        public async Task<DeviceCommandResult> ClearMagBufferAsync()
        {
            byte[] cmd = { (byte)'C', 0x32, 0x36 };
            _deviceManager.Log(LogLevel.INFO, "Sending C26 (Clear Mag Buffer, §8.4)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "C26 OK — mag buffer cleared.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"C26 failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── §8.9.1 ICC Power On ──

        /// <summary>
        /// ICC Power On (C80 = 'C' 0x38 0x30 [Vcc], §8.9.1).
        /// Closes shutter, supplies power, releases reset, receives ATR.
        /// Vcc options:
        ///   0x30 = +5V EMV (default)
        ///   0x33 = +5V ISO7816-3
        ///   0x35 = +3V ISO7816-3 (then adjust per ATR T=15)
        ///   0x36 = +5V ISO7816-3 (then adjust per ATR T=15)
        ///   0x38 = Auto (5V → 3V → 1.8V)
        /// Returns ATR (max 33 bytes) in response.
        /// </summary>
        public async Task<DeviceCommandResult> IccPowerOnAsync(byte vcc = 0x30)
        {
            byte[] cmd;
            if (vcc == 0x30)
            {
                // Default — no Vcc parameter needed
                cmd = new byte[] { (byte)'C', 0x38, 0x30 };
            }
            else
            {
                cmd = new byte[] { (byte)'C', 0x38, 0x30, vcc };
            }

            string vccDesc = GetVccDescription(vcc);
            _deviceManager.Log(LogLevel.INFO,
                $"Sending C80 (ICC Power On, Vcc={vccDesc}, §8.9.1)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, IccTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length > 0)
                {
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C80 OK — ATR ({payload.Length} bytes): "
                        + Aes128Crypto.BytesToHexString(payload));
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC, "C80 OK — ICC powered on (no ATR data).");
                }
            }
            else
            {
                string errDetail = ParseIccError(result.ErrorMessage);
                _deviceManager.Log(LogLevel.ERROR,
                    $"C80 failed: {result.ErrorMessage}. {errDetail}");
            }

            return result;
        }

        #endregion

        #region ── §8.9.2 ICC Power Off ──

        /// <summary>
        /// ICC Power Off (C81 = 'C' 0x38 0x31, §8.9.2).
        /// Deactivates IC card.
        /// </summary>
        public async Task<DeviceCommandResult> IccPowerOffAsync()
        {
            byte[] cmd = { (byte)'C', 0x38, 0x31 };
            _deviceManager.Log(LogLevel.INFO, "Sending C81 (ICC Power Off, §8.9.2)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "C81 OK — ICC deactivated.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"C81 failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── §8.9.3 Inquire ICC Status ──

        /// <summary>
        /// Inquire ICC Status (C82 = 'C' 0x38 0x32, §8.9.3).
        /// Returns status byte with VCC, clock, and active state.
        /// </summary>
        public async Task<DeviceCommandResult> InquireIccStatusAsync()
        {
            byte[] cmd = { (byte)'C', 0x38, 0x32 };
            _deviceManager.Log(LogLevel.INFO, "Sending C82 (Inquire ICC Status, §8.9.3)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 1)
                {
                    string status = ParseIccStatus(payload[0]);
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C82 OK — ICC Status: {status}");
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC, "C82 OK.");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR, $"C82 failed: {result.ErrorMessage}");
            }

            return result;
        }

        #endregion

        #region ── §8.9.9 ICC Warm Reset ──

        /// <summary>
        /// ICC Warm Reset (C89 = 'C' 0x38 0x39, §8.9.9).
        /// Sends reset pulse while keeping contacts active, receives new ATR.
        /// ICC must already be powered on.
        /// </summary>
        public async Task<DeviceCommandResult> IccWarmResetAsync()
        {
            byte[] cmd = { (byte)'C', 0x38, 0x39 };
            _deviceManager.Log(LogLevel.INFO, "Sending C89 (ICC Warm Reset, §8.9.9)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, IccTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length > 0)
                {
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C89 OK — new ATR ({payload.Length} bytes): "
                        + Aes128Crypto.BytesToHexString(payload));
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC, "C89 OK — warm reset done.");
                }
            }
            else
            {
                string errDetail = ParseIccError(result.ErrorMessage);
                _deviceManager.Log(LogLevel.ERROR,
                    $"C89 failed: {result.ErrorMessage}. {errDetail}");
            }

            return result;
        }

        #endregion

        #region ── §8.9.10 ICC Auto Communication (T=0/T=1) ──

        /// <summary>
        /// ICC Automatic Communication (C88 = 'C' 0x38 0x38 + C-APDU, §8.9.10).
        /// Exchanges data with IC card using auto-detected protocol (T=0 or T=1).
        /// Max C-APDU: 1000 bytes (T=1) or 261 bytes (T=0).
        /// Note: Evaluation firmware only.
        /// </summary>
        public async Task<DeviceCommandResult> IccAutoCommAsync(byte[] cApdu)
        {
            if (cApdu == null || cApdu.Length == 0)
                return Fail("C-APDU data is required.");
            if (cApdu.Length > 1000)
                return Fail("C-APDU exceeds max 1000 bytes.");

            byte[] cmd = new byte[3 + cApdu.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x38;
            cmd[2] = 0x38;
            Buffer.BlockCopy(cApdu, 0, cmd, 3, cApdu.Length);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending C88 (ICC Auto Comm, {cApdu.Length} bytes C-APDU, §8.9.10)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, IccTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length > 0)
                {
                    _deviceManager.Log(LogLevel.SUCC,
                        $"C88 OK — R-APDU ({payload.Length} bytes): "
                        + Aes128Crypto.BytesToHexString(payload));
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC, "C88 OK — no response data.");
                }
            }
            else
            {
                string errDetail = ParseIccError(result.ErrorMessage);
                _deviceManager.Log(LogLevel.ERROR,
                    $"C88 failed: {result.ErrorMessage}. {errDetail}");
            }

            return result;
        }

        #endregion

        #region ── Helpers ──

        public static string ParseIccStatus(byte sti)
        {
            var sb = new StringBuilder();

            // Active bit (b0)
            bool active = (sti & 0x01) != 0;
            sb.Append(active ? "Active" : "Inactive");

            // VCC voltage
            bool v18 = (sti & 0x10) != 0;
            bool v5v3 = (sti & 0x02) != 0;

            if (v18)
                sb.Append(", VCC=1.8V");
            else if (v5v3)
                sb.Append(", VCC=3V");
            else
                sb.Append(", VCC=5V");

            // Clock
            int clk = (sti >> 2) & 0x03;
            switch (clk)
            {
                case 0: sb.Append(", No clock"); break;
                case 1: sb.Append(", CLK=4.80MHz"); break;
                default: sb.Append(", CLK=Reserved"); break;
            }

            sb.Append($" (raw: 0x{sti:X2})");
            return sb.ToString();
        }

        private static string GetVccDescription(byte vcc)
        {
            switch (vcc)
            {
                case 0x30: return "+5V EMV (default)";
                case 0x33: return "+5V ISO7816-3";
                case 0x35: return "+3V ISO7816-3 (auto T=15)";
                case 0x36: return "+5V ISO7816-3 (auto T=15)";
                case 0x38: return "Auto (5V→3V→1.8V)";
                default: return $"0x{vcc:X2}";
            }
        }

        private static string ParseIccError(string errorMsg)
        {
            if (errorMsg == null) return "";
            if (errorMsg.Contains("60")) return "Power failure detected on VCC.";
            if (errorMsg.Contains("61")) return "ATR receive error.";
            if (errorMsg.Contains("63")) return "Timeout (BWT/CWT/WWT expired).";
            if (errorMsg.Contains("64")) return "Protocol error.";
            if (errorMsg.Contains("65")) return "ICC not activated — power on first.";
            if (errorMsg.Contains("66")) return "ATR protocol not supported by ICRW.";
            if (errorMsg.Contains("69")) return "ATR protocol not EMV-compliant.";
            return "";
        }

        private static byte[] ExtractPayload(byte[] response, int offset)
        {
            if (response == null || response.Length <= offset) return null;
            byte[] p = new byte[response.Length - offset];
            Buffer.BlockCopy(response, offset, p, 0, p.Length);
            return p;
        }

        private static DeviceCommandResult Fail(string message)
        {
            return new DeviceCommandResult
            {
                Success = false,
                ErrorCode = 0,
                ErrorMessage = message
            };
        }

        #endregion
    }
}