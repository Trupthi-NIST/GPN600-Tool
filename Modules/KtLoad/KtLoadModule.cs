#if MODULE_KTLOAD

using System;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;
using Microsoft.Win32;

namespace GPN600_001_Testtool.Modules.KtLoad
{
    /// <summary>
    /// Kt (Temporary Key) injection via TR-34 certificate exchange.
    /// ASL-NP-37625-03 §10.4: Cc1 (BindStart) → Cc2 (BindExecute) →
    /// Cc3 (KeyTransportStart) → Cc4 (KeyTransportExecute).
    /// Each step has its own button. "Run All" executes the full flow.
    /// All crypto logic lives in KTKeyInjection.cs — this is UI only.
    /// </summary>
    public class KtLoadModule : ITestModule
    {
        public string ModuleId => "KtLoad";
        public string TabHeader => "Kt Load (§10.4)";
        public string SpecReference => "ASL-NP-37625-03 §10.4 (Cc1/Cc2/Cc3/Cc4)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // Same default Kt used in KmInjectionModule / MPT200 tool family
        private const string DefaultKt = "68B0200D04CE453768B65D0185792692";

        private TextBox _ktInput;
        private TextBox _hostCertPathInput;
        private TextBox _caCertPathInput;
        private PasswordBox _hostCertPasswordInput;
        private TextBox _out;
        private Button _btnBindStart;
        private Button _btnBindExecute;
        private Button _btnKeyTransportStart;
        private Button _btnKeyTransportExecute;
        private Button _btnRunAll;

