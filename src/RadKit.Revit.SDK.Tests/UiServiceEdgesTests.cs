using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.SDK.Testing;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-087: <see cref="IRadKitUiService.Choose"/>, <see cref="IRadKitUiService.PickFile"/> and
/// <see cref="IRadKitUiService.PickFolder"/>. They are default interface members that answer "cancelled", so an
/// implementer written before them keeps compiling; the fake scripts them, and the null service cancels.
/// </summary>
public sealed class UiServiceEdgesTests
{
    /// <summary>An implementer of only the members that are abstract, as one written before TASK-087 is.</summary>
    private sealed class OlderImplementer : IRadKitUiService
    {
        public IReadOnlyList<T>? SelectFromList<T>(SelectFromListOptions<T> options) => null;
        public bool Confirm(string message, string title = "RAD·kit", string okText = "OK", string cancelText = "Cancel") => false;
        public void Alert(string message, string title = "RAD·kit") { }
        public string? AskForString(string prompt, string? initial = null, string title = "RAD·kit") => null;
        public T? AskForOneItem<T>(IReadOnlyList<T> items, Func<T, string>? display = null, string title = "RAD·kit",
            string? prompt = null) => default;
        public double? AskForNumber(double min, double max, double initial, string title = "RAD·kit", string? prompt = null)
            => null;
        public IProgressScope BeginProgress(string title, int max, bool cancellable = false, bool indeterminate = false)
            => NullRadKitUiService.Instance.BeginProgress(title, max);
    }

    [Fact]
    public void AnImplementerThatDoesNotOverrideThem_AnswersEachAsCancelled()
    {
        IRadKitUiService ui = new OlderImplementer();

        Assert.Null(ui.Choose("Next?", ["Export", "Print"]));
        Assert.Null(ui.PickFile("Workbooks (*.xlsx)|*.xlsx"));
        Assert.Null(ui.PickFolder());
    }

    [Fact]
    public void TheNullService_AnswersEachAsCancelled()
    {
        IRadKitUiService ui = NullRadKitUiService.Instance;

        Assert.Null(ui.Choose("Next?", ["Export"]));
        Assert.Null(ui.PickFile());
        Assert.Null(ui.PickFolder());
    }

    [Fact]
    public void AChoice_ConvertsFromText_AndCarriesAnOptionalDetail()
    {
        UiChoice plain = "Export";
        var detailed = new UiChoice("Print", "to the default printer");

        Assert.Equal("Export", plain.Text);
        Assert.Null(plain.Detail);
        Assert.Equal("to the default printer", detailed.Detail);
    }

    [Fact]
    public void TheFake_AnswersChooseFromItsScript_ThenItsDefault_AndRecordsThePrompt()
    {
        var ui = new FakeRadKitUiService { ChooseDefault = 0 };
        ui.ChooseResults.Enqueue(1);
        ui.ChooseResults.Enqueue(null);

        Assert.Equal(1, ui.Choose("First?", ["a", "b"]));
        Assert.Null(ui.Choose("Second?", ["a", "b"]));
        Assert.Equal(0, ui.Choose("Third?", ["a", "b"]));

        Assert.Equal(
            [new FakeUiCall("Choose", "First?"), new FakeUiCall("Choose", "Second?"), new FakeUiCall("Choose", "Third?")],
            ui.Calls);
    }

    [Fact]
    public void TheFake_CancelsChooseByDefault()
        => Assert.Null(new FakeRadKitUiService().Choose("Next?", ["a"]));

    [Fact]
    public void TheFake_AnswersThePickersFromTheirScripts_ThenTheirDefaults_AndRecordsTheTitles()
    {
        var ui = new FakeRadKitUiService { PickFileDefault = @"C:\default.xlsx", PickFolderDefault = null };
        ui.PickFileResults.Enqueue(@"C:\Jobs\rooms.xlsx");
        ui.PickFolderResults.Enqueue(@"C:\Jobs");

        Assert.Equal(@"C:\Jobs\rooms.xlsx", ui.PickFile(title: "Open rooms"));
        Assert.Equal(@"C:\default.xlsx", ui.PickFile());
        Assert.Equal(@"C:\Jobs", ui.PickFolder("Export to"));
        Assert.Null(ui.PickFolder());

        Assert.Equal(
            [new FakeUiCall("PickFile", "Open rooms"), new FakeUiCall("PickFile", "Open"),
             new FakeUiCall("PickFolder", "Export to"), new FakeUiCall("PickFolder", "Select a folder")],
            ui.Calls);
    }

    [Fact]
    public void TheFake_CancelsThePickersByDefault()
    {
        var ui = new FakeRadKitUiService();

        Assert.Null(ui.PickFile());
        Assert.Null(ui.PickFolder());
    }

    // ---- RAD·kit's own service checks its arguments before building a window. RadKitUiService itself cannot load
    // headless (its Revit-typed overrides need RevitAPI), so the check lives in the WPF-only ChooseWindow it calls. ----

    [Fact]
    public void RadKitsChooser_RejectsAnEmptyChoiceList_BeforeShowingAnything()
        => Assert.Throws<ArgumentException>(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments("Next?", []));

    [Fact]
    public void RadKitsChooser_RejectsANullPromptListOrChoice()
    {
        Assert.Throws<ArgumentNullException>(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments(null!, ["a"]));
        Assert.Throws<ArgumentNullException>(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments("Next?", null!));
        Assert.Throws<ArgumentException>(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments("Next?", ["a", null!]));
        Assert.Throws<ArgumentException>(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments("Next?", [new UiChoice(null!)]));
    }

    [Fact]
    public void RadKitsChooser_AcceptsOneOrMoreChoices()
        => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments("Next?", ["a", new UiChoice("b", "detail")]);

