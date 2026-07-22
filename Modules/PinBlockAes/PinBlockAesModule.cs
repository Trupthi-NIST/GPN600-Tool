#if MODULE_PINBLOCK
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Views;

namespace GPN600_001_Testtool.Modules.PinBlockAes
{
    /// <summary>
    /// AES PIN block flow — ASL-NP-37625-03 §8.1 (+ §6.6/§6.7 key load). ISO 9564-1 format 4.
    /// Migrated from the MainWindow "PIN Block (AES)" tab. A single button runs the whole atomic order:
    /// Load PIN Keys (CGS→CGT) → Capture PAN (C90→C22) → Capture PIN (Cp0) → Encrypt PIN Block (CpB) → host Decrypt.
    /// Because the host-side decrypt needs the PAN and the flow is one-shot, the PAN must be entered
    /// up front; an empty PAN fails fast before any device command is sent.
    /// This is the -03 AES path; the -01 DUKPT Get PIN Block lives in the separate PIN Ops module (D1).
    /// </summary>
    public class PinBlockAesModule : ITestModule
    {
        public string ModuleId => "PinBlockAes";
        public string TabHeader => "PIN Block (AES)";
        public string SpecReference => "ASL-NP-37625-03 §8.1 (CGS/CGT, C90/C22, Cp0, CpB)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // Hardware-verified test keys, shared with the MPT200 tool family
        // (DecryptionDemoTool defaults). Ke stays blank (Ke = generated).
        private const string DefaultKm = "3e3d3b38373432310e0d0b0807040201";
        private const string DefaultKwp = "00112233445566778899AABBCCDDEEFF";

        private TextBox _km, _ke, _kwp, _pan, _out;
        private readonly List<Button> _buttons = new List<Button>();

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("PIN Block (AES, §8.1)", SpecReference));

            p.Children.Add(ModuleUi.Label("Km (32 hex, required):"));
            _km = ModuleUi.Input(DefaultKm);
            p.Children.Add(_km);
            p.Children.Add(ModuleUi.Label("Ke for PIN (32 hex, optional — generated when blank):"));
            _ke = ModuleUi.Input();
            p.Children.Add(_ke);
            p.Children.Add(ModuleUi.Label("Kwp (32 hex, optional):"));
            _kwp = ModuleUi.Input(DefaultKwp);
            p.Children.Add(_kwp);
            p.Children.Add(ModuleUi.Label("PAN (1–19 digits, REQUIRED — used for host-side decrypt):"));
            _pan = ModuleUi.Input();
            p.Children.Add(_pan);

