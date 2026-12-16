using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-198 (V1-36): the Log pane's filter semantics, headless, through the WPF-free model the pane reads.</summary>
public sealed class LogFilterModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private static LogEntry Entry(RadKitLogLevel level = RadKitLogLevel.Information, string module = "rad.alpha",
        string command = "Hello", string message = "Room 12 renamed") => new(Now, level, module, command, message);

    // ---- TASK-339: what a change of the Log asks of the drop-downs

    [Fact]
    public void AnAdd_OffersOnlyTheAddedEntries()
    {
        var added = Entry(module: "rad.beta");
        var change = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, added, 499);

        Assert.Equal([added], LogFilterModel.EntriesToObserve(change, [Entry(), added])!);
    }

    [Fact]
    public void AnEviction_AsksForNothing()
    {
        // Once the Log is full every landed entry evicts the oldest. Choices never shrink and a removal adds none, so
        // re-reading all 500 entries per eviction was work for nothing.
        var change = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, Entry(), 0);

        Assert.Null(LogFilterModel.EntriesToObserve(change, [Entry(), Entry(module: "rad.beta")]));
    }

    [Theory]
    [InlineData(NotifyCollectionChangedAction.Reset)]
    [InlineData(NotifyCollectionChangedAction.Replace)]
    [InlineData(NotifyCollectionChangedAction.Move)]
    public void AnyOtherChange_ReadsEveryEntry(NotifyCollectionChangedAction action)
    {
        var all = new List<LogEntry> { Entry(), Entry(module: "rad.beta") };
        var change = action switch
        {
            NotifyCollectionChangedAction.Reset => new NotifyCollectionChangedEventArgs(action),
            NotifyCollectionChangedAction.Replace => new NotifyCollectionChangedEventArgs(action, all[1], all[0], 0),
            _ => new NotifyCollectionChangedEventArgs(action, all[1], 1, 0),
        };

        Assert.Equal(all, LogFilterModel.EntriesToObserve(change, all)!);
    }

    [Fact]
    public void ANewModel_PassesEverything()
    {
        var model = new LogFilterModel();

        Assert.True(model.Passes(Entry(RadKitLogLevel.Verbose, module: "", command: "", message: "")));
    }

    [Theory]
    [InlineData(0, RadKitLogLevel.Verbose)]
    [InlineData(1, RadKitLogLevel.Debug)]
    [InlineData(2, RadKitLogLevel.Information)]
    [InlineData(3, RadKitLogLevel.Warning)]
    [InlineData(4, RadKitLogLevel.Error)]
    [InlineData(5, RadKitLogLevel.Fatal)]
    [InlineData(-1, RadKitLogLevel.Verbose)]
    [InlineData(6, RadKitLogLevel.Verbose)]
    public void LevelChoices_MapToTheirThreshold_AndAnythingElseToVerbose(int index, RadKitLogLevel expected)
    {
        Assert.Equal(6, LogFilterModel.LevelChoices.Count);
        Assert.Equal(expected, LogFilterModel.LevelAt(index));
    }

    [Fact]
    public void TheLevel_IsAThreshold()
    {
        var model = new LogFilterModel { MinLevel = RadKitLogLevel.Warning };

        Assert.False(model.Passes(Entry(RadKitLogLevel.Information)));
        Assert.True(model.Passes(Entry(RadKitLogLevel.Warning)));
        Assert.True(model.Passes(Entry(RadKitLogLevel.Fatal)));
    }

    [Theory]
    [InlineData("ROOM 12")]   // the message
    [InlineData("ALPHA")]     // the module
    [InlineData("hel")]       // the command
    public void TheText_MatchesMessageModuleOrCommand_IgnoringCase(string text)
    {
        var model = new LogFilterModel { Text = text };

        Assert.True(model.Passes(Entry()));
        Assert.False(model.Passes(Entry(module: "rad.beta", command: "Other", message: "Nothing here")));
    }

    [Fact]
    public void TheModuleAndCommand_MatchWhole_IgnoringCase()
    {
        var model = new LogFilterModel { Module = "RAD.ALPHA", Command = "hello" };

        Assert.True(model.Passes(Entry()));
        Assert.False(model.Passes(Entry(module: "rad.alpha.extra")));    // whole value, not a substring
        Assert.False(model.Passes(Entry(command: "HelloWorld")));
    }

    [Fact]
    public void EveryFilter_MustPass()
    {
        var model = new LogFilterModel { MinLevel = RadKitLogLevel.Warning, Module = "rad.alpha" };

        Assert.False(model.Passes(Entry(RadKitLogLevel.Error, module: "rad.beta")));
        Assert.False(model.Passes(Entry(RadKitLogLevel.Information, module: "rad.alpha")));
        Assert.True(model.Passes(Entry(RadKitLogLevel.Error, module: "rad.alpha")));
    }

    [Fact]
    public void Observe_OffersEachModuleAndCommandOnce_InFirstSeenOrder_IgnoringCaseAndEmptyValues()
    {
        var model = new LogFilterModel();

        var first = model.Observe(new[] { Entry(module: "rad.b", command: "Two"), Entry(module: "rad.a", command: "") });
        var second = model.Observe(new[] { Entry(module: "RAD.B", command: "one"), Entry(module: "", command: "two") });

        Assert.Equal(new[] { "rad.b", "rad.a" }, first.Modules);
        Assert.Equal(new[] { "Two" }, first.Commands);
        Assert.Empty(second.Modules);                 // "RAD.B" is "rad.b"; an empty module is not offered
        Assert.Equal(new[] { "one" }, second.Commands); // "two" is "Two"
        Assert.Equal(new[] { "rad.b", "rad.a" }, model.ModuleChoices);
        Assert.Equal(new[] { "Two", "one" }, model.CommandChoices);
    }

    // ---- TASK-054: each drop-down offers only what goes with the other's selection

    private static LogFilterModel ThreeModules()
    {
        var model = new LogFilterModel();
        model.Observe(new[]
        {
            Entry(module: "rad.a", command: "Hello"), Entry(module: "rad.b", command: "Sync"),
            Entry(module: "rad.a", command: "Export"), Entry(module: "Core", command: ""),
            Entry(module: "rad.b", command: "hello"),
        });
        return model;
    }

    [Fact]
    public void WithNoSelection_BothDropDownsOfferEverything()
    {
        var model = ThreeModules();

        Assert.Equal(new[] { "rad.a", "rad.b", "Core" }, model.ModulesOffered);
        Assert.Equal(new[] { "Hello", "Sync", "Export" }, model.CommandsOffered);
    }

    [Fact]
    public void SelectingAModule_NarrowsTheCommands_ToThoseItLogged()
    {
        var model = ThreeModules();

        model.SelectModule(LogFilterModel.ChoiceIndex(model.ModulesOffered, "rad.a"));

        Assert.Equal(new[] { "Hello", "Export" }, model.CommandsOffered);
        Assert.Equal(new[] { "rad.a", "rad.b", "Core" }, model.ModulesOffered); // the module's own list is not narrowed by itself
    }

    [Fact]
    public void SelectingACommand_NarrowsTheModules_ToThoseThatLoggedIt_IgnoringCase()
    {
        var model = ThreeModules();

        model.SelectCommand(LogFilterModel.ChoiceIndex(model.CommandsOffered, "Hello"));

        Assert.Equal(new[] { "rad.a", "rad.b" }, model.ModulesOffered); // Core logged no command
    }

    [Fact]
    public void ASelection_IndexesTheNarrowedList()
    {
        var model = ThreeModules();
        model.SelectModule(LogFilterModel.ChoiceIndex(model.ModulesOffered, "rad.a"));

        model.SelectCommand(2); // rad.a's commands: Hello, Export (the whole list's second is Sync)

        Assert.Equal("Export", model.Command);
    }

    [Fact]
    public void AStillValidSelection_IsKept_WhenTheSiblingChanges()
    {
        var model = ThreeModules();
        model.SelectCommand(LogFilterModel.ChoiceIndex(model.CommandsOffered, "Hello"));

        model.SelectModule(LogFilterModel.ChoiceIndex(model.ModulesOffered, "rad.b"));

        Assert.Equal("rad.b", model.Module);
        Assert.Equal("Hello", model.Command); // rad.b logged it too
        var (moduleIndex, commandIndex) = model.RestoreSelections();
        Assert.Equal("rad.b", model.ModulesOffered[moduleIndex - 1]);
        Assert.Equal("Hello", model.CommandsOffered[commandIndex - 1]);
    }

    [Fact]
    public void ACommandTheModuleDidNotLog_FallsBackToAll()
    {
        // The drop-downs narrow each other, so a pick never makes the other invalid; a pair that does not fit (set by
        // hand here) keeps the module and clears the command.
        var model = ThreeModules();
        model.Module = "rad.b";
        model.Command = "Export"; // only rad.a logged it

        var (moduleIndex, commandIndex) = model.RestoreSelections();

        Assert.Equal(("rad.b", ""), (model.Module, model.Command));
        Assert.Equal("rad.b", model.ModulesOffered[moduleIndex - 1]);
        Assert.Equal(0, commandIndex);
    }

    [Fact]
    public void ANewPairing_OfKnownValues_IsAChangeTheDropDownsMustShow()
    {
        var model = ThreeModules();
        model.SelectModule(LogFilterModel.ChoiceIndex(model.ModulesOffered, "rad.b"));
        var before = model.Revision;

        model.Observe(new[] { Entry(module: "rad.b", command: "Export") }); // both known; the pair is new

        Assert.NotEqual(before, model.Revision);
        Assert.Contains("Export", model.CommandsOffered);
        var again = model.Revision;
        model.Observe(new[] { Entry(module: "RAD.B", command: "export") });
        Assert.Equal(again, model.Revision);
    }

    [Fact]
    public void ChoiceIndex_IsAllForEmpty_OneBasedForAnOfferedValue_IgnoringCase()
    {
        var model = new LogFilterModel();
        model.Observe(new[] { Entry(module: "rad.a"), Entry(module: "rad.b") });

        Assert.Equal(0, LogFilterModel.ChoiceIndex(model.ModuleChoices, ""));
        Assert.Equal(2, LogFilterModel.ChoiceIndex(model.ModuleChoices, "RAD.B"));
        Assert.Equal(-1, LogFilterModel.ChoiceIndex(model.ModuleChoices, "rad.gone"));
    }

    [Fact]
    public void RestoreSelections_KeepsAnOfferedValue_AndClearsOneNoLongerOffered()
    {
        var model = new LogFilterModel { Module = "rad.a", Command = "Gone" };
        model.Observe(new[] { Entry(module: "rad.a", command: "Hello") });

        var (moduleIndex, commandIndex) = model.RestoreSelections();

        Assert.Equal(1, moduleIndex);
        Assert.Equal("rad.a", model.Module);
        Assert.Equal(0, commandIndex);   // "All"
        Assert.Equal("", model.Command); // and the filter no longer applies
    }

    [Fact]
    public void SelectChoice_ReadsAllAsNoFilter()
    {
        var model = new LogFilterModel();
        model.Observe(new[] { Entry(module: "rad.a", command: "Hello") });

        model.SelectModule(1);
        model.SelectCommand(1);
        Assert.Equal("rad.a", model.Module);
        Assert.Equal("Hello", model.Command);

        model.SelectModule(0);
        model.SelectCommand(-1);
        Assert.Equal("", model.Module);
        Assert.Equal("", model.Command);
    }
}
