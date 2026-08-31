using System;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// Online PIN (DUKPT) service.
    /// ASL-NP-37625-01 §8.18: Enter PIN (Cp0), Get Key Code (Cp1),
    /// Get PIN Block DUKPT (Cp2), Cancel PIN (Cp3).
    /// </summary>
    public class OnlinePinService
    {
        private readonly DeviceManager _deviceManager;
        private const uint DefaultTimeoutMs = 10000;
        private const uint PinEntryTimeoutMs = 65000;

        public OnlinePinService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── §8.18.1 Enter PIN (Cp0 = 'C' 0x70 0x30) ──

        /// <summary>
        /// Start PIN entry on device screen.
        /// Command: 'C' 0x70 0x30 + mode(1) + PIN digits(1).
        /// mode: 0x00=normal keypad, 0x01=random keypad layout.
        /// pinDigits: 0x04 to 0x0C (4 to 12 digits).
        /// Screen ends on: Enter/Cancel/CancelCommand/60s timeout.
        /// </summary>
        public async Task<DeviceCommandResult> EnterPinAsync(
            bool randomKeypad = false, byte pinDigits = 0x04)
        {
            if (pinDigits < 0x04 || pinDigits > 0x0C)
                return Fail("PIN digits must be 4-12 (0x04-0x0C).");

            byte mode = randomKeypad ? (byte)0x01 : (byte)0x00;

            byte[] cmd = { (byte)'C', 0x70, 0x30, mode, pinDigits };

            _deviceManager.Log(LogLevel.INFO,
                $"Sending Cp0 (Enter PIN, mode={mode:X2}, digits={pinDigits}, §8.18.1)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, PinEntryTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC,
                    "Cp0 OK — PIN entry screen displayed on device.");
            else
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cp0 failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── §8.18.2 Get Key Code (Cp1 = 'C' 0x70 0x31) ──

        /// <summary>
        /// Get next key code pressed during PIN entry.
        /// Command: 'C' 0x70 0x31.
        /// Returns 1 byte key code:
        ///   0x20 = digit (0-9), 0x16 = Backspace, 0x18 = Enter,
        ///   0x19 = Cancel, 0x23 = '#', 0x2A = '*', 0x0A = no key pressed.
        /// Error C4 = 60s total timeout expired.
        /// </summary>
        public async Task<OnlinePinKeyResult> GetKeyCodeAsync()
        {
            byte[] cmd = { (byte)'C', 0x70, 0x31 };

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, PinEntryTimeoutMs));

            var keyResult = new OnlinePinKeyResult { DeviceResult = result };

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 1)
                {
                    keyResult.KeyCode = payload[0];
                    _deviceManager.Log(LogLevel.INFO,
                        $"Cp1 — Key: {GetKeyDescription(payload[0])}");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cp1 failed: {result.ErrorMessage}");
            }

            return keyResult;
        }

        /// <summary>
        /// Polls key codes until Enter (0x18) or Cancel (0x19) is pressed.
        /// Calls the callback for each key event.
        /// </summary>
        public async Task<OnlinePinKeyResult> PollKeysUntilDoneAsync(
            Action<OnlinePinKeyResult> onKey)
        {
            OnlinePinKeyResult lastKey = null;

            while (true)
            {
                lastKey = await GetKeyCodeAsync();
                onKey?.Invoke(lastKey);

                if (!lastKey.DeviceResult.Success)
                    break;
                if (lastKey.KeyCode == 0x18) // Enter
                    break;
                if (lastKey.KeyCode == 0x19) // Cancel
                    break;
            }

            return lastKey;
        }

        #endregion

        #region ── §8.18.3 Get PIN Block DUKPT (Cp2 = 'C' 0x70 0x32) ──

        /// <summary>
        /// Get DUKPT-encrypted PIN block (ISO 9564 Format 0).
        /// Command: 'C' 0x70 0x32.
        /// Must execute within 1 minute after Enter key pressed.
        /// Response: KSN(10) + Encrypted PIN Block(8) + MAC(8) = 26 bytes.
        /// Error 02/04 = no PIN/PAN data.
        /// </summary>
        public async Task<OnlinePinBlockResult> GetPinBlockDukptAsync()
        {
            byte[] cmd = { (byte)'C', 0x70, 0x32 };

            _deviceManager.Log(LogLevel.INFO,
                "Sending Cp2 (Get PIN Block DUKPT, §8.18.3)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            var pinResult = new OnlinePinBlockResult { DeviceResult = result };

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 26)
                {
                    pinResult.Ksn = new byte[10];
                    pinResult.EncryptedPinBlock = new byte[8];
                    pinResult.Mac = new byte[8];

                    Buffer.BlockCopy(payload, 0, pinResult.Ksn, 0, 10);
                    Buffer.BlockCopy(payload, 10, pinResult.EncryptedPinBlock, 0, 8);
                    Buffer.BlockCopy(payload, 18, pinResult.Mac, 0, 8);

                    _deviceManager.Log(LogLevel.SUCC,
                        $"Cp2 OK — KSN: {Aes128Crypto.BytesToHexString(pinResult.Ksn)}, "
                        + $"PIN Block: {Aes128Crypto.BytesToHexString(pinResult.EncryptedPinBlock)}");
                }
                else
                {
                    _deviceManager.Log(LogLevel.WARN,
                        $"Cp2 OK — unexpected payload length: {payload?.Length ?? 0}");
                }
            }
            else
            {
                string errDetail = "";
                if (result.ErrorMessage != null)
                {
                    if (result.ErrorMessage.Contains("02"))
                        errDetail = "No PIN data (PIN entry not completed).";
                    else if (result.ErrorMessage.Contains("04"))
                        errDetail = "No PAN data.";
                }
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cp2 failed: {result.ErrorMessage}. {errDetail}");
            }

            return pinResult;
        }

        #endregion

        #region ── §8.18.4 Cancel PIN Operation (Cp3 = 'C' 0x70 0x33) ──

        /// <summary>
        /// Forcibly cancel PIN entry and delete entered PIN.
        /// Command: 'C' 0x70 0x33.
        /// </summary>
        public async Task<DeviceCommandResult> CancelPinAsync()
        {
            byte[] cmd = { (byte)'C', 0x70, 0x33 };

            _deviceManager.Log(LogLevel.INFO,
                "Sending Cp3 (Cancel PIN Operation, §8.18.4)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC,
                    "Cp3 OK — PIN entry cancelled, PIN data deleted.");
            else
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cp3 failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── Helpers ──

        public static string GetKeyDescription(byte keyCode)
        {
            switch (keyCode)
            {
                case 0x20: return "Digit (0-9)";
                case 0x16: return "Backspace";
                case 0x18: return "Enter";
                case 0x19: return "Cancel";
                case 0x23: return "#";
                case 0x2A: return "*";
                case 0x0A: return "(no key — 1s poll timeout)";
                default: return $"Unknown (0x{keyCode:X2})";
            }
        }

        /// <summary>
        /// Host-side DUKPT verification: decrypt PIN block using BDK + KSN.
        /// PIN Block Format: ISO 9564 Format 0.
        /// Format: 0(4bits) + N(4bits PIN length) + PIN digits + Fill(F).
        /// XORed with PAN block: 0000 + rightmost 12 PAN digits (excl check digit).
        /// </summary>
        public static string VerifyPinBlock(
            byte[] encryptedPinBlock, byte[] ksn, byte[] hostKey, string pan,
            bool hostKeyIsIpek = false)
        {
            if (encryptedPinBlock == null || encryptedPinBlock.Length != 8)
                return "Invalid encrypted PIN block (must be 8 bytes).";
            if (ksn == null || ksn.Length != 10)
                return "Invalid KSN (must be 10 bytes).";
            if (hostKey == null || hostKey.Length != 16)
                return $"Invalid {(hostKeyIsIpek ? "IPEK" : "BDK")} (must be 16 bytes).";
            if (string.IsNullOrEmpty(pan) || pan.Length < 13 || !IsDecimal(pan))
                return "Invalid PAN (must be at least 13 digits).";

            byte[] transactionKey = null;
            byte[] pinKey = null;
            byte[] decryptedBlock = null;
            try
            {
                transactionKey = hostKeyIsIpek
                    ? Aes128Crypto.DeriveDukptKeyFromIpek(hostKey, ksn)
                    : Aes128Crypto.DeriveDukptKey(hostKey, ksn);
                pinKey = Aes128Crypto.DeriveDukptPinKey(transactionKey);
                decryptedBlock = Aes128Crypto.DecryptTripleDesEcb(encryptedPinBlock, pinKey);

                // XOR with PAN block to get clear PIN block
                byte[] panBlock = BuildPanBlock(pan);
                byte[] clearPinBlock = new byte[8];
                for (int i = 0; i < 8; i++)
                    clearPinBlock[i] = (byte)(decryptedBlock[i] ^ panBlock[i]);

                // Parse ISO 9564 Format 0:
                // Nibble 0: 0 (control)
                // Nibble 1: N (PIN length 4-12)
                // Nibbles 2..(1+N): PIN digits
                // Remaining nibbles: Fill (0xF)
                int control = (clearPinBlock[0] >> 4) & 0x0F;
                int pinLength = clearPinBlock[0] & 0x0F;

                if (control != 0)
                    return $"Invalid PIN block control nibble: {control} (expected 0).";
                if (pinLength < 4 || pinLength > 12)
                    return $"Invalid PIN length in block: {pinLength} (expected 4-12).";

                // Extract PIN digits
                var pin = new StringBuilder();
                for (int i = 0; i < pinLength; i++)
                {
                    int byteIdx = 1 + (i / 2);
                    int nibble = (i % 2 == 0)
                        ? (clearPinBlock[byteIdx] >> 4) & 0x0F
                        : clearPinBlock[byteIdx] & 0x0F;
                    if (nibble > 9)
                        return $"Invalid decimal PIN digit nibble: 0x{nibble:X1}.";
                    pin.Append(nibble.ToString("D1"));
                }

                for (int nibbleIndex = 2 + pinLength; nibbleIndex < 16; nibbleIndex++)
                {
                    int value = (nibbleIndex % 2 == 0)
                        ? (clearPinBlock[nibbleIndex / 2] >> 4) & 0x0F
                        : clearPinBlock[nibbleIndex / 2] & 0x0F;
                    if (value != 0x0F)
                        return $"Invalid PIN block fill nibble at position {nibbleIndex}: 0x{value:X1}.";
                }

                return $"✓ Verification OK\n"
                    + $"  Key source: {(hostKeyIsIpek ? "IPEK" : "BDK")}\n"
                    + "  Algorithm: ANSI X9.24-1 TDES DUKPT\n"
                    + $"  PIN Length: {pinLength}\n"
                    + $"  PIN: {pin}\n"
                    + $"  Clear PIN Block: {Aes128Crypto.BytesToHexString(clearPinBlock)}\n"
                    + $"  PAN Block: {Aes128Crypto.BytesToHexString(panBlock)}";
            }
            catch (Exception ex)
            {
                return $"Verification error: {ex.Message}";
            }
            finally
            {
                Aes128Crypto.SecureClear(transactionKey);
                Aes128Crypto.SecureClear(pinKey);
                Aes128Crypto.SecureClear(decryptedBlock);
            }
        }

        private static byte[] BuildPanBlock(string pan)
        {
            // PAN block for ISO Format 0:
            // 0000 + rightmost 12 PAN digits (excluding check digit)
            string panDigits;
            if (pan.Length > 13)
                panDigits = pan.Substring(pan.Length - 13, 12);
            else
                panDigits = pan.Substring(0, Math.Min(12, pan.Length)).PadLeft(12, '0');

            string panBlockHex = "0000" + panDigits;
            return Aes128Crypto.HexStringToBytes(panBlockHex);
        }

        private static bool IsDecimal(string value)
        {
            foreach (char c in value)
                if (c < '0' || c > '9') return false;
            return true;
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

    #region ── Result Models ──

    public class OnlinePinKeyResult
    {
        public DeviceCommandResult DeviceResult { get; set; }
        public byte KeyCode { get; set; }

        public bool IsDigit => KeyCode == 0x20;
        public bool IsEnter => KeyCode == 0x18;
        public bool IsCancel => KeyCode == 0x19;
        public bool IsBackspace => KeyCode == 0x16;
        public bool IsTimeout => KeyCode == 0x0A;
    }

    public class OnlinePinBlockResult
    {
        public DeviceCommandResult DeviceResult { get; set; }
        public byte[] Ksn { get; set; }
        public byte[] EncryptedPinBlock { get; set; }
        public byte[] Mac { get; set; }

        public bool Success => DeviceResult != null && DeviceResult.Success
            && Ksn != null && Ksn.Length == 10
            && EncryptedPinBlock != null && EncryptedPinBlock.Length == 8
            && Mac != null && Mac.Length == 8;
    }

    #endregion
}