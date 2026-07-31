#if MODULE_EMVTAG
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.EmvTagEncrypt
{
    /// <summary>
    /// EMV TAG Encryption — ASL-NP-37625-03 §6.7 + §8.2.
    /// Buttons match test tool stub: Load Kwi → Encrypt EMV TAG → Verify host-side.
    /// </summary>
    public class EmvTagEncryptModule : ITestModule
    {
        public string ModuleId => "EmvTag";
        public string TabHeader => "EMV TAG Encrypt (§8.2)";
        public string SpecReference => "ASL-NP-37625-03 §6.7 §8.2";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private TextBox _kwiInput, _keInput, _tagCustomInput, _out;
        private ComboBox _tagCombo;
        private Button _btnLoadKwi, _btnEncryptEmvTag, _btnVerifyHostSide;

        private EmvTagEncryptService _service;
        private byte[] _lastEncryptedData;
        private ushort _lastTag;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "EMV TAG Encryption", SpecReference));

            p.Children.Add(ModuleUi.Label(
                "Prerequisites: Device Auth (gets Ke) + EMV L2 ReadRecord (CnB) must succeed."));

            // ── Ke input (needed to build TR-31 key block for Kwi loading) ──
            p.Children.Add(ModuleUi.Label(
                "Ke (32 hex / 16 bytes — session key from Device Auth):"));
            _keInput = ModuleUi.Input("");
            p.Children.Add(_keInput);

            // ── Kwi input ──
            p.Children.Add(ModuleUi.Label(
                "Kwi (32 hex / 16 bytes — ICC encryption key):"));
            _kwiInput = ModuleUi.Input("");
            p.Children.Add(_kwiInput);

            // ── Button 1: Load Kwi ──
            _btnLoadKwi = ModuleUi.PrimaryButton(
                "Load Kwi",
                (s, e) => LoadKwiAsync(host));
            _btnLoadKwi.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnLoadKwi);

            // ── Tag selection ──
            p.Children.Add(ModuleUi.Label("Select EMV Tag:"));
            _tagCombo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 450
            };
            _tagCombo.Items.Add("9F26 — Application Cryptogram (8 bytes)");
            _tagCombo.Items.Add("9F27 — Cryptogram Information Data (1 byte)");
            _tagCombo.Items.Add("9F10 — Issuer Application Data (0-32 bytes)");
            _tagCombo.Items.Add("9F36 — ATC (2 bytes)");
            _tagCombo.Items.Add("0057 — Track2 Equivalent Data (1-37 bytes)");
            _tagCombo.Items.Add("005A — Application PAN (up to 10 bytes)");
            _tagCombo.Items.Add("5F24 — Application Expiration Date (3 bytes)");
            _tagCombo.Items.Add("5F34 — PAN Sequence Number (1 byte)");
            _tagCombo.Items.Add("0082 — AIP (2 bytes)");
            _tagCombo.Items.Add("0084 — DF Name (5-16 bytes)");
            _tagCombo.Items.Add("0095 — TVR (5 bytes)");
            _tagCombo.Items.Add("9F34 — CVM Results (3 bytes)");
            _tagCombo.Items.Add("CUSTOM — Enter tag hex below");
            _tagCombo.SelectedIndex = 0;
            p.Children.Add(_tagCombo);

            p.Children.Add(ModuleUi.Label(
                "Custom Tag (4 hex chars, only if CUSTOM selected):"));
            _tagCustomInput = ModuleUi.Input("");
            p.Children.Add(_tagCustomInput);

            // ── Button 2: Encrypt EMV TAG ──
            _btnEncryptEmvTag = ModuleUi.PrimaryButton(
                "Encrypt EMV TAG",
                (s, e) => EncryptEmvTagAsync(host));
            _btnEncryptEmvTag.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnEncryptEmvTag);

            // ── Button 3: Verify host-side ──
            _btnVerifyHostSide = ModuleUi.PrimaryButton(
                "Verify host-side",
                (s, e) => VerifyHostSide());
            _btnVerifyHostSide.IsEnabled = false;
            p.Children.Add(_btnVerifyHostSide);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ══════════════════════════════════════════════════════════
        // Button 1: Load Kwi (§6.7 — C 47H 5DH + TR-31 key block)
        // ══════════════════════════════════════════════════════════

        private async void LoadKwiAsync(IModuleHost host)
        {
            string kwiHex = _kwiInput.Text?.Trim().Replace(" ", "");
            string keHex = _keInput.Text?.Trim().Replace(" ", "");

            if (string.IsNullOrEmpty(kwiHex) || !Aes128Crypto.IsValidHexString(kwiHex, 16))
            {
                _out.Text = "Kwi is required (32 hex characters / 16 bytes).";
                return;
            }
            if (string.IsNullOrEmpty(keHex) || !Aes128Crypto.IsValidHexString(keHex, 16))
            {
                _out.Text = "Ke is required (32 hex characters / 16 bytes).\n"
                    + "Get Ke from Device Auth tab.";
                return;
            }

            _btnLoadKwi.IsEnabled = false;
            host.SetBusy("Load Kwi (§6.7)");
            try
            {
                EnsureService(host);

                byte[] kwi = Aes128Crypto.HexStringToBytes(kwiHex);
                byte[] ke = Aes128Crypto.HexStringToBytes(keHex);

                // Build TR-31 key block (144 ASCII chars)
                string tr31Block = EmvTagEncryptService.BuildTr31KeyBlock(kwi, ke);

                host.Log("INFO",
                    $"TR-31 key block built (144 chars): {tr31Block.Substring(0, 16)}...");

                var result = await _service.LoadKwiAsync(tr31Block);

                if (result.Success)
                {
                    _out.Text = "Load Kwi OK — ICC key loaded successfully.\n"
                        + "  Ke is now cleared on the device.\n"
                        + "  (Cannot load Kwi again without re-authenticating.)\n\n"
                        + "→ Ready to use 'Encrypt EMV TAG' button.";
                }
                else
                {
                    _out.Text = $"Load Kwi FAILED: {result.ErrorMessage}\n\n"
                        + "Error codes:\n"
                        + "  02 = Ke not injected (run Device Auth first)\n"
                        + "  Other = TR-31 key block MAC verification failed";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Load Kwi Exception: {ex.Message}";
                host.Log("ERROR", $"Load Kwi exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
                _btnLoadKwi.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 2: Encrypt EMV TAG (§8.2 — C 6EH 52H + Tag(2))
        // ══════════════════════════════════════════════════════════

        private async void EncryptEmvTagAsync(IModuleHost host)
        {
            ushort tag = GetSelectedTag();
            if (tag == 0)
            {
                _out.Text = "Select a valid tag or enter a custom tag (4 hex chars).";
                return;
            }

            _btnEncryptEmvTag.IsEnabled = false;
            host.SetBusy($"Encrypt EMV TAG ({tag:X4})");
            try
            {
                EnsureService(host);

                var result = await _service.GetEncryptedTagAsync(tag);

                if (result.Success)
                {
                    if (result.TagNotFound)
                    {
                        _out.Text = $"Tag {result.TagHex} not found on card.\n"
                            + "(Positive response with no data = tag does not exist in transaction.)";
                        _lastEncryptedData = null;
                        _btnVerifyHostSide.IsEnabled = false;
                    }
                    else
                    {
                        _lastEncryptedData = result.EncryptedData;
                        _lastTag = tag;
                        _btnVerifyHostSide.IsEnabled = true;

                        _out.Text = $"Encrypt EMV TAG OK — Tag {result.TagHex}:\n"
                            + $"  Encrypted size: {result.EncryptedData.Length} bytes\n"
                            + $"  Data: {Aes128Crypto.BytesToHexString(result.EncryptedData)}\n\n"
                            + "Encrypted with AES-CBC (Kwi, IV=0x00×16, random padding).\n"
                            + "Click 'Verify host-side' to decrypt and check.";
                    }
                }
                else
                {
                    _out.Text = $"Encrypt EMV TAG FAILED for Tag {tag:X4}: "
                        + $"{result.DeviceResult.ErrorMessage}\n\n"
                        + "Error codes:\n"
                        + "  02 = Kwi not loaded (click 'Load Kwi' first)\n"
                        + "  Other = ReadRecord (CnB) not executed yet";
                    _lastEncryptedData = null;
                    _btnVerifyHostSide.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnEncryptEmvTag.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 3: Verify host-side (decrypt with Kwi and show plaintext)
        // ══════════════════════════════════════════════════════════

        private void VerifyHostSide()
        {
            if (_lastEncryptedData == null || _lastEncryptedData.Length == 0)
            {
                _out.Text = "No encrypted data to verify. Click 'Encrypt EMV TAG' first.";
                return;
            }

            string kwiHex = _kwiInput.Text?.Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(kwiHex) || !Aes128Crypto.IsValidHexString(kwiHex, 16))
            {
                _out.Text = "Kwi is required (32 hex characters) for host-side decryption.";
                return;
            }

            try
            {
                byte[] kwi = Aes128Crypto.HexStringToBytes(kwiHex);
                byte[] value = EmvTagEncryptService.DecryptTagValue(_lastEncryptedData, kwi);

                if (value != null)
                {
                    _out.Text = $"Verify host-side OK — Tag {_lastTag:X4} decrypted:\n"
                        + $"  Value length: {value.Length} bytes\n"
                        + $"  HEX: {Aes128Crypto.BytesToHexString(value)}\n"
                        + $"  ASCII: {TryAscii(value)}\n\n"
                        + "Decryption method: AES-128-CBC, IV=0x00×16\n"
                        + $"Plaintext format: Length(2) + Value({value.Length}) + RandomPadding\n\n"
                        + "✓ Verification PASSED — host can decrypt what device encrypted.";
                }
                else
                {
                    _out.Text = $"Verify host-side FAILED — Tag {_lastTag:X4}.\n\n"
                        + "Possible causes:\n"
                        + "  • Wrong Kwi (must match what was loaded on device)\n"
                        + "  • Corrupted encrypted data\n"
                        + "  • Length field in plaintext is invalid\n\n"
                        + "✗ Verification FAILED.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Verify exception: {ex.Message}";
            }
        }

        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnLoadKwi != null) _btnLoadKwi.IsEnabled = isConnected;
            if (_btnEncryptEmvTag != null) _btnEncryptEmvTag.IsEnabled = isConnected;
            if (!isConnected)
            {
                _service = null;
                _lastEncryptedData = null;
                if (_btnVerifyHostSide != null) _btnVerifyHostSide.IsEnabled = false;
            }
        }

        // ── Helpers ──

        private void EnsureService(IModuleHost host)
        {
            if (_service == null)
                _service = new EmvTagEncryptService(host.Device);
        }

        private ushort GetSelectedTag()
        {
            int idx = _tagCombo.SelectedIndex;
            switch (idx)
            {
                case 0: return 0x9F26;
                case 1: return 0x9F27;
                case 2: return 0x9F10;
                case 3: return 0x9F36;
                case 4: return 0x0057;
                case 5: return 0x005A;
                case 6: return 0x5F24;
                case 7: return 0x5F34;
                case 8: return 0x0082;
                case 9: return 0x0084;
                case 10: return 0x0095;
                case 11: return 0x9F34;
                case 12: // CUSTOM
                    string hex = _tagCustomInput.Text?.Trim().Replace(" ", "");
                    if (!string.IsNullOrEmpty(hex) && hex.Length == 4)
                    {
                        try { return Convert.ToUInt16(hex, 16); }
                        catch { return 0; }
                    }
                    return 0;
                default: return 0x9F26;
            }
        }

        private static string TryAscii(byte[] data)
        {
            if (data == null) return "";
            bool printable = true;
            foreach (byte b in data)
            {
                if (b < 0x20 || b > 0x7E) { printable = false; break; }
            }
            return printable
                ? Encoding.ASCII.GetString(data)
                : "(non-printable binary data)";
        }
    }
}
#endif