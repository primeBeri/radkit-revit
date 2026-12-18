using System.Collections.Generic;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// The caller-side presenter for <see cref="RibbonSyncReport"/>s (TASK-106): ONE coalesced,
/// non-modal Output-window notice per reload/update batch — and nothing at all when every item
/// applied cleanly. Callers (dev-reload batch, Module Management, Reload Modules, the RV1-F
/// updater) invoke this on the Revit UI thread after their whole batch completes; never show
/// per-button dialogs (the TASK-065 lesson).
/// </summary>
internal static class RibbonSyncNotice
{
    public static void Publish(IReadOnlyList<RibbonSyncReport> reports)
    {
        var lines = RibbonSyncReport.ComposeNoticeLines(reports);
        if (lines is null)
            return;

        // A real command block, so the notice gets its own title and an outcome footer (output outside a
        // command would get an ad hoc block, titled only by its channel and with no footer). Callers are on the UI thread, so the block is written
        // atomically with no interleave risk.
        var channel = new CoreOutputChannel("Core", "Ribbon Update");
        channel.BeginCommand("Ribbon update");
        channel.WriteHeader("Ribbon changes");
        foreach (var line in lines)
            channel.WriteLine(line);
        channel.EndCommand("see details above", CommandEnd.Succeeded); // a notice: a toast (TASK-394)
    }
}
