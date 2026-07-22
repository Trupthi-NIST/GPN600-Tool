#if MODULE_PINOPS
using System;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Communication;

namespace GPN600_001_Testtool.Modules.PinOps
{
    /// <summary>
    /// PIN Operation command — ASL-NP-37625-01 §8.18 (08-18-pin-operation-command.md).
    /// This is the -01 INTERFACE PIN path, distinct from the -03 AES PIN block (D1):
    ///   Cp0 Enter PIN      = 43 70 30 mode digits   (§8.18.1)
    ///   Cp1 Get Key Code   = 43 70 31               (§8.18.2; response[5] key code)
    ///   Cp2 Get PIN Block  = 43 70 32               (§8.18.3; DUKPT, ISO9564 fmt-0, KSN10+block8+MAC8) — D2
    ///   Cp3 Cancel PIN     = 43 70 33               (§8.18.4) — D3
    /// Bytes are bound directly from the spec via the CommandCatalog.
    /// </summary>
    public class PinOpsModule : ITestModule
    {
        public string ModuleId => "PinOps";
        public string TabHeader => "PIN Ops (§8.18)";
        public string SpecReference => "ASL-NP-37625-01 §8.18 (Cp0/Cp1/Cp2/Cp3)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private TextBox _mode, _digits, _out;
        private readonly System.Collections.Generic.List<Button> _buttons = new System.Collections.Generic.List<Button>();

        public PinOpsModule()
        {
            // Catalog with spec-bound byte builders (§8.18). Mode/digits for Cp0 are filled at click time.
            Catalog
                .Add(new CommandDescriptor { Id = "EnterPin", Label = "Enter PIN (Cp0)", SpecRef = "§8.18.1 / 08-18-pin-operation-command.md", BuildBytes = () => new byte[] { 0x43, 0x70, 0x30, 0x00, 0x04 } })
                .Add(new CommandDescriptor { Id = "GetKeyCode", Label = "Get Key Code (Cp1)", SpecRef = "§8.18.2", BuildBytes = () => new byte[] { 0x43, 0x70, 0x31 }, ParseResponse = ParseKeyCode })
                .Add(new CommandDescriptor { Id = "GetPinBlock", Label = "Get PIN Block DUKPT (Cp2)", SpecRef = "§8.18.3", BuildBytes = () => new byte[] { 0x43, 0x70, 0x32 }, ParseResponse = ParsePinBlock })
                .Add(new CommandDescriptor { Id = "CancelPin", Label = "Cancel PIN (Cp3)", SpecRef = "§8.18.4", BuildBytes = () => new byte[] { 0x43, 0x70, 0x33 } });
        }

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header("PIN Operation (§8.18) — -01 DUKPT path", SpecReference));

            p.Children.Add(ModuleUi.Label("Cp0 mode (1 byte hex; 00=fixed layout, 01=random):"));
            _mode = ModuleUi.Input("00");
            p.Children.Add(_mode);
            p.Children.Add(ModuleUi.Label("Cp0 PIN digits (1 byte hex; 04–0C):"));
            _digits = ModuleUi.Input("04");
            p.Children.Add(_digits);

            var row = new WrapPanel();
            row.Children.Add(MakeButton("Enter PIN (Cp0)", (s, e) => EnterPin(host)));
            row.Children.Add(MakeButton("Get Key Code (Cp1)", (s, e) => Send(host, new byte[] { 0x43, 0x70, 0x31 }, ParseKeyCode)));
            row.Children.Add(MakeButton("Get PIN Block (Cp2)", (s, e) => Send(host, new byte[] { 0x43, 0x70, 0x32 }, ParsePinBlock)));
            row.Children.Add(MakeButton("Cancel PIN (Cp3)", (s, e) => Send(host, new byte[] { 0x43, 0x70, 0x33 }, null)));
            p.Children.Add(row);

            _out = ModuleUi.Output();
            p.Children.Add(_out);

            SetEnabled(host.Device.IsConnected);
            return ModuleUi.Scroll(p);
        }

        private Button MakeButton(string text, System.Windows.RoutedEventHandler h)
        {
            var b = ModuleUi.PrimaryButton(text, h);
            _buttons.Add(b);
            return b;
        }

        private void EnterPin(IModuleHost host)
        {
            byte mode, digits;
            try
            {
                mode = NidecLibWrapper.HexStringToBytes(_mode.Text)[0];
                digits = NidecLibWrapper.HexStringToBytes(_digits.Text)[0];
            }
            catch (Exception ex) { _out.Text = $"Invalid mode/digits: {ex.Message}"; return; }
            Send(host, new byte[] { 0x43, 0x70, 0x30, mode, digits }, null);
        }

        private async void Send(IModuleHost host, byte[] cmd, Func<byte[], string> parse)
        {
            SetEnabled(false);
            host.SetBusy("PIN Op");
            try
            {
                var r = await System.Threading.Tasks.Task.Run(() => host.Device.ExecuteCommand(cmd, 10000));
                if (!r.Success)
                {
                    _out.Text = $"FAILED: {r.ErrorMessage} (0x{r.ErrorCode:X4})";
                    return;
                }
                string extra = parse != null && r.ResponseData != null ? "\n" + parse(r.ResponseData) : "";
                _out.Text = $"OK  resp: {(r.ResponseData != null ? NidecLibWrapper.BytesToHexString(r.ResponseData) : "(none)")}{extra}";
            }
            catch (Exception ex) { host.Log("ERROR", ex.Message); _out.Text = $"Exception: {ex.Message}"; }
            finally { host.ClearBusy(); SetEnabled(host.Device.IsConnected); }
        }

        // §8.18.2 key codes.
        private static string ParseKeyCode(byte[] resp)
        {
            if (resp == null || resp.Length < 6) return "(key code not present)";
            byte k = resp[5];
            switch (k)
            {
                case 0x20: return "Key: digit (0–9)";
                case 0x16: return "Key: Backspace";
                case 0x18: return "Key: Enter";
                case 0x19: return "Key: Cancel";
                case 0x23: return "Key: #";
                case 0x2A: return "Key: *";
                case 0x0A: return "Key: none (1s timeout)";
                default: return $"Key: unknown 0x{k:X2}";
            }
        }

        // §8.18.3 response = header(5) + KSN(10) + DUKPT PIN block(8) + MAC(8).
        private static string ParsePinBlock(byte[] resp)
        {
            if (resp == null || resp.Length < 5 + 10 + 8 + 8) return "(PIN block response too short)";
            string ksn = NidecLibWrapper.BytesToHexString(Slice(resp, 5, 10));
            string blk = NidecLibWrapper.BytesToHexString(Slice(resp, 15, 8));
            string mac = NidecLibWrapper.BytesToHexString(Slice(resp, 23, 8));
            return $"KSN: {ksn}\nDUKPT PIN block: {blk}\nMAC: {mac}";
        }

        private static byte[] Slice(byte[] src, int offset, int len)
        {
            var dst = new byte[len];
            Buffer.BlockCopy(src, offset, dst, 0, len);
            return dst;
        }

        private void SetEnabled(bool e) { foreach (var b in _buttons) b.IsEnabled = e; }
        public void OnConnectionChanged(bool isConnected) => SetEnabled(isConnected);
    }
}
#endif
