using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// Refuses every save, Save As and synchronise with central made through the Revit API or UI in the running Revit
/// while it is installed. <see cref="RevitCommandRunner.Run"/> installs one around every command it runs; install one
/// yourself around other code under test that might save. Other ways of writing a file (<c>Application.CopyModel</c>,
/// plain file IO) are not saves, and the guard does not see them.
/// </summary>
/// <remarks>
/// <para>
/// Revit 2027 has no Viewer mode, so a test run there takes a licence and a save would succeed; on 2025 and 2026
/// Viewer mode blocks saves as well. The guard cancels Revit's <c>DocumentSaving</c>, <c>DocumentSavingAs</c> and
/// <c>DocumentSynchronizingWithCentral</c> events, so the save never starts on any year. In Viewer mode Revit refuses a
/// save itself before it raises the event, so the guard records nothing there.
/// </para>
/// <para>
/// Dispose it when the test ends: until then it refuses every save in that Revit, yours included, and in a Revit the
/// tests attached to (<c>NUnit.Open</c> false) an undisposed guard refuses your own saves until Revit closes. Guards
/// installed together each refuse and record the same save. A save Revit raises as not cancellable goes through and is
/// not listed in <see cref="RefusedSaves"/>; <see cref="RevitCommandRunner.Run"/> fails the run on one. None was seen
/// on Revit 2027 for Save, Save As, a family's Save As or a close that saves.
/// </para>
/// <code>
/// using var guard = RevitSaveGuard.Install(uiApplication);
/// exporter.Run(doc);
/// Assert.That(guard.RefusedSaves, Is.Empty, "the exporter should not save the model");
/// </code>
/// <para>In-Revit only: it names Revit types. Install and dispose it on Revit's API thread, where tests run.</para>
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "In-Revit only: it names Revit types, so the headless tier can't run it. CommandRunnerIntegrationTests covers it inside Revit, which CI can't run (TASK-184).")]
public sealed class RevitSaveGuard : IDisposable
{
    private readonly RevitApplication _application;
    private readonly List<string> _refused = new();
    private readonly List<string> _notRefused = new();
    private bool _disposed;

    private RevitSaveGuard(RevitApplication application)
    {
        _application = application;
        RefusedSaves = _refused.AsReadOnly();
        NotRefused = _notRefused.AsReadOnly();
        try
        {
            _application.DocumentSaving += OnSaving;
            _application.DocumentSavingAs += OnSavingAs;
            _application.DocumentSynchronizingWithCentral += OnSynchronizing;
        }
        catch
        {
            // Off Revit's API thread a subscription can throw: leave none behind, or that Revit refuses saves until it
            // closes. Each removal is tried on its own, so the original exception is the one that propagates.
            RemoveQuietly(() => _application.DocumentSaving -= OnSaving);
            RemoveQuietly(() => _application.DocumentSavingAs -= OnSavingAs);
            RemoveQuietly(() => _application.DocumentSynchronizingWithCentral -= OnSynchronizing);
            throw;
        }
    }

    /// <summary>Installs a guard on the running Revit; it refuses saves until it is disposed.</summary>
    /// <param name="uiApplication">The running Revit, as the test runner provides it.</param>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="uiApplication"/> is null.</exception>
    public static RevitSaveGuard Install(UIApplication uiApplication)
    {
        ArgumentNullException.ThrowIfNull(uiApplication);
        return new RevitSaveGuard(uiApplication.Application);
    }

    /// <summary>
    /// The saves the guard refused, in order, one line each naming the operation and the document's title, for
    /// example <c>Save of 'sample'</c>. The text is for diagnostics: assert on the count, or that a line contains the
    /// title.
    /// </summary>
    public IReadOnlyList<string> RefusedSaves { get; }

    /// <summary>
    /// Saves Revit raised as not cancellable, which went through: the runner fails the run on one. None was seen on
    /// Revit 2027 for Save, Save As, a family's Save As or a close that saves (TASK-322).
    /// </summary>
    internal IReadOnlyList<string> NotRefused { get; }

    /// <summary>Removes the guard, so Revit saves again. Safe to call more than once.</summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _application.DocumentSaving -= OnSaving;
        _application.DocumentSavingAs -= OnSavingAs;
        _application.DocumentSynchronizingWithCentral -= OnSynchronizing;
    }

    private static void RemoveQuietly(Action action)
    {
        try { action(); }
        catch (Exception) { /* the subscription's own exception is the one to report */ }
    }


    private void OnSaving(object? sender, DocumentSavingEventArgs e) => Refuse(e, "Save");

    private void OnSavingAs(object? sender, DocumentSavingAsEventArgs e) => Refuse(e, "Save As");

    private void OnSynchronizing(object? sender, DocumentSynchronizingWithCentralEventArgs e) =>
        Refuse(e, "Synchronise with central");

    private void Refuse(RevitAPIPreDocEventArgs e, string operation)
    {
        var line = $"{operation} of '{e.Document?.Title}'";
        if (!e.Cancellable)
        {
            _notRefused.Add(line);
            return;
        }
        e.Cancel();
        _refused.Add(line);
    }
}
