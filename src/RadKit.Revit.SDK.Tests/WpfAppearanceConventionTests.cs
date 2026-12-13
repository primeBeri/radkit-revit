using System;
using System.IO;
using System.Linq;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// The WPF-UI appearance rule in <c>.claude/rules/wpf.md</c>, enforced (TASK-296): Revit never seeds WPF-UI's accent
/// palette, so a <c>ControlAppearance.Primary</c> button's text is unreadable against its background in both themes.
/// A source scan, since the dialogs are code-only WPF the headless tier cannot render.
/// </summary>
public sealed class WpfAppearanceConventionTests
{
    /// <summary>Split so this file does not match itself.</summary>
    private const string Primary = "ControlAppearance" + ".Primary";

    [Fact]
    public void NoCodeUsesControlAppearancePrimary()
    {
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        var offenders = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, number: index + 1)))
            .Where(l => CodeOf(l.line).Contains(Primary, StringComparison.Ordinal))
            .Select(l => $"{Path.GetRelativePath(src, l.file)}:{l.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            Primary + " renders unreadable text in Revit, which never seeds WPF-UI's accent palette. " +
            "Use Secondary, Info, Success, Caution or Danger (.claude/rules/wpf.md). Found at: " + string.Join(", ", offenders));
    }

    /// <summary>
    /// TASK-324: a coloured appearance needs DialogChrome's text and background together, or its text fails WCAG contrast
    /// in one theme or both. So no code outside <c>DialogChrome.cs</c> sets <c>Appearance</c> itself.
    /// </summary>
    [Fact]
    public void OnlyDialogChromeSetsAButtonsAppearance()
    {
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        var assignment = new System.Text.RegularExpressions.Regex(@"\bAppearance\s*=[^=>]");
        var offenders = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(file => Path.GetFileName(file) != "DialogChrome.cs")
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, number: index + 1)))
            .Where(l => assignment.IsMatch(CodeOf(l.line)))
            .Select(l => $"{Path.GetRelativePath(src, l.file)}:{l.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            "Set a WPF-UI button's appearance with DialogChrome.SetAppearance (or DialogChrome.Button), which pairs each " +
            "coloured appearance with text that meets 4.5:1 contrast (TASK-324). Found at: " + string.Join(", ", offenders));
    }

    /// <summary>
    /// TASK-297: <c>RadBorderBrush</c> is a border colour, about 2:1 on the background: text drawn in it is near-invisible.
    /// </summary>
    [Fact]
    public void NoTextIsDrawnInTheBorderBrush()
    {
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        var textInBorderBrush = new System.Text.RegularExpressions.Regex(@"ForegroundProperty\s*,[^;]*""RadBorderBrush""");
        var offenders = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, number: index + 1)))
            .Where(l => textInBorderBrush.IsMatch(CodeOf(l.line)))
            .Select(l => $"{Path.GetRelativePath(src, l.file)}:{l.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            "Text is drawn in RadBorderBrush, a border colour that fails contrast in both themes. Use RadDimmedForegroundBrush " +
            "for dimmed text (TASK-297). Found at: " + string.Join(", ", offenders));
    }

    /// <summary>
    /// TASK-312: WPF keeps every class of its own types it has shown until Revit exits, so a module that defines one (a
    /// window subclass, say) can't unload in session. The sample modules and the module template model the rule
    /// module authors get: build windows from a plain <c>Window</c>.
    /// </summary>
    [Fact]
    public void NoSampleModuleOrTemplateDefinesAWpfSubclass()
    {
        var offenders = SampleAndTemplateMatches(WpfSubclass);

        Assert.True(offenders.Count == 0,
            "A module class derives from a WPF type. WPF keeps such a class until Revit exits, so the module can't unload " +
            "and its in-session update or reload waits for a restart (TASK-312). Build the window from a plain Window in " +
            "code, as BetaModule's BetaWindow.Create does. Found at: " + string.Join(", ", offenders));
    }

    /// <summary>
    /// Where <paramref name="pattern"/> matches in the C# of <c>src/modules</c> and the module template's content, as
    /// <c>file:line</c>; the whole file is read with comments stripped, so a match may span lines.
    /// </summary>
    private static List<string> SampleAndTemplateMatches(System.Text.RegularExpressions.Regex pattern)
    {
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        return new[] { Path.Combine(src, "modules"), Path.Combine(src, "RadKit.Revit.Templates", "content") }
            .SelectMany(root => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .SelectMany(file =>
            {
                var code = string.Join("\n", File.ReadLines(file).Select(CodeOf));
                return pattern.Matches(code).Select(m =>
                    $"{Path.GetRelativePath(src, file)}:{code.AsSpan(0, m.Index).Count('\n') + 1}");
            })
            .ToList();
    }

    /// <summary>
    /// A class whose base is a WPF <c>DependencyObject</c> type, WPF-UI's <c>FluentWindow</c> or a behaviour: any name,
    /// generic or with a primary constructor, the base qualified or not.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex WpfSubclass = new(
        @"\bclass\s+\w+\s*(<[^>]*>)?\s*(\([^)]*\))?\s*:\s*([\w]+\.)*(Window|FluentWindow|UserControl|Page|ContentControl|" +
        @"Control|Panel|FrameworkElement|UIElement|Freezable|DependencyObject|Border|Decorator|ItemsControl|Grid|" +
        @"StackPanel|Button|Behavior)\b");

    [Theory]
    [InlineData("internal sealed class InfoWindow : Window")]
    [InlineData("class InfoWindow(string title) : System.Windows.Window")]
    [InlineData("class Host<T> : Wpf.Ui.Controls.FluentWindow")]
    [InlineData("class Pane\n    : UserControl")]
    [InlineData("class Hook : Behavior<Button>")]
    public void TheWpfSubclassPattern_FindsEachForm(string code) => Assert.Matches(WpfSubclass, code);

    [Theory]
    [InlineData("internal static class BetaWindow")]
    [InlineData("class WindowFactory : IWindowFactory")]
    [InlineData("var w = new Window { Title = \"Info\" };")]
    public void TheWpfSubclassPattern_LeavesOtherCodeAlone(string code) => Assert.DoesNotMatch(WpfSubclass, code);

    /// <summary>The line without its <c>//</c> comment; empty for a comment line (doc comments name Primary to forbid it).</summary>
    private static string CodeOf(string line)
    {
        var comment = line.IndexOf("//", StringComparison.Ordinal);
        return comment < 0 ? line : line[..comment];
    }
}
