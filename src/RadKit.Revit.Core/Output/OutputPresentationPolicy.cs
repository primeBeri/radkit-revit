using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.Core.Output;

/// <summary>Where a command's output is shown when the command ends (TASK-394).</summary>
internal enum OutputSurface
{
    /// <summary>Nothing: the command wrote nothing.</summary>
    None,

    /// <summary>A toast on Revit's frame that opens the Output window at the command's output when clicked.</summary>
    Toast,

    /// <summary>The Output window, on the Output tab.</summary>
    Window,
}

/// <summary>How a command ended, as the output decision needs it.</summary>
internal enum CommandEnd
{
    Succeeded,
    Cancelled,
    Failed,
    Threw,
}

/// <summary>
/// The output presentation decision (TASK-394), pure so the headless suite covers it. A module says per command,
/// in <c>module.huml</c>'s <c>output</c>, whether its output opens the Output window or shows a toast; unset inherits
/// the module's value, then <see cref="Default"/>. An error always opens the window, and the user's
/// <c>always-open-output</c> setting opens it for everything.
/// </summary>
internal static class OutputPresentationPolicy
{
    /// <summary>Core's default for a command or module that sets no <c>output</c>: the owner's decision, 2026-12-18.</summary>
    public const OutputPresentation Default = OutputPresentation.Toast;

    /// <summary>Whether a command's (or a module's) own value, inherited as the manifest says, is the window.</summary>
    public static bool OpensWindow(OutputPresentation? command, OutputPresentation? module)
        => (command ?? module ?? Default) == OutputPresentation.Window;

    /// <summary>Whether a write opens the Output window at once, as every write did before TASK-394.</summary>
    public static bool WriteOpensWindow(bool alwaysOpenOutput, bool opensWindow) => alwaysOpenOutput || opensWindow;

    /// <summary>Where a command's output goes when it ends.</summary>
    public static OutputSurface AtEnd(bool alwaysOpenOutput, bool opensWindow, CommandEnd end, bool wroteOutput)
    {
        if (end == CommandEnd.Threw)
            return OutputSurface.Window; // the proxy has written the traceback
        if (!wroteOutput)
            return OutputSurface.None;
        if (end == CommandEnd.Failed || WriteOpensWindow(alwaysOpenOutput, opensWindow))
            return OutputSurface.Window;
        return OutputSurface.Toast;
    }
}