            var row = new WrapPanel();
            row.Children.Add(MakeButton("Run PIN Block Test (§8.1)", (s, e) => RunFullFlowAsync(host)));
            p.Children.Add(row);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            SetButtons(host.Device.IsConnected);
            return ModuleUi.Scroll(p);
        }

        private Button MakeButton(string text, RoutedEventHandler onClick)
        {
            var b = ModuleUi.PrimaryButton(text, onClick);
            _buttons.Add(b);
            return b;
        }

        private void SetButtons(bool enabled)
        {
            foreach (var b in _buttons) b.IsEnabled = enabled;
        }

        /// <summary>
        /// Single-button orchestration of the full §8.1 PIN block flow. Validates Km and PAN up front
        /// (empty/invalid PAN fails fast), then runs Load PIN Keys → Capture PAN → Capture PIN →
        /// Encrypt → host Decrypt, aborting on the first failed step.
        /// </summary>
        private async void RunFullFlowAsync(IModuleHost host)
        {
            string km = _km.Text?.Trim();
            if (string.IsNullOrEmpty(km) || !Aes128Crypto.IsValidHexString(km, 16))
            {
                _out.Text = "Km is required (32 hex characters).";
                return;
            }

            string pan = _pan.Text?.Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(pan))
            {
                _out.Text = "PAN is required — enter the PAN (1–19 digits) before running the test.";
                return;
            }
            if (pan.Length > 19 || !IsAllDigits(pan))
            {
                _out.Text = "PAN must be 1–19 digits.";
                return;
            }

            SetButtons(false);
            host.SetBusy("PIN Block");
            var log = new System.Text.StringBuilder();
            void Report(string line) { log.AppendLine(line); _out.Text = log.ToString(); }
            try
            {
                // Step 1: Load PIN Keys (CGS → CGT). Shows the generated session Ke/Kwp.
                Report("1/5 Load PIN Keys (CGS → CGT)...");
                var load = await host.Device.LoadPinKeysAsync(km, _ke.Text?.Trim(), _kwp.Text?.Trim());
                if (!load.Success)
                {
                    Report($"FAILED at Load PIN Keys: {load.ErrorMessage} (0x{load.ErrorCode:X4})");
                    return;
                }
                _ke.Text = host.Device.CurrentKeHex;
                _kwp.Text = host.Device.CurrentKwpHex;
                host.Log("INFO", $"Ke for PIN (session): {host.Device.CurrentKeHex}");
                host.Log("INFO", $"Kwp (session): {host.Device.CurrentKwpHex}");
                Report("    PIN keys loaded (session Ke/Kwp shown above).");

                // Step 2: Capture PAN on device (C90 → C22). MainWindow shows the swipe prompt via events.
                Report("2/5 Capture PAN (C90 → C22) — swipe the card...");
                var capPan = await host.Device.CapturePanAsync();
                if (!capPan.Success)
                {
                    Report($"FAILED at Capture PAN: {capPan.ErrorMessage}");
                    return;
                }
                Report("    PAN captured (buffered on device).");

                // Step 3: Cp0 opens the PINPAD; the cardholder types the PIN + Enter on the device.
                // We then poll Cp1 until Enter (0x18) so CpB is sent only after the PIN is committed.
                // Confirmed sequence: Cp0 → (4 digits + Enter) → Cp1 = 0x20 ×4 then 0x18 → CpB.
                Report("3/5 Capture PIN (Cp0) — enter PIN on the device keypad and press Enter...");
                var capPin = await host.Device.CapturePinEntryAsync();
                if (!capPin.Success)
                {
                    Report($"FAILED at Capture PIN: {capPin.ErrorMessage} (0x{capPin.ErrorCode:X4})");
                    return;
                }
                var pinEntry = await WaitForCardholderPinEntryAsync(host);
                if (!pinEntry.Success)
                {
                    Report($"FAILED during PIN entry: {pinEntry.ErrorMessage}");
                    return;
                }
                Report($"    {pinEntry.ErrorMessage}.");

                // Step 4: Encrypt PIN Block (CpB).
                Report("4/5 Encrypt PIN Block (CpB)...");
                var enc = await host.Device.EncryptPinBlockAsync();
                if (!enc.Success)
                {
                    Report($"FAILED at Encrypt PIN Block: {enc.ErrorMessage} — §8.1 error 02/04 = PIN/PAN missing.");
                    return;
                }
                Report($"    Encrypted PIN block: {(enc.Data != null ? Aes128Crypto.BytesToHexString(enc.Data) : "(stored)")}");

                // Step 5: Host-side decrypt using the up-front PAN.
                Report("5/5 Decrypt PIN Block (host)...");
                var dec = host.Device.DecryptPinBlock(pan);
                Report(dec.Success
                    ? $"    Decrypted PIN: {(dec.Data != null ? System.Text.Encoding.ASCII.GetString(dec.Data) : "")}"
                    : $"FAILED at Decrypt PIN Block: {dec.ErrorMessage} (0x{dec.ErrorCode:X4})");
            }
            catch (Exception ex)
            {
                host.Log("ERROR", ex.Message);
                Report($"Exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
                SetButtons(host.Device.IsConnected);
            }
        }

        // Shows the "enter PIN" prompt and Cp1-polls (via the device) until the cardholder presses
        // Enter, Cancel, or the device times out. The Dismiss button cancels the poll so the operator
        // can abort. The prompt is closed when polling ends.
        private static async Task<DeviceCommandResult> WaitForCardholderPinEntryAsync(IModuleHost host)
        {
            var alert = host.ShowBlockingPrompt("Enter PIN on Device",
                "Enter the PIN on the GPN600-001 keypad and press Enter. (Dismiss to abort.)");
            using (var cts = new CancellationTokenSource())
            {
                if (alert != null) alert.OnDismiss = () => cts.Cancel();
                try { return await host.Device.WaitForPinEntryAsync(cts.Token); }
                finally { alert?.CloseSafe(); }
            }
        }

        private static bool IsAllDigits(string s)
        {
            foreach (char c in s)
                if (c < '0' || c > '9') return false;
            return true;
        }

        public void OnConnectionChanged(bool isConnected) => SetButtons(isConnected);
    }
}
#endif
