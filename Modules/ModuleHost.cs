using System;
using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Views;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Concrete <see cref="IModuleHost"/> wired by MainWindow. Bridges modules to the
    /// shared chrome (log grid, status bar, alert prompt) and the single DeviceManager instance.
    /// </summary>
    public class ModuleHost : IModuleHost
    {
        private readonly Action<string, string> _log;
        private readonly Func<string, string, AlertWindow> _prompt;
        private readonly Action<string> _setBusy;
        private readonly Action _clearBusy;

        public DeviceManager Device { get; }
        public IReadOnlyKeyState Keys { get; }

        public ModuleHost(DeviceManager device,
                          Action<string, string> log,
                          Func<string, string, AlertWindow> prompt,
                          Action<string> setBusy,
                          Action clearBusy)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
            Keys = device;   // DeviceManager implements IReadOnlyKeyState
            _log = log;
            _prompt = prompt;
            _setBusy = setBusy;
            _clearBusy = clearBusy;
        }

        public void Log(string level, string message) => _log?.Invoke(level, message);

        public void SetBusy(string command) => _setBusy?.Invoke(command);

        public void ClearBusy() => _clearBusy?.Invoke();

        public AlertWindow ShowBlockingPrompt(string header, string message)
            => _prompt?.Invoke(header, message);
    }
}
