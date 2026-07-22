using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Models.Logging;

namespace GPN600_001_Testtool.Views
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<LogEntry> LogEntries { get; } = new ObservableCollection<LogEntry>();

        private readonly DeviceManager _deviceManager;
        private AlertWindow _swipeAlertWindow;
        private ICollectionView _logView;

        // Module framework. The test-function tabs are built entirely from the modules
        // compiled into this edition (ModuleRegistry); the window itself only owns the
        // shared chrome (connection bar, log grid, swipe/PIN prompts).
        private Modules.ModuleHost _moduleHost;
        private System.Collections.Generic.IReadOnlyList<Modules.ITestModule> _modules;

        public MainWindow()
        {
            InitializeComponent();

            _logView = CollectionViewSource.GetDefaultView(LogEntries);
            _logView.Filter = LogEntryFilter;
            LogDataGrid.ItemsSource = _logView;

            _deviceManager = new DeviceManager();
            _deviceManager.OnConnectionStateChanged += OnConnectionStateChanged;
            _deviceManager.OnLogMessage += OnDeviceLogMessage;
            _deviceManager.OnMagReadEnabled += OnMagReadEnabled;
            _deviceManager.OnMagSwipePollingEnded += OnMagSwipePollingEnded;

            InitializeModules();

            DllVersionText.Text = $"NidecLib: {_deviceManager.GetDllVersion()}";

            AddLog("INFO", "GPN600-001 Test Tool started");
            AddLog("INFO", $"Waiting for USB device connection (PID: {DeviceManager.Gpn600UsbPid})...");
            UpdateConnectionUi(false);
        }

        private void InitializeModules()
        {
            _moduleHost = new Modules.ModuleHost(
                _deviceManager,
                (level, message) => AddLog(level, message),
                (header, message) =>
                {
                    var alert = new AlertWindow { Owner = this };
                    alert.SetContent(header, message);
                    alert.Show();
                    return alert;
                },
                command => { SetStatus(command + "...", StatusKind.Busy); SetCommand(command); },
                () => { SetStatus("Ready", StatusKind.Idle); SetCommand("Idle"); });

            _modules = Modules.ModuleRegistry.CreateModules(_moduleHost);

            var tabItemStyle = TryFindResource("FluentTabItem") as Style;
            foreach (var module in _modules)
            {
                var tab = new TabItem
                {
                    Header = module.TabHeader,
                    Content = module.CreateView(_moduleHost)
                };
                if (tabItemStyle != null) tab.Style = tabItemStyle;
                MainTabControl.Items.Add(tab);
            }
        }

        private void AddLog(string level, string message)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Level = level,
                Message = message
            };

            Dispatcher.Invoke(() =>
            {
                LogEntries.Add(entry);
                if (AutoScrollCheckBox.IsChecked == true && LogEntryFilter(entry))
                {
                    LogDataGrid.ScrollIntoView(entry);
                }
            });
        }

        private bool LogEntryFilter(object item)
        {
            var entry = item as LogEntry;
            if (entry == null) return false;
            if (LevelFilterComboBox == null) return true;
            var selected = (LevelFilterComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (string.IsNullOrEmpty(selected) || selected == "All Levels") return true;
            return string.Equals(entry.Level, selected, StringComparison.OrdinalIgnoreCase);
        }

        private void LevelFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            _logView?.Refresh();
        }

        private void OnDeviceLogMessage(string level, string message) => AddLog(level, message);

        private void OnMagReadEnabled()
        {
            Dispatcher.Invoke(() =>
            {
                _swipeAlertWindow?.CloseSafe();
                _swipeAlertWindow = new AlertWindow { Owner = this };
                _swipeAlertWindow.SetContent(
                    header: "Swipe Card",
                    message: "Please swipe the card through the GPN600-001 magnetic-stripe head.");
                _swipeAlertWindow.SetIndefiniteStatus("Waiting for swipe...");
                // Dismiss must abort the background C22 swipe poll, not just hide the window.
                _swipeAlertWindow.OnDismiss = () => _deviceManager.CancelMagSwipe();
                _swipeAlertWindow.Show();
            });
        }

        private void OnMagSwipePollingEnded(bool swipeCaptured)
        {
            Dispatcher.Invoke(() =>
            {
                // Null first, then close — the Dismiss path may already have closed this window,
                // so clearing the reference up front avoids any double-close / stale-reference path.
                var w = _swipeAlertWindow;
                _swipeAlertWindow = null;
                w?.CloseSafe();
            });
        }

        private void OnConnectionStateChanged(bool isConnected) =>
            Dispatcher.Invoke(() => UpdateConnectionUi(isConnected));

        private void UpdateConnectionUi(bool isConnected)
        {
            ConnectButton.IsEnabled = !isConnected;
            DisconnectButton.IsEnabled = isConnected;
            CancelButton.IsEnabled = isConnected;
            MenuConnectItem.IsEnabled = !isConnected;
            MenuDisconnectItem.IsEnabled = isConnected;

            // Per-feature controls now live in modules (their tabs are built from ModuleRegistry).
            if (_modules != null)
                foreach (var module in _modules)
                    module.OnConnectionChanged(isConnected);

            if (isConnected)
            {
                StatusBadgeText.Text = "Connected";
                StatusIndicator.Fill = Brushes.LimeGreen;
                DeviceInfoText.Text = _deviceManager.CurrentDeviceInfo?.DisplayName ?? string.Empty;
                SetStatus("Connected", StatusKind.Ok);
                StatusBarDevice.Text = $"Device: Connected (PID:{DeviceManager.Gpn600UsbPid})";
                SetCommand("Idle");
            }
            else
            {
                StatusBadgeText.Text = "Disconnected";
                StatusIndicator.Fill = Brushes.Gray;
                DeviceInfoText.Text = string.Empty;
                SetStatus("Ready", StatusKind.Idle);
                StatusBarDevice.Text = "Device: Disconnected";
                SetCommand("Idle");
            }
        }

        private enum StatusKind { Idle, Busy, Ok, Error }

        private void SetStatus(string text, StatusKind kind)
        {
            StatusText.Text = text;
            string color;
            switch (kind)
            {
                case StatusKind.Busy:  color = "#F59E0B"; break;
                case StatusKind.Ok:    color = "#16A34A"; break;
                case StatusKind.Error: color = "#DC2626"; break;
                default:               color = "#9CA3AF"; break;
            }
            StatusBarStatusDot.Fill = (Brush)new BrushConverter().ConvertFromString(color);
        }

        private void SetCommand(string label)
        {
            StatusBarCommand.Text = "Command: " + label;
        }

        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void MenuConnect_Click(object sender, RoutedEventArgs e) => Connect_Click(sender, e);

        private void MenuDisconnect_Click(object sender, RoutedEventArgs e) => Disconnect_Click(sender, e);

        private void MenuAbout_Click(object sender, RoutedEventArgs e)
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            var ver = asm.GetName().Version;
            string versionStr = $"{ver.Major}.{ver.Minor}.{ver.Build}";

            MessageBox.Show(
                $"App Name: GPN600-001 Test Tool\n" +
                $"App Version: {versionStr}\n\n" +
                $"Copyright © 2026 Nidec Instruments Corporation",
                "About",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = _deviceManager.CancelOperation();
                SetStatus(result.Success ? "Cancelled" : "Cancel returned non-success",
                          result.Success ? StatusKind.Idle : StatusKind.Error);
                SetCommand("Idle");
            }
            catch (Exception ex)
            {
                AddLog("ERROR", $"Exception during cancel: {ex.Message}");
            }
        }

        private async void Connect_Click(object sender, RoutedEventArgs e)
        {
            ConnectButton.IsEnabled = false;
            StatusBadgeText.Text = "Connecting";
            StatusIndicator.Fill = Brushes.Orange;
            SetStatus("Connecting...", StatusKind.Busy);
            SetCommand("Connect");

            try
            {
                var result = await _deviceManager.ConnectUsbDeviceAsync();
                if (!result.Success)
                {
                    StatusBadgeText.Text = "Failed";
                    StatusIndicator.Fill = Brushes.Red;
                    SetStatus("Connection failed", StatusKind.Error);
                    MessageBox.Show(
                        $"Failed to connect:\n{result.ErrorMessage} (0x{result.ErrorCode:X4})",
                        "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                AddLog("ERROR", $"Exception during connect: {ex.Message}");
                MessageBox.Show($"Connect exception:\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (!_deviceManager.IsConnected)
                {
                    ConnectButton.IsEnabled = true;
                    SetCommand("Idle");
                }
            }
        }

        private async void Disconnect_Click(object sender, RoutedEventArgs e)
        {
            DisconnectButton.IsEnabled = false;
            StatusBadgeText.Text = "Disconnecting";
            StatusIndicator.Fill = Brushes.Orange;
            SetStatus("Disconnecting...", StatusKind.Busy);
            SetCommand("Disconnect");

            try
            {
                var result = await _deviceManager.DisconnectDeviceAsync();
                if (!result.Success)
                {
                    MessageBox.Show(
                        $"Failed to disconnect:\n{result.ErrorMessage} (0x{result.ErrorCode:X4})",
                        "Disconnect Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                AddLog("ERROR", $"Exception during disconnect: {ex.Message}");
            }
            finally
            {
                if (_deviceManager.IsConnected) DisconnectButton.IsEnabled = true;
            }
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e) => LogEntries.Clear();
    }
}
