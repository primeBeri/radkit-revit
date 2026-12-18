using System;
using System.Collections.Generic;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-394: what a write and a command's end show. A toast command's writes no longer open the Output window; its end
/// shows a toast, or the window for a failure; a write outside a command toasts its block once, however many lines.
/// </summary>
public sealed class OutputPresenterTests
{
    private readonly OutputHistory _history = new();
    private readonly FakeSurfaces _surfaces = new();
    private readonly Queue<Action> _posted = new();
    private readonly OutputPresenter _presenter;

    public OutputPresenterTests() => _presenter = new OutputPresenter(() => _history, _surfaces, _posted.Enqueue);

    private void RunPosted()
    {
        while (_posted.TryDequeue(out var action))
            action();
    }

    private OutputCommandBlock Write(string module, string command, string text)
    {
        _history.AppendEntry(new OutputEntry(module, command, text, OutputEntryKind.Line));
        return _history.Current!;
    }

    private OutputCommandBlock RunCommand(string module, string command, string? text)
    {
        _history.BeginCommand(module, command, command, DateTimeOffset.Now);
        if (text is not null)
            Write(module, command, text);
        return _history.EndCommand("done", DateTimeOffset.Now)!;
    }

    [Fact]
    public void AWindowCommandsWrite_OpensTheWindow()
    {
        _presenter.Written(opensWindow: true);

        Assert.Equal(1, _surfaces.Opened);
        Assert.Empty(_surfaces.Toasts);
    }

    [Fact]
    public void AToastCommandsWrite_DuringTheCommand_ShowsNothing()
    {
        _history.BeginCommand("acme.tools", "Tidy", "Tidy", DateTimeOffset.Now);
        Write("acme.tools", "Tidy", "12 tags deleted");

        _presenter.Written(opensWindow: false);
        RunPosted();

        Assert.Equal(0, _surfaces.Opened);
        Assert.Empty(_surfaces.Toasts);
    }

    [Fact]
    public void WritesOutsideACommand_ToastTheirBlockOnce()
    {
        var block = Write("acme.tools", "", "Tab Colouring is on");
        _presenter.Written(opensWindow: false);
        Write("acme.tools", "", "3 documents coloured");
        _presenter.Written(opensWindow: false);

        RunPosted();

        Assert.Equal(block, Assert.Single(_surfaces.Toasts));
        Assert.Equal(0, _surfaces.Opened);
    }

    [Fact]
    public void AWriteOutsideACommand_ShowsNoToast_WhileTheWindowIsShowing()
    {
        _surfaces.WindowShowing = true;
        Write("acme.tools", "", "Tab Colouring is on");

        _presenter.Written(opensWindow: false);
        RunPosted();

        Assert.Empty(_surfaces.Toasts);
    }

    [Fact]
    public void AlwaysOpenOutput_OpensTheWindow_ForAToastCommandsWrite()
    {
        _presenter.AlwaysOpenOutput = true;

        _presenter.Written(opensWindow: false);

        Assert.Equal(1, _surfaces.Opened);
    }

    [Fact]
    public void AToastCommandThatSucceeds_ShowsAToastForItsBlock()
    {
        var block = RunCommand("acme.tools", "Tidy", "12 tags deleted");

        _presenter.CommandEnded(block, opensWindow: false, CommandEnd.Succeeded);

        Assert.Equal(block, Assert.Single(_surfaces.Toasts));
        Assert.Equal(0, _surfaces.Opened);
    }

    [Fact]
    public void AToastCommandThatSucceeds_ShowsNoToast_WhileTheWindowIsShowing()
    {
        _surfaces.WindowShowing = true;
        var block = RunCommand("acme.tools", "Tidy", "12 tags deleted");

        _presenter.CommandEnded(block, opensWindow: false, CommandEnd.Succeeded);

        Assert.Empty(_surfaces.Toasts);
    }

    [Theory]
    [InlineData(nameof(CommandEnd.Failed))]
    [InlineData(nameof(CommandEnd.Threw))]
    public void ACommandThatFails_OpensTheWindow_WhateverItsValue(string end)
    {
        var block = RunCommand("acme.tools", "Tidy", "Could not delete 2 tags");

        _presenter.CommandEnded(block, opensWindow: false, Enum.Parse<CommandEnd>(end));

        Assert.Equal(1, _surfaces.Opened);
        Assert.Empty(_surfaces.Toasts);
    }

    [Fact]
    public void ASilentCommand_ShowsNothing_UnlessItThrew()
    {
        _presenter.CommandEnded(null, opensWindow: false, CommandEnd.Succeeded);
        Assert.Equal(0, _surfaces.Opened);
        Assert.Empty(_surfaces.Toasts);

        _presenter.CommandEnded(null, opensWindow: false, CommandEnd.Threw);
        Assert.Equal(1, _surfaces.Opened);
    }

    [Fact]
    public void ASilentCommand_EndsWithNoBlock()
        => Assert.Null(RunCommand("acme.tools", "Tidy", text: null));

    private sealed class FakeSurfaces : IOutputSurfaces
    {
        public bool WindowShowing { get; set; }
        public int Opened { get; private set; }
        public List<OutputCommandBlock> Toasts { get; } = [];

        public void OpenWindow() => Opened++;

        public void Toast(OutputCommandBlock block) => Toasts.Add(block);
    }
}
