using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Communication;
using GPN600_001_Testtool.Models.Cryptography;
using GPN600_001_Testtool.Models.Logging;
using GPN600_001_Testtool.Modules;

namespace GPN600_001_Testtool.Models.Device
{
    /// <summary>
    /// Connect/disconnect orchestrator and device-authentication flow (CGQ → CGR → CG7 → CG8)
    /// for the GPN600-001 ICCR over USB. Implements ASL-NP-37625-03 §6.4, §6.5, §7.1, §7.2.
    /// </summary>
    public class DeviceManager : IReadOnlyKeyState
    {
        public const string Gpn600UsbPid = "1105";

        private const string TraceLogFile = "GPN600-001.log";

        // Default command timeout (ms) for security commands. Auth must complete inside the
        // 1-minute window enforced by the device per spec §7.2; per-command timeout is short.
        private const uint CommandTimeoutMs = 5000;

        private string _connectedPortName = string.Empty;
        private bool _isConnected = false;

        // Set while a Capture PAN swipe wait is polling; cancelled by CancelMagSwipe() (Dismiss).
        private CancellationTokenSource _magSwipeCts;

        // Ke is retained after auth for later PIN-key loading (spec §6.6 / lifecycle table p.9).
        // Kwa is held only during the auth sequence and cleared on disconnect.
        private byte[] _currentKe;
        private byte[] _currentKwa;

        // Kwp is retained after CGT so the host can decrypt the PIN block returned by CpB.
        // The device clears its own Kwp after CpB; the host's copy lives until disconnect or
        // until a new Load PIN Keys call replaces it.
        private byte[] _currentKwp;
        private byte[] _lastEncryptedPinBlock;

        public bool IsConnected
        {
            get => _isConnected;
            private set
            {
                if (_isConnected != value)
                {
                    _isConnected = value;
                    OnConnectionStateChanged?.Invoke(value);
                }
            }
        }

        public string ConnectedPortName => _connectedPortName;
        public DeviceInfo CurrentDeviceInfo { get; private set; } = new DeviceInfo();

        // IReadOnlyKeyState — lets modules check key prerequisites without seeing key bytes.
        public bool HasKe => _currentKe != null;
        public bool HasKwa => _currentKwa != null;
        public bool HasKwp => _currentKwp != null;
        public bool HasEncryptedPinBlock => _lastEncryptedPinBlock != null;

        // UI display accessors — this is a test tool, so session keys (auto-generated when
        // the operator leaves the field blank) are shown in the GUI after the operation,
        // matching the MPT200 DecryptionDemoTool behavior.
        public string CurrentKeHex => _currentKe != null ? Aes128Crypto.BytesToHexString(_currentKe, false) : string.Empty;
        public string CurrentKwaHex => _currentKwa != null ? Aes128Crypto.BytesToHexString(_currentKwa, false) : string.Empty;
        public string CurrentKwpHex => _currentKwp != null ? Aes128Crypto.BytesToHexString(_currentKwp, false) : string.Empty;

        public event Action<bool> OnConnectionStateChanged;
        public event Action<string, string> OnLogMessage;

        // Fires when C90 (mag-stripe enable) returns positive — UI can show "swipe card" prompt.
        public event Action OnMagReadEnabled;

        // Fires when C22 polling sees the first positive (swipe captured) OR when polling
        // exhausts/aborts. Argument: true = swipe captured, false = no swipe / error.
        public event Action<bool> OnMagSwipePollingEnded; // (level, message)

        public DeviceManager()
        {
            if (!NidecLibWrapper.IsDllAvailable())
            {
                OnLogMessage?.Invoke("ERROR", "NidecLib.dll is not available");
            }
        }

        public async Task<DeviceConnectionResult> ConnectUsbDeviceAsync(string pid = Gpn600UsbPid, uint serialNumber = 0)
        {
            if (IsConnected)
            {
                return new DeviceConnectionResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.DEVICE_ALREADY_CONNECTED_ERROR,
                    ErrorMessage = "Device already connected"
                };
            }

            OnLogMessage?.Invoke("INFO", $"Connecting to GPN600-001 over USB (PID: {pid})...");

