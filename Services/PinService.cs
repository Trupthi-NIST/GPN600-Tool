using System;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Communication;
using GPN600_001_Testtool.Models.Data;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Services
{
    /// <summary>
    /// Offline PIN test service — ports the Offline PIN flow from the sister project's
    /// PinService. The full EMV Level-2 transaction is run on the device:
    /// Cn0 → CnZ (terminal capabilities) → CnA (app discovery) → CnB (read record) →
    /// CnC (CAPK / EMV config) → CnQ (transaction status) → Cp00 (open PINPAD for offline) →
    /// Cp1 polling (wait for Enter) → CnF (verify PIN against ICC).
    /// </summary>
    public class PinService
    {
        private readonly DeviceManager _deviceManager;
        private CapkConfig _currentCapk;

        public PinService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));
            _currentCapk = CapkConfig.GetDefaultConfig();
        }

        public void SetCapkConfig(CapkConfig capk) => _currentCapk = capk ?? CapkConfig.GetDefaultConfig();
        public CapkConfig GetCapkConfig() => _currentCapk;

        /// <summary>
        /// Run the full Offline PIN test. Caller is expected to have an ICC card inserted.
        /// Retries EMV-level-2 setup up to 5 times if the card isn't detected.
        /// When <paramref name="pinBypass"/> is true, PIN entry is skipped and the offline PIN
        /// verification is bypassed via CnF0 (43 6E 46 30, spec §8.17.12, D7).
        /// </summary>
        public async Task<PinTestResult> ExecuteOfflinePinTestAsync(bool pinBypass = false)
        {
            return await Task.Run(() =>
            {
                var result = new PinTestResult();
                try
                {
                    _deviceManager.TraceWrite("========== Offline PIN Test Start ==========");
                    _deviceManager.Log(LogLevel.STEP, "Starting Offline PIN Test...");

                    const int maxRetries = 5;
                    int retryCount = 0;

                    while (retryCount < maxRetries)
                    {
                        bool emvSuccess = ExecuteEMVLevel2Commands(result, terminalCapabilitiesByte2: 0x98);
                        if (emvSuccess) break;

                        if (result.Message != null && result.Message.Contains("No applications found on card"))
                        {
                            retryCount++;
                            _deviceManager.TraceWrite($"Card detection failed (attempt {retryCount}/{maxRetries})");
                            if (retryCount >= maxRetries)
                            {
                                result.Message = $"Card detection failed after {maxRetries} attempts. Insert a card and retry.";
                                _deviceManager.Log(LogLevel.ERROR, result.Message);
                                return result;
                            }
                            _deviceManager.Log(LogLevel.ACTION, $"Insert card (attempt {retryCount}/{maxRetries})...");
                            System.Threading.Thread.Sleep(500);
                            result = new PinTestResult();
                        }
                        else
                        {
                            return result;
                        }
                    }

                    return ExecuteOfflinePinFlow(result, pinBypass);
                }
                catch (Exception ex)
                {
                    result.Message = $"Exception: {ex.Message}";
                    _deviceManager.TraceWrite($"ERROR: {ex.Message}");
                    return result;
                }
            });
        }

        /// <summary>
        /// Send only CnC (Set EMV Config) using the current CAPK. Useful for the "Set EMV
        /// Config" button which sets up CAPK without running a full PIN test.
        /// </summary>
        public async Task<bool> ExecuteSetEmvConfigAsync(CapkConfig capk = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    _deviceManager.TraceWrite("========== Set EMV Config (CnC) Start ==========");
                    _deviceManager.Log(LogLevel.STEP, "Setting EMV configuration...");

                    byte[] commandC = BuildCnCCommand(capk);
                    var responseC = _deviceManager.ExecuteCommand(commandC, 5000);
                    if (!responseC.Success)
                    {
                        _deviceManager.Log(LogLevel.ERROR, $"EMV configuration failed: {responseC.ErrorMessage}");
                        return false;
                    }

                    if (responseC.ResponseData != null && responseC.ResponseData.Length > 0
                        && responseC.ResponseData[0] == 0x50)
                    {
                        _deviceManager.Log(LogLevel.SUCC, "EMV configuration set successfully");
                        return true;
                    }

                    string responseHex = responseC.ResponseData != null
                        ? BitConverter.ToString(responseC.ResponseData).Replace("-", " ")
                        : "null";
                    _deviceManager.TraceWrite($"CnC unexpected response: {responseHex}");
                    _deviceManager.Log(LogLevel.WARN, "EMV configuration: unexpected response");
                    return false;
                }
                catch (Exception ex)
                {
                    _deviceManager.Log(LogLevel.ERROR, $"EMV configuration exception: {ex.Message}");
                    return false;
                }
            });
        }

        // EMV Level-2 setup. terminalCapabilitiesByte2: 0x98 = Offline PIN.
        private bool ExecuteEMVLevel2Commands(PinTestResult result, byte terminalCapabilitiesByte2)
        {
            try
            {
                _deviceManager.TraceWrite("Step 1: Executing EMV Level2 commands...");
                _deviceManager.Log(LogLevel.STEP, "Initializing card reader...");

                // Cn0 — memory init
                var response0 = _deviceManager.ExecuteCommand(new byte[] { 0x43, 0x6E, 0x30 }, 5000);
                if (!response0.Success)
                {
                    result.Message = $"Card reader initialization failed: {response0.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                // Cn6 — set device date/time per Fig 8-1 (spec -01 §8.17.7).
                // Format: C 6E 36 + Year(1) + Month(1) + Day(1) + Hour(1) + Min(1) + Sec(1).
                // Year is offset from 1900; spec rejects dates before year 2000.
                DateTime now = DateTime.Now;
                byte[] commandDate = {
                    0x43, 0x6E, 0x36,
                    (byte)(now.Year - 1900),
                    (byte)now.Month,
                    (byte)now.Day,
                    (byte)now.Hour,
                    (byte)now.Minute,
                    (byte)Math.Min(now.Second, 59)
                };
                _deviceManager.TraceWrite($"Cn6 setting date/time to {now:yyyy-MM-dd HH:mm:ss}");
                _deviceManager.Log(LogLevel.STEP, "Setting device date/time...");
                var responseDate = _deviceManager.ExecuteCommand(commandDate, 5000);
                if (!responseDate.Success)
                {
                    result.Message = $"Set Date & Time failed: {responseDate.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                // CnZ — store terminal config + EMV parameters (TLV).
                // Only tags listed in spec §8.17.1 (08-17-...md) are sent. DF27 and 9F1E
                // (MPT200 carry-overs) are NOT in that table and risk a C5 (invalid parameter)
                // on strict GPN600 firmware — removed (D6).
                byte[] commandZ = {
                    0x43, 0x6E, 0x5A,
                    0x9F, 0x33, 0x03, 0x60, terminalCapabilitiesByte2, 0xC8,
                    0x9F, 0x35, 0x01, 0x25,
                    0x9F, 0x40, 0x05, 0x60, 0x00, 0xA0, 0x50, 0x01,
                    0x9F, 0x1A, 0x02, 0x03, 0x92, 0x5F, 0x57, 0x01, 0x30,
                    0x5F, 0x2A, 0x02, 0x03, 0x92,
                    0x5F, 0x36, 0x01, 0x00,
                    0x9F, 0x16, 0x0F, 0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49, 0x4A, 0x4B, 0x4C, 0x4D, 0x4E, 0x4F,
                    0x9F, 0x1C, 0x08, 0x30, 0x34, 0x38, 0x33, 0x30, 0x30, 0x30, 0x31,
                    0x9F, 0x41, 0x04, 0x00, 0x00, 0x02, 0x66
                };
                _deviceManager.TraceWrite($"CnZ Terminal Capabilities: 0x60 0x{terminalCapabilitiesByte2:X2} 0xC8 (Offline PIN)");
                _deviceManager.Log(LogLevel.STEP, "Configuring terminal settings...");

                var responseZ = _deviceManager.ExecuteCommand(commandZ, 5000);
                if (!responseZ.Success)
                {
                    result.Message = $"Terminal configuration failed: {responseZ.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                // CnA — start payment / discover applications.
                // GPN600 spec -01 §8.17.2 (page 63): command data is "Number of AIDs (1)"
                // followed by AIDInfos. Unlike MPT200, there is NO leading "Application
                // selection method" byte — including it triggers C5 (invalid length).
                // Per AID: Priority(1) + Additional Condition(1) + Length(1) + AID Value.
                byte[] commandA = {
                    0x43, 0x6E, 0x41,
                    0x05,                                                          // Number of AIDs
                    0x01, 0x01, 0x07, 0xA0, 0x00, 0x00, 0x00, 0x03, 0x10, 0x10,   // Mastercard
                    0x02, 0x01, 0x07, 0xA0, 0x00, 0x00, 0x00, 0x04, 0x10, 0x10,   // Visa
                    0x03, 0x01, 0x06, 0xA0, 0x00, 0x00, 0x00, 0x25, 0x01,         // JCB
                    0x04, 0x01, 0x07, 0xA0, 0x00, 0x00, 0x00, 0x65, 0x10, 0x10,   // UnionPay
                    0x05, 0x01, 0x07, 0xA0, 0x00, 0x00, 0x01, 0x52, 0x30, 0x10    // Discover
                };
                _deviceManager.Log(LogLevel.STEP, "Searching for payment applications...");
                _deviceManager.Log(LogLevel.ACTION, "Ensure card is properly inserted");

                var responseA = _deviceManager.ExecuteCommand(commandA, 5000);
                if (!responseA.Success)
                {
                    result.Message = $"Payment application search failed: {responseA.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                ParseApplicationInfo(responseA.ResponseData, result);
                if (result.Applications.Count == 0)
                {
                    result.Message = "No applications found on card";
                    _deviceManager.Log(LogLevel.WARN, result.Message);
                    return false;
                }
                _deviceManager.Log(LogLevel.STEP, $"Found {result.Applications.Count} payment application(s)");

                result.SelectedApplication = result.Applications[0];
                _deviceManager.TraceWrite($"Selected application: {result.SelectedApplication}");

                // CnB — read record.
                _deviceManager.Log(LogLevel.STEP, "Reading card data...");
                var responseB = _deviceManager.ExecuteCommand(BuildCnBCommand(result.SelectedApplication), 5000);
                if (!responseB.Success)
                {
                    result.Message = $"Card data reading failed: {responseB.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                // CnC — set EMV config (CAPK).
                _deviceManager.Log(LogLevel.STEP, "Configuring payment parameters (CAPK)...");
                var responseC = _deviceManager.ExecuteCommand(BuildCnCCommand(_currentCapk), 5000);
                if (!responseC.Success)
                {
                    result.Message = $"Payment parameter configuration failed: {responseC.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                // CnQ — transaction info.
                _deviceManager.Log(LogLevel.STEP, "Checking transaction requirements...");
                var responseQ = _deviceManager.ExecuteCommand(BuildCnQCommand(), 5000);
                if (!responseQ.Success)
                {
                    result.Message = $"Transaction check failed: {responseQ.ErrorMessage}";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }

                ParseTransactionInfo(responseQ.ResponseData, result);
                if (result.Transaction == null)
                {
                    result.Message = "Failed to parse transaction information";
                    _deviceManager.Log(LogLevel.ERROR, result.Message);
                    return false;
                }
                _deviceManager.TraceWrite($"CnQ (Transaction info): {result.Transaction}");

                // Spec ASL-NP-37625-01 §8.17.11 defines only: 0x00 = No request, 0x01 = Requested.
                // 0x03 ("online PIN") was an MPT200 carry-over and is not defined for GPN600 (D5).
                if (result.Transaction.PinRequired == 0x01)
                    _deviceManager.Log(LogLevel.STEP, "Offline PIN required — ready for PIN entry");
                else if (result.Transaction.PinRequired == 0x00)
                    _deviceManager.Log(LogLevel.STEP, "No PIN required for this transaction");
                else
                    _deviceManager.Log(LogLevel.WARN,
                        $"PIN-required value 0x{result.Transaction.PinRequired:X2} is not defined in spec §8.17.11 (only 0x00/0x01)");

                return true;
            }
            catch (Exception ex)
            {
                result.Message = $"EMV Level2 exception: {ex.Message}";
                _deviceManager.TraceWrite($"ERROR: {ex.Message}");
                return false;
            }
        }

        // Normal: Cp0 (open PINPAD, offline mode 0x30) → Cp1 polling for Enter → CnF (verify against ICC).
        // Bypass (pinBypass=true): skip PIN entry and send CnF0 (43 6E 46 30) to skip offline PIN
        // verification per spec §8.17.12 (D7) — used to exercise the PIN-bypass transaction path.
        private PinTestResult ExecuteOfflinePinFlow(PinTestResult result, bool pinBypass)
        {
            try
            {
                _deviceManager.TraceWrite("========== Offline PIN Flow Start ==========");

                if (!pinBypass)
                {
                    _deviceManager.Log(LogLevel.STEP, "Ready for PIN entry");
                    _deviceManager.Log(LogLevel.ACTION, "Enter PIN on the device keypad");

                    // Cp0 — open PINPAD. GPN600 spec -01 §8.18.1 (page 87): C 70H 30H + mode + pin_digits.
                    // mode 0x00 = no random keypad layout. pin_digits 0x04 = expect 4-digit PIN.
                    // (MPT200 used a 4-byte "Cp00" form which triggers a length error on GPN600.)
                    var responsePinStart = _deviceManager.ExecuteCommand(
                        new byte[] { 0x43, 0x70, 0x30, 0x00, 0x04 }, 5000);
                    if (!responsePinStart.Success)
                    {
                        result.Message = $"PIN entry mode failed: {responsePinStart.ErrorMessage}";
                        _deviceManager.Log(LogLevel.ERROR, result.Message);
                        return result;
                    }
                    _deviceManager.Log(LogLevel.STEP, "PIN entry mode activated");

                    if (!ExecutePinPolling(result)) return result;
                }
                else
                {
                    _deviceManager.Log(LogLevel.STEP, "PIN bypass selected — skipping PIN entry (CnF0).");
                }

                // CnF — verify PIN against ICC (CnF0 = 43 6E 46 30 bypasses offline PIN verification, §8.17.12).
                byte[] cnfCommand = pinBypass
                    ? new byte[] { 0x43, 0x6E, 0x46, 0x30 }
                    : new byte[] { 0x43, 0x6E, 0x46 };
                _deviceManager.TraceWrite(pinBypass
                    ? "Sending CnF0 (OfflinePINVerify, PIN bypass) command..."
                    : "Sending CnF (OfflinePINVerify) command...");
                _deviceManager.Log(LogLevel.STEP, pinBypass ? "Sending PIN bypass (CnF0)..." : "Verifying PIN with card...");
                var responseVerify = _deviceManager.ExecuteCommand(cnfCommand, 5000);
                if (!responseVerify.Success)
                {
                    result.Message = $"CnF (OfflinePINVerify) failed: {responseVerify.ErrorMessage}";
                    _deviceManager.TraceWrite($"ERROR: {responseVerify.ErrorMessage}");
                    return result;
                }

                string responseHex = BitConverter.ToString(responseVerify.ResponseData).Replace("-", " ");
                _deviceManager.TraceWrite($"CnF Response: {responseHex}");

                if (responseVerify.ResponseData == null || responseVerify.ResponseData.Length < 5)
                {
                    result.Message = "PIN verification: invalid response (too short)";
                    return result;
                }

                if (responseVerify.ResponseData[0] == 0x50) // 'P'
                {
                    result.Success = true;
                    result.Message = "PIN verification: SUCCESS — entered PIN is correct";
                    _deviceManager.Log(LogLevel.SUCC, "PIN verified successfully");
                }
                else if (responseVerify.ResponseData[0] == 0x4E) // 'N'
                {
                    int remaining = responseVerify.ResponseData.Length > 5 ? responseVerify.ResponseData[5] : 0;
                    result.Success = false;
                    result.Message = remaining == 0
                        ? "PIN verification: FAILED — card blocked (no attempts remaining)"
                        : $"PIN verification: FAILED — incorrect PIN (remaining attempts: {remaining})";
                    _deviceManager.Log(remaining == 0 ? LogLevel.WARN : LogLevel.ERROR, result.Message);
                }
                else
                {
                    result.Message = "PIN verification: unknown response";
                    _deviceManager.Log(LogLevel.ERROR,
                        $"Unknown response type: 0x{responseVerify.ResponseData[0]:X2}");
                }

                _deviceManager.TraceWrite("========== Offline PIN Test Completed ==========");
                return result;
            }
            catch (Exception ex)
            {
                result.Message = $"Offline PIN exception: {ex.Message}";
                _deviceManager.TraceWrite($"ERROR: {ex.Message}");
                return result;
            }
        }

        // Cp1 polling — read keystrokes from the PINPAD until Enter (0x18 only, per
        // ASL-NP-37625-01 §8.18.2 / D4) or Cancel (0x19).
        private bool ExecutePinPolling(PinTestResult result)
        {
            try
            {
                bool pinInputCompleted = false;
                bool pinInputCanceled = false;
                int pollCount = 0;
                const int maxPollAttempts = 600;

                _deviceManager.TraceWrite("Starting Cp1 polling for PIN input...");
                _deviceManager.Log(LogLevel.ACTION, "Press Enter on device when finished");

                while (!pinInputCompleted && !pinInputCanceled && pollCount < maxPollAttempts)
                {
                    pollCount++;
                    var responseGetKey = _deviceManager.ExecuteCommand(new byte[] { 0x43, 0x70, 0x31 }, 2000);
                    if (!responseGetKey.Success)
                    {
                        // C4 = device-side 1-minute PIN timeout → give up.
                        if (responseGetKey.ErrorMessage != null && responseGetKey.ErrorMessage.Contains("C4"))
                        {
                            result.Message = "PIN input timeout — please try again";
                            _deviceManager.Log(LogLevel.WARN, "PIN entry timed out");
                            return false;
                        }
                        // Device gone → abort.
                        if (responseGetKey.ErrorCode == NidecLibWrapper.DEVICE_NOT_CONNECTED_ERROR)
                        {
                            result.Message = "Device disconnected during PIN entry";
                            _deviceManager.Log(LogLevel.ERROR, result.Message);
                            return false;
                        }
                        // Otherwise this is a transient "no keystroke buffered yet" negative (e.g. GPN600
                        // returns Np102 = error 02 between keystrokes) — NOT fatal. Keep polling so the
                        // cardholder has time to type. (Same fix as §8.1 DeviceManager.WaitForPinEntryAsync.)
                        System.Threading.Thread.Sleep(100);
                        continue;
                    }

                    if (responseGetKey.ResponseData == null || responseGetKey.ResponseData.Length < 6)
                        continue;

                    byte keyCode = responseGetKey.ResponseData[5];
                    // Spec ASL-NP-37625-01 §8.18.2 (08-18-pin-operation-command.md): Enter = 0x18 only.
                    // 0x17 was an MPT200 carry-over and is not in the GPN600 Get-Key-Code table (D4).
                    if (keyCode == 0x18)
                    {
                        _deviceManager.TraceWrite($"Enter (0x{keyCode:X2}) — PIN input completed");
                        _deviceManager.Log(LogLevel.STEP, "PIN entry completed");
                        pinInputCompleted = true;
                    }
                    else if (keyCode == 0x19)
                    {
                        _deviceManager.Log(LogLevel.WARN, "PIN entry cancelled by user");
                        pinInputCanceled = true;
                    }
                    else if (keyCode == 0x20)
                    {
                        _deviceManager.TraceWrite("Digit key pressed");
                    }
                    // 0x0A = no key (1s timeout) → just continue polling

                    System.Threading.Thread.Sleep(100);
                }

                if (pinInputCanceled)
                {
                    result.Message = "PIN input was cancelled by user";
                    return false;
                }
                if (!pinInputCompleted)
                {
                    result.Message = "PIN input timeout — maximum polling attempts reached";
                    _deviceManager.Log(LogLevel.ERROR, "PIN entry timeout — maximum wait time exceeded");
                    return false;
                }
                _deviceManager.TraceWrite($"PIN input completed after {pollCount} poll attempts");
                return true;
            }
            catch (Exception ex)
            {
                result.Message = $"Polling exception: {ex.Message}";
                _deviceManager.TraceWrite($"ERROR: {ex.Message}");
                return false;
            }
        }

        // Walks CnA TLV response and pulls out AID + Label + Priority for each app.
        private void ParseApplicationInfo(byte[] responseData, PinTestResult result)
        {
            try
            {
                if (responseData == null || responseData.Length < 6)
                {
                    _deviceManager.TraceWrite("CnA response too short");
                    return;
                }

                int offset = 5;
                _deviceManager.TraceWrite($"CnA response data length: {responseData.Length - 5} bytes");

                while (offset < responseData.Length - 2)
                {
                    var appInfo = new ApplicationInfo();
                    ushort aidTag = (ushort)((responseData[offset] << 8) | responseData[offset + 1]);
                    offset += 2;
                    if (aidTag != 0x0084 && aidTag != 0x004F)
                    {
                        _deviceManager.TraceWrite($"Unexpected AID tag: 0x{aidTag:X4}");
                        break;
                    }
                    appInfo.AIDTag = aidTag;

                    if (offset >= responseData.Length) break;
                    byte aidLength = responseData[offset++];
                    if (offset + aidLength > responseData.Length) break;

                    appInfo.AID = new byte[aidLength];
                    Array.Copy(responseData, offset, appInfo.AID, 0, aidLength);
                    offset += aidLength;
                    _deviceManager.TraceWrite($"Found AID: {appInfo.AIDHex}");

                    while (offset < responseData.Length - 2)
                    {
                        ushort nextTag = (ushort)((responseData[offset] << 8) | responseData[offset + 1]);
                        if (nextTag == 0x0050) // Label
                        {
                            offset += 2;
                            if (offset >= responseData.Length) break;
                            byte labelLength = responseData[offset++];
                            if (offset + labelLength > responseData.Length) break;
                            appInfo.Label = System.Text.Encoding.ASCII.GetString(responseData, offset, labelLength);
                            offset += labelLength;
                            _deviceManager.TraceWrite($"  Label: {appInfo.Label}");
                        }
                        else if (nextTag == 0x0087) // Priority Indicator
                        {
                            offset += 2;
                            if (offset >= responseData.Length) break;
                            byte apiLength = responseData[offset++];
                            if (offset + apiLength > responseData.Length) break;
                            if (apiLength > 0)
                            {
                                appInfo.PriorityIndicator = responseData[offset];
                                offset += apiLength;
                                _deviceManager.TraceWrite($"  Priority: {appInfo.PriorityIndicator}");
                            }
                        }
                        else if (nextTag == 0x0084 || nextTag == 0x004F)
                        {
                            break;
                        }
                        else
                        {
                            _deviceManager.TraceWrite($"Unknown tag: 0x{nextTag:X4}");
                            break;
                        }
                    }

                    result.Applications.Add(appInfo);
                }

                _deviceManager.TraceWrite($"Total applications found: {result.Applications.Count}");
            }
            catch (Exception ex)
            {
                _deviceManager.TraceWrite($"Error parsing application info: {ex.Message}");
            }
        }

        // CnB — read record for the selected application.
        // GPN600 spec -01 §8.17.3 (page 64) requires:
        //   App Version(2) + AID Tag(2) + AID Length(1) + AID(N) +
        //   Additional Condition(1) + Number of tags to request notification(1) + Tags(2 × N).
        // MPT200's source omits the "Number of tags" byte; on GPN600 that triggers error CA
        // (invalid command data length).
        private byte[] BuildCnBCommand(ApplicationInfo appInfo)
        {
            int commandSize = 3 + 2 + 2 + 1 + appInfo.AID.Length + 1 + 1;
            byte[] command = new byte[commandSize];
            int offset = 0;
            command[offset++] = 0x43;
            command[offset++] = 0x6E;
            command[offset++] = 0x42;
            command[offset++] = 0x00; // App Version (2 bytes, big-endian)
            command[offset++] = 0x00;
            command[offset++] = (byte)((appInfo.AIDTag >> 8) & 0xFF);
            command[offset++] = (byte)(appInfo.AIDTag & 0xFF);
            command[offset++] = (byte)appInfo.AID.Length;
            Array.Copy(appInfo.AID, 0, command, offset, appInfo.AID.Length);
            offset += appInfo.AID.Length;
            command[offset++] = 0x00; // Additional Condition: 0x00 = Complete Match
            command[offset]   = 0x00; // Number of tags to request notification: 0
            _deviceManager.TraceWrite($"Built CnB command: {commandSize} bytes");
            return command;
        }

        // CnQ — query transaction info (3-byte command, no payload).
        private byte[] BuildCnQCommand()
        {
            _deviceManager.TraceWrite("Built CnQ (Transaction info) command: 3 bytes");
            return new byte[] { 0x43, 0x6E, 0x51 };
        }

        // Parse CnQ response: 5-byte header + TVR(5) + TSI(2) + PinTriesRemaining(1) + PinRequired(1).
        private void ParseTransactionInfo(byte[] responseData, PinTestResult result)
        {
            try
            {
                if (responseData == null || responseData.Length < 14)
                {
                    _deviceManager.TraceWrite($"CnQ response too short: {responseData?.Length ?? 0} bytes");
                    return;
                }
                int offset = 5;
                var t = new TransactionInfo();
                Array.Copy(responseData, offset, t.TVR, 0, 5); offset += 5;
                Array.Copy(responseData, offset, t.TSI, 0, 2); offset += 2;
                t.PinTriesRemaining = responseData[offset++];
                t.PinRequired = responseData[offset];
                result.Transaction = t;

                _deviceManager.TraceWrite("Transaction Information:");
                _deviceManager.TraceWrite($"  TVR: {t.TVRHex}");
                _deviceManager.TraceWrite($"  TSI: {t.TSIHex}");
                _deviceManager.TraceWrite($"  PIN Tries Remaining: {t.PinTriesRemaining}");
                _deviceManager.TraceWrite($"  PIN Required: 0x{t.PinRequired:X2} ({t.PinRequiredStatus})");
            }
            catch (Exception ex)
            {
                _deviceManager.TraceWrite($"Error parsing transaction info: {ex.Message}");
            }
        }

        // CnC — set EMV config + CAPK (TLV-encoded). Builds the wire command from CapkConfig.
        private byte[] BuildCnCCommand(CapkConfig capk = null)
        {
            try
            {
                if (capk == null) capk = CapkConfig.GetDefaultConfig();

                int fixedPartSize = 3 + 12 + 7 + 6 + 8 + 8 + 8 + 7 + 7 + 7;
                int capkSize = (3 + capk.Rid.Length) + (3 + 1) + (3 + capk.Modulus.Length)
                             + (3 + capk.Exponent.Length) + (3 + capk.Hash.Length);
                var commandData = new byte[fixedPartSize + capkSize];
                int offset = 0;

                // Header "CnC"
                commandData[offset++] = 0x43;
                commandData[offset++] = 0x6E;
                commandData[offset++] = 0x43;

                // Amount (6 bytes BCD): 0x000000000208
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                commandData[offset++] = 0x02; commandData[offset++] = 0x08;
                // Other Amount (6 bytes): 0x000000000000
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;

                // 9F1B — Floor Limit (4 bytes)
                commandData[offset++] = 0x9F; commandData[offset++] = 0x1B; commandData[offset++] = 0x04;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                // 9F49 — Default DDOL
                commandData[offset++] = 0x9F; commandData[offset++] = 0x49; commandData[offset++] = 0x03;
                commandData[offset++] = 0x9F; commandData[offset++] = 0x37; commandData[offset++] = 0x04;
                // DF1E — TAC-Default (5 bytes)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x1E; commandData[offset++] = 0x05;
                commandData[offset++] = 0xFE; commandData[offset++] = 0x50; commandData[offset++] = 0xB8;
                commandData[offset++] = 0xA0; commandData[offset++] = 0x00;
                // DF1F — TAC-Denial (5 bytes, all zeros)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x1F; commandData[offset++] = 0x05;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                // DF20 — TAC-Online (5 bytes)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x20; commandData[offset++] = 0x05;
                commandData[offset++] = 0xFE; commandData[offset++] = 0x50; commandData[offset++] = 0xB8;
                commandData[offset++] = 0xF8; commandData[offset++] = 0x00;
                // DF1C — Maximum Target Percentage (4 bytes)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x1C; commandData[offset++] = 0x04;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                // DF1D — Target Percentage (4 bytes)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x1D; commandData[offset++] = 0x04;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00;
                // DF21 — Threshold Value (4 bytes)
                commandData[offset++] = 0xDF; commandData[offset++] = 0x21; commandData[offset++] = 0x04;
                commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00; commandData[offset++] = 0x00;

                // FFA1 — CAPK RID
                commandData[offset++] = 0xFF; commandData[offset++] = 0xA1;
                commandData[offset++] = (byte)capk.Rid.Length;
                Array.Copy(capk.Rid, 0, commandData, offset, capk.Rid.Length);
                offset += capk.Rid.Length;
                // FFA2 — CAPK Index
                commandData[offset++] = 0xFF; commandData[offset++] = 0xA2;
                commandData[offset++] = 0x01;
                commandData[offset++] = capk.Index;
                // FFA3 — CAPK Modulus
                commandData[offset++] = 0xFF; commandData[offset++] = 0xA3;
                commandData[offset++] = (byte)capk.Modulus.Length;
                Array.Copy(capk.Modulus, 0, commandData, offset, capk.Modulus.Length);
                offset += capk.Modulus.Length;
                // FFA4 — CAPK Exponent
                commandData[offset++] = 0xFF; commandData[offset++] = 0xA4;
                commandData[offset++] = (byte)capk.Exponent.Length;
                Array.Copy(capk.Exponent, 0, commandData, offset, capk.Exponent.Length);
                offset += capk.Exponent.Length;
                // FFA5 — CAPK Hash
                commandData[offset++] = 0xFF; commandData[offset++] = 0xA5;
                commandData[offset++] = (byte)capk.Hash.Length;
                Array.Copy(capk.Hash, 0, commandData, offset, capk.Hash.Length);

                _deviceManager.TraceWrite($"Built CnC (SetEMVConfig) command: {commandData.Length} bytes");
                _deviceManager.TraceWrite($"  CAPK RID: {BitConverter.ToString(capk.Rid).Replace("-", "")}");
                _deviceManager.TraceWrite($"  CAPK Index: 0x{capk.Index:X2}");
                _deviceManager.TraceWrite($"  CAPK Modulus: {capk.Modulus.Length} bytes");
                _deviceManager.TraceWrite($"  CAPK Exponent: {capk.Exponent.Length} bytes");
                _deviceManager.TraceWrite($"  CAPK Hash: {capk.Hash.Length} bytes");

                return commandData;
            }
            catch (Exception ex)
            {
                _deviceManager.TraceWrite($"Error building CnC command: {ex.Message}");
                throw;
            }
        }
    }
}
