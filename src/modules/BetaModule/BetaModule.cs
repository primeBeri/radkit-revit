using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Ui;

namespace BetaModule;

public class BetaModuleEntry : IRadKitModule
{
    private static BetaModuleEntry? _instance;

    private IRadKitLogger? _log;
    private ModuleManifest? _manifest;
    private System.Windows.Window? _window; // a plain Window: see BetaWindow

    public void OnLoad(IRadKitServiceProvider services)
    {
        _instance = this;
        _log      = services.GetLogger();
        _manifest = services.GetManifest();
        _log.Info("BetaModule loaded");
    }

    // OnRevitStartup and OnRevitShutdown are left to IRadKitModule's empty defaults (TASK-185): this module
    // subscribes to no Revit events. OnUnload is not optional here: it closes the window, or the ALC can't unload.
    public void OnUnload()
    {
        _window?.Close();
        _window = null;
        _log?.Info("BetaModule unloaded — WPF window closed");
        _instance = null;
    }

    internal static void ShowWindow()
    {
        if (_instance is null) return;

        if (_instance._window is null || !_instance._window.IsLoaded)
        {
            var m = _instance._manifest;
            var window = BetaWindow.Create(m?.Name ?? "", m?.Version ?? "", m?.Id ?? "", m?.Guid.ToString() ?? "", _instance._log);
            _instance._window = window;
            window.Show();
        }
        else
        {
            _instance._window.Activate();
        }
    }
}

/// <summary>
/// The Hello Beta buttons: a tour of the UI service's chooser and pickers (TASK-087). Every answer, cancelled
/// included, is written to the Output window, so the result is visible after the dialog closes.
/// </summary>
public class BetaCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        var choice = Ui.Choose("What would you like to try?",
        [
            new UiChoice("Pick a file", "The Windows Open dialog, filtered to Revit projects"),
            new UiChoice("Pick a folder", "The Windows folder dialog"),
            "Just say hello",
        ], "Beta");

        switch (choice)
        {
            case 0:
                return Report("File", Ui.PickFile("Revit projects (*.rvt)|*.rvt|All files (*.*)|*.*", "Pick a file"));
            case 1:
                return Report("Folder", Ui.PickFolder("Pick a folder"));
            case 2:
                Ui.Alert("Hello from BetaModule v1!", "Beta");
                Output.WriteLine("Said hello.");
                return Result.Succeeded;
            default:
                Output.WriteLine("Cancelled.");
                return Result.Cancelled;
        }
    }

    // A cancelled picker cancels the command, as a cancelled choice does.
    private Result Report(string what, string? path)
    {
        Output.WriteLine(path is null ? $"{what}: cancelled." : $"{what}: {path}");
        return path is null ? Result.Cancelled : Result.Succeeded;
    }
}
