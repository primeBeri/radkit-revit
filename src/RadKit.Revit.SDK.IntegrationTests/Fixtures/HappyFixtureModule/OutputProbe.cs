using RadKit.Revit.SDK;

namespace RadKit.Fixtures.HappyFixtureModule;

/// <summary>
/// A module-assembly core writing an element link through <see cref="IOutputChannel"/>, compiled with Revit
/// references: the headless suite JIT-compiles this call site with no RevitAPI.dll to load (TASK-186), proving the
/// pattern the docs recommend. Never called in Revit.
/// </summary>
public static class OutputProbe
{
    public static void WriteLink(IOutputChannel output) => output.WriteElementLink(42L, "wall");
}