    // ---- docs/conventions/command-authoring.md, "IRadKitUiService members": the guide's example, verbatim ----

    public static (int What, string Folder)? AskForExport(IRadKitUiService ui)
    {
        var what = ui.Choose("Export what?", ["Sheets", new UiChoice("Views", "every view placed on a sheet")]);
        if (what is null)
            return null; // cancelled
        var folder = ui.PickFolder("Export to");
        return folder is null ? null : (what.Value, folder);
    }
    // ---- end of the example ----

    [Fact]
    public void TheGuidesExample_IsThisCode()
    {
        var guide = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "docs", "conventions", "command-authoring.md"));
        var section = guide.IndexOf("### `IRadKitUiService` members", StringComparison.Ordinal);
        var start = guide.IndexOf("```csharp", section, StringComparison.Ordinal) + "```csharp".Length;
        var shown = guide[start..guide.IndexOf("```", start, StringComparison.Ordinal)];

        var source = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.SDK.Tests", "UiServiceEdgesTests.cs"));
        var from = source.IndexOf("public static (int What, string Folder)? AskForExport", StringComparison.Ordinal);
        var tested = source[from..source.IndexOf("// ---- end of the example", StringComparison.Ordinal)];

        Assert.True(Lines(shown).SequenceEqual(Lines(tested)),
            "docs/conventions/command-authoring.md's UI-service example and AskForExport in UiServiceEdgesTests.cs differ: " +
            "change both together, so the guide shows code that compiles and runs.");
    }

    private static IEnumerable<string> Lines(string text)
        => text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);

    // ---- the fake rejects what RAD·kit's service rejects, so a module's test fails where Revit would (Pass 1, I3) ----

    [Fact]
    public void TheFake_RejectsAChoiceListRadKitWouldReject()
    {
        var ui = new FakeRadKitUiService();

        Assert.Throws<ArgumentException>(() => ui.Choose("Next?", []));
        Assert.Throws<ArgumentNullException>(() => ui.Choose("Next?", null!));
        Assert.Throws<ArgumentNullException>(() => ui.Choose(null!, ["a"]));
        Assert.Throws<ArgumentException>(() => ui.Choose("Next?", [new UiChoice(null!)]));
    }

    [Fact]
    public void TheFake_RefusesAScriptedIndexOutsideTheChoices()
    {
        var ui = new FakeRadKitUiService();
        ui.ChooseResults.Enqueue(2);

        var ex = Assert.Throws<InvalidOperationException>(() => ui.Choose("Next?", ["a", "b"]));
        Assert.Contains("2", ex.Message);
    }

    public static TheoryData<string, UiChoice[]?, Type> BadChooseArguments => new()
    {
        { null!, ["a"], typeof(ArgumentNullException) },
        { "Next?", null, typeof(ArgumentNullException) },
        { "Next?", [], typeof(ArgumentException) },
        { "Next?", ["a", null!], typeof(ArgumentException) },
        { "Next?", [new UiChoice(null!)], typeof(ArgumentException) },
    };

    [Theory]
    [MemberData(nameof(BadChooseArguments))]
    public void TheFakeAndRadKitsChooser_RejectTheSameChoiceArguments(string prompt, UiChoice[]? choices, Type expected)
    {
        var fake = Record.Exception(() => new FakeRadKitUiService().Choose(prompt, choices!));
        var core = Record.Exception(() => RadKit.Revit.Core.UI.ChooseWindow.CheckArguments(prompt, choices!));

        Assert.IsType(expected, fake, exactMatch: true);
        Assert.IsType(expected, core, exactMatch: true);
    }

    [Theory]
    [InlineData("Open rooms")]                  // a title passed where the filter goes
    [InlineData("Workbooks (*.xlsx)|*.xlsx|All")] // an odd number of parts
    public void TheFake_RejectsAFilterRadKitWouldReject(string filter)
        => Assert.Throws<ArgumentException>(() => new FakeRadKitUiService().PickFile(filter));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("|*.xlsx")] // WPF accepts a pair with no label, so the fake does too
    [InlineData("Workbooks (*.xlsx)|*.xlsx")]
    [InlineData("Workbooks (*.xlsx)|*.xlsx|All files (*.*)|*.*")]
    public void TheFake_AcceptsAWellFormedFilter(string? filter)
        => Assert.Null(new FakeRadKitUiService().PickFile(filter));

    // ---- a start folder the Windows dialogs would throw on is ignored (Pass 1, I2) ----

    [Fact]
    public void AStartFolder_IsUsedOnlyWhenItIsAFullPathThatExists()
    {
        var existing = Path.GetTempPath();
        var file = Path.GetTempFileName();
        try
        {
            Assert.Equal(existing, RadKit.Revit.Core.UI.PickerFolder.Usable(existing));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable(null));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable(""));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable("relative\\folder"));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable(Path.Combine(existing, Guid.NewGuid().ToString("N"))));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable(file));
            Assert.Null(RadKit.Revit.Core.UI.PickerFolder.Usable("C:\\bad<>|name"));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void TheGuidesExample_ReturnsTheChoiceAndFolder_OrNullWhenEitherIsCancelled()
    {
        var answered = new FakeRadKitUiService();
        answered.ChooseResults.Enqueue(1);
        answered.PickFolderResults.Enqueue(@"C:\Out");
        var noFolder = new FakeRadKitUiService { ChooseDefault = 0 };

        Assert.Equal((1, @"C:\Out"), AskForExport(answered));
        Assert.Null(AskForExport(noFolder));
        Assert.Null(AskForExport(new FakeRadKitUiService()));
    }
}
