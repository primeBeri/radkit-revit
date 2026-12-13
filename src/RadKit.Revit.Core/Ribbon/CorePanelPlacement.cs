using System;
using Serilog;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Where Core's own panel goes (TASK-216). Revit allows 20 custom tabs per session, shared by every add-in; when the
/// others have taken them, Revit refuses the RAD·kit tab and Core's buttons (Reload Modules, Modules, Output Log, About)
/// go in a <see cref="FallbackPanelName"/> panel on the Add-Ins tab instead of disappearing.
/// </summary>
internal static class CorePanelPlacement
{
    /// <summary>Core's panel name on the Add-Ins tab, where "Core" would not say whose it is.</summary>
    public const string FallbackPanelName = "RAD·kit";

    /// <summary>
    /// Creates <paramref name="tabName"/> through <paramref name="createTab"/>. True when the tab exists afterwards
    /// (created now, or already there); false, with one Warning naming the limit, when Revit refuses it. Any other
    /// failure propagates to the isolated start-up step.
    /// </summary>
    public static bool TryCreateCoreTab(Action<string> createTab, string tabName)
    {
        try
        {
            createTab(tabName);
            return true;
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            return true; // it exists already
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            Log.Warning("Core: {Reason}, so Core's buttons are in panel {PanelName} on the Add-Ins tab instead",
                PanelPlan.TabLimitReason(tabName) + " (other add-ins' tabs count against it)", FallbackPanelName);
            return false;
        }
    }
}
