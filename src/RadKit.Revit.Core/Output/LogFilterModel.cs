using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// The Log pane's filter: which entries show, and which module and command choices its drop-downs offer (TASK-198,
/// V1-36). WPF-free, so its semantics are tested headless; <see cref="UI.LogFilterCombos"/> keeps the drop-downs in step
/// with it. An empty <see cref="Text"/>, <see cref="Module"/> or <see cref="Command"/> is no filter ("All").
/// </summary>
/// <remarks>
/// The drop-downs cascade (TASK-054): a selected module offers only the commands it logged, and a selected command only
/// the modules that logged it. That is read from the (module, command) pairs seen, which grow with the choices and never
/// shrink, so an eviction still changes no drop-down (TASK-339) and no choice is worked out from the whole buffer.
/// </remarks>
internal sealed class LogFilterModel
{
    /// <summary>The level drop-down's items, in order: index <c>i</c> shows entries at <see cref="LevelAt"/>(i) or above.</summary>
    public static IReadOnlyList<string> LevelChoices { get; } =
        ["All (Verbose)", "Debug+", "Information+", "Warning+", "Error+", "Fatal only"];

    private readonly List<string> _modules = new();
    private readonly List<string> _commands = new();
    private readonly HashSet<string> _seenModules = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _seenCommands = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _seenPairs = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The lowest level shown.</summary>
    public RadKitLogLevel MinLevel { get; set; } = RadKitLogLevel.Verbose;

    /// <summary>Text that the message, the module or the command must contain, ignoring case.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The one module shown, matched whole and ignoring case.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>The one command shown, matched whole and ignoring case.</summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>The modules seen so far, in first-seen order: the module drop-down's items after "All". Never shrinks:
    /// a value whose entries the ring evicted stays selectable, and simply shows nothing.</summary>
    public IReadOnlyList<string> ModuleChoices => _modules;

    /// <summary>The commands seen so far, as <see cref="ModuleChoices"/>.</summary>
    public IReadOnlyList<string> CommandChoices => _commands;

    /// <summary>The module drop-down's items after "All": the modules that logged the selected <see cref="Command"/>, or
    /// every module seen when none is selected. In first-seen order.</summary>
    public IReadOnlyList<string> ModulesOffered =>
        Command.Length == 0 ? _modules : _modules.Where(m => _seenPairs.Contains(PairKey(m, Command))).ToList();

    /// <summary>The command drop-down's items after "All": the commands the selected <see cref="Module"/> logged, or every
    /// command seen when none is selected. In first-seen order.</summary>
    public IReadOnlyList<string> CommandsOffered =>
        Module.Length == 0 ? _commands : _commands.Where(c => _seenPairs.Contains(PairKey(Module, c))).ToList();

    /// <summary>Changes whenever <see cref="Observe"/> sees a module, a command or a pairing of the two not seen before:
    /// the drop-downs then show it.</summary>
    public int Revision { get; private set; }

    /// <summary>The threshold of the level drop-down's item <paramref name="index"/>; Verbose for any other index.</summary>
    public static RadKitLogLevel LevelAt(int index) =>
        index is >= 0 and <= (int)RadKitLogLevel.Fatal ? (RadKitLogLevel)index : RadKitLogLevel.Verbose;

