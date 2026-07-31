#if MODULE_EMVL2 


using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.EmvL2
{
    /// <summary>
    /// EMV Level 2 Contact Transaction — ASL-NP-37625-01 §8.17.
    /// Flow: CnZ → CnA → CnB → CnC → CnD → CnE → CnF.
    /// </summary>
    public class EmvL2Module : ITestModule
    {
        public string ModuleId => "EmvL2";
        public string TabHeader => "EMV L2 (§8.17)";
        public string SpecReference => "ASL-NP-37625-01 §8.17 Contact EMV Level 2";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // ── Default test values ──
        // Visa AID
        private const string DefaultAid = "A0000000031010";
        // Amount: 1.00 in BCD
        private const string DefaultAmount = "000000000100";
        private const string DefaultAmountOther = "000000000000";

        private Button _btnStoreCfg, _btnStartPayment, _btnReadRecord,
                       _btnSetConfig, _btnFirstAction, _btnSecondAction,
                       _btnGetTransInfo, _btnRunAll;
        private TextBox _aidInput, _amountInput, _out;

        private EmvL2Service _emvService;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "EMV Level 2 Contact Transaction", SpecReference));

            // ── Inputs ──
            p.Children.Add(ModuleUi.Label("AID (hex, e.g. A0000000031010 = Visa):"));
            _aidInput = ModuleUi.Input(DefaultAid);
            p.Children.Add(_aidInput);

            p.Children.Add(ModuleUi.Label("Amount (12 hex / 6 bytes BCD, e.g. 000000000100 = 1.00):"));
            _amountInput = ModuleUi.Input(DefaultAmount);
            p.Children.Add(_amountInput);

            // ── Step buttons ──
            _btnStoreCfg = ModuleUi.PrimaryButton(
                "Step 1: StoreTerminalCFG (CnZ, §8.17.1)",
                (s, e) => StoreCfgAsync(host));
            _btnStoreCfg.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnStoreCfg);

            _btnStartPayment = ModuleUi.PrimaryButton(
                "Step 2: StartPayment (CnA, §8.17.2)",
                (s, e) => StartPaymentAsync(host));
            _btnStartPayment.IsEnabled = false;
            p.Children.Add(_btnStartPayment);

            _btnReadRecord = ModuleUi.PrimaryButton(
                "Step 3: ReadRecord (CnB, §8.17.3)",
                (s, e) => ReadRecordAsync(host));
            _btnReadRecord.IsEnabled = false;
            p.Children.Add(_btnReadRecord);

            _btnSetConfig = ModuleUi.PrimaryButton(
                "Step 4: SetEMVConfig (CnC, §8.17.4)",
                (s, e) => SetConfigAsync(host));
            _btnSetConfig.IsEnabled = false;
            p.Children.Add(_btnSetConfig);

            _btnFirstAction = ModuleUi.PrimaryButton(
                "Step 5: FirstActionAnalysis (CnD, §8.17.5)",
                (s, e) => FirstActionAsync(host));
            _btnFirstAction.IsEnabled = false;
            p.Children.Add(_btnFirstAction);

            _btnSecondAction = ModuleUi.PrimaryButton(
                "Step 6: SecondActionAnalysis (CnE, §8.17.6)",
                (s, e) => SecondActionAsync(host));
            _btnSecondAction.IsEnabled = false;
            p.Children.Add(_btnSecondAction);

            _btnGetTransInfo = ModuleUi.PrimaryButton(
                "Step 7: GetTransactionInfo (CnF, §8.17.8)",
                (s, e) => GetTransInfoAsync(host));
            _btnGetTransInfo.IsEnabled = false;
            p.Children.Add(_btnGetTransInfo);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ══════════════════════════════════════════════════════════
        // Step 1: StoreTerminalCFG (CnZ)
        // ══════════════════════════════════════════════════════════

        private async void StoreCfgAsync(IModuleHost host)
        {
            _btnStoreCfg.IsEnabled = false;
            host.SetBusy("CnZ — StoreTerminalCFG");
            try
            {
                EnsureService(host);

                // Build default terminal config per §8.17.1 essential tags
                byte[] cfgTlv = EmvL2Service.BuildTerminalCfgTlv(
                    terminalCapabilities: new byte[] { 0xE0, 0xF0, 0xC8 },  // 9F33
                    terminalType: 0x22,                                       // 9F35 (attended, online+offline)
                    additionalCapabilities: new byte[] { 0xFF, 0x00, 0xF0, 0xA0, 0x01 }, // 9F40
                    terminalCountryCode: new byte[] { 0x03, 0x92 },          // 9F1A (Japan=0392)
                    accountType: 0x00,                                        // 5F57
                    transactionSeqCounter: new byte[] { 0x00, 0x01 },        // 9F41
                    transactionCurrencyCode: new byte[] { 0x03, 0x92 },      // 5F2A (JPY)
                    currencyExponent: 0x00,                                   // 5F36
                    merchantIdentifier: new byte[] {                          // 9F16 (15 bytes)
                        0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30,
                        0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x31 },
                    terminalIdentification: new byte[] {                      // 9F1C (8 bytes)
                        0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x31 }
                );

                var result = await _emvService.StoreTerminalCfgAsync(cfgTlv);

                if (result.Success)
                {
                    _out.Text = "CnZ OK — Terminal configuration stored.\n"
                        + "Terminal ready for EMV transaction.\n\n"
                        + "→ Ready for Step 2: StartPayment (CnA).";
                    _btnStartPayment.IsEnabled = true;
                }
                else
                {
                    _out.Text = $"CnZ FAILED: {result.ErrorMessage}\n\n"
                        + "Error C5 = invalid data length or missing data.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnZ Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnStoreCfg.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 2: StartPayment (CnA)
        // ══════════════════════════════════════════════════════════

        private async void StartPaymentAsync(IModuleHost host)
        {
            _btnStartPayment.IsEnabled = false;
            host.SetBusy("CnA — StartPayment");
            try
            {
                EnsureService(host);

                string aidHex = _aidInput.Text?.Trim().Replace(" ", "");
                if (string.IsNullOrEmpty(aidHex) || aidHex.Length < 10 || aidHex.Length > 32)
                {
                    _out.Text = "AID must be 5-16 bytes (10-32 hex characters).";
                    return;
                }

                byte[] aidBytes = Aes128Crypto.HexStringToBytes(aidHex);
                var aidList = new AidInfo[]
                {
                    new AidInfo
                    {
                        Priority = 0x01,
                        AdditionalCondition = 0x00, // Complete match
                        AidValue = aidBytes
                    }
                };

                var result = await _emvService.StartPaymentAsync(aidList);

                if (result.Success)
                {
                    byte[] payload = ExtractPayload(result.ResponseData, 5);
                    string payloadHex = payload != null
                        ? Aes128Crypto.BytesToHexString(payload)
                        : "(no data)";

                    _out.Text = $"CnA OK — Supported applications:\n{payloadHex}\n\n"
                        + "→ Insert IC card and proceed to Step 3: ReadRecord (CnB).";
                    _btnReadRecord.IsEnabled = true;
                }
                else
                {
                    _out.Text = $"CnA FAILED: {result.ErrorMessage}\n\n"
                        + "Kernel errors: C5=invalid data, C7=card error, E5=no app found.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnA Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 3: ReadRecord (CnB)
        // ══════════════════════════════════════════════════════════

        private async void ReadRecordAsync(IModuleHost host)
        {
            _btnReadRecord.IsEnabled = false;
            host.SetBusy("CnB — ReadRecord");
            try
            {
                EnsureService(host);

                string aidHex = _aidInput.Text?.Trim().Replace(" ", "");
                byte[] aidBytes = Aes128Crypto.HexStringToBytes(aidHex);

                // Common tags to request
                ushort[] tags = new ushort[]
                {
                    0x0057, // Track2 Equivalent
                    0x005A, // PAN
                    0x5F24, // Expiry
                    0x5F34, // PAN Sequence
                    0x0082, // AIP
                    0x0084, // DF Name
                    0x008E, // CVM List
                    0x9F07, // AUC
                    0x9F08, // App Version Card
                    0x9F36, // ATC
                };

                var result = await _emvService.ReadRecordAsync(
                    applicationVersion: 0x008C,
                    aidTag: 0x0084,
                    aidValue: aidBytes,
                    additionalCondition: 0x00,
                    tagsToRequest: tags);

                if (result.Success)
                {
                    byte[] payload = ExtractPayload(result.ResponseData, 5);
                    if (payload != null)
                    {
                        var tlvEntries = EmvL2Service.ParseTlvData(payload);
                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine("CnB OK — Application data records:");
                        sb.AppendLine($"  Total: {payload.Length} bytes");
                        sb.AppendLine();
                        foreach (var entry in tlvEntries)
                            sb.AppendLine($"  Tag {entry.TagHex}: {entry.ValueHex}");
                        sb.AppendLine();
                        sb.AppendLine("→ Ready for Step 4: SetEMVConfig (CnC).");
                        _out.Text = sb.ToString();
                    }
                    else
                    {
                        _out.Text = "CnB OK — no payload returned.";
                    }
                    _btnSetConfig.IsEnabled = true;
                }
                else
                {
                    _out.Text = $"CnB FAILED: {result.ErrorMessage}\n\n"
                        + "Kernel errors: C5=invalid data, C7=app start failed, C8=read error.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnB Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 4: SetEMVConfig (CnC)
        // ══════════════════════════════════════════════════════════

        private async void SetConfigAsync(IModuleHost host)
        {
            _btnSetConfig.IsEnabled = false;
            host.SetBusy("CnC — SetEMVConfig");
            try
            {
                EnsureService(host);

                string amtHex = _amountInput.Text?.Trim().Replace(" ", "");
                if (string.IsNullOrEmpty(amtHex) || amtHex.Length != 12)
                {
                    _out.Text = "Amount must be 12 hex characters (6 bytes BCD).";
                    return;
                }

                byte[] amount = Aes128Crypto.HexStringToBytes(amtHex);
                byte[] amountOther = Aes128Crypto.HexStringToBytes(DefaultAmountOther);

                // Build config TLV with common test values
                byte[] configTlv = EmvL2Service.BuildSetEmvConfigTlv(
                    floorLimit: new byte[] { 0x00, 0x00, 0x03, 0xE8 },  // 1000
                    defaultDdol: new byte[] { 0x9F, 0x37, 0x04 },       // Unpredictable Number
                    tacDefault: new byte[] { 0xD8, 0x40, 0x00, 0xA8, 0x00 },
                    tacDenial: new byte[] { 0x00, 0x10, 0x00, 0x00, 0x00 },
                    tacOnline: new byte[] { 0xD8, 0x40, 0x04, 0xF8, 0x00 }
                );

                var result = await _emvService.SetEmvConfigAsync(
                    amount, amountOther, configTlv);

                if (result.Success)
                {
                    _out.Text = "CnC OK — EMV config registered.\n"
                        + $"  Amount: {amtHex} (BCD)\n\n"
                        + "→ Ready for Step 5: FirstActionAnalysis (CnD).";
                    _btnFirstAction.IsEnabled = true;
                }
                else
                {
                    _out.Text = $"CnC FAILED: {result.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnC Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 5: FirstActionAnalysis (CnD)
        // ══════════════════════════════════════════════════════════

        private async void FirstActionAsync(IModuleHost host)
        {
            _btnFirstAction.IsEnabled = false;
            host.SetBusy("CnD — FirstActionAnalysis");
            try
            {
                EnsureService(host);

                // Common tags to request for all result types
                ushort[] commonTags = new ushort[]
                {
                    0x9F26, // Application Cryptogram
                    0x9F27, // Cryptogram Information Data
                    0x9F36, // ATC
                    0x9F37, // Unpredictable Number
                    0x0095, // TVR
                    0x009A, // Transaction Date
                    0x009C, // Transaction Type
                    0x9F02, // Amount Authorised
                    0x9F10, // Issuer Application Data
                    0x9F34, // CVM Results
                };

                var result = await _emvService.FirstActionAnalysisAsync(
                    arqcTags: commonTags,
                    tcTags: commonTags,
                    aacTags: commonTags);

                if (result.Success)
                {
                    byte[] payload = ExtractPayload(result.ResponseData, 5);
                    if (payload != null && payload.Length >= 1)
                    {
                        string decision = EmvL2Service.ParseTransactionResult(payload[0]);
                        _out.Text = $"CnD OK — Transaction Decision: {decision}\n"
                            + $"  Raw response: {Aes128Crypto.BytesToHexString(payload)}\n\n";

                        if (payload[0] == 0x03) // ARQC
                            _out.Text += "Result = Go Online → Step 6: SecondActionAnalysis (CnE).";
                        else if (payload[0] == 0x01) // TC
                            _out.Text += "Result = Approved Offline → Transaction complete.";
                        else
                            _out.Text += "Result = Declined → Transaction ended.";

                        _btnSecondAction.IsEnabled = (payload[0] == 0x03);
                        _btnGetTransInfo.IsEnabled = true;
                    }
                    else
                    {
                        _out.Text = "CnD OK — no payload.";
                    }
                }
                else
                {
                    _out.Text = $"CnD FAILED: {result.ErrorMessage}\n\n"
                        + "Kernel error C8 = processing error.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnD Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 6: SecondActionAnalysis (CnE)
        // ══════════════════════════════════════════════════════════

        private async void SecondActionAsync(IModuleHost host)
        {
            _btnSecondAction.IsEnabled = false;
            host.SetBusy("CnE — SecondActionAnalysis");
            try
            {
                EnsureService(host);

                // In a real flow, you'd pass the issuer auth response here.
                // For testing, send empty (or mock auth response code 0x3030 = "00" approved)
                byte[] authResponse = new byte[] { 0x30, 0x30 }; // "00" = approved

                var result = await _emvService.SecondActionAnalysisAsync(authResponse);

                if (result.Success)
                {
                    _out.Text = "CnE OK — Second action analysis completed.\n\n"
                        + "→ Step 7: GetTransactionInfo (CnF) for final data.";
                    _btnGetTransInfo.IsEnabled = true;
                }
                else
                {
                    _out.Text = $"CnE FAILED: {result.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnE Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 7: GetTransactionInfo (CnF)
        // ══════════════════════════════════════════════════════════

        private async void GetTransInfoAsync(IModuleHost host)
        {
            _btnGetTransInfo.IsEnabled = false;
            host.SetBusy("CnF — GetTransactionInfo");
            try
            {
                EnsureService(host);

                ushort[] tags = new ushort[]
                {
                    0x9F26, // Application Cryptogram
                    0x9F27, // CID
                    0x9F10, // Issuer Application Data
                    0x9F36, // ATC
                    0x0095, // TVR
                    0x9F34, // CVM Results
                };

                var result = await _emvService.GetTransactionInfoAsync(tags);

                if (result.Success)
                {
                    byte[] payload = ExtractPayload(result.ResponseData, 5);
                    if (payload != null)
                    {
                        var tlvEntries = EmvL2Service.ParseTlvData(payload);
                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine("CnF OK — Transaction Info:");
                        foreach (var entry in tlvEntries)
                            sb.AppendLine($"  Tag {entry.TagHex}: {entry.ValueHex}");
                        _out.Text = sb.ToString();
                    }
                    else
                    {
                        _out.Text = "CnF OK — no data returned.";
                    }
                }
                else
                {
                    _out.Text = $"CnF FAILED: {result.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"CnF Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnGetTransInfo.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnStoreCfg != null) _btnStoreCfg.IsEnabled = isConnected;
            if (!isConnected)
            {
                if (_btnStartPayment != null) _btnStartPayment.IsEnabled = false;
                if (_btnReadRecord != null) _btnReadRecord.IsEnabled = false;
                if (_btnSetConfig != null) _btnSetConfig.IsEnabled = false;
                if (_btnFirstAction != null) _btnFirstAction.IsEnabled = false;
                if (_btnSecondAction != null) _btnSecondAction.IsEnabled = false;
                if (_btnGetTransInfo != null) _btnGetTransInfo.IsEnabled = false;
                _emvService = null;
            }
        }

        private void EnsureService(IModuleHost host)
        {
            if (_emvService == null)
                _emvService = new EmvL2Service(host.Device);
        }

        private static byte[] ExtractPayload(byte[] response, int offset)
        {
            if (response == null || response.Length <= offset) return null;
            byte[] p = new byte[response.Length - offset];
            Buffer.BlockCopy(response, offset, p, 0, p.Length);
            return p;
        }
    }
}
#endif