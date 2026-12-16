using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-368: while Module Management runs an operation, the top bar looks unavailable as well as the rows' buttons, so
/// Add, Reload all and Update all can't be clicked while a dialog the operation shows (owned by Revit's window) is up.
/// </summary>
public sealed class ModuleManagementBusyTests
{
    [StaFact]
    public void Enter_DisablesTheTopBarAndEveryRow_ExitEnablesThem()
    {
        var (topBar, rows, busy) = Arrange();

        Assert.True(busy.TryEnter());

        Assert.True(busy.IsBusy);
        Assert.False(topBar.IsEnabled);
        Assert.All(rows, row => Assert.False(row.IsEnabled));

        busy.Exit();

        Assert.False(busy.IsBusy);
        Assert.True(topBar.IsEnabled);
        Assert.All(rows, row => Assert.True(row.IsEnabled));
    }

    [StaFact]
    public void ASecondEnter_IsRefused_AndOneExitEndsIt()
    {
        var (topBar, _, busy) = Arrange();
        Assert.True(busy.TryEnter());

        Assert.False(busy.TryEnter()); // a double click, or a click while the operation's dialog is up

        busy.Exit();
        Assert.True(topBar.IsEnabled);
        Assert.True(busy.TryEnter());
    }

    [StaFact]
    public void Exit_EnablesTheRowsAsTheyAreThen_NotAsTheyWereAtEnter()
    {
        // An operation rebuilds rows (RefreshRow, RebuildRows): the panels re-enabled are the current ones.
        var rows = new List<UIElement> { new StackPanel() };
        var busy = new ModuleManagementBusy(new Grid(), () => rows);
        Assert.True(busy.TryEnter());

        rows[0] = new StackPanel { IsEnabled = false };
        busy.Exit();

        Assert.True(rows[0].IsEnabled);
    }

    [StaFact]
    public void AButtonDisabledByItsOwnRule_StaysDisabledAfterExit()
    {
        // The bar's buttons keep their own state (Update all with nothing to update): only the bar itself is switched.
        var update = new Button { IsEnabled = false };
        var reload = new Button();
        var topBar = new StackPanel { Children = { update, reload } };
        var busy = new ModuleManagementBusy(topBar, () => []);

        Assert.True(busy.TryEnter());
        Assert.False(reload.IsEnabled);
        busy.Exit();

        Assert.False(update.IsEnabled);
        Assert.True(reload.IsEnabled);
    }

    private static (Grid TopBar, List<UIElement> Rows, ModuleManagementBusy Busy) Arrange()
    {
        var topBar = new Grid();
        var rows = new List<UIElement> { new StackPanel(), new StackPanel() };
        return (topBar, rows, new ModuleManagementBusy(topBar, () => rows));
    }
}
