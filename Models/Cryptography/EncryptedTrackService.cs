using System;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// Encrypted Track service.
    /// ASL-NP-37625-01 §8.17.9: Magnetic Data Notification (Cn5).
    /// ASL-NP-37625-01 §11.1: Encrypted Magnetic Track Data.
    /// DUKPT encryption under Triple-DES-CBC (IV=8×0x00, random-byte padding).
    /// </summary>
    public class EncryptedTrackService
    {
        private readonly DeviceManager _deviceManager;
        private const uint DefaultTimeoutMs = 10000;

        // DUKPT variant constant for Data Encryption key
        // 0000000000FF0000 0000000000FF0000
        public static readonly byte[] DataEncryptionVariant = Aes128Crypto.HexStringToBytes(
            "0000000000FF00000000000000FF0000");

        public EncryptedTrackService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── §8.17.9 Magnetic Data Notification (Cn5) ──

        /// <summary>
        /// Magnetic Data Notification (Cn5 = 'C' 0x6E 0x35, §8.17.9).
        /// Returns encrypted mag data. Always positive response.
        /// Response: KSN(10) + EncLen(1) + EncData(EncLen) + Reserved(8) + ServiceCode(3).
        /// </summary>
        public async Task<EncryptedTrackResult> GetMagDataNotificationAsync()
        {
            byte[] cmd = { (byte)'C', 0x6E, 0x35 };

            _deviceManager.Log(LogLevel.INFO,
                "Sending Cn5 (Magnetic Data Notification, §8.17.9)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            var trackResult = new EncryptedTrackResult { DeviceResult = result };

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 22) // min: KSN(10)+Len(1)+Reserved(8)+SvcCode(3)
                {
                    // Parse response
                    trackResult.Ksn = new byte[10];
                    Buffer.BlockCopy(payload, 0, trackResult.Ksn, 0, 10);

                    int encLen = payload[10];
                    if (encLen > 0 && payload.Length >= 11 + encLen + 8 + 3)
                    {
                        trackResult.EncryptedData = new byte[encLen];
                        Buffer.BlockCopy(payload, 11, trackResult.EncryptedData, 0, encLen);

                        // Reserved (8 bytes, filled with 0x00)
                        int svcOffset = 11 + encLen + 8;
                        if (payload.Length >= svcOffset + 3)
                        {
                            trackResult.ServiceCode = new byte[3];
                            Buffer.BlockCopy(payload, svcOffset, trackResult.ServiceCode, 0, 3);
                        }
                    }

                    // Status from st0
                    trackResult.ReadStatus = ExtractStatus(result.ResponseData);

                    _deviceManager.Log(LogLevel.SUCC,
                        $"Cn5 OK — KSN: {Aes128Crypto.BytesToHexString(trackResult.Ksn)}, "
                        + $"Encrypted data: {encLen} bytes, "
                        + $"Service code: {(trackResult.ServiceCode != null ? Encoding.ASCII.GetString(trackResult.ServiceCode) : "N/A")}");
                }
                else
                {
                    _deviceManager.Log(LogLevel.WARN,
                        $"Cn5 OK — payload too short ({payload?.Length ?? 0} bytes). No mag data.");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR,
                    $"Cn5 failed: {result.ErrorMessage}");
            }

            return trackResult;
        }

        #endregion

        #region ── §11.1 Encrypted Magnetic Track Data ──

        /// <summary>
        /// Read encrypted magnetic track data (§11.1).
        /// Command: 'C' 0x32 pm.
        /// pm=0x41: Track 1, pm=0x42: Track 2, pm=0x57: Track 1+2 both.
        /// Encrypted with DUKPT data encryption key under Triple-DES-CBC
        /// (IV=8×0x00, PKCS#5 padding).
        /// </summary>
        public async Task<EncryptedTrackResult> ReadEncryptedTrackAsync(byte trackOption)
        {
            if (trackOption != 0x41 && trackOption != 0x42 && trackOption != 0x57)
                return FailTrack("Track option must be 0x41 (T1), 0x42 (T2), or 0x57 (both).");

            byte[] cmd = { (byte)'C', 0x32, trackOption };

            string trackDesc = GetTrackDescription(trackOption);
            _deviceManager.Log(LogLevel.INFO,
                $"Sending C32{trackOption:X2} (Encrypted Track Read: {trackDesc}, §11.1)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, DefaultTimeoutMs));

            var trackResult = new EncryptedTrackResult { DeviceResult = result };

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 10)
                {
                    // Response format: KSN(10) + encrypted data
                    trackResult.Ksn = new byte[10];
                    Buffer.BlockCopy(payload, 0, trackResult.Ksn, 0, 10);

                    if (payload.Length > 10)
                    {
                        trackResult.EncryptedData = new byte[payload.Length - 10];
                        Buffer.BlockCopy(payload, 10, trackResult.EncryptedData, 0, trackResult.EncryptedData.Length);
                    }

                    _deviceManager.Log(LogLevel.SUCC,
                        $"Encrypted Track OK — {trackDesc}, "
                        + $"KSN: {Aes128Crypto.BytesToHexString(trackResult.Ksn)}, "
                        + $"Data: {trackResult.EncryptedData?.Length ?? 0} bytes");
                }
                else
                {
                    _deviceManager.Log(LogLevel.WARN,
                        "Encrypted Track — no data in response.");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR,
                    $"Encrypted Track failed: {result.ErrorMessage}");
            }

            return trackResult;
        }

        #endregion

        #region ── Host-side DUKPT Decrypt Track ──

        /// <summary>
        /// Decrypt encrypted track data using BDK + KSN.
        /// Encryption: Triple-DES-CBC, IV=8×0x00, PKCS#5 padding.
        /// DUKPT variant: 0000000000FF0000 0000000000FF0000.
        /// Returns decrypted plaintext (track data with sentinels).
        /// </summary>
        public static DecryptedTrackData DecryptTrackData(
            byte[] encryptedData, byte[] ksn, byte[] hostKey,
            bool hostKeyIsIpek = false)
        {
            var result = new DecryptedTrackData();

            if (encryptedData == null || encryptedData.Length == 0)
            {
                result.Error = "No encrypted data.";
                return result;
            }
            if (ksn == null || ksn.Length != 10)
            {
                result.Error = "Invalid KSN (must be 10 bytes).";
                return result;
            }
            if (hostKey == null || hostKey.Length != 16)
            {
                result.Error = $"Invalid {(hostKeyIsIpek ? "IPEK" : "BDK")} (must be 16 bytes).";
                return result;
            }
            if (encryptedData.Length % 8 != 0)
            {
                result.Error = "Encrypted track data length must be a multiple of 8 bytes for TDES.";
                return result;
            }

            byte[] transactionKey = null;
            byte[] dataKey = null;
            byte[] decrypted = null;
            try
            {
                transactionKey = hostKeyIsIpek
                    ? Aes128Crypto.DeriveDukptKeyFromIpek(hostKey, ksn)
                    : Aes128Crypto.DeriveDukptKey(hostKey, ksn);
                dataKey = Aes128Crypto.DeriveDukptDataKey(transactionKey);
                decrypted = Aes128Crypto.DecryptTripleDesCbc(
                    encryptedData, dataKey, new byte[8]);

                if (decrypted == null)
                {
                    result.Error = "Decryption failed.";
                    return result;
                }

                // The final byte gives the pad length; preceding pad bytes are random.
                byte[] unpadded = RemoveRandomPadding(decrypted);
                if (unpadded == null)
                {
                    result.Error = "Invalid encrypted-track padding length.";
                    return result;
                }

                result.RawData = unpadded;
                result.TrackDataAscii = Encoding.ASCII.GetString(unpadded);

                // 5. Parse tracks from Cn5 format if applicable
                // Format: T1Len(1) + T1Data + T2Len(1) + T2Data + T3Len(1) + T3Data + Padding
                ParseCn5TrackData(unpadded, result);

                return result;
            }
            catch (Exception ex)
            {
                result.Error = $"Decryption exception: {ex.Message}";
                return result;
            }
            finally
            {
                Aes128Crypto.SecureClear(transactionKey);
                Aes128Crypto.SecureClear(dataKey);
                Aes128Crypto.SecureClear(decrypted);
            }
        }

        /// <summary>
        /// Verify ISO 9564 Format 0 PIN block from track data.
        /// Used when PAN is extracted from decrypted track.
        /// </summary>
        public static string VerifyPinBlockFromTrack(
            byte[] encryptedPinBlock, byte[] ksn, byte[] hostKey, string pan,
            bool hostKeyIsIpek = false)
        {
            return OnlinePinService.VerifyPinBlock(
                encryptedPinBlock, ksn, hostKey, pan, hostKeyIsIpek);
        }

        #endregion

        #region ── Helpers ──

        private static void ParseCn5TrackData(byte[] data, DecryptedTrackData result)
        {
            if (data == null || data.Length < 3) return;

            try
            {
                int offset = 0;

                // Track 1
                if (offset < data.Length)
                {
                    int t1Len = data[offset++];
                    if (t1Len > 0 && offset + t1Len <= data.Length)
                    {
                        result.Track1 = Encoding.ASCII.GetString(data, offset, t1Len);
                        offset += t1Len;
                    }
                }

                // Track 2
                if (offset < data.Length)
                {
                    int t2Len = data[offset++];
                    if (t2Len > 0 && offset + t2Len <= data.Length)
                    {
                        result.Track2 = Encoding.ASCII.GetString(data, offset, t2Len);
                        offset += t2Len;
                    }
                }

                // Track 3
                if (offset < data.Length)
                {
                    int t3Len = data[offset++];
                    if (t3Len > 0 && offset + t3Len <= data.Length)
                    {
                        result.Track3 = Encoding.ASCII.GetString(data, offset, t3Len);
                    }
                }

                // Extract PAN from Track 2 if available
                if (!string.IsNullOrEmpty(result.Track2))
                {
                    int sepIdx = result.Track2.IndexOf('=');
                    if (sepIdx < 0) sepIdx = result.Track2.IndexOf('D');
                    if (sepIdx > 0)
                    {
                        string panStr = result.Track2;
                        if (panStr.StartsWith(";")) panStr = panStr.Substring(1);
                        sepIdx = panStr.IndexOf('=');
                        if (sepIdx < 0) sepIdx = panStr.IndexOf('D');
                        if (sepIdx > 0)
                            result.ExtractedPan = panStr.Substring(0, sepIdx);
                    }
                }
            }
            catch
            {
                // Parsing failed — might be §11.1 format (raw track with sentinels)
            }
        }

        private static byte[] RemoveRandomPadding(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            int padLen = data[data.Length - 1];
            if (padLen < 1 || padLen > 8 || padLen > data.Length) return null;

            byte[] unpadded = new byte[data.Length - padLen];
            Buffer.BlockCopy(data, 0, unpadded, 0, unpadded.Length);
            return unpadded;
        }

        private static string GetTrackDescription(byte pm)
        {
            switch (pm)
            {
                case 0x41: return "Track 1";
                case 0x42: return "Track 2";
                case 0x57: return "Track 1+2 (both)";
                default: return $"Unknown (0x{pm:X2})";
            }
        }

        private static byte ExtractStatus(byte[] response)
        {
            // st0 is at offset 4 in positive response: 'P' cmd1 cmd2 st1 st0
            if (response != null && response.Length >= 5)
                return response[4];
            return 0;
        }

        private static byte[] ExtractPayload(byte[] response, int offset)
        {
            if (response == null || response.Length <= offset) return null;
            byte[] p = new byte[response.Length - offset];
            Buffer.BlockCopy(response, offset, p, 0, p.Length);
            return p;
        }

        private static EncryptedTrackResult FailTrack(string message)
        {
            return new EncryptedTrackResult
            {
                DeviceResult = new DeviceCommandResult
                {
                    Success = false,
                    ErrorCode = 0,
                    ErrorMessage = message
                }
            };
        }

        #endregion
    }

    #region ── Result Models ──

    public class EncryptedTrackResult
    {
        public DeviceCommandResult DeviceResult { get; set; }
        public byte[] Ksn { get; set; }
        public byte[] EncryptedData { get; set; }
        public byte[] ServiceCode { get; set; }
        public byte ReadStatus { get; set; }

        public bool Success => DeviceResult != null && DeviceResult.Success
            && EncryptedData != null && EncryptedData.Length > 0;
    }

    public class DecryptedTrackData
    {
        public byte[] RawData { get; set; }
        public string TrackDataAscii { get; set; }
        public string Track1 { get; set; }
        public string Track2 { get; set; }
        public string Track3 { get; set; }
        public string ExtractedPan { get; set; }
        public string Error { get; set; }

        public bool Success => string.IsNullOrEmpty(Error);
    }

    #endregion
}