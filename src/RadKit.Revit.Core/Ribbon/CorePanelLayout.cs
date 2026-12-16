using System.Collections.Generic;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>What a Core panel item is in Revit's ribbon.</summary>
internal enum CoreItemKind
{
    /// <summary>A push button: runs <see cref="CoreItem.Command"/>.</summary>
    Push,

    /// <summary>A split button: its face runs its first item, always (not synchronised to the last one run).</summary>
    Split,

    /// <summary>A pulldown: a menu of push buttons.</summary>
    Pulldown,
}

/// <summary>
/// One item of Core's panel. <paramref name="Icon"/> names Core's embedded icon
/// (<c>RadKit.Revit.Core.Resources.{Icon}_{16|32}_{D|L}.png</c>); <paramref name="Command"/> is the full name of a push
/// button's command class, and null for a split button or a pulldown, whose <paramref name="Items"/> are push buttons.
/// <paramref name="Url"/> is the page a Links item opens (<c>CoreLinkCommand</c> reads it here), and null otherwise.
/// </summary>
internal sealed record CoreItem(
    string Name, string Text, string Tooltip, string Icon, CoreItemKind Kind, string? Command, IReadOnlyList<CoreItem> Items,
    string? Url = null)
{
    public static CoreItem Push(string name, string text, string tooltip, string icon, string command) =>
        new(name, text, tooltip, icon, CoreItemKind.Push, command, []);

    public static CoreItem Link(string name, string text, string tooltip, string icon, string command, string url) =>
        new(name, text, tooltip, icon, CoreItemKind.Push, command, [], url);

    public static CoreItem Menu(CoreItemKind kind, string name, string text, string tooltip, string icon, params CoreItem[] items) =>
        new(name, text, tooltip, icon, kind, null, items);
}

/// <summary>
/// Core's own ribbon panel (TASK-349): Output Log, Modules, Links and About (last since TASK-367), large, in that order, on the RAD·kit tab or on
/// the Add-Ins fallback panel (TASK-216). Revit-free, so <c>CorePanelLayoutTests</c> pins it; <c>App.CreateCoreRibbonPanel</c>
/// builds it. Command names use <c>nameof</c>, never <c>typeof</c>: loading a command type loads the Revit API.
/// </summary>
internal static class CorePanelLayout
{
    private const string Commands = "RadKit.Revit.Core.Commands.";

    public static IReadOnlyList<CoreItem> Items { get; } =
    [
        CoreItem.Push("OutputLog", "Output\nLog", "Open the RAD·kit output and log viewer.", "console",
            Commands + nameof(Core.Commands.ShowOutputWindowCommand)),

        CoreItem.Menu(CoreItemKind.Split, "Modules", "Modules",
            "Open Module Management, or reload or update every module from this button's menu.", "puzzle",
            CoreItem.Push("ModuleManagement", "Modules",
                "Open Module Management: each module's state, and reload, disable, update or remove it.", "puzzle",
                Commands + nameof(Core.Commands.ModuleManagementCommand)),
            CoreItem.Push("ReloadModules", "Reload all",
                "Unload every module, re-scan the modules folder and load them again. Save your model first.", "refresh",
                Commands + nameof(Core.Commands.ReloadModulesCommand)),
            CoreItem.Push("UpdateModules", "Update all…",
                "Check the update sources for RAD·kit Core and module updates, and list every one found, ticked. Nothing installs until you choose Update.",
                "upload", Commands + nameof(Core.Commands.UpdateModulesCommand))), // ModuleManagementTopBar.UpdateIcon (TASK-366)

        CoreItem.Menu(CoreItemKind.Pulldown, "Links", "Links",
            "RAD·kit's repository, documentation and bug reports, and its folders.", "link",
            CoreItem.Link("RepositoryLink", "RAD·kit Repo", "Open RAD·kit's source repository on GitHub.", "cubeoutline",
                Commands + nameof(Core.Commands.RepositoryLinkCommand), CoreLinks.Repository),
            CoreItem.Link("HelpDocumentationLink", "RAD·kit Help Documentation",
                "Open RAD·kit's help: installing, distributing and configuring it.", "filedocumentoutline",
                Commands + nameof(Core.Commands.HelpDocumentationLinkCommand), CoreLinks.HelpDocumentation),
            CoreItem.Link("DeveloperDocumentationLink", "RAD·kit Developer Documentation",
                "Open RAD·kit's developer documentation: writing, testing and publishing modules.", "filedocumentoutline",
                Commands + nameof(Core.Commands.DeveloperDocumentationLinkCommand), CoreLinks.DeveloperDocumentation),
            CoreItem.Link("ReportBugsLink", "Report Bugs", "Report a bug in RAD·kit's GitHub Issues.", "bug",
                Commands + nameof(Core.Commands.ReportBugsLinkCommand), CoreLinks.ReportBugs),
            CoreItem.Push("OpenModulesFolder", "Open Modules Folder", "Open the Modules folder in Explorer.", "folderopen",
                Commands + nameof(Core.Commands.OpenModulesFolderCommand)),
            CoreItem.Push("OpenLogsFolder", "Open Logs Folder", "Open the Logs folder in Explorer.", "folderopen",
                Commands + nameof(Core.Commands.OpenLogsFolderCommand)),
            CoreItem.Link("HumlLink", "About HUML",
                "Open huml.io: HUML is the format module.huml and config.huml are written in.", "link",
                Commands + nameof(Core.Commands.HumlLinkCommand), CoreLinks.Huml)),

        // Last: the panel's one coloured button anchors its end (TASK-367).
        CoreItem.Push("About", "About",
            "Show the RAD·kit, Revit and .NET versions and module counts, and copy a diagnostics report for support.", "about",
            Commands + nameof(Core.Commands.AboutCommand)),
    ];

    /// <summary>The page the Links item whose command class is <paramref name="commandTypeFullName"/> opens, or null.</summary>
    public static string? UrlFor(string commandTypeFullName)
    {
        foreach (var item in Items)
            foreach (var child in item.Items)
                if (child.Command == commandTypeFullName)
                    return child.Url;
        return null;
    }
}

/// <summary>The pages Core's Links menu opens (TASK-349). The documentation is the GitHub Pages site (TASK-348): its Help
/// and Developer sections are index pages, so these stay put as pages are added.</summary>
internal static class CoreLinks
{
    public const string Repository = "https://github.com/primeBeri/radkit-revit";
    public const string Site = "https://primeberi.github.io/radkit-revit/";
    public const string HelpDocumentation = Site + "help/";
    public const string DeveloperDocumentation = Site + "developer/";
    public const string ReportBugs = Repository + "/issues";
    public const string Huml = "https://huml.io/";
}
