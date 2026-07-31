#if MODULE_MAGIC
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.MagIc
{
    /// <summary>
    /// Magnetic-stripe read + IC Card control — ASL-NP-37625-01 §8.4, §8.7, §8.9.
    /// </summary>
    public class MagIcModule : ITestModule
    {
        public string ModuleId => "MagIc";
        public string TabHeader => "Mag / IC (§8.4/8.7/8.9)";
        public string SpecReference => "ASL-NP-37625-01 §8.4 §8.7 §8.9";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private Button _btnSwipeEnable, _btnSwipeDisable,
                       _btnReadTrack1, _btnReadTrack2, _btnReadTrack3, _btnClearMag,
                       _btnIccPowerOn, _btnIccPowerOff, _btnIccStatus,
                       _btnIccWarmReset, _btnIccSendApdu;
        private ComboBox _vccCombo;
        private TextBox _apduInput, _out;

        private MagIcService _service;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "Magnetic Stripe & IC Card Control", SpecReference));

            // ══════ MAG SECTION ══════
            p.Children.Add(ModuleUi.Label("── Magnetic Stripe (§8.4 / §8.7) ──"));

            _btnSwipeEnable = ModuleUi.PrimaryButton(
                "Enable Swipe Read (C90, §8.7)",
                (s, e) => SwipeEnableAsync(host));
            _btnSwipeEnable.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnSwipeEnable);

            _btnSwipeDisable = ModuleUi.PrimaryButton(
                "Disable Swipe Read (C9A, §8.7.2)",
                (s, e) => SwipeDisableAsync(host));
            _btnSwipeDisable.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnSwipeDisable);

            _btnReadTrack1 = ModuleUi.PrimaryButton(
                "Read Track 1 (C21, §8.4)",
                (s, e) => ReadTrackAsync(host, 1));
            _btnReadTrack1.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnReadTrack1);

            _btnReadTrack2 = ModuleUi.PrimaryButton(
                "Read Track 2 (C22, §8.4)",
                (s, e) => ReadTrackAsync(host, 2));
            _btnReadTrack2.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnReadTrack2);

            _btnReadTrack3 = ModuleUi.PrimaryButton(
                "Read Track 3 (C23, §8.4)",
                (s, e) => ReadTrackAsync(host, 3));
            _btnReadTrack3.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnReadTrack3);

            _btnClearMag = ModuleUi.PrimaryButton(
                "Clear Mag Buffer (C26, §8.4)",
                (s, e) => ClearMagAsync(host));
            _btnClearMag.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnClearMag);

            // ══════ ICC SECTION ══════
            p.Children.Add(ModuleUi.Label("── IC Card Control (§8.9) ──"));

            // VCC selection
            p.Children.Add(ModuleUi.Label("VCC mode for ICC Power On:"));
            _vccCombo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 350
            };
            _vccCombo.Items.Add("0x30 — +5V EMV (default)");
            _vccCombo.Items.Add("0x33 — +5V ISO7816-3");
            _vccCombo.Items.Add("0x35 — +3V ISO7816-3 (auto T=15)");
            _vccCombo.Items.Add("0x36 — +5V ISO7816-3 (auto T=15)");
            _vccCombo.Items.Add("0x38 — Auto (5V → 3V → 1.8V)");
            _vccCombo.SelectedIndex = 0;
            p.Children.Add(_vccCombo);

            _btnIccPowerOn = ModuleUi.PrimaryButton(
                "ICC Power On (C80, §8.9.1) — Returns ATR",
                (s, e) => IccPowerOnAsync(host));
            _btnIccPowerOn.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnIccPowerOn);

            _btnIccPowerOff = ModuleUi.PrimaryButton(
                "ICC Power Off (C81, §8.9.2)",
                (s, e) => IccPowerOffAsync(host));
            _btnIccPowerOff.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnIccPowerOff);

            _btnIccStatus = ModuleUi.PrimaryButton(
                "Inquire ICC Status (C82, §8.9.3)",
                (s, e) => IccStatusAsync(host));
            _btnIccStatus.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnIccStatus);

            _btnIccWarmReset = ModuleUi.PrimaryButton(
                "ICC Warm Reset (C89, §8.9.9) — Returns new ATR",
                (s, e) => IccWarmResetAsync(host));
            _btnIccWarmReset.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnIccWarmReset);

            // APDU input
            p.Children.Add(ModuleUi.Label(
                "C-APDU (hex, for ICC Auto Communication §8.9.10):"));
            _apduInput = ModuleUi.Input("00A40400 07 A0000000031010");
            p.Children.Add(_apduInput);

            _btnIccSendApdu = ModuleUi.PrimaryButton(
                "Send APDU (C88, §8.9.10) — Eval firmware only",
                (s, e) => IccSendApduAsync(host));
            _btnIccSendApdu.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnIccSendApdu);

            // ══════ OUTPUT ══════
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ── Mag Commands ──

        private async void SwipeEnableAsync(IModuleHost host)
        {
            host.SetBusy("Enable Swipe Read");
            try
            {
                EnsureService(host);
                var r = await _service.EnableSwipeReadAsync();
                _out.Text = r.Success
                    ? "C90 OK — Swipe read enabled.\nSwipe a card now, then use Read Track buttons."
                    : $"C90 FAILED: {r.ErrorMessage}";
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void SwipeDisableAsync(IModuleHost host)
        {
            host.SetBusy("Disable Swipe Read");
            try
            {
                EnsureService(host);
                var r = await _service.DisableSwipeReadAsync();
                _out.Text = r.Success
                    ? "C9A OK — Swipe read disabled."
                    : $"C9A FAILED: {r.ErrorMessage}";
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void ReadTrackAsync(IModuleHost host, byte track)
        {
            host.SetBusy($"Read Track {track}");
            try
            {
                EnsureService(host);
                var r = await _service.ReadMagTrackAsync(track);

                if (r.Success)
                {
                    byte[] payload = ExtractPayload(r.ResponseData, 5);
                    if (payload != null && payload.Length > 0)
                    {
                        string ascii = Encoding.ASCII.GetString(payload);
                        string hex = Aes128Crypto.BytesToHexString(payload);
                        _out.Text = $"C2{track} OK — Track {track} data:\n"
                            + $"  ASCII: {ascii}\n"
                            + $"  HEX: {hex}\n"
                            + $"  Length: {payload.Length} bytes";
                    }
                    else
                    {
                        _out.Text = $"C2{track} OK — no data on track {track}.";
                    }
                }
                else
                {
                    _out.Text = $"C2{track} FAILED: {r.ErrorMessage}\n\n"
                        + "Possible causes:\n"
                        + "  • Swipe read not enabled (run C90 first)\n"
                        + "  • No card swiped yet\n"
                        + "  • Card has no data on this track";
                }
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void ClearMagAsync(IModuleHost host)
        {
            host.SetBusy("Clear Mag Buffer");
            try
            {
                EnsureService(host);
                var r = await _service.ClearMagBufferAsync();
                _out.Text = r.Success
                    ? "C26 OK — Mag buffer cleared."
                    : $"C26 FAILED: {r.ErrorMessage}";
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        // ── ICC Commands ──

        private async void IccPowerOnAsync(IModuleHost host)
        {
            host.SetBusy("ICC Power On");
            try
            {
                EnsureService(host);
                byte vcc = GetSelectedVcc();
                var r = await _service.IccPowerOnAsync(vcc);

                if (r.Success)
                {
                    byte[] payload = ExtractPayload(r.ResponseData, 5);
                    if (payload != null && payload.Length > 0)
                    {
                        _out.Text = $"C80 OK — ICC powered on.\n"
                            + $"  ATR ({payload.Length} bytes):\n"
                            + $"  {Aes128Crypto.BytesToHexString(payload)}\n\n"
                            + ParseAtrBasic(payload);
                    }
                    else
                    {
                        _out.Text = "C80 OK — ICC powered on (no ATR returned).";
                    }
                }
                else
                {
                    _out.Text = $"C80 FAILED: {r.ErrorMessage}\n\n"
                        + "Error codes:\n"
                        + "  60 = Power failure on VCC\n"
                        + "  61/63/64 = ATR receive error\n"
                        + "  65 = ICC not inserted\n"
                        + "  66 = Protocol not supported by ICRW\n"
                        + "  69 = Protocol not EMV-compliant";
                }
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void IccPowerOffAsync(IModuleHost host)
        {
            host.SetBusy("ICC Power Off");
            try
            {
                EnsureService(host);
                var r = await _service.IccPowerOffAsync();
                _out.Text = r.Success
                    ? "C81 OK — ICC deactivated."
                    : $"C81 FAILED: {r.ErrorMessage}";
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void IccStatusAsync(IModuleHost host)
        {
            host.SetBusy("ICC Status");
            try
            {
                EnsureService(host);
                var r = await _service.InquireIccStatusAsync();

                if (r.Success)
                {
                    byte[] payload = ExtractPayload(r.ResponseData, 5);
                    if (payload != null && payload.Length >= 1)
                    {
                        string status = MagIcService.ParseIccStatus(payload[0]);
                        _out.Text = $"C82 OK — ICC Status:\n  {status}";
                    }
                    else
                    {
                        _out.Text = "C82 OK — no status byte returned.";
                    }
                }
                else
                {
                    _out.Text = $"C82 FAILED: {r.ErrorMessage}";
                }
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void IccWarmResetAsync(IModuleHost host)
        {
            host.SetBusy("ICC Warm Reset");
            try
            {
                EnsureService(host);
                var r = await _service.IccWarmResetAsync();

                if (r.Success)
                {
                    byte[] payload = ExtractPayload(r.ResponseData, 5);
                    if (payload != null && payload.Length > 0)
                    {
                        _out.Text = $"C89 OK — Warm reset done.\n"
                            + $"  New ATR ({payload.Length} bytes):\n"
                            + $"  {Aes128Crypto.BytesToHexString(payload)}";
                    }
                    else
                    {
                        _out.Text = "C89 OK — warm reset done.";
                    }
                }
                else
                {
                    _out.Text = $"C89 FAILED: {r.ErrorMessage}\n\n"
                        + "Error 65 = ICC not activated (power on first).";
                }
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        private async void IccSendApduAsync(IModuleHost host)
        {
            string apduHex = _apduInput.Text?.Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(apduHex) || apduHex.Length < 8)
            {
                _out.Text = "C-APDU required (min 4 bytes / 8 hex chars).";
                return;
            }

            if (!Aes128Crypto.IsValidHexString(apduHex))
            {
                _out.Text = "Invalid hex in C-APDU.";
                return;
            }

            host.SetBusy("ICC Send APDU");
            try
            {
                EnsureService(host);
                byte[] apdu = Aes128Crypto.HexStringToBytes(apduHex);
                var r = await _service.IccAutoCommAsync(apdu);

                if (r.Success)
                {
                    byte[] payload = ExtractPayload(r.ResponseData, 5);
                    if (payload != null && payload.Length > 0)
                    {
                        // Last 2 bytes are SW1 SW2
                        string sw = payload.Length >= 2
                            ? $"SW: {payload[payload.Length - 2]:X2}{payload[payload.Length - 1]:X2}"
                            : "";
                        _out.Text = $"C88 OK — R-APDU ({payload.Length} bytes):\n"
                            + $"  {Aes128Crypto.BytesToHexString(payload)}\n"
                            + $"  {sw}";
                    }
                    else
                    {
                        _out.Text = "C88 OK — no response data.";
                    }
                }
                else
                {
                    _out.Text = $"C88 FAILED: {r.ErrorMessage}\n\n"
                        + "Error codes:\n"
                        + "  60 = VCC power failure\n"
                        + "  63 = Timeout (BWT/CWT)\n"
                        + "  64 = Protocol error\n"
                        + "  65 = ICC not activated\n\n"
                        + "Note: This command is evaluation firmware only.";
                }
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); }
        }

        // ── Connection state ──

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnSwipeEnable != null) _btnSwipeEnable.IsEnabled = isConnected;
            if (_btnSwipeDisable != null) _btnSwipeDisable.IsEnabled = isConnected;
            if (_btnReadTrack1 != null) _btnReadTrack1.IsEnabled = isConnected;
            if (_btnReadTrack2 != null) _btnReadTrack2.IsEnabled = isConnected;
            if (_btnReadTrack3 != null) _btnReadTrack3.IsEnabled = isConnected;
            if (_btnClearMag != null) _btnClearMag.IsEnabled = isConnected;
            if (_btnIccPowerOn != null) _btnIccPowerOn.IsEnabled = isConnected;
            if (_btnIccPowerOff != null) _btnIccPowerOff.IsEnabled = isConnected;
            if (_btnIccStatus != null) _btnIccStatus.IsEnabled = isConnected;
            if (_btnIccWarmReset != null) _btnIccWarmReset.IsEnabled = isConnected;
            if (_btnIccSendApdu != null) _btnIccSendApdu.IsEnabled = isConnected;
            if (!isConnected) _service = null;
        }

        // ── Helpers ──

        private void EnsureService(IModuleHost host)
        {
            if (_service == null)
                _service = new MagIcService(host.Device);
        }

        private byte GetSelectedVcc()
        {
            switch (_vccCombo.SelectedIndex)
            {
                case 0: return 0x30;
                case 1: return 0x33;
                case 2: return 0x35;
                case 3: return 0x36;
                case 4: return 0x38;
                default: return 0x30;
            }
        }

        private static string ParseAtrBasic(byte[] atr)
        {
            if (atr == null || atr.Length < 2) return "";
            var sb = new StringBuilder();
            sb.AppendLine("  ATR Analysis:");
            sb.AppendLine($"    TS: 0x{atr[0]:X2} ({(atr[0] == 0x3B ? "Direct convention" : "Inverse convention")})");
            sb.AppendLine($"    T0: 0x{atr[1]:X2}");
            sb.AppendLine($"    Historical bytes: {Math.Min(atr[1] & 0x0F, atr.Length - 2)}");
            return sb.ToString();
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