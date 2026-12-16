using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-349: Core's own ribbon panel (the RAD·kit tab, or the Add-Ins fallback) is four large buttons, Output Log, Modules
/// (a split button), About and Links (a pulldown), built from <see cref="CorePanelLayout"/>. The layout is Revit-free, so
/// its order, icons, commands and links are pinned here; App only turns it into ribbon items.
/// </summary>
public class CorePanelLayoutTests
{
    private const string Commands = "RadKit.Revit.Core.Commands.";

    [Fact]
    public void ThePanel_IsOutputLog_Modules_About_Links_InThatOrder()
    {
        Assert.Equal(
            [("Output\nLog", CoreItemKind.Push), ("Modules", CoreItemKind.Split), ("About", CoreItemKind.Push), ("Links", CoreItemKind.Pulldown)],
            CorePanelLayout.Items.Select(i => (i.Text, i.Kind)));
        Assert.Equal(["console", "puzzle", "about", "link"], CorePanelLayout.Items.Select(i => i.Icon));
    }

    [Fact]
    public void TheModulesSplitButtonsFace_OpensModuleManagement_AndItsMenuReloadsOrUpdatesAll()
    {
        var modules = CorePanelLayout.Items.Single(i => i.Kind == CoreItemKind.Split);

        Assert.Equal(
            [
                ("Modules", "puzzle", Commands + "ModuleManagementCommand"),
                ("Reload all", "refresh", Commands + "ReloadModulesCommand"),
                ("Update all…", "trayarrowdown", Commands + "UpdateModulesCommand"),
            ],
            modules.Items.Select(i => (i.Text, i.Icon, i.Command)));
    }

    [Fact]
    public void TheLinksMenu_ListsTheRepo_TheDocumentation_BugReports_TheFolders_AndHuml()
    {
        var links = CorePanelLayout.Items.Single(i => i.Kind == CoreItemKind.Pulldown);

        Assert.Equal(
            [
                ("RAD·kit Repo", "cubeoutline"),
                ("RAD·kit Help Documentation", "filedocumentoutline"),
                ("RAD·kit Developer Documentation", "filedocumentoutline"),
                ("Report Bugs", "bug"),
                ("Open Modules Folder", "folderopen"),
                ("Open Logs Folder", "folderopen"),
                ("About HUML", "link"),
            ],
            links.Items.Select(i => (i.Text, i.Icon)));
    }

    [Fact]
    public void EveryIconTheLayoutNames_IsEmbeddedInCore_AtBothSizes_InBothThemes()
    {
        var embedded = typeof(CorePanelLayout).Assembly.GetManifestResourceNames().ToHashSet();

        var missing = AllItems().Select(i => i.Icon).Distinct()
            .SelectMany(icon => new[] { 16, 32 }.SelectMany(size => new[] { "D", "L" }.Select(theme =>
                $"RadKit.Revit.Core.Resources.{icon}_{size}_{theme}.png")))
            .Where(name => !embedded.Contains(name)).ToList();

        Assert.True(missing.Count == 0,
            $"Core embeds no {string.Join(", ", missing)}. Generate the glyph with tools/RadKit.Revit.IconHelper (generate <Name> " +
            "--output src/RadKit.Revit.Core/Resources; about comes from its mark command) and list it in RadKit.Revit.Core.csproj.");
    }

    // Read from Core's metadata, not by loading the types: a command class derives from a Revit API type, which cannot
    // load here (the load wall, testing.md).
    [Fact]
    public void EveryCommandTheLayoutNames_IsAPublicCoreClass()
    {
        using var stream = File.OpenRead(typeof(CorePanelLayout).Assembly.Location);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var publicTypes = reader.TypeDefinitions.Select(reader.GetTypeDefinition)
            .Where(t => (t.Attributes & System.Reflection.TypeAttributes.VisibilityMask) == System.Reflection.TypeAttributes.Public
                        && (t.Attributes & System.Reflection.TypeAttributes.Abstract) == 0)
            .Select(t => $"{reader.GetString(t.Namespace)}.{reader.GetString(t.Name)}").ToHashSet();

        var commands = AllItems().Where(i => i.Kind == CoreItemKind.Push).Select(i => i.Command!).ToList();

        Assert.All(commands, command => Assert.Contains(command, publicTypes));
    }

    [Fact]
    public void ThePanelsButtons_HaveTheirOwnNames_AndEveryButtonATooltip()
    {
        var all = AllItems().ToList();

        Assert.Equal(all.Count, all.Select(i => i.Name).Distinct().Count());
        Assert.All(all, i => Assert.False(string.IsNullOrWhiteSpace(i.Tooltip), $"{i.Name} has no tooltip"));
        Assert.All(all.Where(i => i.Kind != CoreItemKind.Push), i => Assert.Null(i.Command));
        Assert.All(CorePanelLayout.Items.Where(i => i.Kind == CoreItemKind.Push), i => Assert.Empty(i.Items));
    }

    [Fact]
    public void TheDocumentationLinks_OpenTheSitesHelpAndDeveloperSections()
    {
        var mkdocs = File.ReadAllLines(Path.Combine(TestAssets.RepoRoot, "mkdocs.yml"));
        var siteUrl = mkdocs.Single(l => l.StartsWith("site_url:", StringComparison.Ordinal))["site_url:".Length..].Trim();

        Assert.Equal(CoreLinks.HelpDocumentation, siteUrl + "help/");
        Assert.Equal(CoreLinks.DeveloperDocumentation, siteUrl + "developer/");
        Assert.True(File.Exists(Path.Combine(TestAssets.RepoRoot, "docs", "help", "index.md")));
        Assert.True(File.Exists(Path.Combine(TestAssets.RepoRoot, "docs", "developer", "index.md")));
    }

    // Which page each Links item opens: CoreLinkCommand reads it from the layout by its class, so this pins it (review M1).
    [Fact]
    public void EachLinksItem_OpensItsOwnPage_ThroughItsCommandClass()
    {
        var links = CorePanelLayout.Items.Single(i => i.Kind == CoreItemKind.Pulldown).Items.Where(i => i.Url is not null).ToList();

        Assert.Equal(
            [
                ("RAD·kit Repo", CoreLinks.Repository),
                ("RAD·kit Help Documentation", CoreLinks.HelpDocumentation),
                ("RAD·kit Developer Documentation", CoreLinks.DeveloperDocumentation),
                ("Report Bugs", CoreLinks.ReportBugs),
                ("About HUML", CoreLinks.Huml),
            ],
            links.Select(i => (i.Text, i.Url!)));
        Assert.All(links, i => Assert.Equal(i.Url, CorePanelLayout.UrlFor(i.Command!)));
        Assert.Null(CorePanelLayout.UrlFor(Commands + "OpenModulesFolderCommand"));
    }

    [Fact]
    public void EveryLink_IsHttps()
    {
        Assert.All(
            new[] { CoreLinks.Repository, CoreLinks.HelpDocumentation, CoreLinks.DeveloperDocumentation, CoreLinks.ReportBugs, CoreLinks.Huml },
            url => Assert.True(Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps, url));
        Assert.Equal(CoreLinks.Repository + "/issues", CoreLinks.ReportBugs);
    }

    private static IEnumerable<CoreItem> AllItems() => CorePanelLayout.Items.SelectMany(i => i.Items.Prepend(i));
}
