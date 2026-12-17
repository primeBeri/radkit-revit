using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-134 (filter debounce) and TASK-135 (resizable Log columns). WPF objects only — no Revit
/// types — so they run headless on an STA thread. The panes themselves stay manual-smoke territory
/// (.claude/rules/output-window.md); these pin the two mechanisms the fixes rely on.
/// </summary>
public class LogPaneUiTests
{
    // ---- Debouncer (TASK-134) ----

    /// <summary>Runs the dispatcher until <paramref name="until"/> holds or the timeout passes.</summary>
    private static void PumpUntil(Func<bool> until, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (!until() && DateTime.UtcNow < deadline)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
                new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(5);
        }
    }

    [StaFact]
    public void Debouncer_BurstOfTriggers_RunsTheActionOnceAfterTheQuietPeriod()
    {
        var runs = 0;
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(80), () => runs++);

        for (var i = 0; i < 5; i++)
            debouncer.Trigger();

        Assert.Equal(0, runs); // nothing runs synchronously
        PumpUntil(() => runs > 0, TimeSpan.FromSeconds(2));
        PumpUntil(() => false, TimeSpan.FromMilliseconds(200)); // would expose a second run

        Assert.Equal(1, runs);
    }

    [StaFact]
    public void Debouncer_Flush_RunsAPendingActionNow_AndOnlyOnce()
    {
        var runs = 0;
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(80), () => runs++);

        debouncer.Trigger();
        debouncer.Flush();
        Assert.Equal(1, runs);

        PumpUntil(() => false, TimeSpan.FromMilliseconds(200));
        Assert.Equal(1, runs); // the flushed timer must not fire again
    }

    [StaFact]
    public void Debouncer_FlushWithNothingPending_StillRuns()
    {
        // Enter in the filter box applies the filter even when no keystroke is pending.
        var runs = 0;
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(80), () => runs++);

        debouncer.Flush();

        Assert.Equal(1, runs);
    }

    [StaFact]
    public void Debouncer_Stop_CancelsAPendingAction()
    {
        // Detach() stops it so a pending filter never fires against a closed window.
        var runs = 0;
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(50), () => runs++);

        debouncer.Trigger();
        debouncer.Stop();
        PumpUntil(() => false, TimeSpan.FromMilliseconds(200));

        Assert.Equal(0, runs);
    }

    // ---- Column header grippers (TASK-135) ----

    [StaFact]
    public void ColumnHeaderTemplate_ExposesBothResizeGrippers_WithResizeCursor()
    {
        // DataGridColumnHeader only offers column resize through these named Thumb parts; the
        // themed template replaced Aero2's and dropped them, so no column could be resized.
        var header = new DataGridColumnHeader { Template = LogPane.BuildColumnHeaderTemplate() };
        header.ApplyTemplate();

        foreach (var part in new[] { "PART_LeftHeaderGripper", "PART_RightHeaderGripper" })
        {
            var thumb = Assert.IsType<Thumb>(header.Template.FindName(part, header));
            Assert.Equal(Cursors.SizeWE, thumb.Cursor);
        }
    }

    [StaFact]
    public void TheFilterBarsInputs_LeaveTheirTemplateToTheWindowsWpfUiDictionary()
    {
        // TASK-375: they take WPF-UI's templates, which paint the Rad brushes they are given. Before, a code-built one
        // stood in for Aero2's, which paints from SystemColors and stayed light in the dark theme (TASK-200).
        var pane = new LogPane();
        try
        {
            var inputs = Logical<Control>(pane).Where(c => c is ComboBox || c is TextBox { IsReadOnly: false }).ToList();
            Assert.NotEmpty(inputs);
            Assert.All(inputs, c => Assert.Equal(DependencyProperty.UnsetValue, c.ReadLocalValue(Control.TemplateProperty)));
        }
        finally { pane.Detach(); }
    }

    private static IEnumerable<T> Logical<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is T match)
                yield return match;
            foreach (var deeper in Logical<T>(child))
                yield return deeper;
        }
    }
}
