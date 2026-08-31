using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// EMV Level 2 Contact Transaction service.
    /// ASL-NP-37625-01 §8.17: Cn0/Cn6/CnZ/CnA/CnB/CnC/CnD/CnE/CnQ.
    /// Flow: MemoryReset/SetDateTime → StoreTerminalCFG → StartPayment → ReadRecord → SetEMVConfig →
    ///       FirstActionAnalysis → SecondActionAnalysis → GetTransactionInfo.
    /// </summary>
    public class EmvL2Service
    {
        private readonly DeviceManager _deviceManager;
        private const uint EmvTimeoutMs = 30000;

        public EmvL2Service(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── §8.17.7/8 Initialize transaction (Cn0/Cn6) ──

        public async Task<DeviceCommandResult> MemoryResetAsync()
        {
            return await ExecuteAsync(
                new byte[] { (byte)'C', 0x6E, 0x30 },
                "Cn0 (EMVMemoryReset)");
        }

        public async Task<DeviceCommandResult> SetDateTimeAsync(DateTime value)
        {
            if (value.Year < 2000 || value.Year > 2155)
                return Fail("Device date year must be between 2000 and 2155.");

            byte[] cmd =
            {
                (byte)'C', 0x6E, 0x36,
                (byte)(value.Year - 1900),
                (byte)value.Month,
                (byte)value.Day,
                (byte)value.Hour,
                (byte)value.Minute,
                (byte)Math.Min(value.Second, 59)
            };
            return await ExecuteAsync(cmd, "Cn6 (Set Date & Time)");
        }

        public async Task<DeviceCommandResult> InitializeTransactionAsync(DateTime value)
        {
            DeviceCommandResult reset = await MemoryResetAsync();
            if (!reset.Success) return reset;
            return await SetDateTimeAsync(value);
        }

        #endregion

        #region ── §8.17.1 StoreTerminalCFG (CnZ = 'C' 0x6E 0x5A) ──

        /// <summary>
        /// Sends terminal configuration TLV data to the card reader.
        /// Must be called before ReadRecord.
        /// Command: 'C' 6EH 5AH + TLV configuration data.
        /// </summary>
        public async Task<DeviceCommandResult> StoreTerminalCfgAsync(
            byte[] terminalCfgTlv)
        {
            if (terminalCfgTlv == null || terminalCfgTlv.Length == 0)
                return Fail("Terminal configuration data is required.");

            byte[] cmd = new byte[3 + terminalCfgTlv.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x5A;
            Buffer.BlockCopy(terminalCfgTlv, 0, cmd, 3, terminalCfgTlv.Length);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending CnZ (StoreTerminalCFG, {terminalCfgTlv.Length} bytes)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "CnZ OK — terminal config stored.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"CnZ failed: {result.ErrorMessage}");

            return result;
        }

        /// <summary>
        /// Builds terminal configuration TLV from the essential tags per §8.17.1.
        /// All tags are 2-byte fixed length.
        /// </summary>
        public static byte[] BuildTerminalCfgTlv(
            byte[] terminalCapabilities,     // 9F33, 3 bytes
            byte terminalType,               // 9F35, 1 byte
            byte[] additionalCapabilities,   // 9F40, 5 bytes
            byte[] terminalCountryCode,      // 9F1A, 2 bytes
            byte accountType,                // 5F57, 1 byte
            byte[] transactionSeqCounter,    // 9F41, 2-4 bytes
            byte[] transactionCurrencyCode,  // 5F2A, 2 bytes
            byte currencyExponent,           // 5F36, 1 byte
            byte[] merchantIdentifier,       // 9F16, 15 bytes
            byte[] terminalIdentification)   // 9F1C, 8 bytes
        {
            var tlv = new List<byte>();

            AddTlv2(tlv, 0x9F, 0x33, terminalCapabilities);
            AddTlv2(tlv, 0x9F, 0x35, new byte[] { terminalType });
            AddTlv2(tlv, 0x9F, 0x40, additionalCapabilities);
            AddTlv2(tlv, 0x9F, 0x1A, terminalCountryCode);
            AddTlv2(tlv, 0x5F, 0x57, new byte[] { accountType });
            AddTlv2(tlv, 0x9F, 0x41, transactionSeqCounter);
            AddTlv2(tlv, 0x5F, 0x2A, transactionCurrencyCode);
            AddTlv2(tlv, 0x5F, 0x36, new byte[] { currencyExponent });
            AddTlv2(tlv, 0x9F, 0x16, merchantIdentifier);
            AddTlv2(tlv, 0x9F, 0x1C, terminalIdentification);

            return tlv.ToArray();
        }

        #endregion

        #region ── §8.17.2 StartPayment (CnA = 'C' 0x6E 0x41) ──

        /// <summary>
        /// Returns the list of AIDs supported by the IC card.
        /// Command: 'C' 6EH 41H + AID list.
        /// Response: Supported application data (AID + Label + Priority).
        /// </summary>
        public async Task<DeviceCommandResult> StartPaymentAsync(
            AidInfo[] aidList)
        {
            if (aidList == null || aidList.Length == 0)
                return Fail("At least one AID is required.");

            byte[] cmdData = BuildAidListPayload(aidList);
            byte[] cmd = new byte[3 + cmdData.Length];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x41;
            Buffer.BlockCopy(cmdData, 0, cmd, 3, cmdData.Length);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending CnA (StartPayment, {aidList.Length} AIDs, {cmdData.Length} bytes)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
            {
                _deviceManager.Log(LogLevel.SUCC, "CnA OK — supported AIDs received.");
                // Parse supported applications from response
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null)
                    _deviceManager.TraceWrite(
                        $"CnA response: {Aes128Crypto.BytesToHexString(payload)}");
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR, $"CnA failed: {result.ErrorMessage}");
            }

            return result;
        }

        private static byte[] BuildAidListPayload(AidInfo[] aidList)
        {
            var data = new List<byte>();
            data.Add((byte)aidList.Length); // Number of AIDs

            foreach (var aid in aidList)
            {
                data.Add(aid.Priority);
                data.Add(aid.AdditionalCondition); // 0x00=Complete, 0x01=Partial
                data.Add((byte)aid.AidValue.Length);
                data.AddRange(aid.AidValue);
            }

            return data.ToArray();
        }

        #endregion

        #region ── §8.17.3 ReadRecord (CnB = 'C' 0x6E 0x42) ──

        /// <summary>
        /// Starts the selected AID application and reports application data records.
        /// Command: 'C' 6EH 42H + AppVersion(2) + AIDTag(2) + LenAID(1) + AID + 
        ///          AdditionalCondition(1) + NumTags(1) + Tags(2 each).
        /// Response: ICC data TLV + KSN + DUKPT encrypted data.
        /// </summary>
        public async Task<DeviceCommandResult> ReadRecordAsync(
            ushort applicationVersion,
            ushort aidTag,
            byte[] aidValue,
            byte additionalCondition,
            ushort[] tagsToRequest)
        {
            if (aidValue == null || aidValue.Length < 5 || aidValue.Length > 16)
                return Fail("AID must be 5-16 bytes.");

            var data = new List<byte>();

            // Application Version (2 bytes, big endian)
            data.Add((byte)(applicationVersion >> 8));
            data.Add((byte)(applicationVersion & 0xFF));

            // AID Tag Info (2 bytes, big endian)
            data.Add((byte)(aidTag >> 8));
            data.Add((byte)(aidTag & 0xFF));

            // Length of AID
            data.Add((byte)aidValue.Length);

            // AID value
            data.AddRange(aidValue);

            // Additional Condition
            data.Add(additionalCondition);

            // Number of tags to request notification
            data.Add((byte)(tagsToRequest != null ? tagsToRequest.Length : 0));

            // Tags (2 bytes each)
            if (tagsToRequest != null)
            {
                foreach (ushort tag in tagsToRequest)
                {
                    data.Add((byte)(tag >> 8));
                    data.Add((byte)(tag & 0xFF));
                }
            }

            byte[] cmd = new byte[3 + data.Count];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x42;
            data.CopyTo(cmd, 3);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending CnB (ReadRecord, AID {Aes128Crypto.BytesToHexString(aidValue, false)})...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "CnB OK — application data received.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"CnB failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── §8.17.4 SetEMVConfig (CnC = 'C' 0x6E 0x43) ──

        /// <summary>
        /// Registers essential transaction info (amount, tags) after ReadRecord.
        /// Command: 'C' 6EH 43H + Amount(6) + Amount_Other(6) + TLV tags.
        /// </summary>
        public async Task<DeviceCommandResult> SetEmvConfigAsync(
            byte[] amountBcd,
            byte[] amountOtherBcd,
            byte[] tagTlvData)
        {
            if (amountBcd == null || amountBcd.Length != 6)
                return Fail("Amount must be 6 bytes BCD.");
            if (amountOtherBcd == null || amountOtherBcd.Length != 6)
                return Fail("Amount(Other) must be 6 bytes BCD.");

            int totalLen = 12 + (tagTlvData != null ? tagTlvData.Length : 0);
            byte[] cmd = new byte[3 + totalLen];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x43;

            Buffer.BlockCopy(amountBcd, 0, cmd, 3, 6);
            Buffer.BlockCopy(amountOtherBcd, 0, cmd, 9, 6);

            if (tagTlvData != null && tagTlvData.Length > 0)
                Buffer.BlockCopy(tagTlvData, 0, cmd, 15, tagTlvData.Length);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending CnC (SetEMVConfig, amount + {(tagTlvData?.Length ?? 0)} bytes TLV)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "CnC OK — EMV config set.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"CnC failed: {result.ErrorMessage}");

            return result;
        }

        /// <summary>
        /// Builds SetEMVConfig TLV for common tags (floor limit, TACs, CAPK, etc.)
        /// </summary>
        public static byte[] BuildSetEmvConfigTlv(
            byte[] floorLimit = null,           // 9F1B, 4 bytes
            byte[] defaultDdol = null,          // 9F49, 3 bytes
            byte[] tacDefault = null,           // DF1E, 5 bytes
            byte[] tacDenial = null,            // DF1F, 5 bytes
            byte[] tacOnline = null,            // DF20, 5 bytes
            byte[] capkRid = null,              // FFA1, 5 bytes
            byte[] capkIndex = null,            // FFA2, 1 byte
            byte[] capkModulus = null,          // FFA3, up to 248 bytes
            byte[] capkExponent = null,         // FFA4, 1 or 3 bytes
            byte[] capkHash = null)             // FFA5, 20 bytes (SHA1)
        {
            var tlv = new List<byte>();

            if (floorLimit != null) AddTlv2(tlv, 0x9F, 0x1B, floorLimit);
            if (defaultDdol != null) AddTlv2(tlv, 0x9F, 0x49, defaultDdol);
            if (tacDefault != null) AddTlv2(tlv, 0xDF, 0x1E, tacDefault);
            if (tacDenial != null) AddTlv2(tlv, 0xDF, 0x1F, tacDenial);
            if (tacOnline != null) AddTlv2(tlv, 0xDF, 0x20, tacOnline);
            if (capkRid != null) AddTlv2(tlv, 0xFF, 0xA1, capkRid);
            if (capkIndex != null) AddTlv2(tlv, 0xFF, 0xA2, capkIndex);
            if (capkModulus != null) AddTlv2(tlv, 0xFF, 0xA3, capkModulus);
            if (capkExponent != null) AddTlv2(tlv, 0xFF, 0xA4, capkExponent);
            if (capkHash != null) AddTlv2(tlv, 0xFF, 0xA5, capkHash);

            return tlv.ToArray();
        }

        #endregion

        #region ── §8.17.5 FirstActionAnalysis (CnD = 'C' 0x6E 0x44) ──

        /// <summary>
        /// Performs offline transaction decision: Approved (TC), Denied (AAC), or Go Online (ARQC).
        /// Command: 'C' 6EH 44H + tag lists for each result type.
        /// Response: TransactionResult(1) + KSN(10) + DUKPT len(2) + DUKPT data + Reserved(8).
        /// </summary>
        public async Task<DeviceCommandResult> FirstActionAnalysisAsync(
            ushort[] arqcTags,
            ushort[] tcTags,
            ushort[] aacTags)
        {
            var data = new List<byte>();

            // ARQC tags (Go Online)
            data.Add((byte)(arqcTags != null ? arqcTags.Length : 0));
            if (arqcTags != null)
                foreach (ushort t in arqcTags) { data.Add((byte)(t >> 8)); data.Add((byte)(t & 0xFF)); }

            // TC tags (Approved)
            data.Add((byte)(tcTags != null ? tcTags.Length : 0));
            if (tcTags != null)
                foreach (ushort t in tcTags) { data.Add((byte)(t >> 8)); data.Add((byte)(t & 0xFF)); }

            // AAC tags (Declined)
            data.Add((byte)(aacTags != null ? aacTags.Length : 0));
            if (aacTags != null)
                foreach (ushort t in aacTags) { data.Add((byte)(t >> 8)); data.Add((byte)(t & 0xFF)); }

            byte[] cmd = new byte[3 + data.Count];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x44;
            data.CopyTo(cmd, 3);

            _deviceManager.Log(LogLevel.INFO,
                "Sending CnD (FirstActionAnalysis)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
            {
                byte[] payload = ExtractPayload(result.ResponseData, 5);
                if (payload != null && payload.Length >= 1)
                {
                    string decision = ParseTransactionResult(payload[0]);
                    _deviceManager.Log(LogLevel.SUCC,
                        $"CnD OK — Transaction Result: {decision}");
                }
                else
                {
                    _deviceManager.Log(LogLevel.SUCC, "CnD OK.");
                }
            }
            else
            {
                _deviceManager.Log(LogLevel.ERROR, $"CnD failed: {result.ErrorMessage}");
            }

            return result;
        }

        #endregion

        #region ── §8.17.6 SecondActionAnalysis (CnE = 'C' 0x6E 0x45) ──

        /// <summary>
        /// Performs second generate AC after online auth response.
        /// Command: 'C' 6EH 45H + online auth response data.
        /// </summary>
        public async Task<DeviceCommandResult> SecondActionAnalysisAsync(
            byte[] onlineAuthResponseData)
        {
            int dataLen = onlineAuthResponseData != null ? onlineAuthResponseData.Length : 0;
            byte[] cmd = new byte[3 + dataLen];
            cmd[0] = (byte)'C';
            cmd[1] = 0x6E;
            cmd[2] = 0x45;
            if (dataLen > 0)
                Buffer.BlockCopy(onlineAuthResponseData, 0, cmd, 3, dataLen);

            _deviceManager.Log(LogLevel.INFO,
                $"Sending CnE (SecondActionAnalysis, {dataLen} bytes)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "CnE OK — second action analysis done.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"CnE failed: {result.ErrorMessage}");

            return result;
        }

        public static byte[] BuildSecondActionAnalysisData(
            IEnumerable<TlvEntry> issuerResponseTags,
            ushort[] tcTags,
            ushort[] aacTags)
        {
            var tags = issuerResponseTags != null
                ? new List<TlvEntry>(issuerResponseTags)
                : new List<TlvEntry>();
            if (tags.Count > 255)
                throw new ArgumentException("At most 255 issuer-response tags are supported.");

            var data = new List<byte> { (byte)tags.Count };
            foreach (TlvEntry entry in tags)
            {
                if (entry == null || entry.Value == null || entry.Value.Length > 255)
                    throw new ArgumentException("Issuer-response tags require values of 0-255 bytes.");
                data.Add((byte)(entry.Tag >> 8));
                data.Add((byte)(entry.Tag & 0xFF));
                data.Add((byte)entry.Value.Length);
                data.AddRange(entry.Value);
            }

            AddTagRequestList(data, tcTags);
            AddTagRequestList(data, aacTags);
            return data.ToArray();
        }

        #endregion

        #region ── §8.17.11 GetTransactionInfo (CnQ = 'C' 0x6E 0x51) ──

        /// <summary>
        /// Gets fixed transaction information from the current EMV kernel state.
        /// Command: 'C' 6EH 51H with no command data.
        /// </summary>
        public async Task<DeviceCommandResult> GetTransactionInfoAsync()
        {
            byte[] cmd = { (byte)'C', 0x6E, 0x51 };

            _deviceManager.Log(LogLevel.INFO,
                "Sending CnQ (GetTransactionInfo)...");

            var result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(cmd, EmvTimeoutMs));

            if (result.Success)
                _deviceManager.Log(LogLevel.SUCC, "CnQ OK — transaction info received.");
            else
                _deviceManager.Log(LogLevel.ERROR, $"CnQ failed: {result.ErrorMessage}");

            return result;
        }

        #endregion

        #region ── Helpers ──

        public static string ParseTransactionResult(byte resultByte)
        {
            switch (resultByte)
            {
                case 0x01: return "TC (Approved Offline)";
                case 0x02: return "AAC (Declined)";
                case 0x03: return "ARQC (Go Online)";
                default: return $"Unknown (0x{resultByte:X2})";
            }
        }

        public static EmvReadRecordData ParseReadRecordResponse(byte[] response)
        {
            byte[] payload = ExtractPayload(response, 5);
            if (payload == null || payload.Length < 21)
                throw new FormatException("CnB payload is too short.");

            int iccLength = (payload[0] << 8) | payload[1];
            int offset = 2;
            if (iccLength < 0 || offset + iccLength + 19 > payload.Length)
                throw new FormatException("CnB ICC-data length exceeds the response payload.");

            var parsed = new EmvReadRecordData
            {
                IccData = Slice(payload, offset, iccLength)
            };
            parsed.IccTags = ParseTlvData(parsed.IccData);
            offset += iccLength;
            parsed.Ksn = Slice(payload, offset, 10);
            offset += 10;
            int encryptedLength = payload[offset++];
            if (offset + encryptedLength + 8 > payload.Length)
                throw new FormatException("CnB encrypted-data length exceeds the response payload.");
            parsed.EncryptedData = Slice(payload, offset, encryptedLength);
            offset += encryptedLength;
            parsed.Reserved = Slice(payload, offset, 8);
            return parsed;
        }

        public static EmvActionAnalysisData ParseActionAnalysisResponse(byte[] response)
        {
            byte[] payload = ExtractPayload(response, 5);
            if (payload == null || payload.Length < 21)
                throw new FormatException("Action-analysis payload is too short.");

            var parsed = new EmvActionAnalysisData { Result = payload[0] };
            int offset = 1;
            parsed.Ksn = Slice(payload, offset, 10);
            offset += 10;
            int encryptedLength = (payload[offset] << 8) | payload[offset + 1];
            offset += 2;
            if (offset + encryptedLength + 8 > payload.Length)
                throw new FormatException("Action-analysis encrypted-data length exceeds the response payload.");
            parsed.EncryptedData = Slice(payload, offset, encryptedLength);
            offset += encryptedLength;
            parsed.Reserved = Slice(payload, offset, 8);
            return parsed;
        }

        public static EmvTransactionInfo ParseTransactionInfoResponse(byte[] response)
        {
            byte[] payload = ExtractPayload(response, 5);
            if (payload == null || payload.Length < 9)
                throw new FormatException("CnQ payload must contain TVR(5), TSI(2), PIN tries, and PIN-required.");

            return new EmvTransactionInfo
            {
                Tvr = Slice(payload, 0, 5),
                Tsi = Slice(payload, 5, 2),
                PinTriesRemaining = payload[7],
                PinRequired = payload[8]
            };
        }

        /// <summary>
        /// Parses TLV data from response payload.
        /// Returns list of (Tag hex string, Value bytes).
        /// </summary>
        public static List<TlvEntry> ParseTlvData(byte[] data)
        {
            var entries = new List<TlvEntry>();
            if (data == null) return entries;

            int offset = 0;
            while (offset < data.Length - 2)
            {
                // Tag: 1 or 2 bytes
                ushort tag;
                if ((data[offset] & 0x1F) == 0x1F)
                {
                    // 2-byte tag
                    if (offset + 1 >= data.Length) break;
                    tag = (ushort)((data[offset] << 8) | data[offset + 1]);
                    offset += 2;
                }
                else
                {
                    tag = data[offset];
                    offset += 1;
                }

                if (offset >= data.Length) break;

                // Length: 1 byte (spec says max 255)
                int length = data[offset];
                offset += 1;

                if (offset + length > data.Length) break;

                // Value
                byte[] value = new byte[length];
                Buffer.BlockCopy(data, offset, value, 0, length);
                offset += length;

                entries.Add(new TlvEntry { Tag = tag, Value = value });
            }

            return entries;
        }

        private static void AddTlv2(List<byte> buffer, byte tagHi, byte tagLo, byte[] value)
        {
            buffer.Add(tagHi);
            buffer.Add(tagLo);
            buffer.Add((byte)value.Length);
            buffer.AddRange(value);
        }

        private static void AddTagRequestList(List<byte> buffer, ushort[] tags)
        {
            int count = tags != null ? tags.Length : 0;
            if (count > 255) throw new ArgumentException("At most 255 requested tags are supported.");
            buffer.Add((byte)count);
            if (tags == null) return;
            foreach (ushort tag in tags)
            {
                buffer.Add((byte)(tag >> 8));
                buffer.Add((byte)(tag & 0xFF));
            }
        }

        private async Task<DeviceCommandResult> ExecuteAsync(byte[] command, string name)
        {
            _deviceManager.Log(LogLevel.INFO, $"Sending {name}...");
            DeviceCommandResult result = await Task.Run(() =>
                _deviceManager.ExecuteCommand(command, EmvTimeoutMs));
            _deviceManager.Log(result.Success ? LogLevel.SUCC : LogLevel.ERROR,
                result.Success ? $"{name} OK." : $"{name} failed: {result.ErrorMessage}");
            return result;
        }

        private static byte[] Slice(byte[] source, int offset, int length)
        {
            byte[] result = new byte[length];
            if (length > 0) Buffer.BlockCopy(source, offset, result, 0, length);
            return result;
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

    #region ── Data Models ──

    public class AidInfo
    {
        public byte Priority { get; set; }
        public byte AdditionalCondition { get; set; } // 0x00=Complete, 0x01=Partial
        public byte[] AidValue { get; set; }
    }

    public class TlvEntry
    {
        public ushort Tag { get; set; }
        public byte[] Value { get; set; }

        public string TagHex => Tag > 0xFF
            ? $"{Tag:X4}"
            : $"{Tag:X2}";

        public string ValueHex => Value != null
            ? Aes128Crypto.BytesToHexString(Value, true)
            : "";
    }

    public class EmvReadRecordData
    {
        public byte[] IccData { get; set; }
        public List<TlvEntry> IccTags { get; set; }
        public byte[] Ksn { get; set; }
        public byte[] EncryptedData { get; set; }
        public byte[] Reserved { get; set; }
    }

    public class EmvActionAnalysisData
    {
        public byte Result { get; set; }
        public byte[] Ksn { get; set; }
        public byte[] EncryptedData { get; set; }
        public byte[] Reserved { get; set; }
    }

    public class EmvTransactionInfo
    {
        public byte[] Tvr { get; set; }
        public byte[] Tsi { get; set; }
        public byte PinTriesRemaining { get; set; }
        public byte PinRequired { get; set; }
    }

    #endregion
}