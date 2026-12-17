using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// What the Updates window applies (TASK-160): one item per offered row, Core first, in the plan's order. The rows that
/// can be installed now start checked; a module waiting for the Core restart is listed but can never be checked.
/// WPF-free, so the window is a thin shell over it and the choices are headless-tested (<c>UpdateSelectionTests</c>).
/// </summary>
internal sealed class UpdateSelection
{
    /// <summary>One row of the window.</summary>
    internal sealed class Item
    {
        internal Item(UpdateRow row, bool isChecked)
        {
            Row = row;
            Checked = isChecked;
        }

        public UpdateRow Row { get; }

        /// <summary>False for a module waiting for the Core restart: it is listed, never applied in this session.</summary>
        public bool Checkable => !Row.AfterCoreRestart;

        public bool Checked { get; internal set; }
    }

    /// <param name="onlyModule">Opened for one module (a Module Management row's Update action): only its row starts
    /// checked, and none when it has no update to install now or its version stopped Revit here (TASK-291).</param>
    public UpdateSelection(UpdatePlan plan, Guid? onlyModule = null)
    {
        Items = plan.Rows
            .Select(row => new Item(row, !row.AfterCoreRestart && (onlyModule is { } guid
                ? row.Module?.Guid == guid && row.StoppedRevitHere is null
                : row.SelectedByDefault)))
            .ToList();
    }

    public IReadOnlyList<Item> Items { get; }

    /// <summary>The rows Update applies, in order.</summary>
    public IReadOnlyList<UpdateRow> Selected => Items.Where(i => i.Checked).Select(i => i.Row).ToList();

    /// <summary>A checked Active module is unloaded and reloaded by the update: the window asks the user to save first.</summary>
    public bool UnloadsActiveModules => Items.Any(i => i.Checked && i.Row.State is ModuleState.Active);

    public void Set(Item item, bool value)
    {
        if (item.Checkable)
            item.Checked = value;
    }

    public void SetAll(bool value)
    {
        foreach (var item in Items)
            Set(item, value);
    }
}
