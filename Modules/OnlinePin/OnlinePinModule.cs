#if MODULE_ONLINEPIN
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.OnlinePin
{
    /// <summary>
    /// Online PIN (DUKPT) — ASL-NP-37625-01 §8.18.
    /// Buttons: Enter PIN (Cp0) → Get PIN Block DUKPT (Cp2) → Host DUKPT verify.
    /// </summary>
    public class OnlinePinModule : ITestModule
    {
        public string ModuleId => "OnlinePin";
        public string TabHeader => "Online PIN (§8.18)";
        public string SpecReference => "ASL-NP-37625-01 §8.18 (online)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private ComboBox _modeCombo, _digitsCombo, _hostKeyTypeCombo;
        private TextBox _panInput, _bdkInput, _out;
        private Button _btnCapturePan, _btnEnterPin, _btnGetPinBlockDukpt, _btnHostDukptVerify, _btnCancel;

        private OnlinePinService _service;
        private OnlinePinBlockResult _lastPinBlock;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "Online PIN Block (DUKPT)", SpecReference));

            p.Children.Add(ModuleUi.Label(
                "Prerequisites: DUKPT IPEK must be loaded."));

            // ── Mode selection ──
            p.Children.Add(ModuleUi.Label("Keypad mode:"));
            _modeCombo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 300
            };
            _modeCombo.Items.Add("0x00 — Normal keypad layout");
            _modeCombo.Items.Add("0x01 — Random keypad layout");
            _modeCombo.SelectedIndex = 0;
            p.Children.Add(_modeCombo);

            // ── PIN digits ──
            p.Children.Add(ModuleUi.Label("PIN digits (4-12):"));
            _digitsCombo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 200
            };
            for (int i = 4; i <= 12; i++)
                _digitsCombo.Items.Add($"{i} digits");
            _digitsCombo.SelectedIndex = 0;
            p.Children.Add(_digitsCombo);

            _btnCapturePan = ModuleUi.PrimaryButton(
                "Capture PAN — Swipe Card (C90/C22)",
                (s, e) => CapturePanAsync(host));
            _btnCapturePan.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnCapturePan);

            // ── Button 1: Enter PIN (Cp0) ──
            _btnEnterPin = ModuleUi.PrimaryButton(
                "Enter PIN (Cp0)",
                (s, e) => EnterPinAsync(host));
            _btnEnterPin.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnEnterPin);

            // ── Button 2: Get PIN Block DUKPT (Cp2) ──
            _btnGetPinBlockDukpt = ModuleUi.PrimaryButton(
                "Get PIN Block DUKPT (Cp2)",
                (s, e) => GetPinBlockDukptAsync(host));
            _btnGetPinBlockDukpt.IsEnabled = false;
            p.Children.Add(_btnGetPinBlockDukpt);

            // ── Cancel button ──
            _btnCancel = ModuleUi.PrimaryButton(
                "Cancel PIN Operation (Cp3)",
                (s, e) => CancelPinAsync(host));
            _btnCancel.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnCancel);

            // ── Host verify section ──
            p.Children.Add(ModuleUi.Label("── Host DUKPT Verify ──"));

            p.Children.Add(ModuleUi.Label("PAN (card number, for PIN block XOR):"));
            _panInput = ModuleUi.Input("4111111111111111");
            p.Children.Add(_panInput);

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

            p.Children.Add(ModuleUi.Label("BDK or IPEK (32 hex / 16 bytes):"));
            _bdkInput = ModuleUi.Input("");
            p.Children.Add(_bdkInput);

            // ── Button 3: Host DUKPT verify ──
            _btnHostDukptVerify = ModuleUi.PrimaryButton(
                "Host DUKPT verify",
                (s, e) => HostDukptVerify());
            _btnHostDukptVerify.IsEnabled = false;
            p.Children.Add(_btnHostDukptVerify);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        private async void CapturePanAsync(IModuleHost host)
        {
            _btnCapturePan.IsEnabled = false;
            host.SetBusy("Capture PAN — swipe card");
            try
            {
                var result = await host.Device.CapturePanAsync();
                _out.Text = result.Success
                    ? "PAN capture OK — magnetic data is buffered on the device.\n"
                        + "Proceed to Enter PIN and retrieve Cp2 within the 99-second hold window."
                    : $"PAN capture FAILED: {result.ErrorMessage}";
            }
            catch (Exception ex)
            {
                _out.Text = $"PAN capture exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnCapturePan.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 1: Enter PIN (Cp0)
        // ══════════════════════════════════════════════════════════

        private async void EnterPinAsync(IModuleHost host)
        {
            _btnEnterPin.IsEnabled = false;
            host.SetBusy("Cp0 — Enter PIN");
            try
            {
                EnsureService(host);

                bool randomKeypad = (_modeCombo.SelectedIndex == 1);
                byte digits = (byte)(4 + _digitsCombo.SelectedIndex);

                var result = await _service.EnterPinAsync(randomKeypad, digits);

                if (result.Success)
                {
                    _out.Text = $"Enter PIN (Cp0) OK — PIN entry started on device.\n"
                        + $"  Mode: {(randomKeypad ? "Random keypad" : "Normal keypad")}\n"
                        + $"  Digits: {digits}\n\n"
                        + "Waiting for user to enter PIN on device...\n"
                        + "  Press Enter on device when done, then click 'Get PIN Block DUKPT'.\n"
                        + "  Or click 'Cancel PIN Operation' to abort.";

                    // Poll key codes in background
                    PollKeysBackground(host);
                }
                else
                {
                    _out.Text = $"Enter PIN (Cp0) FAILED: {result.ErrorMessage}\n\n"
                        + "Possible causes:\n"
                        + "  • Another function is running (QR, Amount, NFC)\n"
                        + "  • Device not ready";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cp0 Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnEnterPin.IsEnabled = host.Device.IsConnected;
            }
        }

        private async void PollKeysBackground(IModuleHost host)
        {
            EnsureService(host);

            int digitCount = 0;
            var sb = new StringBuilder();
            sb.AppendLine("PIN entry in progress...");

            var lastKey = await _service.PollKeysUntilDoneAsync((keyResult) =>
            {
                if (!keyResult.DeviceResult.Success)
                {
                    sb.AppendLine("  (Timeout or error)");
                    return;
                }

                if (keyResult.IsDigit)
                {
                    digitCount++;
                    sb.AppendLine($"  Key: * (digit {digitCount})");
                }
                else if (keyResult.IsBackspace)
                {
                    digitCount = Math.Max(0, digitCount - 1);
                    sb.AppendLine($"  Key: Backspace (digits now: {digitCount})");
                }
                else if (keyResult.IsEnter)
                {
                    sb.AppendLine($"  Key: ENTER ({digitCount} digits entered)");
                }
                else if (keyResult.IsCancel)
                {
                    sb.AppendLine("  Key: CANCEL");
                }
                else if (!keyResult.IsTimeout)
                {
                    sb.AppendLine($"  Key: {OnlinePinService.GetKeyDescription(keyResult.KeyCode)}");
                }

                // Update UI
                _out.Dispatcher.Invoke(() => _out.Text = sb.ToString());
            });

            // Enable next step based on result
            _out.Dispatcher.Invoke(() =>
            {
                if (lastKey != null && lastKey.IsEnter)
                {
                    sb.AppendLine("\n→ PIN entered. Click 'Get PIN Block DUKPT (Cp2)' within 1 minute.");
                    _out.Text = sb.ToString();
                    _btnGetPinBlockDukpt.IsEnabled = true;
                }
                else if (lastKey != null && lastKey.IsCancel)
                {
                    sb.AppendLine("\n✗ PIN entry cancelled by user.");
                    _out.Text = sb.ToString();
                    _btnGetPinBlockDukpt.IsEnabled = false;
                }
                else
                {
                    sb.AppendLine("\n✗ PIN entry ended (timeout or error).");
                    _out.Text = sb.ToString();
                    _btnGetPinBlockDukpt.IsEnabled = false;
                }
            });
        }

        // ══════════════════════════════════════════════════════════
        // Button 2: Get PIN Block DUKPT (Cp2)
        // ══════════════════════════════════════════════════════════

        private async void GetPinBlockDukptAsync(IModuleHost host)
        {
            _btnGetPinBlockDukpt.IsEnabled = false;
            host.SetBusy("Cp2 — Get PIN Block DUKPT");
            try
            {
                EnsureService(host);

                var result = await _service.GetPinBlockDukptAsync();

                if (result.Success)
                {
                    _lastPinBlock = result;
                    _btnHostDukptVerify.IsEnabled = true;

                    _out.Text = "Get PIN Block DUKPT (Cp2) OK:\n"
                        + "══════════════════════════════\n"
                        + $"  KSN (10 bytes): {Aes128Crypto.BytesToHexString(result.Ksn)}\n"
                        + $"  Encrypted PIN Block (8 bytes): {Aes128Crypto.BytesToHexString(result.EncryptedPinBlock)}\n"
                        + $"  MAC (8 bytes): {Aes128Crypto.BytesToHexString(result.Mac)}\n"
                        + "══════════════════════════════\n\n"
                        + "PIN Block Format: ISO 9564 Format 0\n"
                        + "Encryption: DUKPT\n\n"
                        + "→ Enter the matching host BDK or IPEK + PAN below and click 'Host DUKPT verify'.";
                }
                else
                {
                    _out.Text = $"Get PIN Block DUKPT (Cp2) FAILED: {result.DeviceResult.ErrorMessage}\n\n"
                        + "Error codes:\n"
                        + "  02 = No PIN data (PIN entry not completed)\n"
                        + "  04 = No PAN data\n\n"
                        + "Note: Must execute within 1 minute after Enter key pressed.";
                    _lastPinBlock = null;
                    _btnHostDukptVerify.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cp2 Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Cancel PIN Operation (Cp3)
        // ══════════════════════════════════════════════════════════

        private async void CancelPinAsync(IModuleHost host)
        {
            host.SetBusy("Cp3 — Cancel PIN");
            try
            {
                EnsureService(host);
                var result = await _service.CancelPinAsync();

                _out.Text = result.Success
                    ? "Cancel PIN Operation (Cp3) OK — PIN entry terminated, PIN data deleted."
                    : $"Cancel PIN Operation (Cp3) FAILED: {result.ErrorMessage}";

                _btnGetPinBlockDukpt.IsEnabled = false;
            }
            catch (Exception ex)
            {
                _out.Text = $"Cp3 Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 3: Host DUKPT verify
        // ══════════════════════════════════════════════════════════

        private void HostDukptVerify()
        {
            if (_lastPinBlock == null || !_lastPinBlock.Success)
            {
                _out.Text = "No PIN block data. Click 'Get PIN Block DUKPT (Cp2)' first.";
                return;
            }

            string pan = _panInput.Text?.Trim().Replace(" ", "");
            string hostKeyHex = _bdkInput.Text?.Trim().Replace(" ", "");
            bool keyIsIpek = _hostKeyTypeCombo.SelectedIndex == 1;
            string keyName = keyIsIpek ? "IPEK" : "BDK";

            if (string.IsNullOrEmpty(pan) || pan.Length < 13)
            {
                _out.Text = "PAN required (at least 13 digits).";
                return;
            }
            if (string.IsNullOrEmpty(hostKeyHex) || !Aes128Crypto.IsValidHexString(hostKeyHex, 16))
            {
                _out.Text = $"{keyName} required (32 hex characters / 16 bytes).";
                return;
            }

            try
            {
                byte[] hostKey = Aes128Crypto.HexStringToBytes(hostKeyHex);

                string verifyResult = OnlinePinService.VerifyPinBlock(
                    _lastPinBlock.EncryptedPinBlock,
                    _lastPinBlock.Ksn,
                    hostKey,
                    pan,
                    keyIsIpek);

                _out.Text = "Host DUKPT verify:\n"
                    + "══════════════════════════════\n"
                    + $"  KSN: {Aes128Crypto.BytesToHexString(_lastPinBlock.Ksn)}\n"
                    + $"  Encrypted PIN Block: {Aes128Crypto.BytesToHexString(_lastPinBlock.EncryptedPinBlock)}\n"
                    + $"  MAC: {Aes128Crypto.BytesToHexString(_lastPinBlock.Mac)}\n"
                    + $"  PAN: {pan}\n"
                    + $"  {keyName}: {hostKeyHex}\n"
                    + "══════════════════════════════\n"
                    + $"  {verifyResult}\n"
                    + "══════════════════════════════";
            }
            catch (Exception ex)
            {
                _out.Text = $"Host DUKPT verify exception: {ex.Message}";
            }
        }

        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnCapturePan != null) _btnCapturePan.IsEnabled = isConnected;
            if (_btnEnterPin != null) _btnEnterPin.IsEnabled = isConnected;
            if (_btnCancel != null) _btnCancel.IsEnabled = isConnected;
            if (!isConnected)
            {
                if (_btnGetPinBlockDukpt != null) _btnGetPinBlockDukpt.IsEnabled = false;
                if (_btnHostDukptVerify != null) _btnHostDukptVerify.IsEnabled = false;
                _service = null;
                _lastPinBlock = null;
            }
        }

        private void EnsureService(IModuleHost host)
        {
            if (_service == null)
                _service = new OnlinePinService(host.Device);
        }
    }
}
#endif