        // Single KTKeyInjection instance for step-by-step execution.
        // Holds state (device cert, nonce) across steps.
        private KTKeyInjection _ktInjection;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "Temporary Key (Kt) Injection — TR-34", SpecReference));

            p.Children.Add(ModuleUi.Label("KDH host certificate (.pfx, ECDSA P-256 with private key):"));
            _hostCertPathInput = ModuleUi.Input("");
            p.Children.Add(_hostCertPathInput);
            p.Children.Add(ModuleUi.PrimaryButton(
                "Browse KDH Certificate...",
                (s, e) => BrowseCertificate(_hostCertPathInput, "PFX certificates (*.pfx)|*.pfx|All files (*.*)|*.*")));

            p.Children.Add(ModuleUi.Label("KDH certificate password:"));
            _hostCertPasswordInput = new PasswordBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                Width = 450,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            p.Children.Add(_hostCertPasswordInput);

            p.Children.Add(ModuleUi.Label("Device certificate CA (.cer/.crt, optional but recommended):"));
            _caCertPathInput = ModuleUi.Input("");
            p.Children.Add(_caCertPathInput);
            p.Children.Add(ModuleUi.PrimaryButton(
                "Browse Device CA Certificate...",
                (s, e) => BrowseCertificate(_caCertPathInput, "Certificate files (*.cer;*.crt)|*.cer;*.crt|All files (*.*)|*.*")));

            // ── Kt input ──
            p.Children.Add(ModuleUi.Label(
                "Temporary Key Kt (32 hex / 16 bytes AES-128):"));
            _ktInput = ModuleUi.Input(DefaultKt);
            p.Children.Add(_ktInput);

            // ── Step 1 ──
            _btnBindStart = ModuleUi.PrimaryButton(
                "Step 1: Bind Start (Cc1) — Get Device Certificate",
                (s, e) => BindStartAsync(host));
            _btnBindStart.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnBindStart);

            // ── Step 2 ──
            _btnBindExecute = ModuleUi.PrimaryButton(
                "Step 2: Bind Execute (Cc2) — Send Host Certificate",
                (s, e) => BindExecuteAsync(host));
            _btnBindExecute.IsEnabled = false;
            p.Children.Add(_btnBindExecute);

            // ── Step 3 ──
            _btnKeyTransportStart = ModuleUi.PrimaryButton(
                "Step 3: Key Transport Start (Cc3) — Get Nonce",
                (s, e) => KeyTransportStartAsync(host));
            _btnKeyTransportStart.IsEnabled = false;
            p.Children.Add(_btnKeyTransportStart);

            // ── Step 4 ──
            _btnKeyTransportExecute = ModuleUi.PrimaryButton(
                "Step 4: Key Transport Execute (Cc4) — Send Encrypted Kt",
                (s, e) => KeyTransportExecuteAsync(host));
            _btnKeyTransportExecute.IsEnabled = false;
            p.Children.Add(_btnKeyTransportExecute);

            // ── Run All ──
            _btnRunAll = ModuleUi.PrimaryButton(
                "Run All Steps (Cc1 → Cc2 → Cc3 → Cc4)",
                (s, e) => RunAllAsync(host));
            _btnRunAll.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnRunAll);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ══════════════════════════════════════════════════════════
        // Step 1: Bind Start (Cc1)
        // Calls KTKeyInjection.RunBindStartAsync()
        // ══════════════════════════════════════════════════════════

        private async void BindStartAsync(IModuleHost host)
        {
            _btnBindStart.IsEnabled = false;
            host.SetBusy("Cc1 — Bind Start");
            try
            {
                EnsureKtInjectionCreated(host);

                bool ok = await _ktInjection.RunBindStartAsync();

                if (ok)
                {
                    _out.Text = "Cc1 OK — device certificate (CredKRD) received.\n"
                        + "Check log for certificate details (Subject, Serial, etc.).\n\n"
                        + "→ Ready for Step 2: Bind Execute (Cc2).";
                    _btnBindExecute.IsEnabled = true;
                }
                else
                {
                    _out.Text = "Cc1 FAILED — could not get device certificate.\n"
                        + "Check log for error details.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cc1 Exception: {ex.Message}";
                host.Log("ERROR", $"Cc1 exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
                _btnBindStart.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 2: Bind Execute (Cc2)
        // Calls KTKeyInjection.RunBindExecuteAsync()
        // ══════════════════════════════════════════════════════════

        private async void BindExecuteAsync(IModuleHost host)
        {
            _btnBindExecute.IsEnabled = false;
            host.SetBusy("Cc2 — Bind Execute");
            try
            {
                EnsureKtInjectionCreated(host);

                bool ok = await _ktInjection.RunBindExecuteAsync();

                if (ok)
                {
                    _out.Text = "Cc2 OK — device accepted host certificate.\n"
                        + "Bind established between host and device.\n\n"
                        + "→ Ready for Step 3: Key Transport Start (Cc3).";
                    _btnKeyTransportStart.IsEnabled = true;
                }
                else
                {
                    _out.Text = "Cc2 FAILED — device rejected host certificate.\n\n"
                        + "Verify that the selected KDH certificate is trusted by the device\n"
                        + "and belongs to the TR-34 environment provisioned in firmware.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cc2 Exception: {ex.Message}";
                host.Log("ERROR", $"Cc2 exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 3: Key Transport Start (Cc3)
        // Calls KTKeyInjection.RunKeyTransportStartAsync()
        // ══════════════════════════════════════════════════════════

        private async void KeyTransportStartAsync(IModuleHost host)
        {
            _btnKeyTransportStart.IsEnabled = false;
            host.SetBusy("Cc3 — Key Transport Start");
            try
            {
                EnsureKtInjectionCreated(host);

                bool ok = await _ktInjection.RunKeyTransportStartAsync();

                if (ok)
                {
                    _out.Text = "Cc3 OK — RTKRD nonce received (16 bytes).\n"
                        + "Check log for nonce hex value.\n\n"
                        + "→ Ready for Step 4: Key Transport Execute (Cc4).";
                    _btnKeyTransportExecute.IsEnabled = true;
                }
                else
                {
                    _out.Text = "Cc3 FAILED — could not get RTKRD nonce.\n"
                        + "Check log for error details.";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cc3 Exception: {ex.Message}";
                host.Log("ERROR", $"Cc3 exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
            }
        }

        // ══════════════════════════════════════════════════════════
        // Step 4: Key Transport Execute (Cc4)
        // Calls KTKeyInjection.RunKeyTransportExecuteAsync()
        // ══════════════════════════════════════════════════════════

        private async void KeyTransportExecuteAsync(IModuleHost host)
        {
            string kt = _ktInput.Text?.Trim();
            if (string.IsNullOrEmpty(kt) || !Aes128Crypto.IsValidHexString(kt, 16))
            {
                _out.Text = "Kt is required (32 hex characters / 16 bytes).";
                return;
            }

            _btnKeyTransportExecute.IsEnabled = false;
            host.SetBusy("Cc4 — Key Transport Execute");
            try
            {
                EnsureKtInjectionCreated(host);

                byte[] kcv = await _ktInjection.RunKeyTransportExecuteAsync(kt);

                if (kcv != null)
                {
                    string kcvHex = kcv.Length > 0
                        ? Aes128Crypto.BytesToHexString(kcv, false)
                        : "(none)";
                    _out.Text = $"Cc4 OK — Kt injected successfully!\n"
                        + $"KCV: {kcvHex}\n\n"
                        + "Kt is now loaded on the device.";
                    MessageBox.Show(
                        $"Kt injection completed successfully.\nKCV: {kcvHex}",
                        "Kt Injection Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    _out.Text = "Cc4 FAILED — Kt injection failed.\n"
                        + "Check log for error details.\n\n"
                        + "Possible causes:\n"
                        + "  • ECIES key derivation mismatch\n"
                        + "  • Wrong certificate\n"
                        + "  • KTKDH structure rejected by device";
                }
            }
            catch (Exception ex)
            {
                _out.Text = $"Cc4 Exception: {ex.Message}";
                host.Log("ERROR", $"Cc4 exception: {ex.Message}");
            }
            finally
            {
                host.ClearBusy();
                _btnKeyTransportExecute.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Run All: Cc1 → Cc2 → Cc3 → Cc4 in one click
        // Calls KTKeyInjection.ExecuteKtInjectionAsync()
        // ══════════════════════════════════════════════════════════

        private async void RunAllAsync(IModuleHost host)
        {
            string kt = _ktInput.Text?.Trim();
            if (string.IsNullOrEmpty(kt) || !Aes128Crypto.IsValidHexString(kt, 16))
            {
                _out.Text = "Kt is required (32 hex characters / 16 bytes).";
                return;
            }

            var confirm = MessageBox.Show(
                "Inject Temporary Key (Kt) via TR-34?\n\n"
                + "This runs the full certificate exchange:\n"
                + "  Step 1: Cc1 — Bind Start (get device cert)\n"
                + "  Step 2: Cc2 — Bind Execute (send host cert)\n"
                + "  Step 3: Cc3 — Key Transport Start (get nonce)\n"
                + "  Step 4: Cc4 — Key Transport Execute (send encrypted Kt)\n\n"
                + "Requires host certificate to be configured.\n\nProceed?",
                "Confirm Kt Injection (TR-34)",
                MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.OK) return;

            SetAllButtonsEnabled(false);
            host.SetBusy("Kt Injection (TR-34 Full Flow)");
            _out.Text = "Running Cc1 → Cc2 → Cc3 → Cc4...\n"
                + "Check log for step-by-step progress.\n";
            try
            {
                // Creates a fresh KTKeyInjection instance for the full flow.
                // ExecuteKtInjectionAsync handles all 4 steps internally
                // and cleans up certificates/state in its finally block.
                var ktInjection = CreateKtInjection(host);
                byte[] kcv = await ktInjection.ExecuteKtInjectionAsync(kt);

                if (kcv != null)
                {
                    string kcvHex = kcv.Length > 0
                        ? Aes128Crypto.BytesToHexString(kcv, false)
                        : "(none)";
                    _out.Text += "\n══════════════════════════════\n"
                        + $"  Kt injection SUCCEEDED\n"
                        + $"  KCV: {kcvHex}\n"
                        + "══════════════════════════════";
                    MessageBox.Show(
                        $"Kt injection completed successfully.\nKCV: {kcvHex}",
                        "Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    _out.Text += "\n══════════════════════════════\n"
                        + "  Kt injection FAILED\n"
                        + "  Check log for details.\n"
                        + "══════════════════════════════";
                }
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"Kt injection exception: {ex.Message}");
                _out.Text += $"\nException: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                SetAllButtonsEnabled(host.Device.IsConnected);
                // Reset step-by-step state since Run All used its own instance
                _ktInjection = null;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Connection state handler
        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            // Cc1 and Run All are always available when connected
            if (_btnBindStart != null) _btnBindStart.IsEnabled = isConnected;
            if (_btnRunAll != null) _btnRunAll.IsEnabled = isConnected;

            // Cc2/Cc3/Cc4 require previous step — disable on disconnect
            if (!isConnected)
            {
                if (_btnBindExecute != null) _btnBindExecute.IsEnabled = false;
                if (_btnKeyTransportStart != null) _btnKeyTransportStart.IsEnabled = false;
                if (_btnKeyTransportExecute != null) _btnKeyTransportExecute.IsEnabled = false;

                // Discard step-by-step state (device cert, nonce are no longer valid)
                _ktInjection = null;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Helpers
        // ══════════════════════════════════════════════════════════

        private void EnsureKtInjectionCreated(IModuleHost host)
        {
            if (_ktInjection == null)
                _ktInjection = CreateKtInjection(host);
        }

        private KTKeyInjection CreateKtInjection(IModuleHost host)
        {
            string hostPath = _hostCertPathInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(hostPath))
                throw new InvalidOperationException("Select the TR-34 KDH host certificate (.pfx) first.");

            string caPath = _caCertPathInput.Text?.Trim();
            return new KTKeyInjection(
                host.Device,
                hostPath,
                _hostCertPasswordInput.Password,
                string.IsNullOrWhiteSpace(caPath) ? null : caPath);
        }

        private static void BrowseCertificate(TextBox target, string filter)
        {
            var dialog = new OpenFileDialog
            {
                Filter = filter,
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog() == true)
                target.Text = dialog.FileName;
        }

        private void SetAllButtonsEnabled(bool enabled)
        {
            if (_btnBindStart != null) _btnBindStart.IsEnabled = enabled;
            if (_btnBindExecute != null) _btnBindExecute.IsEnabled = enabled;
            if (_btnKeyTransportStart != null) _btnKeyTransportStart.IsEnabled = enabled;
            if (_btnKeyTransportExecute != null) _btnKeyTransportExecute.IsEnabled = enabled;
            if (_btnRunAll != null) _btnRunAll.IsEnabled = enabled;
        }
    }
}
#endif