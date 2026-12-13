using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using RadKit.Revit.Core.Loader;
using Serilog.Events;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-302: module state changes only through <see cref="ModuleRecordState.TransitionTo"/> and its table.</summary>
public class ModuleStateTransitionsTests
{
    // The lifecycle, written out independently of the table it pins.
    private static readonly HashSet<(ModuleState From, ModuleState To)> Legal =
    [
        (ModuleState.Discovered, ModuleState.Loading),
        (ModuleState.Unloaded, ModuleState.Loading),
        (ModuleState.Error, ModuleState.Loading),       // TASK-105: a retry from Error
        (ModuleState.Disabled, ModuleState.Loading),    // Enable
        (ModuleState.Loading, ModuleState.Active),
        (ModuleState.Active, ModuleState.Unloading),
        (ModuleState.Unloading, ModuleState.Unloaded),
        (ModuleState.Discovered, ModuleState.Disabled),
        (ModuleState.Loading, ModuleState.Disabled),    // disabled at the start-up scan
        (ModuleState.Unloaded, ModuleState.Disabled),
        (ModuleState.Error, ModuleState.Disabled),
        (ModuleState.Disabled, ModuleState.Disabled),
        .. Enum.GetValues<ModuleState>().Select(from => (from, ModuleState.Error)),   // a failure can happen anywhere
    ];

    public static TheoryData<ModuleState, ModuleState> AllPairs()
    {
        var data = new TheoryData<ModuleState, ModuleState>();
        foreach (var from in Enum.GetValues<ModuleState>())
            foreach (var to in Enum.GetValues<ModuleState>())
                data.Add(from, to);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void TheTable_AllowsExactlyTheLifecycle(ModuleState from, ModuleState to)
        => Assert.Equal(Legal.Contains((from, to)), ModuleStateTransitions.IsAllowed(from, to));

    [Fact]
    public void ALegalTransition_ChangesTheState()
    {
        var record = new ModuleRecordState { DirectoryPath = @"C:\m\legal", State = ModuleState.Loading };

        Assert.True(record.TransitionTo(ModuleState.Active, "test"));

        Assert.Equal(ModuleState.Active, record.State);
    }

    [Fact]
    public void ALegalTransition_IsLoggedAtDebug_NamingBothStates()
    {
        LogCapture.Install();
        var reason = $"legal-{Guid.NewGuid():N}";
        var record = new ModuleRecordState { DirectoryPath = @"C:\m\logged", State = ModuleState.Active };

        record.TransitionTo(ModuleState.Unloading, reason);

        var logged = Assert.Single(LogCapture.Matching("Reason", reason));
        Assert.Equal(LogEventLevel.Debug, logged.Level);
        Assert.Equal("Active", logged.Properties["From"].ToString());
        Assert.Equal("Unloading", logged.Properties["To"].ToString());
    }

    [Fact]
    public void AnIllegalTransition_IsRefusedAndLogged_AndTheStateStays()
    {
        LogCapture.Install();
        var reason = $"refusal-{Guid.NewGuid():N}";
        var record = new ModuleRecordState { DirectoryPath = @"C:\m\illegal", State = ModuleState.Unloaded };

        bool changed;
        using (RefusedTransitionGuard.ExpectRefusals())
            changed = record.TransitionTo(ModuleState.Active, reason);

        Assert.False(changed);
        Assert.Equal(ModuleState.Unloaded, record.State);
        var logged = Assert.Single(LogCapture.Matching("Reason", reason));
        Assert.Equal(LogEventLevel.Warning, logged.Level);
    }

    [Fact]
    public void State_HasNoSetterButInit_SoOnlyTransitionToChangesIt()
    {
        var setter = typeof(ModuleRecordState).GetProperty(nameof(ModuleRecordState.State))!.SetMethod!;

        Assert.True(setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)),
            "ModuleRecordState.State must stay init-only: change a record's state with TransitionTo, which applies " +
            "ModuleStateTransitions and logs a refused transition (TASK-302).");
    }
}
