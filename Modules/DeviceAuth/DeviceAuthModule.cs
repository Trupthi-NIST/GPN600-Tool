#if MODULE_DEVICEAUTH
using System;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.DeviceAuth
{
    /// <summary>
    /// Device authentication — CGQ → CGR → CG7 → CG8, ASL-NP-37625-03 §6.4/§6.5/§7.1/§7.2.
    /// Migrated from MainWindow.Authenticate_Click; wraps DeviceManager.ExecuteAuthenticationSequenceAsync.
    /// WARNING: 3 consecutive CG8 negatives erase Km and brick the device — never auto-retry.
    /// </summary>
    public class DeviceAuthModule : ITestModule
    {
        public string ModuleId => "DeviceAuth";
        public string TabHeader => "Device Auth";
        public string SpecReference => "ASL-NP-37625-03 §6.4-§7.2 (CGQ/CGR/CG7/CG8)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // Hardware-verified test Km, shared with the MPT200 tool family.
        // Same default as the pre-migration UI; Ke/Kwa stay blank (= random).
        private const string DefaultKm = "3e3d3b38373432310e0d0b0807040201";

        private TextBox _km, _ke, _kwa, _out;
        private Button _authButton;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("Device Authentication", SpecReference));

            p.Children.Add(ModuleUi.Label("Master Key Km (32 hex, required):"));
            _km = ModuleUi.Input(DefaultKm);
            p.Children.Add(_km);

            p.Children.Add(ModuleUi.Label("Ke (32 hex, optional — blank = random):"));
            _ke = ModuleUi.Input();
            p.Children.Add(_ke);

            p.Children.Add(ModuleUi.Label("Kwa (32 hex, optional — blank = random):"));
            _kwa = ModuleUi.Input();
            p.Children.Add(_kwa);

            _authButton = ModuleUi.PrimaryButton("Authenticate", (s, e) => AuthAsync(host));
            _authButton.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_authButton);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        private async void AuthAsync(IModuleHost host)
        {
            string km = _km.Text?.Trim();
            string ke = _ke.Text?.Trim();
            string kwa = _kwa.Text?.Trim();
            if (string.IsNullOrEmpty(km) || !Aes128Crypto.IsValidHexString(km, 16))
            {
                _out.Text = "Master Key (Km) is required (32 hex characters).";
                return;
            }

            var confirm = MessageBox.Show(
                "Run device authentication?\n\nWarning (§7.2): 3 consecutive CG8 failures ERASE Km and " +
                "brick the device. The full CGQ→CGR→CG7→CG8 sequence must complete within 1 minute.\n\nProceed?",
                "Confirm device authentication", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;

            _authButton.IsEnabled = false;
            host.SetBusy("Authenticate");
            try
            {
                var r = await host.Device.ExecuteAuthenticationSequenceAsync(km, ke, kwa);
                if (r.Success)
                {
                    // Show the session keys (auto-generated when left blank), as the MPT200 tool does.
                    _ke.Text = host.Device.CurrentKeHex;
                    _kwa.Text = host.Device.CurrentKwaHex;
                    host.Log("INFO", $"Ke (session): {host.Device.CurrentKeHex}");
                    host.Log("INFO", $"Kwa (session): {host.Device.CurrentKwaHex}");
                    _out.Text = "Device authentication completed (device is genuine). Session Ke/Kwa shown above.";
                }
                else
                {
                    _ke.Text = string.Empty;
                    _kwa.Text = string.Empty;
                    _out.Text = $"FAILED: {r.ErrorMessage} (0x{r.ErrorCode:X4})";
                }
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"Authentication exception: {ex.Message}");
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _authButton.IsEnabled = host.Device.IsConnected;
            }
        }

        public void OnConnectionChanged(bool isConnected)
        {
            if (_authButton != null) _authButton.IsEnabled = isConnected;
            if (!isConnected)
            {
                // DeviceManager SecureClears the keys on disconnect; clear the display too.
                if (_ke != null) _ke.Text = string.Empty;
                if (_kwa != null) _kwa.Text = string.Empty;
            }
        }
    }
}
#endif
