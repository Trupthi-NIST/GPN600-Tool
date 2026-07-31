using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// EMV TAG Encryption service.
    /// ASL-NP-37625-03 §6.7: ICC Key Loading with TR-31 (Load Kwi).
    /// ASL-NP-37625-03 §8.2: Get EMVTag Info (encrypted TLV data out).
    /// </summary>
    public class EmvTagEncryptService
    {
        private readonly DeviceManager _deviceManager;
        private const uint DefaultTimeoutMs = 10000;

        public EmvTagEncryptService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── §6.7 Load Kwi (C 47H 5DH) ──

        /// <summary>
        /// Load ICC Key (Kwi) using TR-31 key block format (§6.7).
        /// Command: 'C' 0x47 0x5D + TR-31 key block (144 bytes ASCII).
        /// Kwi is decrypted from the block using Ke (AES-ECB).
        /// After success, Ke is cleared — cannot load Kwi again without re-auth.
        /// Error 02 = Ke not injected.
        /// </summary>
        public async Task<DeviceCommandResult> LoadKwiAsync(string tr31KeyBlock)
        {
            if (string.IsNullOrEmpty(tr31KeyBlock))
                return Fail("TR-31 key block is required.");

            if (tr31KeyBlock.Length != 144)
                return Fail($"TR-31 key block must be 144 ASCII characters (got {tr31KeyBlock.Length}).");

            byte[] tr31Bytes = Encoding.ASCII.GetBytes(tr31KeyBlock);

            byte[] cmd = new byte[3 + tr31Bytes.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x47;
            cmd[2] = 0x5D;
            Buffer.BlockCopy(tr31Bytes, 0, cmd, 3, tr31Bytes.Length);

            _deviceManager.Log(LogLevel.INFO,
                "Sending C475D (Load Kwi, TR-31 key block, §6.7)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            if (result.Success)
            {
                _deviceManager.Log(LogLevel.SUCC,
                    "C475D OK — Kwi loaded. Ke is now cleared.");
            }
            else
            {
                string errDetail = "";
                if (result.ErrorMessage != null && result.ErrorMessage.Contains("02"))
                    errDetail = "Ke not injected — run Device Auth first.";
                _deviceManager.Log(LogLevel.ERROR,
                    $"C475D failed: {result.ErrorMessage}. {errDetail}");
            }

            return result;
        }

        /// <summary>
        /// Builds a TR-31 key block for Kwi (144 ASCII chars).
        /// Encrypted using Ke with AES-ECB.
        /// </summary>
        public static string BuildTr31KeyBlock(byte[] kwi, byte[] ke)
        {
            if (kwi == null || kwi.Length != 16)
                throw new ArgumentException("Kwi must be 16 bytes.");
            if (ke == null || ke.Length != 16)
                throw new ArgumentException("Ke must be 16 bytes.");

            // TR-31 Header (16 ASCII chars)
            string header = "D0144E0AN00N0000";

            // Key data to encrypt: length(2) + key(16) + padding(14) = 32 bytes
            byte[] keyData = new byte[32];
            keyData[0] = 0x00;
            keyData[1] = 0x10; // 16 bytes
            Buffer.BlockCopy(kwi, 0, keyData, 2, 16);

            // Fill padding with random
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                byte[] padding = new byte[14];
                rng.GetBytes(padding);
                Buffer.BlockCopy(padding, 0, keyData, 18, 14);
            }

            // Encrypt with Ke using AES-ECB
            byte[] encryptedKey = Aes128Crypto.EncryptAesEcb(keyData, ke);

            // MAC: CMAC over header + encrypted key
            byte[] macInput = new byte[16 + encryptedKey.Length];
            Buffer.BlockCopy(Encoding.ASCII.GetBytes(header), 0, macInput, 0, 16);
            Buffer.BlockCopy(encryptedKey, 0, macInput, 16, encryptedKey.Length);
            byte[] mac = Aes128Crypto.CalculateCmac(macInput, ke);

            // Build final: header(16) + encrypted hex(64) + mac hex(32) + pad to 144
            string encHex = Aes128Crypto.BytesToHexString(encryptedKey, false);
            string macHex = Aes128Crypto.BytesToHexString(mac, false);

            string block = header + encHex + macHex;

            while (block.Length < 144)
                block += "0";

            return block.Substring(0, 144);
        }

        #endregion

        #region ── §8.2 Get Encrypted Tag (C 6EH 52H) ──

        /// <summary>
        /// Get encrypted EMV tag value (Cn52 = 'C' 0x6E 0x52 + Tag(2), §8.2).
        /// Tag is 2 bytes big-endian.
        /// Response is AES-CBC encrypted with Kwi, IV=16 bytes 0x00, random padding.
        /// </summary>
        public async Task<EmvTagEncryptResult> GetEncryptedTagAsync(ushort tag)
        {
            byte[] cmd = new byte[5];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x52;
            cmd[3] = (byte)(tag >> 8);
            cmd[4] = (byte)(tag & 0xFF);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending Cn52 (GetEMVTagInfo encrypted, Tag={tag:X4}, §8.2)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            var tagResult = new EmvTagEncryptResult
            {
                Tag = tag,
                DeviceResult = result
            };

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length > 0)
                {
                    tagResult.EncryptedData = payload;
                    _deviceManager.Log(LogLevel.SUCC,
                        $"Cn52 OK — Tag {tag:X4} encrypted data ({payload.Length} bytes): "
                        + Aes128Crypto.BytesToHexString(payload));
                }
                else
                {
                    tagResult.TagNotFound = true;
                    _deviceManager.Log(LogLevel.WARN,
                        $"Cn52 OK — Tag {tag:X4} not found on card (empty response).");
                }
            }
            else
            {
                string errDetail = "";
                if (result.ErrorMessage != null && result.ErrorMessage.Contains("02"))
                    errDetail = "Kwi not loaded — load Kwi first.";
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cn52 failed for Tag {tag:X4}: {result.ErrorMessage}. {errDetail}");
            }

            return tagResult;
        }

        /// <summary>
        /// Get encrypted data for multiple tags in sequence.
        /// </summary>
        public async Task<List<EmvTagEncryptResult>> GetEncryptedTagsAsync(ushort[] tags)
        {
            var results = new List<EmvTagEncryptResult>();
            foreach (ushort tag in tags)
            {
                var r = await GetEncryptedTagAsync(tag);
                results.Add(r);
            }
            return results;
        }

        /// <summary>
        /// Decrypt the response using Kwi (AES-128-CBC, IV=all zeros).
        /// Plaintext format: Length(2) + Value(Length) + Padding(1-16 random).
        /// </summary>
        public static byte[] DecryptTagValue(byte[] encryptedData, byte[] kwi)
        {
            if (encryptedData == null || encryptedData.Length == 0)
                return null;
            if (kwi == null || kwi.Length != 16)
                return null;

            byte[] iv = new byte[16];
            byte[] decrypted = Aes128Crypto.DecryptAesCbc(encryptedData, kwi, iv);

            if (decrypted == null || decrypted.Length < 2)
                return null;

            int valueLength = (decrypted[0] << 8) | decrypted[1];
            if (valueLength <= 0 || valueLength > decrypted.Length - 2)
                return null;

            byte[] value = new byte[valueLength];
            Buffer.BlockCopy(decrypted, 2, value, 0, valueLength);
            return value;
        }

        #endregion

        #region ── Helpers ──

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

    /// <summary>
    /// Result of a single EMV TAG encrypt request.
    /// </summary>
    public class EmvTagEncryptResult
    {
        public ushort Tag { get; set; }
        public DeviceCommandResult DeviceResult { get; set; }
        public byte[] EncryptedData { get; set; }
        public bool TagNotFound { get; set; }

        public bool Success => DeviceResult != null && DeviceResult.Success;
        public string TagHex => $"{Tag:X4}";
    }
}