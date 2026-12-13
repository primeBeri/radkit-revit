using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RadKit.Fixtures.RibbonFixtureModule;

/// <summary>
/// Integration-test command (TASK-027). It deliberately <b>ignores</b> its
/// <see cref="ExternalCommandData"/> and <see cref="ElementSet"/> so the dispatch test can invoke it
/// with <c>null</c> arguments (a real <c>ExternalCommandData</c> cannot be constructed outside Revit's
/// own dispatch loop). It sets <see cref="Ran"/> and returns a distinctive sentinel
/// <see cref="Result"/> so the test can prove the proxy resolved to <b>this</b> command and surfaced
/// its result.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class PingCommand : IExternalCommand
{
    /// <summary>Set to true when <see cref="Execute"/> runs — confirms dispatch reached this command.</summary>
    public static volatile bool Ran;

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        Ran = true;
        return Result.Cancelled; // sentinel — distinct from the default Succeeded
    }
}
