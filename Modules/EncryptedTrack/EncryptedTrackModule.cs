#if MODULE_ENCTRACK
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.EncryptedTrack
{
    /// <summary>
    /// Encrypted Track — ASL-NP-37625-01 §8.17.9, §11.
    /// Buttons: Magnetic Data Notification (Cn5) → DUKPT decrypt track → Verify ISO9564 fmt-0 PIN Block.
    /// </summary>
    public class EncryptedTrackModule : ITestModule
    {
        public string ModuleId => "EncTrack";
        public string TabHeader => "Encrypted Track (§11)";
        public string SpecReference => "ASL-NP-37625-01 §8.17.9 §11";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private TextBox _bdkInput, _panInput, _pinBlockInput, _pinKsnInput, _out;
        private ComboBox _hostKeyTypeCombo;
        private Button _btnMagNotification, _btnDukptDecrypt, _btnVerifyPinBlock;

        private EncryptedTrackService _service;
        private EncryptedTrackResult _lastResult;
        private DecryptedTrackData _lastDecrypted;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "Encrypted Track Data", SpecReference));

            p.Children.Add(ModuleUi.Label(
                "Prerequisites: DUKPT IPEK loaded + EMV L2 ReadRecord completed (for Cn5) or Mag swipe done (for §11)."));

            // ── Host key input ──
            p.Children.Add(ModuleUi.Label("Host key source:"));
            _hostKeyTypeCombo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 300
            };
            _hostKeyTypeCombo.Items.Add("BDK — derive IPEK and transaction key");
            _hostKeyTypeCombo.Items.Add("IPEK — derive transaction key only");
            _hostKeyTypeCombo.SelectedIndex = 0;
            p.Children.Add(_hostKeyTypeCombo);

            p.Children.Add(ModuleUi.Label(
                "BDK or IPEK (32 hex / 16 bytes):"));
            _bdkInput = ModuleUi.Input("");
            p.Children.Add(_bdkInput);

            // ── Button 1: Magnetic Data Notification (Cn5) ──
            _btnMagNotification = ModuleUi.PrimaryButton(
                "Magnetic Data Notification (Cn5)",
                (s, e) => MagDataNotificationAsync(host));
            _btnMagNotification.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnMagNotification);

            // ── Button 2: DUKPT decrypt track ──
            _btnDukptDecrypt = ModuleUi.PrimaryButton(
                "DUKPT decrypt track",
                (s, e) => DukptDecryptTrack());
            _btnDukptDecrypt.IsEnabled = false;
            p.Children.Add(_btnDukptDecrypt);

            // ── Verify PIN Block section ──
            p.Children.Add(ModuleUi.Label("── Verify ISO9564 fmt-0 PIN Block ──"));

            p.Children.Add(ModuleUi.Label(
                "PAN (auto-extracted from track, or enter manually):"));
            _panInput = ModuleUi.Input("");
            p.Children.Add(_panInput);

            p.Children.Add(ModuleUi.Label(
                "Encrypted PIN Block (16 hex / 8 bytes, from Online PIN Cp2):"));
            _pinBlockInput = ModuleUi.Input("");
            p.Children.Add(_pinBlockInput);

            p.Children.Add(ModuleUi.Label(
                "PIN Block KSN (20 hex / 10 bytes, from the same Online PIN Cp2 response):"));
            _pinKsnInput = ModuleUi.Input("");
            p.Children.Add(_pinKsnInput);

            // ── Button 3: Verify ISO9564 fmt-0 PIN Block ──
            _btnVerifyPinBlock = ModuleUi.PrimaryButton(
                "Verify ISO9564 fmt-0 PIN Block",
                (s, e) => VerifyPinBlock());
            _btnVerifyPinBlock.IsEnabled = false;
            p.Children.Add(_btnVerifyPinBlock);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ══════════════════════════════════════════════════════════
        // Button 1: Magnetic Data Notification (Cn5)
        // ══════════════════════════════════════════════════════════

        private async void MagDataNotificationAsync(IModuleHost host)
        {
            _btnMagNotification.IsEnabled = false;
            host.SetBusy("Cn5 — Magnetic Data Notification");
            try
            {
                EnsureService(host);

                var result = await _service.GetMagDataNotificationAsync();
                _lastResult = result;

                if (result.DeviceResult.Success)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("Magnetic Data Notification (Cn5) OK:");
                    sb.AppendLine("══════════════════════════════");

                    if (result.Ksn != null)
                        sb.AppendLine($"  KSN (10 bytes): {Aes128Crypto.BytesToHexString(result.Ksn)}");

                    if (result.EncryptedData != null && result.EncryptedData.Length > 0)
                    {
                        sb.AppendLine($"  Encrypted data ({result.EncryptedData.Length} bytes):");
                        sb.AppendLine($"    {Aes128Crypto.BytesToHexString(result.EncryptedData)}");
                    }
                    else
                    {
                        sb.AppendLine("  Encrypted data: NONE (no mag data read)");
                    }

                    if (result.ServiceCode != null)
                        sb.AppendLine($"  Service Code: {Encoding.ASCII.GetString(result.ServiceCode)}");

                    sb.AppendLine($"  Read Status: 0x{result.ReadStatus:X2}");
                    sb.AppendLine("══════════════════════════════");
                    sb.AppendLine();

                    if (result.Success)
                    {
                        sb.AppendLine("→ Enter the matching BDK or IPEK above and click 'DUKPT decrypt track'.");
                        _btnDukptDecrypt.IsEnabled = true;
                    }
                    else
                    {
                        sb.AppendLine("No encrypted data to decrypt.");
                        _btnDukptDecrypt.IsEnabled = false;
                    }

                    _out.Text = sb.ToString();
                }
                else
                {
                    _out.Text = $"Cn5 FAILED: {result.DeviceResult.ErrorMessage}";
                    _btnDukptDecrypt.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cn5 Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnMagNotification.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 2: DUKPT decrypt track
        // ══════════════════════════════════════════════════════════

        private void DukptDecryptTrack()
        {
            if (_lastResult == null || !_lastResult.Success)
            {
                _out.Text = "No encrypted track data. Click 'Magnetic Data Notification (Cn5)' first.";
                return;
            }

            string hostKeyHex = _bdkInput.Text?.Trim().Replace(" ", "");
            bool keyIsIpek = _hostKeyTypeCombo.SelectedIndex == 1;
            string keyName = keyIsIpek ? "IPEK" : "BDK";
            if (string.IsNullOrEmpty(hostKeyHex) || !Aes128Crypto.IsValidHexString(hostKeyHex, 16))
            {
                _out.Text = $"{keyName} required (32 hex characters / 16 bytes).";
                return;
            }

            try
            {
                byte[] hostKey = Aes128Crypto.HexStringToBytes(hostKeyHex);

                var decrypted = EncryptedTrackService.DecryptTrackData(
                    _lastResult.EncryptedData,
                    _lastResult.Ksn,
                    hostKey,
                    keyIsIpek);

                _lastDecrypted = decrypted;

                var sb = new StringBuilder();
                sb.AppendLine("DUKPT decrypt track:");
                sb.AppendLine("══════════════════════════════");
                sb.AppendLine($"  KSN: {Aes128Crypto.BytesToHexString(_lastResult.Ksn)}");
                sb.AppendLine($"  {keyName}: {hostKeyHex}");
                sb.AppendLine($"  Variant: 0000000000FF00000000000000FF0000");
                sb.AppendLine("  Algorithm: ANSI X9.24-1 TDES DUKPT / TDES-CBC");
                sb.AppendLine("══════════════════════════════");

                if (decrypted.Success)
                {
                    sb.AppendLine("✓ Decryption OK");
                    sb.AppendLine();

                    if (!string.IsNullOrEmpty(decrypted.Track1))
                        sb.AppendLine($"  Track 1: {decrypted.Track1}");
                    if (!string.IsNullOrEmpty(decrypted.Track2))
                        sb.AppendLine($"  Track 2: {decrypted.Track2}");
                    if (!string.IsNullOrEmpty(decrypted.Track3))
                        sb.AppendLine($"  Track 3: {decrypted.Track3}");

                    if (!string.IsNullOrEmpty(decrypted.ExtractedPan))
                    {
                        sb.AppendLine();
                        sb.AppendLine($"  Extracted PAN: {decrypted.ExtractedPan}");
                        _panInput.Text = decrypted.ExtractedPan;
                    }

                    if (string.IsNullOrEmpty(decrypted.Track1) &&
                        string.IsNullOrEmpty(decrypted.Track2) &&
                        string.IsNullOrEmpty(decrypted.Track3))
                    {
                        sb.AppendLine($"  Raw ASCII: {decrypted.TrackDataAscii}");
                        sb.AppendLine($"  Raw HEX: {Aes128Crypto.BytesToHexString(decrypted.RawData)}");
                    }

                    _btnVerifyPinBlock.IsEnabled = true;
                }
                else
                {
                    sb.AppendLine($"✗ Decryption FAILED: {decrypted.Error}");
                    _btnVerifyPinBlock.IsEnabled = false;
                }

                _out.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                _out.Text = $"Decrypt exception: {ex.Message}";
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 3: Verify ISO9564 fmt-0 PIN Block
        // ══════════════════════════════════════════════════════════

        private void VerifyPinBlock()
        {
            string pan = _panInput.Text?.Trim().Replace(" ", "");
            string hostKeyHex = _bdkInput.Text?.Trim().Replace(" ", "");
            bool keyIsIpek = _hostKeyTypeCombo.SelectedIndex == 1;
            string keyName = keyIsIpek ? "IPEK" : "BDK";
            string pinBlockHex = _pinBlockInput.Text?.Trim().Replace(" ", "");
            string pinKsnHex = _pinKsnInput.Text?.Trim().Replace(" ", "");

            if (string.IsNullOrEmpty(pan) || pan.Length < 13)
            {
                _out.Text = "PAN required (at least 13 digits).\n"
                    + "PAN is auto-extracted from track decrypt, or enter manually.";
                return;
            }
            if (string.IsNullOrEmpty(hostKeyHex) || !Aes128Crypto.IsValidHexString(hostKeyHex, 16))
            {
                _out.Text = $"{keyName} required (32 hex characters / 16 bytes).";
                return;
            }
            if (string.IsNullOrEmpty(pinBlockHex) || !Aes128Crypto.IsValidHexString(pinBlockHex, 8))
            {
                _out.Text = "Encrypted PIN Block required (16 hex characters / 8 bytes).\n"
                    + "Get this from Online PIN tab → 'Get PIN Block DUKPT (Cp2)'.";
                return;
            }
            if (string.IsNullOrEmpty(pinKsnHex) || !Aes128Crypto.IsValidHexString(pinKsnHex, 10))
            {
                _out.Text = "PIN Block KSN required (20 hex characters / 10 bytes).\n"
                    + "Use the KSN returned with the same Online PIN Cp2 block.";
                return;
            }

            try
            {
                byte[] hostKey = Aes128Crypto.HexStringToBytes(hostKeyHex);
                byte[] pinBlock = Aes128Crypto.HexStringToBytes(pinBlockHex);
                byte[] ksn = Aes128Crypto.HexStringToBytes(pinKsnHex);

                string verifyResult = EncryptedTrackService.VerifyPinBlockFromTrack(
                    pinBlock, ksn, hostKey, pan, keyIsIpek);

                var sb = new StringBuilder();
                sb.AppendLine("Verify ISO9564 fmt-0 PIN Block:");
                sb.AppendLine("══════════════════════════════");
                sb.AppendLine($"  KSN: {Aes128Crypto.BytesToHexString(ksn)}");
                sb.AppendLine($"  Encrypted PIN Block: {pinBlockHex}");
                sb.AppendLine($"  PAN: {pan}");
                sb.AppendLine($"  {keyName}: {hostKeyHex}");
                sb.AppendLine("══════════════════════════════");
                sb.AppendLine();
                sb.AppendLine("PIN Block Format: ISO 9564 Format 0");
                sb.AppendLine("  C=0x0, N=PIN length, P=PIN digits, F=Fill(0xF)");
                sb.AppendLine("  XORed with PAN block: 0000 + rightmost 12 PAN digits");
                sb.AppendLine("══════════════════════════════");
                sb.AppendLine();
                sb.AppendLine(verifyResult);

                _out.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                _out.Text = $"Verify exception: {ex.Message}";
            }
        }

        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnMagNotification != null) _btnMagNotification.IsEnabled = isConnected;
            if (!isConnected)
            {
                if (_btnDukptDecrypt != null) _btnDukptDecrypt.IsEnabled = false;
                if (_btnVerifyPinBlock != null) _btnVerifyPinBlock.IsEnabled = false;
                _service = null;
                _lastResult = null;
                _lastDecrypted = null;
            }
        }

        private void EnsureService(IModuleHost host)
        {
            if (_service == null)
                _service = new EncryptedTrackService(host.Device);
        }
    }
}
#endif