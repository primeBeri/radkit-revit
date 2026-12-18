using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-394 AC#3: a toast never takes focus from Revit, sits on Revit's frame, names the command and its first line,
/// goes away by itself, and clicking it opens the Output window at that command's output.
/// </summary>
public sealed class OutputToastTests
{
    private static OutputCommandBlock Block(params string[] lines)
    {
        var history = new OutputHistory();
        history.BeginCommand("acme.tools", "Tidy", "Tidy Tags", DateTimeOffset.Now);
        foreach (var line in lines)
            history.AppendEntry(new OutputEntry("acme.tools", "Tidy", line, OutputEntryKind.Line));
        return history.EndCommand("done", DateTimeOffset.Now)!;
    }

    private static OutputToast Toast(OutputCommandBlock block, Action<long>? open = null, TimeSpan? lifetime = null,
        Rect? frame = null)
        => new(block, owner: IntPtr.Zero, frame ?? new Rect(100, 100, 1200, 800), open ?? (_ => { }),
            lifetime ?? TimeSpan.FromMinutes(1));

    private static string Text(DependencyObject root) => string.Join(" | ",
        Descendants(root).OfType<TextBlock>().Select(t => t.Text).Where(t => t.Length > 0));

    private static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var d in Descendants(child))
                yield return d;
        }
    }

    private static void PumpUntil(Func<bool> done, TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();
        while (!done() && watch.Elapsed < timeout)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }
    }

    [StaFact]
    public void NamesTheCommand_ItsFirstLine_AndHowManyMoreThereAre()
    {
        var toast = Toast(Block("12 tags deleted", "3 views tidied", "Done"));
        toast.Show();
        try
        {
            var text = Text(toast);
            Assert.Contains("Tidy Tags", text);
            Assert.Contains("12 tags deleted", text);
            Assert.Contains("2 more lines", text);
            Assert.DoesNotContain("3 views tidied", text);
        }
        finally { toast.Close(); }
    }

    [StaFact]
    public void NeverTakesFocus()
    {
        var toast = Toast(Block("12 tags deleted"));
        toast.Show();
        try
        {
            Assert.False(toast.ShowActivated);
            Assert.False(toast.IsActive);
            var style = GetWindowLong(new WindowInteropHelper(toast).Handle, GwlExStyle);
            Assert.True((style & WsExNoActivate) != 0, "the toast's window must have WS_EX_NOACTIVATE, so a click leaves Revit's focus alone");
        }
        finally { toast.Close(); }
    }

    [StaFact]
    public void SitsInTheBottomRightOfRevitsFrame()
    {
        var frame = new Rect(100, 100, 1200, 800); // device pixels
        var toast = Toast(Block("12 tags deleted"), frame: frame);
        toast.Show();
        try
        {
            // Placed by a posted callback once its size is known (and again after any DPI change), not inline.
            PumpUntil(() => toast.Left > -1000, TimeSpan.FromSeconds(5));
            var toDevice = PresentationSource.FromVisual(toast)!.CompositionTarget!.TransformToDevice;
            var bottomRight = toDevice.Transform(new Point(toast.Left + toast.ActualWidth, toast.Top + toast.ActualHeight));
            Assert.InRange(bottomRight.X, frame.Right - 200, frame.Right);
            Assert.InRange(bottomRight.Y, frame.Bottom - 200, frame.Bottom);
        }
        finally { toast.Close(); }
    }

    [StaFact]
    public void GoesAwayByItself()
    {
        var toast = Toast(Block("12 tags deleted"), lifetime: TimeSpan.FromMilliseconds(150));
        var closed = false;
        toast.Closed += (_, _) => closed = true;
        toast.Show();

        PumpUntil(() => closed, TimeSpan.FromSeconds(5));

        Assert.True(closed);
    }

    [StaFact]
    public void StaysWhileTheMouseIsOverIt()
    {
        var toast = Toast(Block("12 tags deleted"), lifetime: TimeSpan.FromMilliseconds(150));
        var closed = false;
        toast.Closed += (_, _) => closed = true;
        toast.Show();
        try
        {
            toast.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });

            PumpUntil(() => closed, TimeSpan.FromMilliseconds(600));

            Assert.False(closed);
        }
        finally { toast.Close(); }
    }

    [StaFact]
    public void AClick_OpensTheOutputAtItsBlock_AndClosesIt()
    {
        var block = Block("12 tags deleted");
        long? opened = null;
        var toast = Toast(block, open: sequence => opened = sequence);
        var closed = false;
        toast.Closed += (_, _) => closed = true;
        toast.Show();

        toast.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });

        Assert.Equal(block.Sequence, opened);
        Assert.True(closed);
    }

    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);
}
