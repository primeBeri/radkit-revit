using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// Runs a module's command inside Revit, from an in-Revit test, as the RAD·kit proxy would: it gives a
/// <see cref="RadKitCommandBase"/> command its output channel, logger, services and context, then calls
/// <see cref="IExternalCommand.Execute"/>.
/// </summary>
/// <remarks>
/// <para>
/// In-Revit only: call it from a test that a Revit test runner (such as ricaun.RevitTest) runs inside
/// Revit, passing the <see cref="UIApplication"/> the runner gives the test. Set
/// <c>&lt;RadKitInRevitTests&gt;true&lt;/RadKitInRevitTests&gt;</c> in the test project for the runner settings this
/// package supplies.
/// </para>
/// <para>
/// Unlike the proxy, an exception the command throws reaches the test, the document is active only through
/// the command's <c>Context</c>, transactions aren't real, and a save the command makes is refused unless
/// <see cref="CommandRunOptions.AllowSaves"/> is set (<see cref="RevitSaveGuard"/>). See
/// <c>docs/conventions/integration-testing.md</c> › <i>In-Revit tests in a module repository</i>.
/// </para>
/// <para>
/// It needs no RAD·kit Core: only this package and <c>RadKit.Revit.SDK</c>. When RAD·kit is installed,
/// the command binds to the installed SDK, so test against a RAD·kit at least as new as your SDK package.
/// </para>
/// <code>
/// var run = RevitCommandRunner.Run(new CountWallsCommand(), uiApplication,
///     new CommandRunOptions { Document = doc });
/// Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
/// Assert.That(run.Output.Lines, Does.Contain("12 walls"));
/// </code>
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "In-Revit only: it names Revit types, so the headless tier can't run it. CommandRunnerIntegrationTests covers it inside Revit, which CI can't run (TASK-184).")]
public static class RevitCommandRunner
{
    /// <summary>
    /// Runs <paramref name="command"/> once and returns what it did. A command that is not a
    /// <see cref="RadKitCommandBase"/> (any other <see cref="IExternalCommand"/>) is executed without the
    /// RAD·kit services, as Revit would run it. Exceptions the command throws propagate to the test, wrapped
    /// when the runner refused a save first (below).
    /// </summary>
    /// <param name="command">A new command instance; Revit creates one per run, so don't reuse it.</param>
    /// <param name="uiApplication">The running Revit, as the test runner provides it.</param>
    /// <param name="options">Optional: the document, services, context and command data.</param>
    /// <returns>The command's result, message and the fakes it wrote to.</returns>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="command"/> or <paramref name="uiApplication"/> is null.</exception>
    /// <exception cref="T:System.ArgumentException">
    /// <see cref="CommandRunOptions.Services"/> has a logger that is not a <see cref="FakeRadKitLogger"/>.
    /// </exception>
    /// <exception cref="T:System.InvalidOperationException">
    /// <see cref="CommandRunOptions.WithCommandData"/> is set, and this Revit's <c>ExternalCommandData</c> can't be created;
    /// or the runner refused a save and the command then threw (the command's exception is the
    /// <see cref="Exception.InnerException"/>); or Revit did not let the runner refuse a save.
    /// </exception>
    public static CommandRun Run(IExternalCommand command, UIApplication uiApplication, CommandRunOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(uiApplication);
        options ??= new CommandRunOptions();

        var services = options.Services ?? new FakeRadKitServiceProvider();
        var log = services.Logger as FakeRadKitLogger ?? throw new ArgumentException(
            "CommandRunOptions.Services.Logger must be a FakeRadKitLogger, so the run can return what the command logged.",
            nameof(options));
        var output = new FakeOutputChannel();
        var context = options.Context ?? new FakeRevitCommandContext();
        context.SetUiApplication(uiApplication);
        if (options.Document is not null)
            context.SetActiveDocument(new UIDocument(options.Document));

        if (command is IRadKitCommandInitializer initializer)
            initializer.Initialize(output, log, services, context);

        var data = options.WithCommandData ? CreateCommandData(uiApplication) : null;
        var message = string.Empty;
        var elements = new ElementSet();
        // Refuse saves unless the test allows them (TASK-322): on Revit 2027, which has no Viewer mode, a save would
        // write the model.
        var guard = options.AllowSaves ? null : RevitSaveGuard.Install(uiApplication);
        Result result;
        try
        {
            result = command.Execute(data!, ref message, elements);
        }
        catch (Exception ex) when (guard is { RefusedSaves.Count: > 0 })
        {
            throw new InvalidOperationException(
                $"The runner refused the command's {string.Join(", ", guard.RefusedSaves)}, and the command then threw. " +
                $"To test a command that saves, set {nameof(CommandRunOptions)}.{nameof(CommandRunOptions.AllowSaves)} and run " +
                "it on a copy of the model.", ex);
        }
        finally
        {
            guard?.Dispose();
        }

        if (guard is { NotRefused.Count: > 0 })
        {
            throw new InvalidOperationException(
                $"The command's {string.Join(", ", guard.NotRefused)} went through: Revit did not let the runner refuse it. " +
                $"In-Revit tests must not save a model; to test a command that saves, set {nameof(CommandRunOptions)}." +
                $"{nameof(CommandRunOptions.AllowSaves)} and run it on a copy of the model.");
        }

        return new CommandRun(result, message, elements, output, log, context, guard is null ? [] : [.. guard.RefusedSaves]);
    }

