using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-393: every Core modal dialog is shown through <see cref="DialogChrome.ShowModal"/>. In TASK-392 a WPF fault in a
/// dialog's frame escaped <c>ShowDialog</c> and failed the command, but the window stayed open, and its next layout
/// pass threw again on Revit's dispatcher, under Revit's error dialog, with no handler: Revit ended.
/// </summary>
public sealed class DialogChromeModalTests
{
    [StaFact]
    public void ADialogThatFaultsInItsFrame_IsClosed_AndTheFaultReachesTheCaller()
    {
        var faulty = new FaultOnMeasure();
        var window = NewWindow(faulty);
        // Armed once the dialog is up and its frame is running, by a dispatcher operation, as TASK-392's fault was.
        // Armed earlier (on Loaded), the layout throws inside Show's own WM_SIZE, where nothing can catch it.
        window.ContentRendered += (_, _) => window.Dispatcher.BeginInvoke(() =>
        {
            faulty.Armed = true;
            faulty.InvalidateMeasure();
        });
        var closed = false;
        window.Closed += (_, _) => closed = true;
        try
        {
            var thrown = Assert.Throws<InvalidOperationException>(() => DialogChrome.ShowModal(window));

            Assert.Equal(FaultOnMeasure.Message, thrown.Message);
            Assert.True(closed, "The faulted dialog must be closed before the fault reaches the command: open, its next " +
                "layout pass throws again on Revit's dispatcher with no handler, which ends Revit (TASK-392).");
            Idle(); // An open window would lay out here, and throw again.
        }
        finally
        {
            faulty.Armed = false;
            if (!closed)
                window.Close();
        }
    }

    [StaFact]
    public void ADialogThatCloses_ReturnsItsResult()
    {
        var window = NewWindow(new FaultOnMeasure());
        window.Loaded += (_, _) => window.Dispatcher.BeginInvoke(() => window.DialogResult = true);

        Assert.True(DialogChrome.ShowModal(window));
        Assert.False(window.IsVisible);
    }

    /// <summary>
    /// The files that may call <c>ShowDialog</c> themselves, each for its reason. A new Core dialog goes through
    /// <see cref="DialogChrome.ShowModal"/> instead.
    /// </summary>
    private static readonly string[] OwnShowDialog =
    [
        "DialogChrome.cs",           // ShowModal itself.
        "ModalProgress.cs",          // Runs the work inside the frame and handles its own faults.
        "RevitWindowOwner.cs",       // Win32 file and folder pickers, owned by Revit's window.
        "OutputPane.cs",             // Win32 SaveFileDialog.
        "ModuleManagementDialog.cs", // Win32 OpenFileDialog.
    ];

    [Fact]
    public void CoreShowsItsDialogsThroughShowModal()
    {
        var core = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Core");
        var offenders = Directory.EnumerateFiles(core, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(file => !OwnShowDialog.Contains(Path.GetFileName(file)))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, number: index + 1)))
            .Where(l => l.line.Contains(".ShowDialog(", StringComparison.Ordinal) && !l.line.TrimStart().StartsWith("//"))
            .Select(l => $"{Path.GetRelativePath(core, l.file)}:{l.number}")
            .ToList();

        Assert.True(offenders.Count == 0,
            "Show a Core dialog with DialogChrome.ShowModal, not ShowDialog: it closes a window whose frame faulted, which " +
            "left open throws again on Revit's dispatcher and ends Revit (TASK-393). Found at: " + string.Join(", ", offenders));
    }

    private static Window NewWindow(UIElement content) => new()
    {
        Content = content,
        Width = 200,
        Height = 120,
        ShowActivated = false,
        ShowInTaskbar = false,
        WindowStartupLocation = WindowStartupLocation.Manual,
    };

    private static void Idle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

    /// <summary>Throws from every measure pass once armed, as a WPF fault inside a dialog's frame does.</summary>
    private sealed class FaultOnMeasure : FrameworkElement
    {
        public const string Message = "A layout fault inside the dialog's frame.";

        public bool Armed { get; set; }

        protected override Size MeasureOverride(Size availableSize)
            => Armed ? throw new InvalidOperationException(Message) : new Size(10, 10);
    }
}
