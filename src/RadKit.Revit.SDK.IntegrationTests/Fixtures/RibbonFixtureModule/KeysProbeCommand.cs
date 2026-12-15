using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace RadKit.Fixtures.RibbonFixtureModule;

/// <summary>
/// Integration-test command (TASK-351): records the modifier keys its context reports, so the dispatch test can prove
/// the keys the proxy read reach <c>Context.ModifierKeys</c>. Like <see cref="PingCommand"/>, it ignores its command data.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class KeysProbeCommand : RadKitCommandBase
{
    /// <summary>What the last run saw, as text (the test reads it by reflection across the module's load context).</summary>
    public static volatile string? Seen;

    protected override Result Run(ExternalCommandData data)
    {
        Seen = Context.ModifierKeys.ToString();
        return Result.Succeeded;
    }
}