    /// <summary>Whether <paramref name="entry"/> shows under every filter.</summary>
    public bool Passes(LogEntry entry)
    {
        if (entry.Level < MinLevel)
            return false;
        if (Text.Length > 0
            && !entry.Message.Contains(Text, StringComparison.OrdinalIgnoreCase)
            && !entry.ModuleId.Contains(Text, StringComparison.OrdinalIgnoreCase)
            && !entry.CommandName.Contains(Text, StringComparison.OrdinalIgnoreCase))
            return false;
        if (Module.Length > 0 && !string.Equals(entry.ModuleId, Module, StringComparison.OrdinalIgnoreCase))
            return false;
        return Command.Length == 0 || string.Equals(entry.CommandName, Command, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Adds the modules and commands of <paramref name="entries"/> not offered yet (empty values never are) and
    /// returns them, in order, for the drop-downs to append.</summary>
    public (IReadOnlyList<string> Modules, IReadOnlyList<string> Commands) Observe(IEnumerable<LogEntry> entries)
    {
        var modules = new List<string>();
        var commands = new List<string>();
        foreach (var entry in entries)
        {
            if (entry.ModuleId.Length > 0 && entry.CommandName.Length > 0 && _seenPairs.Add(PairKey(entry.ModuleId, entry.CommandName)))
                Revision++;
            if (entry.ModuleId.Length > 0 && _seenModules.Add(entry.ModuleId))
            {
                _modules.Add(entry.ModuleId);
                modules.Add(entry.ModuleId);
            }
            if (entry.CommandName.Length > 0 && _seenCommands.Add(entry.CommandName))
            {
                _commands.Add(entry.CommandName);
                commands.Add(entry.CommandName);
            }
        }
        if (modules.Count + commands.Count > 0)
            Revision++;
        return (modules, commands);
    }

    /// <summary>
    /// The entries a change of the Log asks <see cref="Observe"/> to read (TASK-339): an add's own entries; nothing (null)
    /// for a removal, which adds no choice and, as choices never shrink, invalidates no selection: once the Log is full
    /// every landed entry evicts the oldest, so re-reading all <paramref name="all"/> per eviction was wasted; and every
    /// entry for any other change.
    /// </summary>
    public static IEnumerable<LogEntry>? EntriesToObserve(NotifyCollectionChangedEventArgs change, IReadOnlyList<LogEntry> all) =>
        change.Action switch
        {
            NotifyCollectionChangedAction.Add when change.NewItems is not null => change.NewItems.OfType<LogEntry>(),
            NotifyCollectionChangedAction.Remove => null,
            _ => all,
        };

    /// <summary>The drop-down index of <paramref name="value"/> among <paramref name="choices"/> after "All": 0 for an
    /// empty value, -1 for one not offered.</summary>
    public static int ChoiceIndex(IReadOnlyList<string> choices, string value)
    {
        if (value.Length == 0)
            return 0;
        for (var i = 0; i < choices.Count; i++)
            if (string.Equals(choices[i], value, StringComparison.OrdinalIgnoreCase))
                return i + 1;
        return -1;
    }

    /// <summary>The drop-down indexes, into <see cref="ModulesOffered"/> and <see cref="CommandsOffered"/>, that show the
    /// current module and command filters. A filter no longer offered is cleared, so it shows "All" and filters nothing:
    /// the module against every module seen, then the command against what that module offers.</summary>
    public (int Module, int Command) RestoreSelections()
    {
        if (ChoiceIndex(_modules, Module) < 0)
            Module = string.Empty;
        if (ChoiceIndex(CommandsOffered, Command) < 0)
            Command = string.Empty;
        return (ChoiceIndex(ModulesOffered, Module), ChoiceIndex(CommandsOffered, Command));
    }

    /// <summary>Applies the module drop-down's item <paramref name="index"/> in <see cref="ModulesOffered"/>: 0 ("All") or
    /// any index not offered is no filter. A selected command the new module did not log is cleared (TASK-054).</summary>
    public void SelectModule(int index)
    {
        Module = Choice(ModulesOffered, index);
        if (ChoiceIndex(CommandsOffered, Command) < 0)
            Command = string.Empty;
    }

    /// <summary>Applies the command drop-down's item <paramref name="index"/>, as <see cref="SelectModule"/>: a selected
    /// module that did not log the new command is cleared.</summary>
    public void SelectCommand(int index)
    {
        Command = Choice(CommandsOffered, index);
        if (ChoiceIndex(ModulesOffered, Module) < 0)
            Module = string.Empty;
    }

    private static string Choice(IReadOnlyList<string> choices, int index) =>
        index >= 1 && index <= choices.Count ? choices[index - 1] : string.Empty;

    private static string PairKey(string module, string command) => module + "\u0000" + command;
}
