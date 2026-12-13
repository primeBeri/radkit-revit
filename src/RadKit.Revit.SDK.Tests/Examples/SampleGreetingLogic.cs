using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.SDK.Tests.Examples;

/// <summary>
/// Worked example of a command's <b>business logic</b> as a Revit-free core: it takes the
/// headless-safe SDK abstractions (<see cref="IRadKitUiService"/>, <see cref="IRadKitLogger"/>) plus
/// plain primitives, so the RadKit.Revit.SDK.Testing fakes can drive it end-to-end with no Revit and
/// no WPF.
/// </summary>
/// <remarks>
/// The imperative shell (a <c>RadKitCommandBase</c> subclass, verified in Revit) stays tiny and
/// extracts everything Revit-typed into primitives before calling the core:
/// <code>
/// protected override Result Run(ExternalCommandData data)
/// {
///     return SampleGreetingLogic.Execute(Context.HasActiveDocument, Ui, Log) switch
///     {
///         GreetingOutcome.Completed => Result.Succeeded,
///         _                         => Result.Cancelled,
///     };
/// }
/// </code>
/// Note the core takes <c>bool hasActiveDocument</c> — a primitive — rather than the
/// <see cref="IRevitCommandContext"/>: the shell reads <c>Context.HasActiveDocument</c>. This keeps
/// the core free of any Revit-typed signature, which is what makes it constructible and runnable in
/// the headless runner (see <c>.claude/rules/testing.md</c>).
/// </remarks>
internal static class SampleGreetingLogic
{
    public static GreetingOutcome Execute(bool hasActiveDocument, IRadKitUiService ui, IRadKitLogger log)
    {
        if (!hasActiveDocument)
        {
            log.Warning("Greeting skipped — no active document.");
            return GreetingOutcome.NoDocument;
        }

        var name = ui.AskForString("Your name?");
        if (string.IsNullOrWhiteSpace(name))
            return GreetingOutcome.Cancelled;

        if (!ui.Confirm($"Greet {name}?"))
            return GreetingOutcome.Cancelled;

        log.Info("Greeted {Name}", name);
        return GreetingOutcome.Completed;
    }
}

/// <summary>Revit-free outcome of <see cref="SampleGreetingLogic.Execute"/> (the shell maps it to a Revit <c>Result</c>).</summary>
internal enum GreetingOutcome
{
    /// <summary>The greeting ran to completion.</summary>
    Completed,
    /// <summary>The user cancelled (no name, or declined the confirmation).</summary>
    Cancelled,
    /// <summary>There was no active document.</summary>
    NoDocument,
}
