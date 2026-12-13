using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The command class backing a "pool exhausted" placeholder ribbon button (TASK-036). When a
/// <see cref="ProxyTypePool"/> command/link pool is exhausted, <see cref="Ribbon.RibbonBuilder"/>
/// renders a greyed placeholder pointing at this single shared class instead of consuming a slot.
/// The placeholder is permanently disabled via <see cref="NeverAvailable"/>, so this normally never
/// runs; <see cref="Execute"/> is a defensive fallback that explains the condition if it ever does.
/// </summary>
/// <remarks>
/// This is a standalone class in Core.dll, <b>not</b> a pooled slot type — every placeholder shares
/// it, so rendering one costs zero proxy slots.
/// </remarks>
[Transaction(TransactionMode.Manual)]
internal sealed class PoolExhaustedCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        TaskDialog.Show(
            "RAD·kit",
            "This button is unavailable: the RAD·kit proxy-slot pool is exhausted, so no command " +
            "slot could be assigned. Reduce the number of ribbon buttons across loaded modules, or " +
            "increase the pool size in RadKitProxySlots.cs.");
        return Result.Cancelled;
    }
}

/// <summary>
/// An availability rule that is always unavailable — used to keep a "pool exhausted" placeholder
/// button (see <see cref="PoolExhaustedCommand"/>) permanently greyed. Disabling through
/// <c>AvailabilityClassName</c> is the framework's proven mechanism (<c>RibbonItem.Enabled</c> is
/// unused and unverified in Revit's host); a single shared class costs zero proxy slots.
/// </summary>
internal sealed class NeverAvailable : IExternalCommandAvailability
{
    public bool IsCommandAvailable(UIApplication applicationData, CategorySet selectedCategories) => false;
}
