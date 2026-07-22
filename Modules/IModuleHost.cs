using GPN600_001_Testtool.Models.Device;
using GPN600_001_Testtool.Views;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// The narrow surface a test module is allowed to touch. Routing all module access
    /// through this host keeps modules from reaching <c>NidecLibWrapper</c> directly and
    /// gives one place to swap logging / prompting. See the unified test-tool plan §3.2.
    /// </summary>
    public interface IModuleHost
    {
        /// <summary>Device orchestration: ExecuteCommand primitive plus the existing async flows.</summary>
        DeviceManager Device { get; }

        /// <summary>Read-only key state (which keys are loaded).</summary>
        IReadOnlyKeyState Keys { get; }

        /// <summary>Append a line to the shared log grid (level is the LogLevel name).</summary>
        void Log(string level, string message);

        /// <summary>Mark the shared status bar busy with the given command label (call at operation start).</summary>
        void SetBusy(string command);

        /// <summary>Return the shared status bar to idle (call at operation end, in a finally).</summary>
        void ClearBusy();

        /// <summary>Show a non-modal operator prompt (e.g. "swipe card"). Returns the window so the caller can close it.</summary>
        AlertWindow ShowBlockingPrompt(string header, string message);
    }
}
