using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace TemplateAuthor.Modules.TemplateModule.Commands;

/// <summary>
/// The Hello button (module.huml). A thin shell: it reads what it needs from Revit as plain values and leaves every
/// decision to <see cref="HelloLogic"/>. RadKitCommandBase supplies Output, Log, Ui, Services and Context, and its
/// Transaction attribute (Manual): don't add [Transaction] or [Regeneration] here.
/// </summary>
public sealed class HelloCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        var title = Context.HasActiveDocument ? Context.ActiveDocument?.Title : null;
        var hello = HelloLogic.Execute(title, Ui, Log);
        if (hello.Greeting is not null)
            Output.WriteLine(hello.Greeting);
        return hello.Outcome == HelloOutcome.Greeted ? Result.Succeeded : Result.Cancelled;
    }
}
