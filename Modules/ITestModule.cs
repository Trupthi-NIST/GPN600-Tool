using System.Windows.Controls;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// A self-contained test feature surfaced as one tab. The host iterates the modules
    /// the current build compiled in (see <see cref="ModuleRegistry"/>) and builds a tab
    /// per module. Modules are in-app (single assembly) but gated at build time per
    /// edition, so an external build physically lacks the excluded module types.
    /// </summary>
    public interface ITestModule
    {
        /// <summary>Stable identifier, e.g. "KmInjection".</summary>
        string ModuleId { get; }

        /// <summary>Tab caption.</summary>
        string TabHeader { get; }

        /// <summary>Spec section this module covers, shown as a subtitle/badge.</summary>
        string SpecReference { get; }

        /// <summary>Declarative command catalog (see <see cref="CommandCatalog"/>).</summary>
        CommandCatalog Catalog { get; }

        /// <summary>Builds the tab body. Called once when the tab is created.</summary>
        UserControl CreateView(IModuleHost host);

        /// <summary>Notifies the module of connection state changes so it can enable/disable controls.</summary>
        void OnConnectionChanged(bool isConnected);
    }
}
