using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-200: a click handler's failure (the clipboard held by another process, Explorer refusing a folder) is logged
/// and shown, never thrown into WPF, where it would reach Revit's dispatcher.
/// </summary>
public sealed class UiActionGuardTests
{
    public UiActionGuardTests() => LogCapture.Install();

    [Fact]
    public void AFailure_IsLoggedAndShown_NotThrown()
    {
        var shown = new List<string>();
        var action = $"Copy {Guid.NewGuid():N}";

        UiActionGuard.Run(action, () => throw new COMException("OpenClipboard failed"), shown.Add);

        var message = Assert.Single(shown);
        Assert.Contains(action, message);
        Assert.Contains("OpenClipboard failed", message);
        var logged = Assert.Single(LogCapture.Matching("Action", action));
        Assert.IsType<COMException>(logged.Exception);
    }

    [Fact]
    public void ASuccess_ShowsNothing()
    {
        var shown = new List<string>();
        var ran = false;

        UiActionGuard.Run("Open", () => ran = true, shown.Add);

        Assert.True(ran);
        Assert.Empty(shown);
    }

    [Fact]
    public void AFailureToShowTheFailure_IsNotThrownEither()
    {
        var action = $"Open {Guid.NewGuid():N}";
        UiActionGuard.Run(action, () => throw new InvalidOperationException("no"), _ => throw new InvalidOperationException("no window"));
        Assert.NotEmpty(LogCapture.Matching("Action", action));
    }
}
