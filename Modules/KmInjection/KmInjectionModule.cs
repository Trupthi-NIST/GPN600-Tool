#if MODULE_KMINJECTION
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.KmInjection
{
    /// <summary>
    /// Master Key (Km) injection — CGʹ (47H 60H), ASL-NP-37625-03 §6.2.
    /// Migrated from MainWindow.InjectKm_Click; wraps DeviceManager.InjectMasterKeyAsync.
    /// One-shot per device lifecycle (first success permanently sets Km; idempotent after).
    /// </summary>
    public class KmInjectionModule : ITestModule
    {
        public string ModuleId => "KmInjection";
        public string TabHeader => "Master Key (Km)";
        public string SpecReference => "ASL-NP-37625-03 §6.2 (CGʹ)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // Hardware-verified test keys, shared with the MPT200 tool family
        // (DecryptionDemoTool / KtInjectionTool). Same defaults as the pre-migration UI.
        private const string DefaultKt = "68B0200D04CE453768B65D0185792692";
        private const string DefaultKm = "3e3d3b38373432310e0d0b0807040201";

        private TextBox _kt, _km, _out;
        private Button _injectButton;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("Master Key (Km) Injection", SpecReference));

            p.Children.Add(ModuleUi.Label("Temporary Key Kt (32 hex / 16 bytes):"));
            _kt = ModuleUi.Input(DefaultKt);
            p.Children.Add(_kt);

            p.Children.Add(ModuleUi.Label("Master Key Km (32 hex / 16 bytes):"));
            _km = ModuleUi.Input(DefaultKm);
            p.Children.Add(_km);

            _injectButton = ModuleUi.PrimaryButton("Inject Km", (s, e) => InjectAsync(host));
            _injectButton.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_injectButton);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        private async void InjectAsync(IModuleHost host)
        {
            string kt = _kt.Text?.Trim();
            string km = _km.Text?.Trim();
            if (string.IsNullOrEmpty(kt) || !Aes128Crypto.IsValidHexString(kt, 16) ||
                string.IsNullOrEmpty(km) || !Aes128Crypto.IsValidHexString(km, 16))
            {
                _out.Text = "Kt and Km are both required (32 hex characters each).";
                return;
            }

            var confirm = MessageBox.Show(
                "Inject Master Key (Km)?\n\nPer spec §6.2 this is one-shot per device lifecycle:\n" +
                "  • virgin device → Km is PERMANENTLY written.\n  • device with Km → harmless no-op.\n\nProceed?",
                "Confirm Master Key Injection", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;

            _injectButton.IsEnabled = false;
            host.SetBusy("Inject Km");
            try
            {
                var r = await host.Device.InjectMasterKeyAsync(kt, km);
                if (r.Success)
                {
                    _out.Text = "Km injection accepted. Device is ready for authentication.";
                    MessageBox.Show("Km injection accepted by the device. You can now run Authenticate.",
                        "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    _out.Text = $"FAILED: {r.ErrorMessage} (0x{r.ErrorCode:X4})";
                }
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"Km injection exception: {ex.Message}");
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _injectButton.IsEnabled = host.Device.IsConnected;
            }
        }

        public void OnConnectionChanged(bool isConnected)
        {
            if (_injectButton != null) _injectButton.IsEnabled = isConnected;
        }
    }
}
#endif
