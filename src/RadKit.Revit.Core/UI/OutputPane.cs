using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Output tab's detail pane — a read-only <see cref="RichTextBox"/> + <see cref="FlowDocument"/>
/// renderer for a chosen view over the <see cref="OutputState.History"/> ring, plus its Copy / Save all /
/// Save current / Clear all toolbar. Extracted from <see cref="OutputWindow"/> (TASK-30) and re-pointed at the history
/// model by the master/detail rework (TASK-31): instead of streaming a flat entry list it renders a
/// selected <see cref="OutputViewMode"/> (last command / all commands / a pinned block) and appends the
/// running command's entries live.
/// </summary>
/// <remarks>
/// Constructed entirely in code (no XAML), like every RAD·kit window. It is a passive renderer:
/// <see cref="OutputTabView"/> owns the <see cref="OutputHistory"/> subscriptions and drives this pane
/// via <see cref="ShowView"/> (full render) and <see cref="AppendLive"/> (incremental tail). It holds no
/// subscriptions of its own; <see cref="Detach"/> is retained for host symmetry and is a safe no-op.
///
/// <para>Header and footer are <b>derived from block metadata at render time</b>
/// (<see cref="OutputBlockText"/>), not carried as <c>CommandStart</c>/<c>CommandEnd</c> entries.</para>
/// </remarks>
internal sealed class OutputPane : DockPanel
{
    /// <summary>Red traceback brush for <see cref="OutputEntryKind.Error"/> blocks (content-level colour).</summary>
    private static readonly SolidColorBrush _errorBrush = MakeFrozenBrush(0xEF, 0x53, 0x50);

    private readonly RichTextBox _outputRtb;
    private readonly Wpf.Ui.Controls.Button _copyBtn;
    private readonly Wpf.Ui.Controls.Button _saveAllBtn;
    private readonly Wpf.Ui.Controls.Button _saveCurrentBtn;

    /// <summary>The view currently rendered (set by <see cref="ShowView"/>); resolves the "current" block for Save current.</summary>
    private OutputViewMode _currentMode = OutputViewMode.LastCommand;

    // ---- Output line-start tracking ----------------------------------------------------------

    /// <summary>
    /// True when the next write starts at the beginning of a new line, driving whether an
    /// attribution prefix is prepended. Set false after <see cref="OutputEntryKind.Inline"/>;
    /// true after all others.
    /// </summary>
    private bool _atStartOfOutputLine = true;

    /// <summary>The open <see cref="Paragraph"/> for an in-progress inline sequence; null otherwise.</summary>
    private Paragraph? _openOutputParagraph;

    /// <summary>
    /// The <see cref="Section"/> of the running command's block (the live append target), or null when
    /// the current view shows no open command. Set by <see cref="ShowView"/>; appended to by
    /// <see cref="AppendLive"/>.
    /// </summary>
    private Section? _currentBlock;

