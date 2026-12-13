using System.Diagnostics.CodeAnalysis;
using Autodesk.Revit.DB;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// Options for <see cref="RevitCommandRunner.Run"/>. Every option is optional; the defaults run the
/// command with no document, <see langword="null"/> <c>ExternalCommandData</c> and fresh fakes.
/// </summary>
/// <remarks>In-Revit only: it names Revit types, so construct it only inside a running Revit.</remarks>
[ExcludeFromCodeCoverage(Justification = "In-Revit only: it names Revit types, so the headless tier can't run it. CommandRunnerIntegrationTests covers it inside Revit, which CI can't run (TASK-184).")]
public sealed class CommandRunOptions
{
    /// <summary>
    /// The document the command sees as active through its <c>Context</c>, for example a
    /// <see cref="SampleModels"/> model opened with <c>Application.OpenDocumentFile</c>.
    /// <see langword="null"/> (the default) runs the command with no active document.
    /// </summary>
    public Document? Document { get; init; }

    /// <summary>
    /// When <see langword="true"/>, the command receives an <c>ExternalCommandData</c> whose
    /// <c>Application</c> is the running Revit's. The default, <see langword="false"/>, passes
    /// <see langword="null"/>, which is enough for a <see cref="RadKitCommandBase"/> command that works
    /// through <c>Context</c>.
    /// </summary>
    /// <remarks>
    /// Revit offers no public way to create <c>ExternalCommandData</c>, so the runner calls its non-public
    /// constructor. Use this only for a command that reads its <c>data</c> argument.
    /// </remarks>
    public bool WithCommandData { get; init; }

    /// <summary>
    /// The service provider the command receives, for example one with services registered through
    /// <see cref="FakeRadKitServiceProvider.Register{T}"/>. Its <see cref="FakeRadKitServiceProvider.Logger"/>
    /// becomes the command's <c>Log</c> and must be a <see cref="FakeRadKitLogger"/>, so the run can return
    /// it. <see langword="null"/> (the default) gives the command a fresh provider.
    /// </summary>
    public FakeRadKitServiceProvider? Services { get; init; }

    /// <summary>
    /// The command context to use, for example to set a selection with
    /// <see cref="FakeRevitCommandContext.SetSelectedIds"/>. The runner sets its <c>UIApplication</c>,
    /// and its active document when <see cref="Document"/> is set. <see langword="null"/> (the default)
    /// gives the command a fresh context.
    /// </summary>
    /// <remarks>
    /// To run a command that changes the model, pass a context with
    /// <see cref="FakeRevitCommandContext.UseRevitTransactions"/> set, and a <see cref="Document"/> you opened
    /// and close without saving: its <c>RunTransaction</c> then commits a real Revit transaction (TASK-239).
    /// </remarks>
    public FakeRevitCommandContext? Context { get; init; }

    /// <summary>
    /// When <see langword="true"/>, the runner lets the command save. The default, <see langword="false"/>, refuses
    /// every save, Save As and synchronise with central the command makes (<see cref="RevitSaveGuard"/>), and
    /// <see cref="CommandRun.RefusedSaves"/> lists them: on Revit 2027, which has no Viewer mode, a save would write
    /// the model.
    /// </summary>
    /// <remarks>
    /// Set it only for a command whose save you test, on a copy of the model. In Viewer mode (2025 and 2026 under this
    /// package's run settings) Revit refuses the save itself, so run such a test on a licensed Revit.
    /// </remarks>
    public bool AllowSaves { get; init; }
}
