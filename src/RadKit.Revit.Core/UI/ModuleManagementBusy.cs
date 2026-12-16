using System;
using System.Collections.Generic;
using System.Windows;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Module Management's one operation at a time (TASK-368): entering refuses a second operation and greys out the top bar
/// and every row's buttons, so nothing looks clickable while an operation, or a dialog it shows, is up. Dialogs owned by
/// Revit's window leave this one clickable, so the look is not only cosmetic. Only the containers are switched: a button
/// disabled by its own rule (Update all with nothing to update) stays so after <see cref="Exit"/>.
/// </summary>
/// <param name="topBar">The sorts, Add, Reload all and Update all.</param>
/// <param name="rowPanels">The rows' button panels as they are at each call: an operation may rebuild them.</param>
internal sealed class ModuleManagementBusy(UIElement topBar, Func<IEnumerable<UIElement>> rowPanels)
{
    /// <summary>True from a successful <see cref="TryEnter"/> to its <see cref="Exit"/>.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Starts an operation and greys the window's buttons out; false, and nothing changes, while one runs.</summary>
    public bool TryEnter()
    {
        if (IsBusy)
            return false;
        IsBusy = true;
        SetEnabled(false);
        return true;
    }

    /// <summary>Ends the operation: the top bar and the rows as they are now are enabled again.</summary>
    public void Exit()
    {
        IsBusy = false;
        SetEnabled(true);
    }

    private void SetEnabled(bool enabled)
    {
        topBar.IsEnabled = enabled;
        foreach (var panel in rowPanels())
            panel.IsEnabled = enabled;
    }
}
