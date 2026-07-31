using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Models.Cryptography
{
    /// <summary>
    /// Fuzzing service for protocol robustness testing.
    /// Tests device handling of malformed packets per §3 transmission spec.
    /// </summary>
    public class FuzzingService
    {
        private readonly DeviceManager _deviceManager;
        private const uint FuzzTimeoutMs = 5000;

        public FuzzingService(DeviceManager deviceManager)
        {
            _deviceManager = deviceManager
                ?? throw new ArgumentNullException(nameof(deviceManager));
        }

        #region ── LEN Field Mutation ──

        /// <summary>
        /// Sends packets with incorrect LEN field values.
        /// LEN is 2 bytes preceding the command/response body.
        /// Tests: LEN=0, LEN too short, LEN too long, LEN=0xFFFF.
        /// Expected: device should reject or handle gracefully.
        /// </summary>
        public async Task<List<FuzzResult>> LenFieldMutationAsync()
        {
            var results = new List<FuzzResult>();

            // Valid command for baseline: Initialize (C 30H 40H), actual LEN=3
            byte[] validPayload = { (byte)'C', 0x30, 0x40 };

            // Test cases: various bad LEN values
            ushort[] badLens = { 0x0000, 0x0001, 0x0002, 0x00FF, 0x7FFF, 0xFFFF, 0x0040 };

            _deviceManager.Log(LogLevel.INFO, "Fuzzing: LEN field mutation started...");

            foreach (ushort badLen in badLens)
            {
                var r = await SendWithCustomLenAsync(validPayload, badLen);
                r.TestName = $"LEN=0x{badLen:X4} (actual payload={validPayload.Length})";
                results.Add(r);

                _deviceManager.Log(LogLevel.INFO,
                    $"  LEN=0x{badLen:X4}: {(r.GotResponse ? $"Response: {r.ResponseSummary}" : "No response/timeout")}");
            }

            _deviceManager.Log(LogLevel.SUCC, $"LEN field mutation complete: {results.Count} tests.");
            return results;
        }

        #endregion

        #region ── R-ID Toggle ──

        /// <summary>
        /// Sends packets with invalid Report ID values.
        /// Valid R-IDs: 0xFF (full report with continuation), 0x04 (single/end report).
        /// Tests: 0x00, 0x01, 0x02, 0x03, 0x05, 0x80, 0xFE, random values.
        /// </summary>
        public async Task<List<FuzzResult>> RidToggleAsync()
        {
            var results = new List<FuzzResult>();

            // Valid command payload: Status inquiry (C 31H 30H)
            byte[] validPayload = { (byte)'C', 0x31, 0x30 };

            // Invalid Report IDs (valid are only 0xFF and 0x04)
            byte[] badRids = { 0x00, 0x01, 0x02, 0x03, 0x05, 0x06, 0x10, 0x80, 0xFE, 0xFD };

            _deviceManager.Log(LogLevel.INFO, "Fuzzing: R-ID toggle started...");

            foreach (byte badRid in badRids)
            {
                var r = await SendWithCustomRidAsync(validPayload, badRid);
                r.TestName = $"R-ID=0x{badRid:X2} (valid: 0x04 or 0xFF)";
                results.Add(r);

                _deviceManager.Log(LogLevel.INFO,
                    $"  R-ID=0x{badRid:X2}: {(r.GotResponse ? $"Response: {r.ResponseSummary}" : "No response/timeout")}");
            }

            _deviceManager.Log(LogLevel.SUCC, $"R-ID toggle complete: {results.Count} tests.");
            return results;
        }

        #endregion

        #region ── DLE-EOT Injection ──

        /// <summary>
        /// Injects DLE,EOT (0x10, 0x04) sequences in various positions.
        /// Per §3.5: device should stop current execution and send DLE,EOT back.
        /// Tests: DLE-EOT before command, mid-command, after command, double DLE-EOT.
        /// </summary>
        public async Task<List<FuzzResult>> DleEotInjectionAsync()
        {
            var results = new List<FuzzResult>();

            byte DLE = 0x10;
            byte EOT = 0x04;

            _deviceManager.Log(LogLevel.INFO, "Fuzzing: DLE-EOT injection started...");

            // Test 1: Standalone DLE-EOT (cancel with no active command)
            var r1 = await SendRawAsync(new byte[] { DLE, EOT }, "DLE-EOT standalone (no active cmd)");
            results.Add(r1);

            // Test 2: DLE-EOT before a valid command
            byte[] cmd = { (byte)'C', 0x31, 0x30 }; // Status
            byte[] dleBeforeCmd = new byte[2 + cmd.Length];
            dleBeforeCmd[0] = DLE;
            dleBeforeCmd[1] = EOT;
            Buffer.BlockCopy(cmd, 0, dleBeforeCmd, 2, cmd.Length);
            var r2 = await SendRawAsync(dleBeforeCmd, "DLE-EOT before valid command");
            results.Add(r2);

            // Test 3: DLE-EOT injected mid-command
            byte[] midCmd = { (byte)'C', DLE, EOT, 0x31, 0x30 };
            var r3 = await SendRawAsync(midCmd, "DLE-EOT mid-command");
            results.Add(r3);

            // Test 4: Valid command then DLE-EOT immediately after
            byte[] cmdThenDle = new byte[cmd.Length + 2];
            Buffer.BlockCopy(cmd, 0, cmdThenDle, 0, cmd.Length);
            cmdThenDle[cmd.Length] = DLE;
            cmdThenDle[cmd.Length + 1] = EOT;
            var r4 = await SendRawAsync(cmdThenDle, "Valid command + DLE-EOT appended");
            results.Add(r4);

            // Test 5: Double DLE-EOT
            var r5 = await SendRawAsync(new byte[] { DLE, EOT, DLE, EOT }, "Double DLE-EOT");
            results.Add(r5);

            // Test 6: Only DLE (no EOT)
            var r6 = await SendRawAsync(new byte[] { DLE }, "DLE only (no EOT)");
            results.Add(r6);

            // Test 7: EOT only (no DLE)
            var r7 = await SendRawAsync(new byte[] { EOT }, "EOT only (no DLE)");
            results.Add(r7);

            _deviceManager.Log(LogLevel.SUCC, $"DLE-EOT injection complete: {results.Count} tests.");
            return results;
        }

        #endregion

        #region ── Undefined cm/pm Sweep ──

        /// <summary>
        /// Sends commands with undefined cm and pm values.
        /// Per §9.1: device should respond with error "01" (parameter error)
        /// or "02" (un-executable command) or "03" (hardware doesn't exist).
        /// Sweeps through unused cm codes and invalid pm codes.
        /// </summary>
        public async Task<List<FuzzResult>> UndefinedCmPmSweepAsync()
        {
            var results = new List<FuzzResult>();

            _deviceManager.Log(LogLevel.INFO, "Fuzzing: Undefined cm/pm sweep started...");

            // Known valid cm codes: 30,31,32,33,36,39,41,49,4B,57,66,67,70,71,7A
            // Undefined cm codes to test:
            byte[] undefinedCm = {
                0x00, 0x01, 0x10, 0x20, 0x34, 0x35, 0x37, 0x38,
                0x3A, 0x3F, 0x40, 0x42, 0x43, 0x44, 0x45, 0x46,
                0x48, 0x4A, 0x4C, 0x50, 0x55, 0x58, 0x60, 0x65,
                0x68, 0x69, 0x6F, 0x72, 0x75, 0x79, 0x7B, 0x7F,
                0x80, 0x90, 0xA0, 0xB0, 0xC0, 0xD0, 0xE0, 0xF0, 0xFF
            };

            // Test undefined cm values with pm=0x30
            foreach (byte cm in undefinedCm)
            {
                byte[] cmdBytes = { (byte)'C', cm, 0x30 };
                var r = await SendCommandAsync(cmdBytes, $"Undefined cm=0x{cm:X2}, pm=0x30");
                results.Add(r);

                _deviceManager.Log(LogLevel.INFO,
                    $"  cm=0x{cm:X2} pm=0x30: {r.ResponseSummary}");
            }

            // Test valid cm with undefined pm values
            // Using cm=0x31 (STATUS) with invalid pm codes
            byte[] undefinedPm = {
                0x00, 0x01, 0x10, 0x20, 0x31, 0x33, 0x34, 0x35,
                0x40, 0x50, 0x60, 0x70, 0x80, 0x90, 0xFF
            };

            foreach (byte pm in undefinedPm)
            {
                byte[] cmdBytes = { (byte)'C', 0x31, pm };
                var r = await SendCommandAsync(cmdBytes, $"Valid cm=0x31(STATUS), undefined pm=0x{pm:X2}");
                results.Add(r);

                _deviceManager.Log(LogLevel.INFO,
                    $"  cm=0x31 pm=0x{pm:X2}: {r.ResponseSummary}");
            }

            _deviceManager.Log(LogLevel.SUCC, $"Undefined cm/pm sweep complete: {results.Count} tests.");
            return results;
        }

        #endregion

        #region ── Low-level Send Methods (using ExecuteCommand) ──

        private async Task<FuzzResult> SendWithCustomLenAsync(byte[] payload, ushort customLen)
        {
            var result = new FuzzResult();
            try
            {
                // Build packet with bad LEN prepended to payload
                byte[] packet = new byte[2 + payload.Length];
                packet[0] = (byte)(customLen >> 8);
                packet[1] = (byte)(customLen & 0xFF);
                Buffer.BlockCopy(payload, 0, packet, 2, payload.Length);

                var response = await Task.Run(() =>
                    _deviceManager.ExecuteCommand(packet, FuzzTimeoutMs));

                result.GotResponse = true;
                if (response.Success)
                {
                    result.ResponseData = response.ResponseData;
                    result.ResponseSummary = ParseResponseType(response.ResponseData);
                    result.IsPositiveResponse = true;
                }
                else
                {
                    result.ResponseSummary = $"Negative/Error: {response.ErrorMessage}";
                    result.IsNegativeResponse = true;
                    result.ErrorCode = response.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                result.ResponseSummary = $"Exception: {ex.Message}";
                result.CausedException = true;
            }
            return result;
        }

        private async Task<FuzzResult> SendWithCustomRidAsync(byte[] payload, byte customRid)
        {
            var result = new FuzzResult();
            try
            {
                // Prepend bad R-ID to payload
                byte[] packet = new byte[1 + payload.Length];
                packet[0] = customRid;
                Buffer.BlockCopy(payload, 0, packet, 1, payload.Length);

                var response = await Task.Run(() =>
                    _deviceManager.ExecuteCommand(packet, FuzzTimeoutMs));

                result.GotResponse = true;
                if (response.Success)
                {
                    result.ResponseData = response.ResponseData;
                    result.ResponseSummary = ParseResponseType(response.ResponseData);
                    result.IsPositiveResponse = true;
                }
                else
                {
                    result.ResponseSummary = $"Negative/Error: {response.ErrorMessage}";
                    result.IsNegativeResponse = true;
                    result.ErrorCode = response.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                result.ResponseSummary = $"Exception: {ex.Message}";
                result.CausedException = true;
            }
            return result;
        }

        private async Task<FuzzResult> SendRawAsync(byte[] rawBytes, string testName)
        {
            var result = new FuzzResult { TestName = testName };
            try
            {
                var response = await Task.Run(() =>
                    _deviceManager.ExecuteCommand(rawBytes, FuzzTimeoutMs));

                result.GotResponse = true;
                if (response.Success)
                {
                    result.ResponseData = response.ResponseData;
                    result.ResponseSummary = ParseResponseType(response.ResponseData);
                    // Check if response is DLE-EOT
                    if (response.ResponseData != null && response.ResponseData.Length >= 2
                        && response.ResponseData[0] == 0x10 && response.ResponseData[1] == 0x04)
                        result.ResponseSummary = "DLE-EOT received (cancel acknowledged)";
                    result.IsPositiveResponse = true;
                }
                else
                {
                    result.ResponseSummary = $"Negative/Error: {response.ErrorMessage}";
                    result.IsNegativeResponse = true;
                    result.ErrorCode = response.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                result.ResponseSummary = $"Exception: {ex.Message}";
                result.CausedException = true;
            }
            return result;
        }

        private async Task<FuzzResult> SendCommandAsync(byte[] cmd, string testName)
        {
            var result = new FuzzResult { TestName = testName };
            try
            {
                var response = await Task.Run(() =>
                    _deviceManager.ExecuteCommand(cmd, FuzzTimeoutMs));

                result.GotResponse = true;
                if (response.Success)
                {
                    result.ResponseSummary = "Positive (unexpected for invalid cmd)";
                    result.IsPositiveResponse = true;
                }
                else
                {
                    result.ResponseSummary = $"Negative: error {response.ErrorMessage}";
                    result.IsNegativeResponse = true;
                    result.ErrorCode = response.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                result.ResponseSummary = $"Exception: {ex.Message}";
                result.CausedException = true;
            }
            return result;
        }

        private static string ParseResponseType(byte[] response)
        {
            if (response == null || response.Length == 0) return "Empty";
            switch ((char)response[0])
            {
                case 'P': return $"Positive response ({response.Length} bytes)";
                case 'N':
                    if (response.Length >= 5)
                        return $"Negative: err={(char)response[3]}{(char)response[4]}";
                    return "Negative response";
                default: return $"Unknown first byte: 0x{response[0]:X2} ({response.Length} bytes)";
            }
        }

        #endregion
    }

    #region ── Result Model ──

    public class FuzzResult
    {
        public string TestName { get; set; }
        public bool GotResponse { get; set; }
        public byte[] ResponseData { get; set; }
        public string ResponseSummary { get; set; }
        public bool IsPositiveResponse { get; set; }
        public bool IsNegativeResponse { get; set; }
        public bool CausedException { get; set; }
        public string ErrorCode { get; set; }

        /// <summary>PASS = got proper error response. FAIL = unexpected behavior.</summary>
        public string Verdict
        {
            get
            {
                if (CausedException) return "CRASH";
                if (IsNegativeResponse) return "PASS";
                if (!GotResponse) return "WARN";
                if (IsPositiveResponse) return "FAIL";
                return "UNKNOWN";
            }
        }
    }

    #endregion
}