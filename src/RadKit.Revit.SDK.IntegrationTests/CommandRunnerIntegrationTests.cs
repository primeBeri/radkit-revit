using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using NUnit.Framework;
using RadKit.Revit.SDK.Testing;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-184 AC#2-3: the in-Revit command harness module repositories use. These tests drive a command only
/// through SDK.Testing's public surface (no Core types), as a module repository's tests would.
/// </summary>
public class CommandRunnerIntegrationTests
{
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Transaction(TransactionMode.Manual)]
    private sealed class ProbeCommand : RadKitCommandBase
    {
        public bool DataWasNull { get; private set; }
        public UIApplication? DataApplication { get; private set; }
        public IRadKitServiceProvider? SeenServices { get; private set; }
        public IRadKitUiService? SeenUi { get; private set; }

        protected override Result Run(ExternalCommandData data)
        {
            DataWasNull = data is null;
            DataApplication = data?.Application;
            SeenServices = Services;
            SeenUi = Ui;
            Output.WriteLine($"Revit {Context.UiApplication.Application.VersionNumber}");
            Log.Info("probe ran");
            if (!Context.HasActiveDocument)
            {
                ErrorMessage = "No active document.";
                return Result.Failed;
            }
            Output.WriteLine($"Document {Context.ActiveDocument!.Title}");
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    private sealed class PlainCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            message = "plain";
            return Result.Cancelled;
        }
    }

    /// <summary>Adds a level through <c>Context.RunTransaction</c>, optionally throwing after the change (TASK-239).</summary>
    [Transaction(TransactionMode.Manual)]
    private sealed class AddLevelCommand : RadKitCommandBase
    {
        public const string LevelName = "RadKit TASK-239 level";
        public bool ThrowAfterTheChange { get; init; }
        public bool ActionRan { get; private set; }
        public TransactionStatus Status { get; private set; }

        protected override Result Run(ExternalCommandData data)
        {
            Status = Context.RunTransaction("Add level", doc =>
            {
                ActionRan = true;
                Level.Create(doc, 12.5).Name = LevelName;
                if (ThrowAfterTheChange)
                    throw new InvalidOperationException("thrown after the change");
            });
            return Result.Succeeded;
        }
    }

    /// <summary>TASK-045 AC#1: writes a line, then links the model's first level through <c>Output</c>.</summary>
    [Transaction(TransactionMode.Manual)]
    private sealed class LinkFirstLevelCommand : RadKitCommandBase
    {
        protected override Result Run(ExternalCommandData data)
        {
            var level = new FilteredElementCollector(Context.ActiveDocument!).OfClass(typeof(Level)).First();
            Output.WriteLine("First level:");
            Output.WriteElementLink(level.Id, level.Name);
            return Result.Succeeded;
        }
    }

    /// <summary>TASK-045 AC#2: acts on the selection in one transaction, and cancels if Revit rolled it back.</summary>
    [Transaction(TransactionMode.Manual)]
    private sealed class ActOnSelectionCommand : RadKitCommandBase
    {
        protected override Result Run(ExternalCommandData data)
        {
            var ids = Context.SelectedIds;
            if (ids.Count == 0)
            {
                // ErrorMessage reaches Revit only on Result.Failed; a cancel says why in Output.
                Output.WriteLine("Select something first.");
                return Result.Cancelled;
            }
            var status = Context.RunTransaction($"Act on {ids.Count} elements", _ => { });
            Output.WriteLine($"{ids.Count} selected; transaction {status}.");
            return status == TransactionStatus.Committed ? Result.Succeeded : Result.Cancelled;
        }
    }

    private static bool HasTheLevel(Document doc) =>
        new FilteredElementCollector(doc).OfClass(typeof(Level)).Any(e => e.Name == AddLevelCommand.LevelName);

    /// <summary>Runs <paramref name="test"/> on a copy of the sample model, closed without saving afterwards.</summary>
    private void WithSampleCopy(Action<Document> test)
    {
        // A copy, so a test neither depends on nor disturbs a test that opened the shared model itself.
        var copy = Path.Combine(Path.GetTempPath(), $"radkit-sample-{Guid.NewGuid():N}.rvt");
        File.Copy(SampleModels.Basic, copy);
        Document? doc = null;
        try
        {
            doc = _uiapp.Application.OpenDocumentFile(copy);
            test(doc);
        }
        finally
        {
            if (doc is { IsValidObject: true }) // a test may have closed it
                doc.Close(false);
            File.Delete(copy);
        }
    }

    /// <summary>Writes the modifier keys it sees (TASK-351).</summary>
    [Transaction(TransactionMode.Manual)]
    private sealed class ModifierKeysProbeCommand : RadKitCommandBase
    {
        protected override Result Run(ExternalCommandData data)
        {
            Output.WriteLine(Context.ModifierKeys.ToString());
            return Result.Succeeded;
        }
    }

    /// <summary>Changes the model, then saves it: a module command that saves (TASK-322).</summary>
    [Transaction(TransactionMode.Manual)]
    private sealed class SaveCommand : RadKitCommandBase
    {
        public bool CatchTheSaveFailure { get; init; }
        public bool Saved { get; private set; }
        public Exception? SaveFailure { get; private set; }

        protected override Result Run(ExternalCommandData data)
        {
            var doc = Context.ActiveDocument!;
            ChangeTheModel(doc);

            try
            {
                doc.Save();
                Saved = true;
                return Result.Succeeded;
            }
            catch (Exception ex) when (CatchTheSaveFailure)
            {
                SaveFailure = ex;
                return Result.Failed;
            }
        }
    }

    private static DateTime LastWritten(Document doc) => File.GetLastWriteTimeUtc(doc.PathName);

    // Viewer mode (2025 and 2026 under the harness) refuses a save itself, before Revit raises DocumentSaving, so the
    // guard sees nothing there. Revit 2027 has no Viewer mode: there the guard is what refuses it (TASK-322).
    private static bool ViewerModeRefused(Exception? ex) =>
        ex is Autodesk.Revit.Exceptions.InvalidOperationException && ex.Message.Contains("application mode");

    private static Exception? Attempt(Action save)
    {
        try { save(); return null; }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine($"TASK-322: the save threw {ex.GetType().FullName}: {ex.Message}");
            return ex;
        }
    }

    [Test]
    public void Run_ACommandThatSaves_IsRefused_TheFileIsUnchanged_AndTheRunNamesTheSave() => WithSampleCopy(doc =>
    {
        var before = LastWritten(doc);
        var command = new SaveCommand { CatchTheSaveFailure = true };

        var run = RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Document = doc });

        Assert.That(command.Saved, Is.False, "the save should be refused");
        Assert.That(LastWritten(doc), Is.EqualTo(before), "the file should not be written");
        if (ViewerModeRefused(command.SaveFailure))
        {
            Assert.That(run.RefusedSaves, Is.Empty, "Viewer mode refuses the save before the guard can see it");
            return;
        }
        Assert.That(run.RefusedSaves, Is.EqualTo(new[] { $"Save of '{doc.Title}'" }));
    });

    [Test]
    public void Run_ACommandWhoseRefusedSaveThrows_ThrowsNamingTheSaveAndAllowSaves() => WithSampleCopy(doc =>
    {
        var ex = Assert.Catch(() =>
            RevitCommandRunner.Run(new SaveCommand(), _uiapp, new CommandRunOptions { Document = doc }));

        if (ViewerModeRefused(ex))
            return; // Viewer mode's own exception: no guard refused anything, so the runner leaves it as it is
        Assert.That(ex, Is.TypeOf<InvalidOperationException>());
        Assert.That(ex!.Message, Does.Contain($"Save of '{doc.Title}'").And.Contain(nameof(CommandRunOptions.AllowSaves)));
        Assert.That(ex.InnerException, Is.Not.Null, "the command's own exception is kept");
    });

    [Test]
    public void Run_WithAllowSaves_RefusesNothing() => WithSampleCopy(doc =>
    {
        var command = new SaveCommand { CatchTheSaveFailure = true };

        var run = RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Document = doc, AllowSaves = true });

        Assert.That(run.RefusedSaves, Is.Empty);
        Assert.That(command.Saved || ViewerModeRefused(command.SaveFailure), Is.True,
            $"with no guard the save should go through, or meet Viewer mode: {command.SaveFailure}");
    });

    [Test]
    public void SaveGuard_RefusesSaveAndSaveAs_UntilItIsDisposed()
    {
        // Deleted only once the model is closed: a Save As that went through leaves the document open on this file.
        var other = Path.Combine(Path.GetTempPath(), $"radkit-saveas-{Guid.NewGuid():N}.rvt");
        try { WithSampleCopy(doc => GuardRefusesSaveAndSaveAs(doc, other)); }
        finally { File.Delete(other); }
    }

    private void GuardRefusesSaveAndSaveAs(Document doc, string other)
    {
        var before = LastWritten(doc);
        var expected = new List<string>();
        var guard = RevitSaveGuard.Install(_uiapp);
        try
        {
            if (!ViewerModeRefused(Attempt(() => doc.Save())))
                expected.Add($"Save of '{doc.Title}'");
            if (!ViewerModeRefused(Attempt(() => doc.SaveAs(other, new SaveAsOptions { OverwriteExistingFile = true }))))
                expected.Add($"Save As of '{doc.Title}'");

            Assert.That(guard.RefusedSaves, Is.EqualTo(expected));
            Assert.That(LastWritten(doc), Is.EqualTo(before), "the file should not be written");
            Assert.That(File.Exists(other), Is.False, "Save As should not write a file");
        }
        finally
        {
            guard.Dispose();
        }

        Attempt(() => doc.Save());
        Assert.That(guard.RefusedSaves, Is.EqualTo(expected), "a disposed guard should refuse nothing more");
    }

    private static int _levelsCreated;

    private static void ChangeTheModel(Document doc)
    {
        using var transaction = new Transaction(doc, "Change before saving");
        transaction.Start();
        Level.Create(doc, 84.0 + ++_levelsCreated);
        transaction.Commit();
    }

    /// <summary>
    /// Whether this Revit refuses saves itself (Viewer mode). Probed with an unguarded save of the caller's own copy,
    /// which on a licensed Revit writes it.
    /// </summary>
    private static bool InViewerMode(Document copy)
    {
        ChangeTheModel(copy);
        return ViewerModeRefused(Attempt(() => copy.Save()));
    }

    [Test]
    public void SaveGuard_RefusesTheSaveOfACloseThatSaves() => WithSampleCopy(doc =>
    {
        var path = doc.PathName;
        var viewerMode = InViewerMode(doc);
        var before = File.GetLastWriteTimeUtc(path);
        ChangeTheModel(doc);

        using var guard = RevitSaveGuard.Install(_uiapp);
        Attempt(() => doc.Close(true));

        Assert.That(File.GetLastWriteTimeUtc(path), Is.EqualTo(before), "the close should not write the file");
        if (!viewerMode)
            Assert.That(guard.RefusedSaves, Has.Count.EqualTo(1).And.Some.Contains("Save of"));
    });

    [Test]
    public void SaveGuard_RefusesAFamilyDocumentsSaveAs() => WithSampleCopy(doc =>
    {
        var viewerMode = InViewerMode(doc);
        var family = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().FirstOrDefault(f => f.IsEditable);
        Assert.That(family, Is.Not.Null, "the sample model should hold an editable family");
        var target = Path.Combine(Path.GetTempPath(), $"radkit-family-{Guid.NewGuid():N}.rfa");
        var familyDoc = doc.EditFamily(family!);
        try
        {
            using var guard = RevitSaveGuard.Install(_uiapp);
            Attempt(() => familyDoc.SaveAs(target));

            Assert.That(File.Exists(target), Is.False, "the family should not be written");
            if (!viewerMode)
                Assert.That(guard.RefusedSaves, Has.Count.EqualTo(1).And.Some.Contains("Save As of"));
        }
        finally
        {
            familyDoc.Close(false);
            File.Delete(target);
        }
    });

    [Test]
    public void Run_WithRevitTransactions_CommitsTheCommandsChange() => WithSampleCopy(doc =>
    {
        var command = new AddLevelCommand();
        var context = new FakeRevitCommandContext { UseRevitTransactions = true };

        var run = RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Document = doc, Context = context });

        Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
        Assert.That(command.Status, Is.EqualTo(TransactionStatus.Committed));
        Assert.That(HasTheLevel(doc), Is.True, "the level should be in the model after the commit");
        Assert.That(run.Context.TransactionsRun, Is.EqualTo(new[] { "Add level" }));
    });

    [Test]
    public void Run_WithRevitTransactions_RollsBackWhenTheActionThrows() => WithSampleCopy(doc =>
    {
        var command = new AddLevelCommand { ThrowAfterTheChange = true };
        var context = new FakeRevitCommandContext { UseRevitTransactions = true };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Document = doc, Context = context }));

        Assert.That(ex!.Message, Is.EqualTo("thrown after the change"), "the action's own exception reaches the test");
        Assert.That(command.ActionRan, Is.True);
        Assert.That(HasTheLevel(doc), Is.False, "the change should be rolled back");
        Assert.That(doc.IsModifiable, Is.False, "no transaction should be left open");
    });

    [Test]
    public void Run_WithRevitTransactions_AndNoDocument_Throws_WithoutRunningTheAction()
    {
        var command = new AddLevelCommand();
        var context = new FakeRevitCommandContext { UseRevitTransactions = true };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Context = context }));

        Assert.That(ex!.Message, Does.Contain("active document"));
        Assert.That(command.ActionRan, Is.False);
    }

    [Test]
    public void Run_WithNoDocument_ReturnsTheCommandsFailure_AndRecordsItsOutputAndLog()
    {
        var command = new ProbeCommand();

        var run = RevitCommandRunner.Run(command, _uiapp);

        Assert.That(run.Result, Is.EqualTo(Result.Failed));
        Assert.That(run.Message, Is.EqualTo("No active document."), "ErrorMessage should reach the run's message");
        Assert.That(command.DataWasNull, Is.True, "by default the command receives null ExternalCommandData");
        Assert.That(run.Output.Lines, Is.EqualTo(new[] { $"Revit {_uiapp.Application.VersionNumber}" }));
        Assert.That(run.Log.Entries.Select(e => e.Message), Does.Contain("probe ran"));
        Assert.That(run.Context.HasActiveDocument, Is.False);
        Assert.That(run.Elements, Is.Not.Null);
    }

    [Test]
    public void Run_WithCommandData_PassesAnInstanceCarryingTheApplication()
    {
        var command = new ProbeCommand();

        RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { WithCommandData = true });

        Assert.That(command.DataWasNull, Is.False, "WithCommandData should give the command an ExternalCommandData");
        Assert.That(command.DataApplication, Is.Not.Null);
        Assert.That(command.DataApplication!.Application.VersionNumber, Is.EqualTo(_uiapp.Application.VersionNumber));
    }

    [Test]
    public void Run_WithServices_GivesTheCommandThatProvider_AndItsLogger()
    {
        var log = new FakeRadKitLogger();
        var services = new FakeRadKitServiceProvider { Logger = log };
        var command = new ProbeCommand();

        var run = RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Services = services });

        Assert.That(command.SeenServices, Is.SameAs(services));
        Assert.That(run.Log, Is.SameAs(log), "the run's log is the provider's logger when one is given");
        Assert.That(log.Entries.Select(e => e.Message), Does.Contain("probe ran"));
    }

    [Test]
    public void Run_WithAUiServiceRegistered_UiIsThatService()
    {
        var ui = new FakeRadKitUiService();
        var services = new FakeRadKitServiceProvider().Register<IRadKitUiService>(ui);
        var command = new ProbeCommand();

        RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Services = services });

        Assert.That(command.SeenUi, Is.SameAs(ui));
    }

    /// <summary>
    /// TASK-185 (CQ-24): a command Revit runs directly, never initialised by the proxy, sees the null objects:
    /// a provider with no services, and a UI service that answers every prompt as cancelled.
    /// </summary>
    [Test]
    public void Execute_WithoutTheProxy_ServicesAndUiAreTheNullObjects()
    {
        var command = new ProbeCommand();
        var message = string.Empty;

        try { command.Execute(null!, ref message, new ElementSet()); }
        catch (InvalidOperationException) { /* the null context throws on UiApplication, after the probe */ }

        Assert.That(command.SeenServices, Is.SameAs(NullRadKitServiceProvider.Instance));
        Assert.That(command.SeenUi, Is.SameAs(NullRadKitUiService.Instance));
    }

    /// <summary>TASK-186: the ElementId overload is a default member that forwards to WriteElementLink(long).</summary>
    [Test]
    public void WriteElementLink_AnElementId_ForwardsItsValueToTheLongOverload()
    {
        var fake = new FakeOutputChannel();
        IOutputChannel output = fake;

        output.WriteElementLink(new ElementId(4242L), "Wall");
        output.WriteElementLink((ElementId)null!);

        Assert.That(fake.Entries.Select(e => e.ElementIdValue), Is.EqualTo(new long?[] { 4242L, ElementId.InvalidElementId.Value }));
        Assert.That(fake.Entries[0].Text, Is.EqualTo("Wall"));
    }

    [Test]
    public void Run_APlainExternalCommand_RunsWithoutInitialisation()
    {
        var run = RevitCommandRunner.Run(new PlainCommand(), _uiapp);

        Assert.That(run.Result, Is.EqualTo(Result.Cancelled));
        Assert.That(run.Message, Is.EqualTo("plain"));
    }

    [Test]
    public void Run_AgainstTheSampleModel_TheCommandSeesTheDocument() => WithSampleCopy(doc =>
    {
        var command = new ProbeCommand();

        var run = RevitCommandRunner.Run(command, _uiapp, new CommandRunOptions { Document = doc });

        Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
        // Revit hands out a new managed wrapper per call (UIDocument.Document), so compare the files.
        Assert.That(run.Context.ActiveDocument!.PathName, Is.EqualTo(doc.PathName));
        Assert.That(run.Output.Lines, Does.Contain($"Document {doc.Title}"));
    });

    [Test]
    public void Run_ACommandThatLinksAnElement_RecordsTheLineAndTheLink() => WithSampleCopy(doc =>
    {
        var level = new FilteredElementCollector(doc).OfClass(typeof(Level)).First();

        var run = RevitCommandRunner.Run(new LinkFirstLevelCommand(), _uiapp, new CommandRunOptions { Document = doc });

        Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
        Assert.That(run.Output.Lines, Does.Contain("First level:"));
        var link = run.Output.Entries.Single(e => e.ElementIdValue is not null);
        Assert.That(link.ElementIdValue, Is.EqualTo(level.Id.Value));
        Assert.That(link.Text, Is.EqualTo(level.Name));
    });

    [Test]
    public void Run_ThroughTheContextsSetHelpers_TheCommandSeesTheSelection_AndTheScriptedTransactionResult()
        => WithSampleCopy(doc =>
        {
            var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).ToElementIds();
            var context = new FakeRevitCommandContext();
            context.SetSelectedIds(levels);
            context.SetTransactionResult(TransactionStatus.RolledBack);

            var run = RevitCommandRunner.Run(new ActOnSelectionCommand(), _uiapp,
                new CommandRunOptions { Document = doc, Context = context });

            Assert.That(run.Result, Is.EqualTo(Result.Cancelled), run.Message);
            Assert.That(run.Output.Lines, Is.EqualTo(new[] { $"{levels.Count} selected; transaction RolledBack." }));
            Assert.That(context.TransactionsRun, Is.EqualTo(new[] { $"Act on {levels.Count} elements" }));
            Assert.That(context.HasActiveDocument, Is.True);
            Assert.That(context.ActiveDocument!.Title, Is.EqualTo(doc.Title));
        });

    [Test]
    public void Run_ThroughTheContextsSetHelpers_WithNoSelection_TheCommandAsksForOne()
    {
        var context = new FakeRevitCommandContext();

        var run = RevitCommandRunner.Run(new ActOnSelectionCommand(), _uiapp, new CommandRunOptions { Context = context });

        Assert.That(run.Result, Is.EqualTo(Result.Cancelled));
        Assert.That(run.Output.Lines, Is.EqualTo(new[] { "Select something first." }));
        Assert.That(context.TransactionsRun, Is.Empty);
    }

    [Test]
    public void RunTransaction_WithNoDocument_Throws_AsRadKitsContextDoes_WithoutRunningTheAction()
    {
        // TASK-045 (audit 03 CQ-26): the fake used to return Committed here, so a command missing its
        // HasActiveDocument guard passed its test and failed under RAD·kit.
        var context = new FakeRevitCommandContext();
        context.SetUiApplication(_uiapp);
        var ran = false;

        Assert.Throws<InvalidOperationException>(() => context.RunTransaction("Edit", _ => ran = true));
        Assert.That(ran, Is.False);
    }

    [Test]
    public void Run_WithTheFakesModifierKeys_TheCommandSeesThem_AndAPlainRunSeesNone()
    {
        // TASK-351: a module tests its Shift-click branch by setting the keys on the fake.
        var shift = RevitCommandRunner.Run(new ModifierKeysProbeCommand(), _uiapp, new CommandRunOptions
        {
            Context = new FakeRevitCommandContext { ModifierKeys = CommandModifierKeys.Shift | CommandModifierKeys.Control },
        });
        var plain = RevitCommandRunner.Run(new ModifierKeysProbeCommand(), _uiapp);

        Assert.That(shift.Output.Lines, Is.EqualTo(new[] { "Control, Shift" }));
        Assert.That(plain.Output.Lines, Is.EqualTo(new[] { "None" }));
    }

    [Test]
    public void ModifierKeys_OfTheNullContext_AndOfAnImplementationWithoutTheMember_AreNone()
    {
        // The default member keeps an implementation written before TASK-351 compiling, and reporting a plain click.
        Assert.That(NullRevitCommandContext.Instance.ModifierKeys, Is.EqualTo(CommandModifierKeys.None));
        IRevitCommandContext older = new ContextWithoutModifierKeys();
        Assert.That(older.ModifierKeys, Is.EqualTo(CommandModifierKeys.None));
    }

    /// <summary>An <see cref="IRevitCommandContext"/> as written before TASK-351: no <c>ModifierKeys</c>.</summary>
    private sealed class ContextWithoutModifierKeys : IRevitCommandContext
    {
        public bool HasActiveDocument => false;
        public UIApplication UiApplication => throw new InvalidOperationException();
        public UIDocument? ActiveUiDocument => null;
        public Document? ActiveDocument => null;
        public IReadOnlyCollection<ElementId> SelectedIds => Array.Empty<ElementId>();
        public Selection? Selection => null;
        public TransactionStatus RunTransaction(string name, Action<Document> action) => throw new InvalidOperationException();
    }
}
