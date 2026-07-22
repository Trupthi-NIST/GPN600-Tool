#if MODULE_OFFLINEPIN
using System;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Communication;
using GPN600_001_Testtool.Models.Data;
using GPN600_001_Testtool.Services;

namespace GPN600_001_Testtool.Modules.OfflinePin
{
    /// <summary>
    /// Offline PIN verification — EMV Level-2 transaction (Cn0…CnF), ASL-NP-37625-01 §8.17.
    /// Migrated from the MainWindow "Offline PIN Test" tab; wraps PinService.
    /// Spec discrepancies D4–D7 are all resolved in PinService (D4 Enter=0x18 only,
    /// D5 CnQ 0x03 removed, D6 CnZ DF27/9F1E removed, D7 CnF0 bypass added).
    /// </summary>
    public class OfflinePinModule : ITestModule
    {
        public string ModuleId => "OfflinePin";
        public string TabHeader => "Offline PIN";
        public string SpecReference => "ASL-NP-37625-01 §8.17 (Cn0→…→CnF)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private PinService _pinService;
        private TextBox _rid, _index, _exponent, _hash, _modulus, _out;
        private Button _runButton;
        private CheckBox _bypassCheck;

        public UserControl CreateView(IModuleHost host)
        {
            _pinService = new PinService(host.Device);
            var def = CapkConfig.GetDefaultConfig();

            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("Offline PIN Test (EMV L2)", SpecReference));

            p.Children.Add(ModuleUi.Label("CAPK RID (5 bytes):"));
            _rid = ModuleUi.Input(NidecLibWrapper.BytesToHexString(def.Rid, false));
            p.Children.Add(_rid);
            p.Children.Add(ModuleUi.Label("CAPK Index (1 byte):"));
            _index = ModuleUi.Input(def.Index.ToString("X2"));
            p.Children.Add(_index);
            p.Children.Add(ModuleUi.Label("CAPK Exponent (1–3 bytes):"));
            _exponent = ModuleUi.Input(NidecLibWrapper.BytesToHexString(def.Exponent, false));
            p.Children.Add(_exponent);
            p.Children.Add(ModuleUi.Label("CAPK Hash (20 bytes):"));
            _hash = ModuleUi.Input(NidecLibWrapper.BytesToHexString(def.Hash, false));
            p.Children.Add(_hash);
            p.Children.Add(ModuleUi.Label("CAPK Modulus (1–248 bytes):"));
            _modulus = ModuleUi.Input(NidecLibWrapper.BytesToHexString(def.Modulus, false));
            _modulus.TextWrapping = TextWrapping.Wrap;
            _modulus.MinWidth = 520;
            p.Children.Add(_modulus);

            _bypassCheck = new CheckBox
            {
                Content = "PIN Bypass (CnF0 — skip offline PIN verification, §8.17.12)",
                Margin = new Thickness(0, 10, 0, 0)
            };
            p.Children.Add(_bypassCheck);

            // Single button: the full EMV-L2 offline-PIN transaction (Cn0…CnC…CnQ→Cp0→Cp1→CnF).
            // CnC (Set EMV Config) is run internally by the test, so no separate config button.
            var row = new WrapPanel();
            _runButton = ModuleUi.PrimaryButton("Run Offline PIN Test", (s, e) => RunAsync(host));
            row.Children.Add(_runButton);
            p.Children.Add(row);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            SetEnabled(host.Device.IsConnected);
            return ModuleUi.Scroll(p);
        }

        private bool TryReadCapk(out CapkConfig capk, out string error)
        {
            capk = null; error = null;
            try
            {
                byte[] rid = NidecLibWrapper.HexStringToBytes(_rid.Text);
                if (rid.Length != 5) { error = "RID must be 5 bytes."; return false; }
                byte[] idx = NidecLibWrapper.HexStringToBytes(_index.Text);
                if (idx.Length != 1) { error = "Index must be 1 byte."; return false; }
                byte[] exp = NidecLibWrapper.HexStringToBytes(_exponent.Text);
                if (exp.Length < 1 || exp.Length > 3) { error = "Exponent must be 1–3 bytes."; return false; }
                byte[] hash = NidecLibWrapper.HexStringToBytes(_hash.Text);
                if (hash.Length != 20) { error = "Hash must be 20 bytes."; return false; }
                byte[] mod = NidecLibWrapper.HexStringToBytes(_modulus.Text);
                if (mod.Length < 1 || mod.Length > 248) { error = "Modulus must be 1–248 bytes."; return false; }
                capk = new CapkConfig { Rid = rid, Index = idx[0], Exponent = exp, Hash = hash, Modulus = mod };
                return true;
            }
            catch (Exception ex) { error = $"Invalid hex: {ex.Message}"; return false; }
        }

        private async void RunAsync(IModuleHost host)
        {
            if (!TryReadCapk(out var capk, out var err)) { _out.Text = err; return; }
            bool pinBypass = _bypassCheck.IsChecked == true;
            var confirm = MessageBox.Show(
                pinBypass
                    ? "Insert an ICC card, then run the PIN-bypass transaction? The device reads the chip, " +
                      "runs the EMV L2 transaction, and sends CnF0 to skip offline PIN verification (no PIN entry)."
                    : "Insert an ICC card, then run Offline PIN Test? The device reads the chip, runs the EMV " +
                      "L2 transaction, prompts for PIN, and verifies it against the chip.",
                "Confirm Offline PIN Test", MessageBoxButton.OKCancel, MessageBoxImage.Information);
            if (confirm != MessageBoxResult.OK) return;

            SetEnabled(false);
            host.SetBusy(pinBypass ? "Offline PIN Test (bypass)" : "Offline PIN Test");
            try
            {
                _pinService.SetCapkConfig(capk);
                var r = await _pinService.ExecuteOfflinePinTestAsync(pinBypass);
                _out.Text = r.Success
                    ? (pinBypass ? "PIN bypass (CnF0) accepted." : "Offline PIN verified.")
                    : $"Result: {r.Message}";
            }
            catch (Exception ex) { _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); SetEnabled(host.Device.IsConnected); }
        }

        private void SetEnabled(bool e)
        {
            if (_runButton != null) _runButton.IsEnabled = e;
        }

        public void OnConnectionChanged(bool isConnected) => SetEnabled(isConnected);
    }
}
#endif
