using System;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-394 AC#5: the setting × module value × command value × outcome table.</summary>
public sealed class OutputPresentationPolicyTests
{
    [Theory]
    [InlineData(null, null, false)] // Core's default: a toast
    [InlineData(null, OutputPresentation.Toast, false)]
    [InlineData(null, OutputPresentation.Window, true)] // the button inherits the module's value
    [InlineData(OutputPresentation.Toast, OutputPresentation.Window, false)] // the button's own value wins
    [InlineData(OutputPresentation.Window, OutputPresentation.Toast, true)]
    [InlineData(OutputPresentation.Window, null, true)]
    public void OpensWindow_TakesTheCommandsValue_ThenTheModules_ThenToast(
        OutputPresentation? command, OutputPresentation? module, bool expected)
        => Assert.Equal(expected, OutputPresentationPolicy.OpensWindow(command, module));

    [Theory]
    // A toast command that wrote: a toast for a success or a cancel; the window for Failed.
    [InlineData(false, false, nameof(CommandEnd.Succeeded), true, nameof(OutputSurface.Toast))]
    [InlineData(false, false, nameof(CommandEnd.Cancelled), true, nameof(OutputSurface.Toast))]
    [InlineData(false, false, nameof(CommandEnd.Failed), true, nameof(OutputSurface.Window))]
    // Nothing written: nothing shown, unless it threw (the proxy writes the traceback).
    [InlineData(false, false, nameof(CommandEnd.Succeeded), false, nameof(OutputSurface.None))]
    [InlineData(false, false, nameof(CommandEnd.Failed), false, nameof(OutputSurface.None))]
    [InlineData(false, false, nameof(CommandEnd.Threw), false, nameof(OutputSurface.Window))]
    [InlineData(false, false, nameof(CommandEnd.Threw), true, nameof(OutputSurface.Window))]
    // A window command keeps the window.
    [InlineData(false, true, nameof(CommandEnd.Succeeded), true, nameof(OutputSurface.Window))]
    [InlineData(false, true, nameof(CommandEnd.Succeeded), false, nameof(OutputSurface.None))]
    // The user's always-open-output setting overrides every module.
    [InlineData(true, false, nameof(CommandEnd.Succeeded), true, nameof(OutputSurface.Window))]
    [InlineData(true, false, nameof(CommandEnd.Cancelled), true, nameof(OutputSurface.Window))]
    [InlineData(true, false, nameof(CommandEnd.Succeeded), false, nameof(OutputSurface.None))]
    public void AtEnd_FollowsTheTable(bool alwaysOpenOutput, bool opensWindow, string end, bool wrote, string expected)
        => Assert.Equal(Enum.Parse<OutputSurface>(expected),
            OutputPresentationPolicy.AtEnd(alwaysOpenOutput, opensWindow, Enum.Parse<CommandEnd>(end), wrote));

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    public void WriteOpensWindow_OnlyForAWindowCommand_OrTheSetting(bool alwaysOpenOutput, bool opensWindow, bool expected)
        => Assert.Equal(expected, OutputPresentationPolicy.WriteOpensWindow(alwaysOpenOutput, opensWindow));
}
