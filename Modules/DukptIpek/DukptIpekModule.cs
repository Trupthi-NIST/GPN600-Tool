#if MODULE_DUKPT
using System;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.DukptIpek
{
    /// <summary>
    /// DUKPT IPEK injection — Cna (43H 6EH 61H), plaintext IPEK load. One button sends the
    /// KSN + IPEK in a single Cna command via DeviceManager.InjectDukptIpekAsync. Defaults from
    /// the reference script test_emvl2_cmd-_GPN.txt. A key-injection step, placed near the top
    /// (under Master Key) since the flow runs top→bottom. Awaiting -03 §10 / FW confirmation.
    /// </summary>
    public class DukptIpekModule : ITestModule
    {
        public string ModuleId => "DukptIpek";
        public string TabHeader => "DUKPT IPEK";
        public string SpecReference => "DUKPT IPEK inject (Cna) — ref test_emvl2_cmd-_GPN.txt";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        // Reference-script defaults (plaintext IPEK).
        private const string DefaultKsn = "FFFF9876543210E00000";
        private const string DefaultIpek = "6AC292FAA1315B4D858AB3A3D7D5933A";

        private TextBox _ksn, _ipek, _out;
        private Button _injectButton;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("DUKPT IPEK Injection (Cna)", SpecReference));

            p.Children.Add(ModuleUi.Label("KSN (20 hex / 10 bytes):"));
            _ksn = ModuleUi.Input(DefaultKsn);
            p.Children.Add(_ksn);

            p.Children.Add(ModuleUi.Label("IPEK (32 hex / 16 bytes, plaintext):"));
            _ipek = ModuleUi.Input(DefaultIpek);
            p.Children.Add(_ipek);

            _injectButton = ModuleUi.PrimaryButton("Inject DUKPT IPEK", (s, e) => InjectAsync(host));
            _injectButton.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_injectButton);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        private async void InjectAsync(IModuleHost host)
        {
            string ksn = _ksn.Text?.Trim();
            string ipek = _ipek.Text?.Trim();
            if (string.IsNullOrEmpty(ksn) || !Aes128Crypto.IsValidHexString(ksn, 10))
            {
                _out.Text = "KSN is required (20 hex characters / 10 bytes).";
                return;
            }
            if (string.IsNullOrEmpty(ipek) || !Aes128Crypto.IsValidHexString(ipek, 16))
            {
                _out.Text = "IPEK is required (32 hex characters / 16 bytes).";
                return;
            }

            _injectButton.IsEnabled = false;
            host.SetBusy("Inject DUKPT IPEK");
            try
            {
                var r = await host.Device.InjectDukptIpekAsync(ksn, ipek);
                _out.Text = r.Success
                    ? "DUKPT IPEK (Cna) accepted by device."
                    : $"FAILED: {r.ErrorMessage} (0x{r.ErrorCode:X4})";
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"DUKPT IPEK injection exception: {ex.Message}");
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
