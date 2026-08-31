#if MODULE_FUZZING
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GPN600_001_Testtool.Models.Cryptography;

namespace GPN600_001_Testtool.Modules.Fuzzing
{
    /// <summary>
    /// Fuzzing module — protocol robustness testing per §3.
    /// Buttons: LEN field mutation, R-ID Toggle, DLE-EOT Injection, Undefined cm/pm sweep.
    /// </summary>
    public class FuzzingModule : ITestModule
    {
        public string ModuleId => "Fuzzing";
        public string TabHeader => "Fuzzing (§3)";
        public string SpecReference => "ASL-NP-37625-01 §3";
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private Button _btnLenMutation, _btnRidToggle, _btnDleEot, _btnCmPmSweep;
        private TextBox _out;

        private FuzzingService _service;

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(
                "Protocol Fuzzing", SpecReference));

            p.Children.Add(ModuleUi.Label(
                "Tests device robustness against malformed packets.\n"
                + "LEN, R-ID and DLE/EOT are raw 64-byte HID tests: disconnect the normal device connection first.\n"
                + "Undefined cm/pm is a command-level test and requires the normal connection.\n"
                + "Expected: device rejects with Negative response (error 01/02/03).\n"
                + "PASS = proper rejection. FAIL = accepted invalid input. CRASH = exception."));

            // ── Button 1: LEN field mutation ──
            _btnLenMutation = ModuleUi.PrimaryButton(
                "LEN field mutation",
                (s, e) => LenMutationAsync(host));
            _btnLenMutation.IsEnabled = true;
            p.Children.Add(_btnLenMutation);

            // ── Button 2: R-ID Toggle ──
            _btnRidToggle = ModuleUi.PrimaryButton(
                "R-ID Toggle",
                (s, e) => RidToggleAsync(host));
            _btnRidToggle.IsEnabled = true;
            p.Children.Add(_btnRidToggle);

            // ── Button 3: DLE-EOT Injection ──
            _btnDleEot = ModuleUi.PrimaryButton(
                "DLE-EOT Injection",
                (s, e) => DleEotInjectionAsync(host));
            _btnDleEot.IsEnabled = true;
            p.Children.Add(_btnDleEot);

            // ── Button 4: Undefined cm/pm sweep ──
            _btnCmPmSweep = ModuleUi.PrimaryButton(
                "Undefined cm/pm sweep",
                (s, e) => CmPmSweepAsync(host));
            _btnCmPmSweep.IsEnabled = host.Device.IsConnected;
            p.Children.Add(_btnCmPmSweep);

            // ── Output ──
            _out = ModuleUi.Output();
            p.Children.Add(_out);