            return await Task.Run(() =>
            {
                try
                {
                    uint traceResult = NidecLibWrapper.TraceOpen("0", TraceLogFile);
                    if (traceResult != NidecLibWrapper.NO_ERROR)
                    {
                        OnLogMessage?.Invoke("WARN", $"TraceOpen failed: {NidecLibWrapper.GetErrorMessage(traceResult)}");
                    }

                    var serialNumberOut = new StringBuilder(NidecLibWrapper.MAX_PORT_NAME_SIZE);
                    uint errorCode = NidecLibWrapper.ConnectDevice("USB", pid, serialNumber, serialNumberOut);

                    if (errorCode == NidecLibWrapper.NO_ERROR)
                    {
                        _connectedPortName = serialNumberOut.ToString();
                        CurrentDeviceInfo = new DeviceInfo
                        {
                            DeviceType = "USB",
                            PID = pid,
                            SerialNumber = _connectedPortName,
                            PortName = _connectedPortName,
                            ConnectionTime = DateTime.Now
                        };
                        IsConnected = true;

                        OnLogMessage?.Invoke("SUCC", $"Connected to GPN600-001 (Serial: {_connectedPortName})");

                        SendDeviceInitCommand();

                        return new DeviceConnectionResult
                        {
                            Success = true,
                            ErrorCode = NidecLibWrapper.NO_ERROR,
                            ErrorMessage = "Success",
                            PortName = _connectedPortName,
                            DeviceInfo = CurrentDeviceInfo
                        };
                    }

                    string errorMessage = NidecLibWrapper.GetErrorMessage(errorCode);
                    OnLogMessage?.Invoke("ERROR", $"Connect failed: {errorMessage} (0x{errorCode:X4})");
                    return new DeviceConnectionResult
                    {
                        Success = false,
                        ErrorCode = errorCode,
                        ErrorMessage = errorMessage
                    };
                }
                catch (Exception ex)
                {
                    OnLogMessage?.Invoke("ERROR", $"Exception during connect: {ex.Message}");
                    return new DeviceConnectionResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.ACCESS_VIOLATION_ERROR,
                        ErrorMessage = ex.Message
                    };
                }
            });
        }

        public async Task<DeviceOperationResult> DisconnectDeviceAsync()
        {
            if (!IsConnected)
            {
                return new DeviceOperationResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR,
                    ErrorMessage = "Device not connected"
                };
            }

            OnLogMessage?.Invoke("INFO", $"Disconnecting GPN600-001 (Serial: {_connectedPortName})...");

            return await Task.Run(() =>
            {
                try
                {
                    uint errorCode = NidecLibWrapper.DisconnectDevice(_connectedPortName);

                    if (errorCode == NidecLibWrapper.NO_ERROR)
                    {
                        string disconnectedSerial = _connectedPortName;

                        uint traceResult = NidecLibWrapper.TraceClose(_connectedPortName);
                        if (traceResult != NidecLibWrapper.NO_ERROR)
                        {
                            OnLogMessage?.Invoke("WARN", $"TraceClose failed: {NidecLibWrapper.GetErrorMessage(traceResult)}");
                        }

                        ClearStoredKeys();
                        _connectedPortName = string.Empty;
                        CurrentDeviceInfo = new DeviceInfo();
                        IsConnected = false;

                        OnLogMessage?.Invoke("INFO", $"Disconnected from GPN600-001 (Serial: {disconnectedSerial})");

                        return new DeviceOperationResult
                        {
                            Success = true,
                            ErrorCode = NidecLibWrapper.NO_ERROR,
                            ErrorMessage = "Success"
                        };
                    }

                    string errorMessage = NidecLibWrapper.GetErrorMessage(errorCode);
                    OnLogMessage?.Invoke("ERROR", $"Disconnect failed: {errorMessage} (0x{errorCode:X4})");
                    return new DeviceOperationResult
                    {
                        Success = false,
                        ErrorCode = errorCode,
                        ErrorMessage = errorMessage
                    };
                }
                catch (Exception ex)
                {
                    OnLogMessage?.Invoke("ERROR", $"Exception during disconnect: {ex.Message}");
                    return new DeviceOperationResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.ACCESS_VIOLATION_ERROR,
                        ErrorMessage = ex.Message
                    };
                }
            });
        }

        public bool CheckConnectionStatus()
        {
            if (string.IsNullOrEmpty(_connectedPortName))
                return false;

            try
            {
                bool isConnected = NidecLibWrapper.CheckConnection(_connectedPortName);
                if (IsConnected != isConnected)
                {
                    IsConnected = isConnected;
                    if (!isConnected)
                    {
                        _connectedPortName = string.Empty;
                        CurrentDeviceInfo = new DeviceInfo();
                        OnLogMessage?.Invoke("WARN", "Device connection lost");
                    }
                }
                return isConnected;
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"CheckConnection error: {ex.Message}");
                return false;
            }
        }

        public string GetDllVersion()
        {
            try
            {
                return NidecLibWrapper.GetDllRevision() ?? "Unknown";
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"GetDllVersion error: {ex.Message}");
                return "Error";
            }
        }

        #region Master Key Injection (spec §6.2)

        /// <summary>
        /// Inject Km via CGʹ (cmd 47H 60H). Wraps Km under Kt in TR-31 format and sends.
        /// Spec §6.2 says this command is one-shot per device lifecycle: the first successful
        /// call permanently sets Km; every subsequent call returns positive without changing
        /// anything. So it's safe to re-run on a device that already has Km, but the very
        /// first call is irreversible.
        /// </summary>
        public async Task<DeviceCommandResult> InjectMasterKeyAsync(string ktHex, string kmHex)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            if (string.IsNullOrEmpty(ktHex) || !Aes128Crypto.IsValidHexString(ktHex, 16))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "Temporary Key (Kt) is required and must be 32 hex characters (16 bytes).");

            if (string.IsNullOrEmpty(kmHex) || !Aes128Crypto.IsValidHexString(kmHex, 16))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "Master Key (Km) is required and must be 32 hex characters (16 bytes).");

            byte[] ktBytes = null;
            byte[] kmBytes = null;
            byte[] encrypted = null;

            try
            {
                WriteTrace("=== Master Key Injection (CG`) Started ===");
                OnLogMessage?.Invoke("INFO", "=== Master Key Injection (CG`) Started ===");

                ktBytes = Aes128Crypto.HexStringToBytes(ktHex);
                kmBytes = Aes128Crypto.HexStringToBytes(kmHex);

                encrypted = await Task.Run(() =>
                    Tr31Aes128Crypto.EncryptKeKeyAes128(ktBytes, kmBytes, _connectedPortName));

                byte[] command = new byte[3 + encrypted.Length];
                command[0] = (byte)'C';
                command[1] = (byte)'G';
                command[2] = 0x60;
                Buffer.BlockCopy(encrypted, 0, command, 3, encrypted.Length);

                OnLogMessage?.Invoke("INFO", $"Sending CG` (Km injection, {encrypted.Length}-byte TR-31 block)...");
                var result = await Task.Run(() => ExecuteCommand(command));

                if (result.Success)
                {
                    OnLogMessage?.Invoke("SUCC", "Km injection accepted. Device is now ready for authentication.");
                    WriteTrace("=== Master Key Injection Completed Successfully ===");
                }
                else
                {
                    OnLogMessage?.Invoke("ERROR", $"Km injection failed: {result.ErrorMessage}");
                }
                return result;
            }
            catch (Exception ex)
            {
                WriteTrace($"EXCEPTION in Km injection: {ex.Message}");
                OnLogMessage?.Invoke("ERROR", $"Exception during Km injection: {ex.Message}");
                return new DeviceCommandResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                    ErrorMessage = ex.Message
                };
            }
            finally
            {
                Aes128Crypto.SecureClear(ktBytes);
                Aes128Crypto.SecureClear(kmBytes);
                Aes128Crypto.SecureClear(encrypted);
            }
        }

        #endregion

        #region PIN Block Encryption (spec §8.1, plus -01 prerequisites)

        // Per-step timeouts mirror MPT200's. C90/C22 are short polls; Cpb/CpB give the
        // cardholder time to swipe + type PIN.
        private const uint MagEnableTimeoutMs = 5000;
        private const uint MagPollTimeoutMs = 5000;
        private const int MagPollIntervalMs = 500;
        private const int MagPollMaxAttempts = 20;
        private const uint PinEntryTimeoutMs = 10000;
        private const uint PinBlockTimeoutMs = 10000;
        // Cp1 (Get Key Code, §8.18.2) polling for §8.1 PIN entry. While the cardholder has not yet
        // pressed a key, Cp1 returns a transient negative (error 02 "un-executable" = no keystroke
        // buffered yet) — that is NOT fatal, we keep polling. Real keystrokes come back positive:
        // 0x20 per digit, 0x18 = Enter (done), 0x19 = Cancel. The device's own C4 (1-min no-key)
        // timeout ends an abandoned entry; the attempt cap is just a backstop.
        private const uint PinKeyReadTimeoutMs = 2000;
        private const int PinPollIntervalMs = 100;
        private const int PinPollMaxAttempts = 600;

        /// <summary>
        /// Step 1: load Ke for PIN (CGS, 47H 53H, spec §6.6) then Kwp (CGT, 47H 54H, spec §6.7).
        /// keHex/kwpHex are optional (blank = auto-generate fresh randoms).
        /// </summary>
        public async Task<DeviceCommandResult> LoadPinKeysAsync(
            string masterKeyHex, string keHex = null, string kwpHex = null)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            if (string.IsNullOrEmpty(masterKeyHex) || !Aes128Crypto.IsValidHexString(masterKeyHex, 16))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "Master Key (Km) is required and must be 32 hex characters (16 bytes).");

            byte[] masterKeyBytes = null;
            byte[] providedKe = null;
            byte[] providedKwp = null;
            byte[] keBytes = null;
            byte[] kwpBytes = null;

            try
            {
                OnLogMessage?.Invoke("INFO", "=== Load PIN Keys Started ===");
                masterKeyBytes = Aes128Crypto.HexStringToBytes(masterKeyHex);

                if (!string.IsNullOrEmpty(keHex))
                {
                    if (!Aes128Crypto.IsValidHexString(keHex, 16))
                        return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "Invalid Ke format. Expected 32 hex characters.");
                    providedKe = Aes128Crypto.HexStringToBytes(keHex);
                }
                if (!string.IsNullOrEmpty(kwpHex))
                {
                    if (!Aes128Crypto.IsValidHexString(kwpHex, 16))
                        return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "Invalid Kwp format. Expected 32 hex characters.");
                    providedKwp = Aes128Crypto.HexStringToBytes(kwpHex);
                }

                OnLogMessage?.Invoke("INFO", "Loading Ke for PIN (CGS)...");
                var keResult = await EncryptAndInjectKeyAsync(masterKeyBytes, providedKe, 0x53, "Ke (PIN)");
                if (!keResult.Success) return keResult;
                keBytes = keResult.Data;

                OnLogMessage?.Invoke("INFO", "Loading Kwp (CGT)...");
                var kwpResult = await EncryptAndInjectKeyAsync(keBytes, providedKwp, 0x54, "Kwp");
                if (!kwpResult.Success) return kwpResult;
                kwpBytes = kwpResult.Data;

                // Store the Ke actually used (generated or provided) so CurrentKeHex is
                // authoritative even when Load PIN Keys runs without a prior auth.
                StoreKe(keBytes);
                StoreKwp(kwpBytes);
                ClearLastEncryptedPinBlock();

                OnLogMessage?.Invoke("SUCC", "=== Load PIN Keys Completed ===");
                return new DeviceCommandResult
                {
                    Success = true,
                    ErrorCode = NidecLibWrapper.NO_ERROR,
                    ErrorMessage = "PIN keys loaded"
                };
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"Exception during PIN key loading: {ex.Message}");
                return new DeviceCommandResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                    ErrorMessage = ex.Message
                };
            }
            finally
            {
                // Kwp is intentionally NOT cleared here — it lives in _currentKwp until
                // disconnect or next Load PIN Keys. Everything else gets wiped.
                Aes128Crypto.SecureClear(masterKeyBytes);
                Aes128Crypto.SecureClear(providedKe);
                Aes128Crypto.SecureClear(providedKwp);
                Aes128Crypto.SecureClear(keBytes);
                Aes128Crypto.SecureClear(kwpBytes);
            }
        }

        /// <summary>
        /// DUKPT IPEK injection — Cna (`43H 6EH 61H`), plaintext IPEK load (reference script
        /// test_emvl2_cmd-_GPN.txt). Command = "Cna" (3 ASCII bytes) + KSN (10 RAW bytes) +
        /// IPEK (16 RAW bytes) = 29 bytes.
        ///
        /// HW (2026-06-24): the ASCII-hex form ("Cna" + 20-char KSN + 32-char IPEK) was REJECTED
        /// with Nna04 (error 04 = "error data was included in command", §9.1) — the Cna command code
        /// is accepted but that data format is wrong. Switched to RAW key bytes. (Still awaiting
        /// -03 §10 / FW confirmation; if raw also fails, the exact data layout — length/IV/parity —
        /// must come from the -03 §10 spec.)
        /// </summary>
        public async Task<DeviceCommandResult> InjectDukptIpekAsync(string ksnHex, string ipekHex)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            string ksn = ksnHex?.Trim().Replace(" ", "");
            string ipek = ipekHex?.Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(ksn) || !Aes128Crypto.IsValidHexString(ksn, 10))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "KSN must be 20 hex characters (10 bytes).");
            if (string.IsNullOrEmpty(ipek) || !Aes128Crypto.IsValidHexString(ipek, 16))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "IPEK must be 32 hex characters (16 bytes).");

            // "Cna" header (ASCII) + KSN (10 raw bytes) + IPEK (16 raw bytes).
            byte[] ksnBytes = Aes128Crypto.HexStringToBytes(ksn);
            byte[] ipekBytes = Aes128Crypto.HexStringToBytes(ipek);
            byte[] command = new byte[3 + ksnBytes.Length + ipekBytes.Length];
            command[0] = (byte)'C';
            command[1] = (byte)'n';
            command[2] = (byte)'a';
            Buffer.BlockCopy(ksnBytes, 0, command, 3, ksnBytes.Length);
            Buffer.BlockCopy(ipekBytes, 0, command, 3 + ksnBytes.Length, ipekBytes.Length);

            OnLogMessage?.Invoke("INFO",
                $"Sending Cna (DUKPT IPEK inject, KSN+IPEK raw, {command.Length} bytes)...");
            var result = await Task.Run(() => ExecuteCommand(command));
            if (result.Success)
                OnLogMessage?.Invoke("SUCC", "DUKPT IPEK (Cna) accepted by device.");
            else
                OnLogMessage?.Invoke("ERROR", $"Cna (IPEK inject) failed: {result.ErrorMessage}");

            Aes128Crypto.SecureClear(ksnBytes);
            Aes128Crypto.SecureClear(ipekBytes);
            return result;
        }

        /// <summary>
        /// Open the PINPAD on the device for §8.1 PIN entry — Cp0 / EnterPIN (ASL-NP-37625-01
        /// §8.18.1, 'C' 0x70 0x30 + mode 0x00 + PIN digits 0x04). Returns positive once the pad opens.
        ///
        /// §8.1 PIN entry RESOLVED (HW-verified 2026-06-23): Cp0 opens the pad, then poll Cp1
        /// (WaitForPinEntryAsync) until Enter (0x20 ×digits → 0x18), then CpB. A negative Cp1
        /// (Np102 = error 02) just means "no keystroke yet" — keep polling. The PAN must be held
        /// past the default 5s mag timer via CW0 99 (§8.11) or it expires before CpB. This method
        /// only opens the pad; the polling + encrypt steps live in WaitForPinEntryAsync / EncryptPinBlockAsync.
        /// </summary>
        public async Task<DeviceCommandResult> CapturePinEntryAsync()
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            byte[] cmd = { (byte)'C', 0x70, 0x30, 0x00, 0x04 };
            OnLogMessage?.Invoke("INFO", "Sending Cp0 + 00 04 — opening PINPAD on device...");
            var result = await Task.Run(() => ExecuteCommand(cmd, PinEntryTimeoutMs));
            if (result.Success)
            {
                OnLogMessage?.Invoke("SUCC",
                    "PINPAD opened. Cardholder: enter PIN on the device keypad and press Enter.");
            }
            else
            {
                OnLogMessage?.Invoke("ERROR", $"Cp0 (open PINPAD) failed: {result.ErrorMessage}");
            }
            return result;
        }

        /// <summary>
        /// Diagnostic: read the next masked keystroke from the device's PIN entry buffer (Cp1, 70H 31H).
        /// Call after Cp0 + PIN entry + Enter. Each call pops one entry:
        ///   response[5] == 0x20  → a digit was captured (value masked for security)
        ///   response[5] == 0x18  → Enter was captured
        /// Hardware-confirmed: 4-digit PIN produces 5 successful Cp1 calls (4 × 0x20 + 1 × 0x18),
        /// then the 6th returns negative (Np102, queue empty).
        /// Whether Cp1 is destructive to the PIN data needed by CpB is currently unknown — verify
        /// on hardware before relying on it in production flows.
        /// </summary>
        public async Task<DeviceCommandResult> ReadPinKeystrokeAsync()
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            byte[] cmd = { (byte)'C', 0x70, 0x31 };
            OnLogMessage?.Invoke("INFO", "Sending Cp1 — reading next PIN keystroke from device buffer...");
            var result = await Task.Run(() => ExecuteCommand(cmd, 5000));

            if (!result.Success)
            {
                OnLogMessage?.Invoke("WARN",
                    $"Cp1 returned no data: {result.ErrorMessage}. " +
                    "Likely cause: PINPAD not yet closed (Enter not pressed), or queue already drained.");
                return result;
            }

            if (result.ResponseData == null || result.ResponseData.Length < 6)
            {
                OnLogMessage?.Invoke("WARN",
                    $"Cp1 returned positive but payload was {result.ResponseData?.Length ?? 0} bytes (expected ≥6).");
                return result;
            }

            byte keystroke = result.ResponseData[5];
            switch (keystroke)
            {
                case 0x20:
                    OnLogMessage?.Invoke("SUCC", "Cp1 → 0x20: digit captured (masked, real value not exposed)");
                    break;
                case 0x18:
                    OnLogMessage?.Invoke("SUCC", "Cp1 → 0x18: Enter pressed (PIN entry sequence complete)");
                    break;
                default:
                    OnLogMessage?.Invoke("WARN",
                        $"Cp1 → unexpected byte 0x{keystroke:X2} (expected 0x20 digit or 0x18 Enter)");
                    break;
            }
            return result;
        }

        /// <summary>
        /// §8.1 PIN-entry control: after Cp0 opens the PINPAD, poll Cp1 (Get Key Code, §8.18.2) until
        /// the cardholder presses Enter (0x18). The confirmed sequence is
        /// Cp0 → (cardholder types 4 digits + Enter) → Cp1 returns 0x20 ×4 then 0x18 → CpB.
        ///
        /// CRITICAL: a NEGATIVE Cp1 response (e.g. Np102 = error 02 "un-executable command", §9.1)
        /// means "no keystroke buffered yet" — it is TRANSIENT, so we KEEP POLLING. (The earlier bug
        /// aborted on the first such negative, which is why Bus Hound showed a single Cp1→Np102 then
        /// the flow died before any PIN could be entered.) Only C4 (device 1-min no-key timeout),
        /// disconnect, operator-cancel (token) or the attempt cap end the wait.
        /// Key codes (§8.18.2): 0x20 digit, 0x16 backspace, 0x18 Enter, 0x19 Cancel, 0x0A no-key.
        /// On Enter the result is Success with the entered digit count in ErrorMessage.
        /// </summary>
        public async Task<DeviceCommandResult> WaitForPinEntryAsync(CancellationToken token)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            byte[] cp1 = { (byte)'C', 0x70, 0x31 };
            int digitCount = 0;
            OnLogMessage?.Invoke("INFO", "Waiting for PIN entry — polling Cp1 until Enter (0x18)...");

            for (int attempt = 1; attempt <= PinPollMaxAttempts; attempt++)
            {
                if (token.IsCancellationRequested)
                    return Fail(NidecLibWrapper.NEGATIVE_RESPONSE_ERROR, "PIN entry cancelled by operator.");

                var r = await Task.Run(() => ExecuteCommand(cp1, PinKeyReadTimeoutMs));

                if (token.IsCancellationRequested)
                    return Fail(NidecLibWrapper.NEGATIVE_RESPONSE_ERROR, "PIN entry cancelled by operator.");

                if (r.Success && r.ResponseData != null && r.ResponseData.Length >= 6)
                {
                    byte key = r.ResponseData[5];
                    switch (key)
                    {
                        case 0x18: // Enter — PIN entry complete; ready for CpB.
                            OnLogMessage?.Invoke("SUCC",
                                $"Enter pressed — PIN entry complete ({digitCount} digit(s) entered).");
                            return new DeviceCommandResult
                            {
                                Success = true,
                                ErrorCode = NidecLibWrapper.NO_ERROR,
                                ErrorMessage = $"PIN entered ({digitCount} digits)",
                                ResponseData = r.ResponseData
                            };
                        case 0x19: // Cancel.
                            OnLogMessage?.Invoke("WARN", "Cancel pressed on the device — PIN entry aborted.");
                            return Fail(NidecLibWrapper.NEGATIVE_RESPONSE_ERROR, "PIN entry cancelled on the device.");
                        case 0x20: // Digit (value masked for security).
                            digitCount++;
                            OnLogMessage?.Invoke("INFO", $"PIN digit entered (count: {digitCount}).");
                            break;
                        case 0x16: // Backspace.
                            if (digitCount > 0) digitCount--;
                            OnLogMessage?.Invoke("INFO", $"Backspace (count: {digitCount}).");
                            break;
                        case 0x0A: // No key in the last ~1s — keep waiting.
                            break;
                        default:
                            OnLogMessage?.Invoke("WARN", $"Cp1 → unexpected key 0x{key:X2} (continuing to wait).");
                            break;
                    }
                }
                else
                {
                    // Negative / short response. C4 = device-side 1-minute PIN timeout → give up.
                    if (r.ErrorMessage != null && r.ErrorMessage.Contains("C4"))
                        return Fail(NidecLibWrapper.REPLY_TIMEOUT, "PIN entry timed out on the device (C4).");
                    if (r.ErrorCode == NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR)
                        return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device disconnected during PIN entry.");
                    // Otherwise this is the transient "no keystroke buffered yet" negative
                    // (Np102 error 02 / Np104 error 04) — keep polling so the cardholder has time to type.
                }

                try { await Task.Delay(PinPollIntervalMs, token); }
                catch (TaskCanceledException)
                {
                    return Fail(NidecLibWrapper.NEGATIVE_RESPONSE_ERROR, "PIN entry cancelled by operator.");
                }
            }

            return Fail(NidecLibWrapper.REPLY_TIMEOUT,
                $"PIN entry timed out after {PinPollMaxAttempts} poll attempts (no Enter).");
        }

        /// <summary>
        /// Step 3: enable mag reader (C90, 39H 30H), extend the read-data hold timer (CW0 99,
        /// §8.11), then poll for swipe (C22, 32H 32H). Card data — including PAN — gets buffered
        /// on the device for later CpB use. Polls 0.5s × MagPollMaxAttempts.
        /// </summary>
        public async Task<DeviceCommandResult> CapturePanAsync()
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            OnLogMessage?.Invoke("INFO", "Enabling magnetic-stripe read (C90)...");
            var magEnable = await Task.Run(() => ExecuteCommand(
                new byte[] { (byte)'C', (byte)'9', (byte)'0' }, MagEnableTimeoutMs));
            if (!magEnable.Success)
            {
                OnLogMessage?.Invoke("ERROR", $"C90 failed: {magEnable.ErrorMessage}");
                return magEnable;
            }

            // FW guidance (2026-06-23): the swiped magnetic read-data is discarded after a DEFAULT
            // 5s timer (§8.11 Timer Set). §8.1 PIN entry (Cp0 → Cp1 until Enter) takes longer than
            // 5s, so the PAN was cleared before CpB ran → CpB returned NpB02. Send CW0 99 right after
            // C90 to hold the read data for the max 99s. Best-effort: warn (don't abort) on failure.
            var holdTimer = await Task.Run(() => ExecuteCommand(
                new byte[] { (byte)'C', (byte)'W', (byte)'0', (byte)'9', (byte)'9' }, MagEnableTimeoutMs));
            if (holdTimer.Success)
                OnLogMessage?.Invoke("INFO", "Magnetic read-data hold timer set to 99s (CW0 99, §8.11).");
            else
                OnLogMessage?.Invoke("WARN",
                    $"CW0 99 (hold timer) failed: {holdTimer.ErrorMessage} — PAN may expire in the default 5s.");

            // C90 positive — UI shows the "swipe card" prompt.
            OnMagReadEnabled?.Invoke();

            OnLogMessage?.Invoke("INFO",
                $"Polling for card swipe (C22, max {MagPollMaxAttempts} × {MagPollIntervalMs}ms)...");

            // Fresh cancellation source for this swipe wait; CancelMagSwipe() (Dismiss button)
            // cancels it so the poll loop stops promptly instead of running all attempts.
            _magSwipeCts?.Dispose();
            _magSwipeCts = new CancellationTokenSource();
            DeviceCommandResult pollResult;
            try
            {
                pollResult = await PollForCardSwipeAsync(_magSwipeCts.Token);
            }
            finally
            {
                _magSwipeCts.Dispose();
                _magSwipeCts = null;
            }

            // Tell UI whether we got a positive swipe or not — drives modal close/keep-hidden.
            OnMagSwipePollingEnded?.Invoke(pollResult.Success);
            return pollResult;
        }

        // Cancels an in-progress Capture PAN swipe wait. Called from the UI thread (AlertWindow
        // "Dismiss"). Only flips the token here — the SwipeRead Disable (C9A) is issued from the
        // poll thread itself so the native port is never touched from two threads at once.
        // The poll thread may dispose the CTS concurrently (CapturePanAsync finally), so a
        // benign ObjectDisposedException is swallowed: a disposed CTS means the wait already ended.
        public void CancelMagSwipe()
        {
            try { _magSwipeCts?.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        /// <summary>
        /// Step 4: encrypt PIN block (CpB, 70H 42H, spec §8.1).
        /// Requires PIN and PAN already captured on device. Returns AES-ECB(Kwp, ISO PIN block
        /// format 4) in result.Data (16 bytes). Device clears PIN data and Kwp after this call.
        /// </summary>
        public async Task<DeviceCommandResult> EncryptPinBlockAsync()
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            OnLogMessage?.Invoke("INFO", "Sending CpB — generating encrypted PIN block...");
            var result = await Task.Run(() => ExecuteCommand(
                new byte[] { (byte)'C', 0x70, 0x42 }, PinBlockTimeoutMs));
            if (!result.Success)
            {
                OnLogMessage?.Invoke("ERROR",
                    $"CpB failed: {result.ErrorMessage}. " +
                    "Per spec §8.1, error 02/04 means PIN or PAN data is missing — capture both first.");
                return result;
            }

            // Layout: 'P' 70H 42H st1 st0 + 16 bytes encrypted PIN block.
            byte[] encryptedPinBlock = null;
            if (result.ResponseData != null && result.ResponseData.Length >= 21)
            {
                encryptedPinBlock = new byte[16];
                Buffer.BlockCopy(result.ResponseData, 5, encryptedPinBlock, 0, 16);
                StoreLastEncryptedPinBlock(encryptedPinBlock);
                OnLogMessage?.Invoke("SUCC",
                    $"Encrypted PIN block (16 bytes): {Aes128Crypto.BytesToHexString(encryptedPinBlock)}");
                OnLogMessage?.Invoke("INFO",
                    "Encrypted block stored. Enter PAN and click Decrypt PIN Block to recover plaintext PIN.");
            }
            else
            {
                OnLogMessage?.Invoke("WARN",
                    $"CpB returned positive but payload was {result.ResponseData?.Length ?? 0} bytes (expected ≥21)");
            }

            return new DeviceCommandResult
            {
                Success = true,
                ErrorCode = NidecLibWrapper.NO_ERROR,
                ErrorMessage = "PIN block generated",
                Data = encryptedPinBlock,
                ResponseData = result.ResponseData
            };
        }

        /// <summary>
        /// Host-side decryption of the encrypted PIN block per ISO 9564-1 PIN block format 4.
        /// Reverses the device's encipherment (spec §8.1, p.34–35):
        ///   1. AES-decrypt(encrypted block, Kwp)        → Intermediate Block B
        ///   2. Intermediate B XOR PAN field             → Intermediate Block A
        ///   3. AES-decrypt(Intermediate A, Kwp)         → Plain PIN field
        ///   4. Parse PIN digits from plain PIN field
        /// Requires: Kwp from prior Load PIN Keys + an encrypted block from prior Encrypt PIN Block.
        /// </summary>
        public DeviceCommandResult DecryptPinBlock(string panString)
        {
            if (_currentKwp == null)
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "Kwp not available — run Load PIN Keys first.");
            if (_lastEncryptedPinBlock == null)
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "No encrypted PIN block stored — run Encrypt PIN Block first.");
            if (string.IsNullOrEmpty(panString))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "PAN is required.");

            string trimmedPan = panString.Trim().Replace(" ", "");
            if (trimmedPan.Length < 1 || trimmedPan.Length > 19)
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "PAN length must be 1–19 digits.");
            foreach (char c in trimmedPan)
                if (c < '0' || c > '9')
                    return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "PAN must contain only digits.");

            byte[] panField = null;
            byte[] intermediateB = null;
            byte[] intermediateA = null;
            byte[] plainPinField = null;

            try
            {
                OnLogMessage?.Invoke("INFO",
                    $"Decrypting PIN block (host-side, ISO 9564 format 4) using PAN length={trimmedPan.Length}...");

                panField = BuildIso9564PanField(trimmedPan);
                intermediateB = Aes128Crypto.DecryptAes128(_currentKwp, _lastEncryptedPinBlock);

                intermediateA = new byte[16];
                for (int i = 0; i < 16; i++)
                    intermediateA[i] = (byte)(intermediateB[i] ^ panField[i]);

                plainPinField = Aes128Crypto.DecryptAes128(_currentKwp, intermediateA);
                string pin = ExtractPinFromField(plainPinField);

                OnLogMessage?.Invoke("SUCC", $"Decrypted PIN: {pin}");
                return new DeviceCommandResult
                {
                    Success = true,
                    ErrorCode = NidecLibWrapper.NO_ERROR,
                    ErrorMessage = "PIN block decrypted",
                    Data = Encoding.ASCII.GetBytes(pin)
                };
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"PIN block decryption failed: {ex.Message}");
                return new DeviceCommandResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                    ErrorMessage = ex.Message
                };
            }
            finally
            {
                Aes128Crypto.SecureClear(panField);
                Aes128Crypto.SecureClear(intermediateB);
                Aes128Crypto.SecureClear(intermediateA);
                Aes128Crypto.SecureClear(plainPinField);
            }
        }

        // ISO 9564-1 PIN block format 4, plaintext PAN field (16 bytes / 32 nibbles).
        // Layout: M (4 bits) | 12 PAN nibbles | 7 more PAN nibbles or zeros | 12 zero nibbles.
        // M = PAN_len - 12 if PAN ≥ 12 digits (range 0–7), else 0 with PAN right-justified.
        private static byte[] BuildIso9564PanField(string pan)
        {
            byte[] field = new byte[16];
            int len = pan.Length;
            int m;
            int startNibble;

            if (len >= 12)
            {
                m = len - 12;
                startNibble = 1;
            }
            else
            {
                m = 0;
                startNibble = 1 + (12 - len);
            }

            field[0] = (byte)((m & 0x0F) << 4);
            for (int i = 0; i < len; i++)
            {
                int nibblePos = startNibble + i;
                int bytePos = nibblePos / 2;
                int digit = pan[i] - '0';
                if ((nibblePos & 1) == 0)
                    field[bytePos] |= (byte)((digit & 0x0F) << 4);
                else
                    field[bytePos] |= (byte)(digit & 0x0F);
            }
            return field;
        }

        // Plaintext PIN field layout (16 bytes / 32 nibbles):
        //   nibble 0    : C = 0x4 (control)
        //   nibble 1    : N = PIN length (4 ≤ N ≤ 12)
        //   nibbles 2..(2+N-1): PIN digits
        //   remaining nibbles: 0xA (fill) and random
        private static string ExtractPinFromField(byte[] pinField)
        {
            if (pinField == null || pinField.Length != 16)
                throw new InvalidOperationException("Plain PIN field must be 16 bytes.");

            int c = (pinField[0] >> 4) & 0x0F;
            if (c != 0x4)
                throw new InvalidOperationException(
                    $"Decryption produced invalid PIN block (control nibble 0x{c:X1}, expected 0x4). " +
                    "Likely cause: wrong PAN, wrong Kwp, or block was tampered with.");

            int n = pinField[0] & 0x0F;
            if (n < 4 || n > 12)
                throw new InvalidOperationException($"Invalid PIN length nibble: {n}.");

            var sb = new StringBuilder(n);
            for (int i = 0; i < n; i++)
            {
                int nibblePos = 2 + i;
                int bytePos = nibblePos / 2;
                int digit = (nibblePos & 1) == 0
                    ? (pinField[bytePos] >> 4) & 0x0F
                    : pinField[bytePos] & 0x0F;
                if (digit > 9)
                    throw new InvalidOperationException($"Invalid PIN digit nibble: 0x{digit:X1}.");
                sb.Append((char)('0' + digit));
            }
            return sb.ToString();
        }

        // Per team guidance: exit on the FIRST positive C22 response (P22xx).
        // Once positive is seen, the device has the PAN buffered and gives the host
        // a 5-second window to call CpB before purging. Issuing additional C22 calls
        // after the first positive risks getting a negative response, which clears
        // the buffer — so we stop polling immediately on success.
        // Fallback (never observed on this hardware, kept for parity with MPT200):
        // if a response is >5 bytes, treat the inline payload as the PAN data.
        private async Task<DeviceCommandResult> PollForCardSwipeAsync(CancellationToken token)
        {
            byte[] c22 = { (byte)'C', (byte)'2', (byte)'2' };

            for (int attempt = 1; attempt <= MagPollMaxAttempts; attempt++)
            {
                if (token.IsCancellationRequested)
                    return CancelSwipeWait();

                var result = await Task.Run(() => ExecuteCommand(c22, MagPollTimeoutMs));

                if (token.IsCancellationRequested)
                    return CancelSwipeWait();

                if (result.ErrorCode != NidecLibWrapper.NO_ERROR
                    && result.ErrorCode != NidecLibWrapper.NEGATIVE_RESPONSE_ERROR)
                {
                    OnLogMessage?.Invoke("ERROR", $"C22 polling failed: {result.ErrorMessage}");
                    return result;
                }

                byte[] data = result.ResponseData;
                if (data != null && data.Length > 5)
                {
                    OnLogMessage?.Invoke("SUCC",
                        $"Card data returned inline on attempt {attempt} ({data.Length} bytes)");
                    return new DeviceCommandResult
                    {
                        Success = true,
                        ErrorCode = NidecLibWrapper.NO_ERROR,
                        ErrorMessage = "Card swiped (inline data)",
                        ResponseData = data
                    };
                }

                bool isPositive = data != null && data.Length >= 1 && data[0] == (byte)'P';
                if (isPositive)
                {
                    OnLogMessage?.Invoke("SUCC",
                        $"Swipe captured on attempt {attempt}. PAN is buffered on the device.");
                    return new DeviceCommandResult
                    {
                        Success = true,
                        ErrorCode = NidecLibWrapper.NO_ERROR,
                        ErrorMessage = "Card swiped (single positive)",
                        ResponseData = data
                    };
                }

                if (attempt < MagPollMaxAttempts)
                {
                    try
                    {
                        await Task.Delay(MagPollIntervalMs, token);
                    }
                    catch (TaskCanceledException)
                    {
                        return CancelSwipeWait();
                    }
                }
            }

            return Fail(NidecLibWrapper.REPLY_TIMEOUT,
                $"No card swipe detected after {MagPollMaxAttempts} attempts. Try again.");
        }

        // Operator dismissed the swipe prompt. Take the device out of the SwipeRead wait state
        // and erase any buffered magnetic data (C9A = 'C' 39H 41H, spec §8.7.2). Issued from the
        // poll thread only, so the native port is single-owner. Returns a non-success result so
        // the caller treats the swipe as not captured.
        private DeviceCommandResult CancelSwipeWait()
        {
            OnLogMessage?.Invoke("INFO", "Swipe cancelled by operator — disabling SwipeRead (C9A)...");
            ExecuteCommand(new byte[] { (byte)'C', 0x39, 0x41 }, MagEnableTimeoutMs);
            return Fail(NidecLibWrapper.REPLY_TIMEOUT, "Card swipe cancelled by operator.");
        }

        #endregion

        // Vendor-specific init sent right after connect, on team's guidance. Not in spec
        // ASL-NP-37625-03 — appears to put the Security CPU into a ready state before key ops.
        // Bytes: 'C' '0' '@' '2' = 43 30 40 32. Failure is logged but non-fatal.
        private void SendDeviceInitCommand()
        {
            byte[] initCmd = { (byte)'C', (byte)'0', (byte)'@', (byte)'2' };
            OnLogMessage?.Invoke("INFO", "Sending device init command (C0@2)...");
            var result = ExecuteCommand(initCmd);
            if (result.Success)
                OnLogMessage?.Invoke("SUCC", "Device init command accepted");
            else
                OnLogMessage?.Invoke("WARN", $"Device init returned: {result.ErrorMessage} — continuing anyway");
        }

        #region Device Authentication (spec §6.4, §6.5, §7.1, §7.2)

        /// <summary>
        /// Run the full device-authentication sequence: CGQ → CGR → CG7 → CG8.
        /// masterKeyHex is required — the host wraps Ke under Km in TR-31 format for CGQ, so it
        /// must know Km even though Km also lives in the device. keHex/kwaHex are optional;
        /// null/empty means auto-generate a fresh random key. Per spec §3.8 the device rejects a
        /// key it has seen before, so reuse across sessions is unsafe.
        /// </summary>
        public async Task<DeviceCommandResult> ExecuteAuthenticationSequenceAsync(
            string masterKeyHex, string keHex = null, string kwaHex = null)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device is not connected");

            if (string.IsNullOrEmpty(masterKeyHex) || !Aes128Crypto.IsValidHexString(masterKeyHex, 16))
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR,
                    "Master Key (Km) is required and must be 32 hex characters (16 bytes).");

            byte[] masterKeyBytes = null;
            byte[] providedKe = null;
            byte[] providedKwa = null;
            byte[] keBytes = null;
            byte[] kwaBytes = null;
            byte[] rndDtA = null;

            try
            {
                WriteTrace("=== Device Authentication Sequence Started ===");
                OnLogMessage?.Invoke("INFO", "=== Device Authentication Sequence Started ===");

                masterKeyBytes = Aes128Crypto.HexStringToBytes(masterKeyHex);

                if (!string.IsNullOrEmpty(keHex))
                {
                    if (!Aes128Crypto.IsValidHexString(keHex, 16))
                        return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "Invalid Ke format. Expected 32 hex characters (16 bytes).");
                    providedKe = Aes128Crypto.HexStringToBytes(keHex);
                }
                if (!string.IsNullOrEmpty(kwaHex))
                {
                    if (!Aes128Crypto.IsValidHexString(kwaHex, 16))
                        return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "Invalid Kwa format. Expected 32 hex characters (16 bytes).");
                    providedKwa = Aes128Crypto.HexStringToBytes(kwaHex);
                }

                OnLogMessage?.Invoke("INFO", "Step 1/4: Loading Key Encrypting Key (Ke) via CGQ...");
                var keResult = await EncryptAndInjectKeyAsync(masterKeyBytes, providedKe, 0x51, "Ke");
                if (!keResult.Success) return keResult;
                keBytes = keResult.Data;
                StoreKe(keBytes);

                OnLogMessage?.Invoke("INFO", "Step 2/4: Loading Authentication Key (Kwa) via CGR...");
                var kwaResult = await EncryptAndInjectKeyAsync(keBytes, providedKwa, 0x52, "Kwa");
                if (!kwaResult.Success) return kwaResult;
                kwaBytes = kwaResult.Data;
                StoreKwa(kwaBytes);

                OnLogMessage?.Invoke("INFO", "Step 3/4: Requesting device challenge (CG7)...");
                var challengeResult = await RequestChallengeDataAsync(kwaBytes);
                if (!challengeResult.Success) return challengeResult;
                rndDtA = challengeResult.Data;

                OnLogMessage?.Invoke("INFO", "Step 4/4: Mutual authentication (CG8)...");
                var authResult = await ExecuteMutualAuthenticationAsync(kwaBytes, rndDtA);
                if (!authResult.Success) return authResult;

                WriteTrace("=== Device Authentication Sequence Completed Successfully ===");
                OnLogMessage?.Invoke("SUCC", "=== Device Authentication Sequence Completed Successfully ===");
                return new DeviceCommandResult
                {
                    Success = true,
                    ErrorCode = NidecLibWrapper.NO_ERROR,
                    ErrorMessage = "Device authentication completed"
                };
            }
            catch (Exception ex)
            {
                WriteTrace($"EXCEPTION in authentication sequence: {ex.Message}");
                OnLogMessage?.Invoke("ERROR", $"Exception during authentication: {ex.Message}");
                return new DeviceCommandResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                    ErrorMessage = ex.Message
                };
            }
            finally
            {
                // Ke is retained in _currentKe for later PIN-key loading (spec §6.6). Everything else cleared.
                Aes128Crypto.SecureClear(masterKeyBytes);
                Aes128Crypto.SecureClear(providedKe);
                Aes128Crypto.SecureClear(providedKwa);
                Aes128Crypto.SecureClear(kwaBytes);
                Aes128Crypto.SecureClear(rndDtA);
            }
        }

        private async Task<DeviceCommandResult> EncryptAndInjectKeyAsync(
            byte[] parentKey, byte[] keyToInject, byte parameterCode, string keyName)
        {
            return await Task.Run(() =>
            {
                byte[] generated = null;
                try
                {
                    if (keyToInject == null)
                    {
                        generated = Aes128Crypto.GenerateRandomKey(16);
                        keyToInject = generated;
                        WriteTrace($"Generated random {keyName}: {Aes128Crypto.BytesToHexString(keyToInject, false)}");
                    }
                    else
                    {
                        WriteTrace($"Using provided {keyName}: {Aes128Crypto.BytesToHexString(keyToInject, false)}");
                    }

                    // 0x52 (CGR/Kwa) and 0x54 (CGT/Kwp) both use the D0144D0AB00N0000 header
                    // per spec p.21. 0x51 (CGQ/Ke) and 0x53 (CGS/Ke for PIN) use D0144K1AD00N0000.
                    byte[] encrypted;
                    if (parameterCode == 0x52)
                        encrypted = Tr31Aes128Crypto.EncryptKwaKeyAes128(parentKey, keyToInject, _connectedPortName);
                    else if (parameterCode == 0x54)
                        encrypted = Tr31Aes128Crypto.EncryptKwpKeyAes128(parentKey, keyToInject, _connectedPortName);
                    else
                        encrypted = Tr31Aes128Crypto.EncryptKeKeyAes128(parentKey, keyToInject, _connectedPortName);

                    // Build command: 'C' 'G' <pm> + 144-byte ASCII TR-31 block.
                    byte[] command = new byte[3 + encrypted.Length];
                    command[0] = (byte)'C';
                    command[1] = (byte)'G';
                    command[2] = parameterCode;
                    Buffer.BlockCopy(encrypted, 0, command, 3, encrypted.Length);

                    OnLogMessage?.Invoke("INFO", $"Sending CG{(char)parameterCode} ({keyName}, {encrypted.Length}-byte TR-31 block)...");
                    var result = ExecuteCommand(command);

                    if (!result.Success)
                    {
                        OnLogMessage?.Invoke("ERROR", $"{keyName} injection failed: {result.ErrorMessage}");
                        return result;
                    }

                    OnLogMessage?.Invoke("SUCC", $"{keyName} injection accepted by device");
                    byte[] returned = new byte[keyToInject.Length];
                    Buffer.BlockCopy(keyToInject, 0, returned, 0, keyToInject.Length);
                    return new DeviceCommandResult
                    {
                        Success = true,
                        ErrorCode = NidecLibWrapper.NO_ERROR,
                        ErrorMessage = $"{keyName} injection successful",
                        Data = returned,
                        ResponseData = result.ResponseData
                    };
                }
                catch (Exception ex)
                {
                    WriteTrace($"EXCEPTION in {keyName} injection: {ex.Message}");
                    return new DeviceCommandResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                        ErrorMessage = ex.Message
                    };
                }
                finally
                {
                    if (generated != null) Aes128Crypto.SecureClear(generated);
                }
            });
        }

        // Spec §7.1: device generates 16-byte RndDt_A, encrypts under Kwa (AES-ECB), returns it.
        // Response = 'P' 'G' '7' st1 st0 + 16 encrypted bytes = 21 bytes total.
        private async Task<DeviceCommandResult> RequestChallengeDataAsync(byte[] kwaBytes)
        {
            return await Task.Run(() =>
            {
                try
                {
                    byte[] command = new byte[] { (byte)'C', (byte)'G', 0x37 };
                    var result = ExecuteCommand(command);
                    if (!result.Success) return result;

                    if (result.ResponseData == null || result.ResponseData.Length < 21)
                    {
                        return Fail(NidecLibWrapper.INVALID_DATA_ERROR,
                            $"CG7 response too short: expected ≥21 bytes, got {result.ResponseData?.Length ?? 0}");
                    }

                    byte[] encryptedRndA = new byte[16];
                    Buffer.BlockCopy(result.ResponseData, 5, encryptedRndA, 0, 16);
                    byte[] rndDtA = Aes128Crypto.DecryptAes128(kwaBytes, encryptedRndA);

                    WriteTrace($"CG7 RndDt_A (decrypted): {Aes128Crypto.BytesToHexString(rndDtA, false)}");
                    OnLogMessage?.Invoke("INFO", $"Received challenge RndDt_A: {Aes128Crypto.BytesToHexString(rndDtA)}");

                    return new DeviceCommandResult
                    {
                        Success = true,
                        ErrorCode = NidecLibWrapper.NO_ERROR,
                        ErrorMessage = "Challenge received",
                        Data = rndDtA
                    };
                }
                catch (Exception ex)
                {
                    return new DeviceCommandResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                        ErrorMessage = ex.Message
                    };
                }
            });
        }

        // Spec §7.2: host generates RndDt_B, interleaves with RndDt_A as [B0,A0,B1,A1,...,B15,A15],
        // encrypts the 32-byte mix under Kwa (AES-ECB), sends as CG8 payload. Device replies with
        // AES-ECB(Kwa, RndDt_B) which the host verifies.
        // WARNING (§7.2): three consecutive negative CG8 responses cause the device to ERASE Km
        // and enter a permanent security-error state. Do not auto-retry.
        private async Task<DeviceCommandResult> ExecuteMutualAuthenticationAsync(byte[] kwaBytes, byte[] rndDtA)
        {
            return await Task.Run(() =>
            {
                byte[] rndDtB = null;
                byte[] mixed = null;
                byte[] encryptedChallenge = null;
                byte[] decryptedResponse = null;

                try
                {
                    rndDtB = Aes128Crypto.GenerateRandomKey(16);
                    WriteTrace($"CG8 RndDt_B (host random): {Aes128Crypto.BytesToHexString(rndDtB, false)}");

                    mixed = MixDataInterleaved(rndDtB, rndDtA);
                    WriteTrace($"CG8 mixed (B||A interleaved): {Aes128Crypto.BytesToHexString(mixed, false)}");

                    encryptedChallenge = Aes128Crypto.EncryptAes128(kwaBytes, mixed);

                    byte[] command = new byte[3 + encryptedChallenge.Length];
                    command[0] = (byte)'C';
                    command[1] = (byte)'G';
                    command[2] = 0x38;
                    Buffer.BlockCopy(encryptedChallenge, 0, command, 3, encryptedChallenge.Length);

                    var result = ExecuteCommand(command);

                    if (!result.Success)
                    {
                        if (result.ErrorCode == NidecLibWrapper.NEGATIVE_RESPONSE_ERROR)
                        {
                            OnLogMessage?.Invoke("WARN",
                                "CG8 returned negative — device rejected the challenge. " +
                                "Per spec §7.2, THREE consecutive failures will ERASE Km and brick this device. " +
                                "Do not retry without verifying the cause (likely wrong Km, wrong Ke, or stale Kwa).");
                        }
                        return result;
                    }

                    if (result.ResponseData == null || result.ResponseData.Length < 21)
                    {
                        return Fail(NidecLibWrapper.INVALID_DATA_ERROR,
                            $"CG8 response too short: expected ≥21 bytes, got {result.ResponseData?.Length ?? 0}");
                    }

                    byte[] encryptedRndB = new byte[16];
                    Buffer.BlockCopy(result.ResponseData, 5, encryptedRndB, 0, 16);
                    decryptedResponse = Aes128Crypto.DecryptAes128(kwaBytes, encryptedRndB);

                    for (int i = 0; i < 16; i++)
                    {
                        if (decryptedResponse[i] != rndDtB[i])
                        {
                            OnLogMessage?.Invoke("ERROR",
                                $"CG8 verification mismatch at byte {i}: expected 0x{rndDtB[i]:X2}, got 0x{decryptedResponse[i]:X2}. " +
                                "Device returned a positive response but the decrypted payload does not match RndDt_B — " +
                                "the device may not be genuine.");
                            return new DeviceCommandResult
                            {
                                Success = false,
                                ErrorCode = NidecLibWrapper.INVALID_DATA_ERROR,
                                ErrorMessage = "Mutual authentication failed: RndDt_B verification mismatch"
                            };
                        }
                    }

                    OnLogMessage?.Invoke("SUCC", "CG8 verification successful — device is genuine");
                    return new DeviceCommandResult
                    {
                        Success = true,
                        ErrorCode = NidecLibWrapper.NO_ERROR,
                        ErrorMessage = "Mutual authentication completed"
                    };
                }
                catch (Exception ex)
                {
                    return new DeviceCommandResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                        ErrorMessage = ex.Message
                    };
                }
                finally
                {
                    Aes128Crypto.SecureClear(rndDtB);
                    Aes128Crypto.SecureClear(mixed);
                    Aes128Crypto.SecureClear(encryptedChallenge);
                    Aes128Crypto.SecureClear(decryptedResponse);
                }
            });
        }

        // Spec §7.2 example: mixed[2i] = RndDt_B[i], mixed[2i+1] = RndDt_A[i].
        private static byte[] MixDataInterleaved(byte[] rndDtB, byte[] rndDtA)
        {
            if (rndDtB == null || rndDtB.Length != 16) throw new ArgumentException("RndDt_B must be 16 bytes", nameof(rndDtB));
            if (rndDtA == null || rndDtA.Length != 16) throw new ArgumentException("RndDt_A must be 16 bytes", nameof(rndDtA));

            byte[] mixed = new byte[32];
            for (int i = 0; i < 16; i++)
            {
                mixed[i * 2] = rndDtB[i];
                mixed[i * 2 + 1] = rndDtA[i];
            }
            return mixed;
        }

        /// <summary>
        /// Aborts whatever command is currently in flight on the device — closes an open
        /// PINPAD, stops C22 polling, unblocks Cpb / Cp0 waits, etc. Safe to call when
        /// nothing is in progress (returns success and does nothing).
        /// </summary>
        public DeviceOperationResult CancelOperation()
        {
            if (!IsConnected)
                return new DeviceOperationResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR,
                    ErrorMessage = "Device not connected"
                };

            try
            {
                OnLogMessage?.Invoke("INFO", "Cancelling current device operation...");
                uint err = NidecLibWrapper.CancelCommand(_connectedPortName);
                if (err == NidecLibWrapper.NO_ERROR)
                {
                    OnLogMessage?.Invoke("SUCC", "Cancel acknowledged by device");
                    return new DeviceOperationResult { Success = true, ErrorCode = err, ErrorMessage = "Cancelled" };
                }
                string msg = NidecLibWrapper.GetErrorMessage(err);
                OnLogMessage?.Invoke("WARN", $"Cancel returned: {msg} (0x{err:X4})");
                return new DeviceOperationResult { Success = false, ErrorCode = err, ErrorMessage = msg };
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"Cancel exception: {ex.Message}");
                return new DeviceOperationResult
                {
                    Success = false,
                    ErrorCode = NidecLibWrapper.UNKNOWN_ERROR,
                    ErrorMessage = ex.Message
                };
            }
        }

        public DeviceCommandResult ExecuteCommand(byte[] commandData, uint timeoutMs = CommandTimeoutMs)
        {
            if (!IsConnected)
                return Fail(NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR, "Device not connected");
            if (commandData == null || commandData.Length == 0)
                return Fail(NidecLibWrapper.INVALID_PARAMETER_ERROR, "Empty command");

            try
            {
                byte[] receiveBuffer = new byte[NidecLibWrapper.MAX_DATA_ARRAY_SIZE];
                OnLogMessage?.Invoke("SEND", $">> {NidecLibWrapper.BytesToHexString(commandData)}");

                uint err = NidecLibWrapper.ExecuteCommand(
                    _connectedPortName, commandData, (uint)commandData.Length,
                    receiveBuffer, (uint)receiveBuffer.Length, out uint receivedLen, timeoutMs);

                if (err != NidecLibWrapper.NO_ERROR)
                {
                    string msg = NidecLibWrapper.GetErrorMessage(err);
                    OnLogMessage?.Invoke("ERROR", $"ExecuteCommand failed: {msg} (0x{err:X4})");
                    return Fail(err, msg);
                }

                byte[] response = new byte[receivedLen];
                Buffer.BlockCopy(receiveBuffer, 0, response, 0, (int)receivedLen);
                OnLogMessage?.Invoke("RECV", $"<< {NidecLibWrapper.BytesToHexString(response)}");

                if (NidecLibWrapper.IsNegativeResponse(response))
                {
                    string msg = NidecLibWrapper.GetNegativeResponseMessage(response);
                    OnLogMessage?.Invoke("ERROR", msg);
                    return new DeviceCommandResult
                    {
                        Success = false,
                        ErrorCode = NidecLibWrapper.NEGATIVE_RESPONSE_ERROR,
                        ErrorMessage = msg,
                        ResponseData = response
                    };
                }

                return new DeviceCommandResult
                {
                    Success = true,
                    ErrorCode = NidecLibWrapper.NO_ERROR,
                    ErrorMessage = "Success",
                    ResponseData = response
                };
            }
            catch (Exception ex)
            {
                OnLogMessage?.Invoke("ERROR", $"ExecuteCommand exception: {ex.Message}");
                return Fail(NidecLibWrapper.ACCESS_VIOLATION_ERROR, ex.Message);
            }
        }

        private static DeviceCommandResult Fail(uint code, string message) => new DeviceCommandResult
        {
            Success = false,
            ErrorCode = code,
            ErrorMessage = message
        };

        private void StoreKe(byte[] keBytes)
        {
            ClearKe();
            if (keBytes == null) return;
            _currentKe = new byte[keBytes.Length];
            Buffer.BlockCopy(keBytes, 0, _currentKe, 0, keBytes.Length);
        }

        private void StoreKwa(byte[] kwaBytes)
        {
            ClearKwa();
            if (kwaBytes == null) return;
            _currentKwa = new byte[kwaBytes.Length];
            Buffer.BlockCopy(kwaBytes, 0, _currentKwa, 0, kwaBytes.Length);
        }

        private void StoreKwp(byte[] kwpBytes)
        {
            ClearKwp();
            if (kwpBytes == null) return;
            _currentKwp = new byte[kwpBytes.Length];
            Buffer.BlockCopy(kwpBytes, 0, _currentKwp, 0, kwpBytes.Length);
        }

        private void StoreLastEncryptedPinBlock(byte[] block)
        {
            ClearLastEncryptedPinBlock();
            if (block == null) return;
            _lastEncryptedPinBlock = new byte[block.Length];
            Buffer.BlockCopy(block, 0, _lastEncryptedPinBlock, 0, block.Length);
        }

        private void ClearKe()
        {
            if (_currentKe != null) { Aes128Crypto.SecureClear(_currentKe); _currentKe = null; }
        }

        private void ClearKwa()
        {
            if (_currentKwa != null) { Aes128Crypto.SecureClear(_currentKwa); _currentKwa = null; }
        }

        private void ClearKwp()
        {
            if (_currentKwp != null) { Aes128Crypto.SecureClear(_currentKwp); _currentKwp = null; }
        }

        private void ClearLastEncryptedPinBlock()
        {
            if (_lastEncryptedPinBlock != null) { Aes128Crypto.SecureClear(_lastEncryptedPinBlock); _lastEncryptedPinBlock = null; }
        }

        private void ClearStoredKeys()
        {
            ClearKe();
            ClearKwa();
            ClearKwp();
            ClearLastEncryptedPinBlock();
        }

        private void WriteTrace(string message)
        {
            if (string.IsNullOrEmpty(_connectedPortName)) return;
            try { NidecLibWrapper.TraceWrite(_connectedPortName, message); }
            catch { /* trace write failures are non-fatal */ }
        }

        // Public wrappers used by services (PinService, etc.) that operate on the device.
        public void TraceWrite(string message) => WriteTrace(message);
        public void Log(LogLevel level, string message) => OnLogMessage?.Invoke(level.ToString(), message);

        #endregion
    }
}
