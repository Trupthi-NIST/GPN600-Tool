using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// A framed-but-not-yet-implemented module. Renders its header, spec reference, and the
    /// planned command steps as disabled rows ("Awaiting binding / hardware"), so the full
    /// test-tool surface is visible and navigable before each feature is built out. The
    /// concrete byte sequences and flows are bound later (unified plan Phase 4/5). This class
    /// is always compiled; the registry gates each stub TAB behind its MODULE_* symbol.
    /// </summary>
    public class StubModule : ITestModule
    {
        public string ModuleId { get; }
        public string TabHeader { get; }
        public string SpecReference { get; }
        public CommandCatalog Catalog { get; } = new CommandCatalog();

        private readonly string _note;
        private readonly string[] _plannedSteps;

        public StubModule(string id, string header, string spec, string note, string[] plannedSteps)
        {
            ModuleId = id;
            TabHeader = header;
            SpecReference = spec;
            _note = note;
            _plannedSteps = plannedSteps ?? new string[0];
            foreach (var step in _plannedSteps)
                Catalog.Add(new CommandDescriptor { Id = step, Label = step, SpecRef = spec, BuildBytes = null });
        }

        public UserControl CreateView(IModuleHost host)
        {
            var p = ModuleUi.Panel();
            p.Children.Add(ModuleUi.Header(TabHeader + "  (not yet implemented)", SpecReference));

            p.Children.Add(new TextBlock
            {
                Text = _note,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            if (_plannedSteps.Length > 0)
            {
                p.Children.Add(new TextBlock { Text = "Planned command steps:", FontWeight = FontWeights.SemiBold });
                foreach (var step in _plannedSteps)
                {
                    var b = new Button
                    {
                        Content = step + "  —  Awaiting binding / hardware",
                        IsEnabled = false,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 4, 0, 0),
                        Padding = new Thickness(12, 4, 12, 4),
                        Foreground = Brushes.Gray
                    };
                    p.Children.Add(b);
                }
            }

            return ModuleUi.Scroll(p);
        }

        public void OnConnectionChanged(bool isConnected) { /* stub: nothing to toggle */ }
    }
}
