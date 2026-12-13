using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Ui;

namespace TemplateAuthor.Modules.TemplateModule.Commands;

/// <summary>
/// The Hello command's functional core: every decision the command makes, with no Revit type in its signature, so the
/// headless tests run it with RadKit.Revit.SDK.Testing's fakes. <see cref="HelloCommand"/> is the thin shell that
/// reads Revit, calls this and writes the result.
/// </summary>
/// <remarks>
/// The core returns what to write rather than taking the output channel, which keeps its tests to one assertion
/// per outcome. A core may take <c>IOutputChannel</c> instead: tests then pass the SDK's headless
/// <c>FakeOutputChannel</c> and assert on its entries.
/// </remarks>
internal static class HelloLogic
{
    public static HelloResult Execute(string? documentTitle, IRadKitUiService ui, IRadKitLogger log)
    {
        var name = ui.AskForString("What's your name?", title: "Hello")?.Trim();
        if (string.IsNullOrEmpty(name))
            return new HelloResult(HelloOutcome.Cancelled, null);

        log.Info("Greeted {Name}", name);
        return new HelloResult(HelloOutcome.Greeted, documentTitle is null
            ? $"Hello, {name}. No document is open."
            : $"Hello, {name}. The active document is {documentTitle}.");
    }
}

/// <summary>What <see cref="HelloLogic.Execute"/> decided: the outcome, and the greeting to write when there is one.</summary>
internal sealed record HelloResult(HelloOutcome Outcome, string? Greeting);

/// <summary>The outcome of <see cref="HelloLogic.Execute"/>, which the shell maps to a Revit <c>Result</c>.</summary>
internal enum HelloOutcome
{
    /// <summary>The user gave a name and was greeted.</summary>
    Greeted,

    /// <summary>The user gave no name, or closed the dialog.</summary>
    Cancelled,
}