            return ModuleUi.Scroll(p);
        }

        // ══════════════════════════════════════════════════════════
        // Button 1: LEN field mutation
        // ══════════════════════════════════════════════════════════

        private async void LenMutationAsync(IModuleHost host)
        {
            _btnLenMutation.IsEnabled = false;
            host.SetBusy("Fuzzing: LEN field mutation");
            try
            {
                EnsureService(host);
                var results = await _service.LenFieldMutationAsync();
                _out.Text = FormatResults("LEN Field Mutation", results,
                    "Sends packets with incorrect LEN field (§3.3).\n"
                    + "LEN(2 bytes) should match actual payload length.\n"
                    + "Expected: device rejects malformed length.");
            }
            catch (Exception ex)
            {
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnLenMutation.IsEnabled = true;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 2: R-ID Toggle
        // ══════════════════════════════════════════════════════════

        private async void RidToggleAsync(IModuleHost host)
        {
            _btnRidToggle.IsEnabled = false;
            host.SetBusy("Fuzzing: R-ID Toggle");
            try
            {
                EnsureService(host);
                var results = await _service.RidToggleAsync();
                _out.Text = FormatResults("R-ID Toggle", results,
                    "Sends HID reports with invalid Report ID (§3.1).\n"
                    + "Valid R-IDs: 0xFF (continuation) and 0x04 (single/end).\n"
                    + "Expected: device ignores or rejects invalid R-ID.");
            }
            catch (Exception ex)
            {
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnRidToggle.IsEnabled = true;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 3: DLE-EOT Injection
        // ══════════════════════════════════════════════════════════

        private async void DleEotInjectionAsync(IModuleHost host)
        {
            _btnDleEot.IsEnabled = false;
            host.SetBusy("Fuzzing: DLE-EOT Injection");
            try
            {
                EnsureService(host);
                var results = await _service.DleEotInjectionAsync();
                _out.Text = FormatResults("DLE-EOT Injection", results,
                    "Injects DLE(0x10)+EOT(0x04) cancel sequences (§3.5).\n"
                    + "Per spec: device should stop execution and echo DLE-EOT.\n"
                    + "Tests various positions: before, mid, after command.");
            }
            catch (Exception ex)
            {
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnDleEot.IsEnabled = true;
            }
        }

        // ══════════════════════════════════════════════════════════
        // Button 4: Undefined cm/pm sweep
        // ══════════════════════════════════════════════════════════

        private async void CmPmSweepAsync(IModuleHost host)
        {
            _btnCmPmSweep.IsEnabled = false;
            host.SetBusy("Fuzzing: Undefined cm/pm sweep");
            try
            {
                EnsureService(host);
                var results = await _service.UndefinedCmPmSweepAsync();
                _out.Text = FormatResults("Undefined cm/pm Sweep", results,
                    "Sends commands with undefined cm and pm codes (§7, §9.1).\n"
                    + "Expected: error 01 (param error), 02 (un-executable), or 03 (no HW).\n"
                    + "Valid cm: 30,31,32,33,36,39,41,49,4B,57,66,67,70,71,7A.");
            }
            catch (Exception ex)
            {
                _out.Text = $"Exception: {ex.Message}";
            }
            finally
            {
                host.ClearBusy();
                _btnCmPmSweep.IsEnabled = host.Device.IsConnected;
            }
        }

        // ══════════════════════════════════════════════════════════

        public void OnConnectionChanged(bool isConnected)
        {
            if (_btnLenMutation != null) _btnLenMutation.IsEnabled = true;
            if (_btnRidToggle != null) _btnRidToggle.IsEnabled = true;
            if (_btnDleEot != null) _btnDleEot.IsEnabled = true;
            if (_btnCmPmSweep != null) _btnCmPmSweep.IsEnabled = isConnected;
        }

        private void EnsureService(IModuleHost host)
        {
            if (_service == null)
                _service = new FuzzingService(host.Device);
        }

        // ── Format output ──

        private static string FormatResults(string title, List<FuzzResult> results, string description)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{title}:");
            sb.AppendLine("══════════════════════════════");
            sb.AppendLine(description);
            sb.AppendLine("══════════════════════════════");
            sb.AppendLine();

            int pass = 0, fail = 0, warn = 0, crash = 0;

            foreach (var r in results)
            {
                string icon;
                switch (r.Verdict)
                {
                    case "PASS": icon = "✓"; pass++; break;
                    case "FAIL": icon = "✗"; fail++; break;
                    case "CRASH": icon = "💥"; crash++; break;
                    case "WARN": icon = "⚠"; warn++; break;
                    default: icon = "?"; break;
                }

                sb.AppendLine($"  {icon} [{r.Verdict}] {r.TestName}");
                sb.AppendLine($"         → {r.ResponseSummary}");
            }

            sb.AppendLine();
            sb.AppendLine("══════════════════════════════");
            sb.AppendLine($"  Total: {results.Count} | PASS: {pass} | FAIL: {fail} | WARN: {warn} | CRASH: {crash}");

            if (crash > 0)
                sb.AppendLine("  ⚠ CRASH detected — device may have unexpected behavior!");
            if (fail > 0)
                sb.AppendLine("  ⚠ FAIL detected — device accepted invalid input!");
            if (crash == 0 && fail == 0)
                sb.AppendLine("  ✓ All tests passed — device properly rejects malformed input.");

            sb.AppendLine("══════════════════════════════");
            return sb.ToString();
        }
    }
}
#endif