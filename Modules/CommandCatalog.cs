using System.Collections.Generic;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Ordered set of <see cref="CommandDescriptor"/> a module exposes. A module declares
    /// WHAT it does as a catalog; the bytes for each step are bound (or left unbound) per
    /// the current spec coverage.
    /// </summary>
    public class CommandCatalog
    {
        private readonly List<CommandDescriptor> _items = new List<CommandDescriptor>();

        public IReadOnlyList<CommandDescriptor> Items => _items;

        public CommandCatalog Add(CommandDescriptor descriptor)
        {
            _items.Add(descriptor);
            return this;
        }
    }
}
