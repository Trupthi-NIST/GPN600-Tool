using System;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Spec-agnostic declaration of a single device command / test step.
    /// The concrete byte layout is supplied by <see cref="BuildBytes"/>, bound to a
    /// specific spec section when it is known. Until bound, <see cref="IsBound"/> is
    /// false and the UI renders the step disabled with <see cref="SpecRef"/> shown
    /// ("Awaiting spec ..."). This is the layer that lets modules be framed before the
    /// GPN600 command spec is fully pinned down — see the unified test-tool plan §4.
    /// </summary>
    public class CommandDescriptor
    {
        /// <summary>Stable identifier, e.g. "GetKeyCode".</summary>
        public string Id { get; set; }

        /// <summary>Human-readable label for the UI button.</summary>
        public string Label { get; set; }

        /// <summary>
        /// Spec citation, e.g. "ASL-NP-37625-01 §8.18.2 / 08-18-pin-operation-command.md".
        /// Shown in the UI so the operator can trace each step to the document.
        /// </summary>
        public string SpecRef { get; set; }

        /// <summary>
        /// Builds the command bytes to send. Null means the step is not yet bound to a
        /// concrete spec definition (renders disabled).
        /// </summary>
        public Func<byte[]> BuildBytes { get; set; }

        /// <summary>
        /// Optional: turns a raw response into a human-readable string for the log.
        /// </summary>
        public Func<byte[], string> ParseResponse { get; set; }

        /// <summary>Per-command timeout in milliseconds.</summary>
        public uint TimeoutMs { get; set; } = 5000;

        /// <summary>True once <see cref="BuildBytes"/> is supplied (spec is bound).</summary>
        public bool IsBound => BuildBytes != null;
    }
}