    public OutputPane()
    {
        LastChildFill = true;

        // Build the RichTextBox first so the toolbar click handlers capture an assigned field
        // (it is still added to the DockPanel last, as the fill child).
        _outputRtb = MakeReadOnlyRichTextBox(wrapLines: true);

        // WPF-UI-styled buttons with the ControlsDictionary scoped to each button element only.
        // DO NOT apply WPF-UI implicit styles at window/pane scope — see .claude/rules/wpf.md.
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4, 8, 8) };
        SetDock(toolbar, Dock.Bottom);

        // Copy — copies the current view's plain text (WYSIWYG) to the clipboard.
        _copyBtn = DialogChrome.MakeToolbarButton("Copy");
        _copyBtn.Margin = new Thickness(0, 0, 4, 0);
        _copyBtn.Click += (_, _) =>
        {
            var text = new TextRange(
                _outputRtb.Document.ContentStart,
                _outputRtb.Document.ContentEnd).Text;
            UiActionGuard.Run("Copy", () => Clipboard.SetText(text), this); // another process may hold the clipboard
        };

        // Save all — serialises the entire retained history (oldest-first) to a user-chosen .txt file.
        _saveAllBtn = DialogChrome.MakeToolbarButton("Save all");
        _saveAllBtn.Margin = new Thickness(0, 0, 4, 0);
        _saveAllBtn.Click += (_, _) => SaveTextToFile(
            $"radkit-output-all-{DateTimeOffset.Now:yyyy-MM-dd-HHmm}.txt",
            OutputHistoryText.All(OutputState.Instance.History));

        // Save current — serialises only the focused command's block.
        _saveCurrentBtn = DialogChrome.MakeToolbarButton("Save current");
        _saveCurrentBtn.Margin = new Thickness(0, 0, 8, 0);
        _saveCurrentBtn.Click += (_, _) =>
        {
            var block = FocusedBlock();
            if (block is null) return; // disabled in this state, but guard defensively
            var name = string.IsNullOrEmpty(block.CommandName) ? "command" : block.CommandName;
            SaveTextToFile(
                $"radkit-output-{name}-{DateTimeOffset.Now:yyyy-MM-dd-HHmm}.txt",
                OutputHistoryText.Block(block));
        };

        var clearBtn = DialogChrome.MakeToolbarButton("Clear all");
        clearBtn.Click += (_, _) => OutputState.Instance.ClearOutput();

        toolbar.Children.Add(_copyBtn);
        toolbar.Children.Add(_saveAllBtn);
        toolbar.Children.Add(_saveCurrentBtn);
        toolbar.Children.Add(clearBtn);
        Children.Add(toolbar);

        var sep = new Border { Height = 1 };
        sep.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");
        SetDock(sep, Dock.Bottom);
        Children.Add(sep);

        Children.Add(_outputRtb);

        // The host (OutputTabView) calls ShowView once subscriptions are wired; reflect the initial
        // empty/buffered state on the toolbar in the meantime.
        UpdateToolbarState();
    }

    /// <summary>
    /// Retained for host symmetry with the other tab content. The pane holds no
    /// <see cref="OutputHistory"/> subscription of its own (the host owns them), so this is a no-op.
    /// </summary>
    public void Detach()
    {
        // Intentionally empty — see the class remarks. Kept so OutputWindow.OnClosed can call it
        // uniformly and so a future per-pane resource can be released here without a call-site change.
    }

    // -----------------------------------------------------------------------
    // View rendering (driven by OutputTabView)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Renders the chosen <paramref name="mode"/> over <paramref name="history"/> from scratch and
    /// re-establishes the live-append cursor on the running command's block if it is in view.
    /// </summary>
    public void ShowView(OutputViewMode mode, OutputHistory history)
    {
        _currentMode = mode;
        var doc = _outputRtb.Document;
        doc.Blocks.Clear();
        _openOutputParagraph = null;
        _atStartOfOutputLine = true;
        _currentBlock = null;

        switch (mode.Kind)
        {
            case OutputViewKind.AllCommands:
                RenderAll(history);
                break;
            case OutputViewKind.Pinned:
                RenderSingle(FindBySequence(history, mode.PinnedSequence), history);
                break;
            default: // LastCommand: the newest command block, never one written outside a command (TASK-274)
                RenderSingle(history.LastCommandBlock, history);
                break;
        }

        UpdateToolbarState();
        // Newest command block is at the top — keep it in view.
        Dispatcher.InvokeAsync(_outputRtb.ScrollToHome, DispatcherPriority.Background);
    }

    /// <summary>
    /// Appends one entry to the running command's block currently on screen (the hot path — O(1)).
    /// A no-op when the current view shows no open command.
    /// </summary>
    public void AppendLive(OutputEntry entry)
    {
        if (_currentBlock is null) return;
        RenderEntryInto(_currentBlock, entry);
        UpdateToolbarState();
        QueueScrollToNewest();
    }

    /// <summary>
    /// Shows, under the running command's block on screen, that it has started dropping entries (TASK-200). Raised
    /// once per block; its count shows when the block ends and re-renders.
    /// </summary>
    public void AppendTruncationNotice(OutputCommandBlock block)
    {
        if (_currentBlock is null) return;
        AddTruncationNotice(_currentBlock, block);
        QueueScrollToNewest();
    }

    /// <summary>
    /// Keeps the newest block in view, one pending scroll at a time: a burst of appends queued a scroll each (TASK-200,
    /// as <c>LogPane.QueueScrollLogToNewest</c>).
    /// </summary>
    private void QueueScrollToNewest()
    {
        if (_scrollQueued) return;
        _scrollQueued = true;
        Dispatcher.InvokeAsync(() =>
        {
            _scrollQueued = false;
            _outputRtb.ScrollToHome();
        }, DispatcherPriority.Background);
    }

    private bool _scrollQueued;

    /// <summary>Adds the block's truncation notice: counted once it has ended, uncounted while it runs (TASK-200).</summary>
    private void AddTruncationNotice(Section section, OutputCommandBlock block)
    {
        var trunc = new Paragraph { Margin = new Thickness(0, 2, 0, 0) };
        var truncRun = new Run(OutputBlockText.TruncationNotice(block)) { FontStyle = FontStyles.Italic };
        truncRun.SetResourceReference(TextElement.ForegroundProperty, "RadDimmedForegroundBrush");
        trunc.Inlines.Add(truncRun);
        section.Blocks.Add(trunc);
        _openOutputParagraph = null;
        _atStartOfOutputLine = true;
    }

    /// <summary>Renders every retained block newest-first; captures the open block's cursor for live tailing.</summary>
    private void RenderAll(OutputHistory history)
    {
        var blocks = history.Blocks; // oldest-first

        Section? openSection = null;
        Paragraph? openParagraph = null;
        var openAtLineStart = true;

        // Render newest-first so the most recent command sits at the top of the document.
        for (var i = blocks.Count - 1; i >= 0; i--)
        {
            // A themed rule (with breathing space either side) between consecutive command blocks,
            // so the boundary between one command's output and the next reads clearly. Only in the
            // multi-block "Last N commands" view; single-block views render no inter-block rule.
            if (i < blocks.Count - 1)
                _outputRtb.Document.Blocks.Add(MakeBlockSeparator());

            var block = blocks[i];
            var section = NewSection();
            _outputRtb.Document.Blocks.Add(section); // appended in newest-first order → newest at top
            RenderBlockInto(section, block);

            if (ReferenceEquals(block, history.Current))
            {
                // Capture the open block's trailing cursor now — older blocks rendered after this
                // iteration clobber the shared inline-cursor fields.
                openSection = section;
                openParagraph = _openOutputParagraph;
                openAtLineStart = _atStartOfOutputLine;
            }
        }

        if (openSection is not null)
        {
            _currentBlock = openSection;
            _openOutputParagraph = openParagraph;
            _atStartOfOutputLine = openAtLineStart;
        }
        else
        {
            _currentBlock = null;
        }
    }

    /// <summary>Renders a single block (last command / pinned); sets the live cursor if it is the running block.</summary>
    private void RenderSingle(OutputCommandBlock? block, OutputHistory history)
    {
        if (block is null)
        {
            _currentBlock = null;
            return;
        }

        var section = NewSection();
        _outputRtb.Document.Blocks.Add(section);
        RenderBlockInto(section, block);

        // The single block is the only thing rendered, so the inline cursor already reflects its
        // trailing state — keep it for live appends only while the command is still running.
        _currentBlock = ReferenceEquals(block, history.Current) ? section : null;
    }

    /// <summary>
    /// Renders one command block into <paramref name="section"/>: the metadata-derived start header,
    /// the body entries (replayed through <see cref="RenderEntryInto"/> — so element links re-create
    /// their <see cref="Hyperlink"/> from the raw id and resolve lazily on click), an optional
    /// truncation marker, and the metadata-derived end footer once the command has closed.
    /// </summary>
    private void RenderBlockInto(Section section, OutputCommandBlock block)
    {
        // Start header (bold accent) — same visual as the former CommandStart entry.
        var header = new Paragraph { Margin = new Thickness(0, 0, 0, 2) };
        var headerRun = new Run(OutputBlockText.StartHeader(
            block.ModuleId, block.CommandName, block.Title, block.StartedAt))
        {
            FontWeight = FontWeights.Bold,
            FontSize = 14,
        };
        headerRun.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush");
        header.Inlines.Add(headerRun);
        section.Blocks.Add(header);

        // Body entries — start a fresh inline cursor for this block.
        _openOutputParagraph = null;
        _atStartOfOutputLine = true;
        foreach (var entry in block.Entries)
            RenderEntryInto(section, entry);

        // Truncation marker, if the per-block soft cap dropped entries.
        if (block.TruncatedCount > 0)
            AddTruncationNotice(section, block);

        // End footer (italic accent) — only once the command has closed. The end timestamp is
        // reconstructed from the block's start + elapsed (the live end time is not retained).
        if (!block.IsOpen && !block.IsAdHoc) // an ad hoc block has no outcome, so no footer (TASK-186)
        {
            var elapsed = block.Elapsed ?? TimeSpan.Zero;
            var footer = new Paragraph { Margin = new Thickness(0, 4, 0, 0) };
            var footerRun = new Run(OutputBlockText.EndFooter(
                block.ModuleId, block.CommandName, block.Outcome ?? string.Empty,
                block.StartedAt + elapsed, elapsed))
            {
                FontStyle = FontStyles.Italic,
            };
            footerRun.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush");
            footer.Inlines.Add(footerRun);
            section.Blocks.Add(footer);
            _openOutputParagraph = null;
            _atStartOfOutputLine = true;
        }
    }

    /// <summary>
    /// Renders a single body entry into <paramref name="section"/>, maintaining
    /// <see cref="_atStartOfOutputLine"/> and <see cref="_openOutputParagraph"/> so
    /// <see cref="OutputEntryKind.Inline"/> writes compose with subsequent
    /// <see cref="OutputEntryKind.Line"/> writes onto the same visual line.
    /// </summary>
    /// <remarks>
    /// The attribution + inline-composition decisions are delegated to the shared
    /// <see cref="Output.OutputLineLayout"/> (TASK-53); this method only builds the WPF
    /// <see cref="Paragraph"/>/<see cref="Run"/> tree for the resulting <see cref="Output.OutputSegment"/>.
    /// <see cref="Output.OutputHistoryText"/> is the plain-text consumer of the same layout.
    /// </remarks>
    private void RenderEntryInto(Section section, OutputEntry entry)
    {
        var seg = OutputLineLayout.Resolve(entry, _atStartOfOutputLine, out var nextAtLineStart);
        var blocks = section.Blocks;
        switch (seg.Kind)
        {
            case OutputSegmentKind.None:
                // Reserved entry (CommandStart/CommandEnd) — render nothing.
                break;

            case OutputSegmentKind.Header:
                {
                    // Close any open inline sequence and render an accented header line.
                    _openOutputParagraph = null;
                    var para = new Paragraph { Margin = new Thickness(0) };
                    var headerRun = new Run($"── {seg.Text} ──") { FontWeight = FontWeights.SemiBold };
                    headerRun.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush");
                    para.Inlines.Add(headerRun);
                    blocks.Add(para);
                    break;
                }

            case OutputSegmentKind.Separator:
                {
                    // A genuine 1px styled rule rendered via BlockUIContainer.
                    _openOutputParagraph = null;
                    var rule = new Border
                    {
                        Height = 1,
                        Margin = new Thickness(0, 2, 0, 2),
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                    };
                    rule.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");
                    blocks.Add(new BlockUIContainer(rule));
                    break;
                }

            case OutputSegmentKind.Error:
                {
                    // Red monospace traceback block — no [Module][Command] attribution prefix;
                    // the header line "[ERROR] Module · Command" is embedded in the text itself.
                    // Each \n-separated line becomes a Run + LineBreak so the paragraph stays
                    // a single WPF block with consistent indent/colouring.
                    _openOutputParagraph = null;
                    var para = new Paragraph
                    {
                        Margin = new Thickness(0, 2, 0, 2),
                        FontFamily = new FontFamily("Consolas"),
                        Foreground = _errorBrush,
                    };
                    var lines = seg.Text.Split('\n');
                    for (var i = 0; i < lines.Length; i++)
                    {
                        var line = lines[i].TrimEnd('\r');
                        var run = new Run(line);
                        if (i == 0)
                            run.FontWeight = FontWeights.SemiBold;
                        para.Inlines.Add(run);
                        if (i < lines.Length - 1)
                            para.Inlines.Add(new LineBreak());
                    }
                    blocks.Add(para);
                    break;
                }

            case OutputSegmentKind.ElementLink:
                {
                    // A clickable element link — selects the carried element in Revit on click. The id
                    // rides as a raw long, so nothing Revit is captured (AC #5 holds for history replays).
                    _openOutputParagraph = null;
                    var para = new Paragraph { Margin = new Thickness(0) };
                    AppendAttributionRun(para, seg.Prefix);
                    var link = new Hyperlink(new Run(seg.Text)) { Cursor = Cursors.Hand };
                    link.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush");
                    var idValue = seg.ElementId;
                    link.Click += (_, _) => RevitElementSelection.SelectAndShow(idValue);
                    para.Inlines.Add(link);
                    blocks.Add(para);
                    break;
                }

            default: // Text — a Line or Inline write, possibly continuing an open inline line.
                {
                    if (!seg.ContinuesOpenLine)
                    {
                        // Fresh line: open a new paragraph with the (possibly empty) attribution prefix.
                        var para = new Paragraph { Margin = new Thickness(0) };
                        AppendAttributionRun(para, seg.Prefix);
                        blocks.Add(para);
                        _openOutputParagraph = para;
                    }
                    _openOutputParagraph!.Inlines.Add(new Run(seg.Text));
                    if (seg.EndsLine)
                        _openOutputParagraph = null;   // Line closes the visual line; Inline leaves it open.
                    break;
                }
        }

        _atStartOfOutputLine = nextAtLineStart;
    }

    /// <summary>
    /// Prepends a styled attribution <see cref="Run"/> carrying <paramref name="prefix"/> (the
    /// <c>[ModuleId] [CommandName] </c> string resolved by <see cref="Output.OutputLineLayout"/>) to
    /// <paramref name="para"/> when it is non-empty. Uses <c>RadAccentBrush</c> (DynamicResource) so
    /// the prefix repaints on theme change.
    /// </summary>
    private static void AppendAttributionRun(Paragraph para, string prefix)
    {
        if (string.IsNullOrEmpty(prefix))
            return;
        var run = new Run(prefix);
        run.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush");
        para.Inlines.Add(run);
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static Section NewSection() => new() { Margin = new Thickness(0, 0, 0, 12) };

    /// <summary>
    /// A full-width 1px <c>RadBorderBrush</c> rule with generous vertical margin, used between
    /// consecutive command blocks in the "Last N commands" view (TASK-31) to strengthen the boundary.
    /// </summary>
    private static BlockUIContainer MakeBlockSeparator()
    {
        var rule = new Border
        {
            Height = 1,
            Margin = new Thickness(0, 6, 0, 14),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        rule.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");
        return new BlockUIContainer(rule);
    }

    private static OutputCommandBlock? FindBySequence(OutputHistory history, long sequence)
    {
        foreach (var block in history.Blocks)
            if (block.Sequence == sequence)
                return block;
        return null;
    }

    /// <summary>
    /// The single command block the current view is focused on, for Save current: the block Last command shows
    /// (<see cref="OutputHistory.LastCommandBlock"/>) in Last-command view, the pinned block in Pinned view, or
    /// <see langword="null"/> in the All view (no single focus) or when the history is empty.
    /// </summary>
    private OutputCommandBlock? FocusedBlock()
    {
        var history = OutputState.Instance.History;
        return _currentMode.Kind switch
        {
            OutputViewKind.AllCommands => null,
            OutputViewKind.Pinned => FindBySequence(history, _currentMode.PinnedSequence),
            _ => history.LastCommandBlock,
        };
    }

    /// <summary>Enables Copy / Save all / Clear all on any output; Save current only on a focusable block.</summary>
    private void UpdateToolbarState()
    {
        var has = OutputState.Instance.HasOutput;
        _copyBtn.IsEnabled = has;
        _saveAllBtn.IsEnabled = has;
        _saveCurrentBtn.IsEnabled = FocusedBlock() is not null;
    }

    /// <summary>Prompts for a path and writes <paramref name="text"/> as UTF-8, reporting failures via a dialog.</summary>
    private static void SaveTextToFile(string fileName, string text)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = ".txt",
            FileName = fileName,
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            File.WriteAllText(dlg.FileName, text, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Save failed:\n{ex.Message}",
                "RAD·kit — Save Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // -----------------------------------------------------------------------
    // RichTextBox factory
    // -----------------------------------------------------------------------

    internal static RichTextBox MakeReadOnlyRichTextBox(bool wrapLines)
    {
        var doc = new FlowDocument
        {
            // PagePadding replaces the TextBox.Padding = 8 from the previous plain-TextBox design.
            PagePadding = new Thickness(8),
        };

        if (!wrapLines)
        {
            // A large PageWidth prevents the FlowDocument from soft-wrapping text.
            doc.PageWidth = 4096;
        }

        var rtb = new RichTextBox
        {
            IsReadOnly = true,
            // Hyperlinks in a read-only RichTextBox are inert unless the document is enabled —
            // without this, element-link Click never fires (single-click navigation). WPF gotcha.
            IsDocumentEnabled = true,
            BorderThickness = new Thickness(0),
            FontFamily = new FontFamily("Consolas"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = wrapLines ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            IsUndoEnabled = false,
            Document = doc,
        };
        rtb.SetResourceReference(RichTextBox.BackgroundProperty, "RadBackgroundBrush");
        rtb.SetResourceReference(RichTextBox.ForegroundProperty, "RadForegroundBrush");
        DialogChrome.KeepOwnLook(rtb); // a document view, not an input: no WPF-UI input style (TASK-375)
        return rtb;
    }

    private static SolidColorBrush MakeFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
