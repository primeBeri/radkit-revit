using System.Collections.Generic;
using RadKit.Revit.Core.Config;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// How the machine's update policy (TASK-175, decision-007) governs the start-up check and Update Modules, and what
/// each says, and whether Install from file… may install (decision-032). Revit-free, so headless tests pin it.
/// </summary>
internal static class UpdatePolicyText
{
    /// <summary>The start-up check runs when the machine does not turn updates off, the user's <c>check-for-updates</c>
    /// is on (a user may be stricter than the machine, never looser), and there is a source.</summary>
    public static bool StartupCheckRuns(CoreConfig config)
        => config.UpdatePolicy != UpdatePolicy.Off && config.CheckForUpdates && config.Sources.Count > 0;

    /// <summary>The start-up notice's last line: where updates are installed from.</summary>
    public static string NoticeInstallLine(UpdatePolicy policy) => policy == UpdatePolicy.Notify
        ? "No update has been applied automatically. Your administrator installs updates on this computer."
        : "No update has been applied automatically. Install them with Modules › Update all (RAD·kit tab).";

    /// <summary>The start-up notice's closing lines. Rows waiting for the Core are said to be installable once it runs,
    /// except under <see cref="UpdatePolicy.Notify"/>, where nothing is installed here.</summary>
    public static IEnumerable<string> NoticeClosingLines(UpdatePolicy policy, bool awaitingCore)
    {
        yield return NoticeInstallLine(policy);
        if (awaitingCore && policy != UpdatePolicy.Notify)
            yield return "Those marked 'after the Core restart' can be installed once the new Core is running.";
    }

    /// <summary>Update Modules under <see cref="UpdatePolicy.Off"/>: nothing is checked.</summary>
    public static string TurnedOff =>
        $"Updates are turned off on this computer by its administrator, in {ConfigLoader.DefaultMachineConfigPath}.\n\n" +
        "Ask your administrator to install the updates you need.";

    /// <summary>Whether Install from file… may install: the machine config's <c>install-from-file:</c> (TASK-295).</summary>
    public static bool InstallFromFileAllowed(CoreConfig config) => config.InstallFromFileAllowed;

    /// <summary>Install from file… when the machine config blocks it.</summary>
    public static string InstallFromFileTurnedOff =>
        "Installing modules from a file is turned off on this computer by its administrator, in " +
        $"{ConfigLoader.DefaultMachineConfigPath}.\n\nAsk your administrator to install the modules you need.";

    /// <summary>Update Modules under <see cref="UpdatePolicy.Notify"/>: the updates are listed, none is installed.</summary>
    public static string NotifyHeader(int count) =>
        $"{count} update(s) available. Your administrator installs updates on this computer, so none can be installed " +
        "from here.";
}
