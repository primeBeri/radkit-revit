using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Keeps the Log pane's Module and Command drop-downs in step with <see cref="LogFilterModel"/> (TASK-054): each offers
/// "All" and then the model's <see cref="LogFilterModel.ModulesOffered"/> or <see cref="LogFilterModel.CommandsOffered"/>,
/// so a choice in one narrows the other. A user's choice re-filters the Log once, through <c>filterChanged</c>.
/// </summary>
/// <remarks>
/// Rebuilding a drop-down's items, or setting its index, raises its <c>SelectionChanged</c>. Those raised by
/// <see cref="Sync"/> are ignored (<see cref="_syncing"/>): otherwise each would apply a half-rebuilt selection to the model
/// and re-filter, and the two drop-downs would rebuild each other. WPF-only, no <see cref="OutputState"/>, so it is tested
/// headless on its own drop-downs (<c>LogFilterCombosTests</c>).
/// </remarks>
internal sealed class LogFilterCombos
{
    private const string All = "All";

    private readonly LogFilterModel _model;
    private readonly ComboBox _modules;
    private readonly ComboBox _commands;
    private readonly Action _filterChanged;
    private bool _syncing;

    public LogFilterCombos(LogFilterModel model, ComboBox modules, ComboBox commands, Action filterChanged)
    {
        _model = model;
        _modules = modules;
        _commands = commands;
        _filterChanged = filterChanged;
        modules.SelectionChanged += (_, _) => Chosen(() => _model.SelectModule(_modules.SelectedIndex));
        commands.SelectionChanged += (_, _) => Chosen(() => _model.SelectCommand(_commands.SelectedIndex));
        Sync();
    }

    /// <summary>Reads new Log entries into the model; the drop-downs change only when it saw something new, and the Log is
    /// not re-filtered: no selection a user made can be invalidated by more entries.</summary>
    public void Observe(IEnumerable<LogEntry> entries)
    {
        var before = _model.Revision;
        _model.Observe(entries);
        if (_model.Revision != before)
            Sync();
    }

    private void Chosen(Action apply)
    {
        if (_syncing)
            return;
        apply();
        Sync();
        _filterChanged();
    }

    private void Sync()
    {
        _syncing = true;
        try
        {
            var (moduleIndex, commandIndex) = _model.RestoreSelections();
            Fill(_modules, _model.ModulesOffered, moduleIndex);
            Fill(_commands, _model.CommandsOffered, commandIndex);
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Shows "All" and <paramref name="choices"/>, selecting <paramref name="index"/>. The items are replaced only
    /// when they differ, so an open drop-down is not rebuilt under the user by entries that change nothing in it.</summary>
    private static void Fill(ComboBox combo, IReadOnlyList<string> choices, int index)
    {
        var wanted = choices.Prepend(All);
        if (!combo.Items.Cast<object>().Select(i => i as string).SequenceEqual(wanted))
        {
            combo.Items.Clear();
            foreach (var choice in wanted)
                combo.Items.Add(choice);
        }
        if (combo.SelectedIndex != index)
            combo.SelectedIndex = index;
    }
}
