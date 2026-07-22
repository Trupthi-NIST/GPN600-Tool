#if MODULE_RAWCOMMAND
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Communication;

namespace GPN600_001_Testtool.Modules.RawCommand
{
    /// <summary>
    /// Internal-only diagnostic module: send arbitrary command bytes (hex) and show the
    /// raw response. It exercises the whole module framework end to end (ITestModule →
    /// ModuleRegistry → tab → IModuleHost → DeviceManager.ExecuteCommand) without needing
    /// any spec binding, and is gated out of external editions. Unified plan: RawCommandModule.
    /// </summary>
    public class RawCommandModule : ITestModule
    {
        public string ModuleId => "RawCommand";
        public string TabHeader => "Raw Command";
        public string SpecReference => "ASL-NP-37625-01 §3 Logical level (frame format)";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private Button _sendButton;
        private TextBox _inputBox;
        private TextBox _outputBox;

        public UserControl CreateView(IModuleHost host)
        {
            var panel = new StackPanel { Margin = new Thickness(12) };

            panel.Children.Add(new TextBlock
            {
                Text = "Raw Command (internal diagnostic) — " + SpecReference,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });
            panel.Children.Add(new TextBlock
            {
                Text = "Command bytes in hex (e.g. \"43 30 40 32\" for C0@2):",
                Margin = new Thickness(0, 0, 0, 4)
            });

            _inputBox = new TextBox
            {
                MinWidth = 360,
                Padding = new Thickness(6),
                Margin = new Thickness(0, 0, 0, 8),
                FontFamily = new System.Windows.Media.FontFamily("Consolas")
            };
            panel.Children.Add(_inputBox);

            _sendButton = new Button
            {
                Content = "Send",
                Padding = new Thickness(16, 6, 16, 6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8),
                IsEnabled = host.Device.IsConnected
            };
            _sendButton.Click += (s, e) => SendAsync(host);
            panel.Children.Add(_sendButton);

            _outputBox = new TextBox
            {
                IsReadOnly = true,
                MinHeight = 120,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new System.Windows.Media.FontFamily("Consolas")
            };
            panel.Children.Add(_outputBox);

            return ModuleUi.Scroll(panel);
        }

        private async void SendAsync(IModuleHost host)
        {
            string hex = _inputBox.Text?.Trim();
            if (string.IsNullOrEmpty(hex))
            {
                host.Log("WARN", "Raw Command: enter command bytes in hex first.");
                return;
            }

            byte[] command;
            try
            {
                command = NidecLibWrapper.HexStringToBytes(hex);
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"Raw Command: invalid hex — {ex.Message}");
                _outputBox.Text = $"Invalid hex: {ex.Message}";
                return;
            }

            _sendButton.IsEnabled = false;
            host.SetBusy("Raw Command");
            try
            {
                var result = await Task.Run(() => host.Device.ExecuteCommand(command));
                if (result.Success)
                {
                    string resp = result.ResponseData != null
                        ? NidecLibWrapper.BytesToHexString(result.ResponseData)
                        : "(no data)";
                    _outputBox.Text = $"OK\nResponse: {resp}";
                }
                else
                {
                    string resp = result.ResponseData != null
                        ? NidecLibWrapper.BytesToHexString(result.ResponseData)
                        : "(no data)";
                    _outputBox.Text = $"FAILED: {result.ErrorMessage} (0x{result.ErrorCode:X4})\nResponse: {resp}";
                }
            }
            catch (Exception ex)
            {
                host.Log("ERROR", $"Raw Command exception: {ex.Message}");
                _outputBox.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _sendButton.IsEnabled = host.Device.IsConnected;
            }
        }

        public void OnConnectionChanged(bool isConnected)
        {
            if (_sendButton != null)
                _sendButton.IsEnabled = isConnected;
        }
    }
}
#endif