    private static ExternalCommandData CreateCommandData(UIApplication uiApplication)
    {
        ExternalCommandData data;
        try
        {
            data = (ExternalCommandData)Activator.CreateInstance(typeof(ExternalCommandData), nonPublic: true)!;
        }
        catch (Exception ex) when (ex is MissingMethodException or MemberAccessException)
        {
            throw new InvalidOperationException(
                "This Revit's ExternalCommandData can't be created outside Revit's own dispatch. Run the command " +
                "without CommandRunOptions.WithCommandData, and have it read Revit through its Context.", ex);
        }

        data.Application = uiApplication;
        data.JournalData = new Dictionary<string, string>();
        return data;
    }
}

/// <summary>What one <see cref="RevitCommandRunner.Run"/> of a command did.</summary>
/// <remarks>In-Revit only: it names Revit types.</remarks>
[ExcludeFromCodeCoverage(Justification = "In-Revit only: it names Revit types, so the headless tier can't run it. CommandRunnerIntegrationTests covers it inside Revit, which CI can't run (TASK-184).")]
public sealed class CommandRun
{
    internal CommandRun(
        Result result, string message, ElementSet elements,
        FakeOutputChannel output, FakeRadKitLogger log, FakeRevitCommandContext context, IReadOnlyList<string> refusedSaves)
    {
        Result = result;
        Message = message;
        Elements = elements;
        Output = output;
        Log = log;
        Context = context;
        RefusedSaves = refusedSaves;
    }

    /// <summary>The result the command returned.</summary>
    public Result Result { get; }

    /// <summary>
    /// The message the command set, which Revit would show the user. For a <see cref="RadKitCommandBase"/>
    /// command it is the <c>ErrorMessage</c> of a failed run; empty when the command set none.
    /// </summary>
    public string Message { get; }

    /// <summary>The element set the command could add to, which Revit highlights after a failed run.</summary>
    public ElementSet Elements { get; }

    /// <summary>Everything the command wrote to its <c>Output</c>.</summary>
    public FakeOutputChannel Output { get; }

    /// <summary>Everything the command wrote to its <c>Log</c>.</summary>
    public FakeRadKitLogger Log { get; }

    /// <summary>The context the command ran with, including any transactions it ran.</summary>
    public FakeRevitCommandContext Context { get; }

    /// <summary>
    /// The saves the runner refused while the command ran, one line each (<see cref="RevitSaveGuard.RefusedSaves"/>);
    /// empty when the command saved nothing, or when <see cref="CommandRunOptions.AllowSaves"/> was set.
    /// </summary>
    public IReadOnlyList<string> RefusedSaves { get; }
}
