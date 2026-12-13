using System;
using System.Collections.Generic;
using System.IO;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Config;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Verifies that <see cref="ModuleManifest"/> and all Config model classes
/// correctly deserialize from a sample <c>module.huml</c> using Huml.Net
/// with <c>HumlNamingPolicy.KebabCase</c>.
///
/// Huml.Net is intentionally in the TEST project, not the SDK. This proves
/// the POCO-only pattern: SDK has zero dependencies; Core configures the deserializer.
/// </summary>
public class ModuleManifestDeserializationTests
{
    private static readonly HumlOptions KebabCaseOptions = BuildOptions();

    private static HumlOptions BuildOptions() => new HumlOptions
    {
        PropertyNamingPolicy = HumlNamingPolicy.KebabCase,
        Converters = new List<HumlConverter> { GuidConverter.Instance, new LenientEnumConverterFactory() }
    };

    private static ModuleManifest DeserializeSample()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "sample-module.huml");
        var huml = File.ReadAllText(humlPath);
        return HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);
    }

    [Fact]
    public void Manifest_TopLevelFields_DeserializeCorrectly()
    {
        var manifest = DeserializeSample();

        Assert.Equal(Guid.Parse("8B013059-428E-4BA0-BBEE-E1A9DDA7E9A9"), manifest.Guid);
        Assert.Equal("rad.architecture.roomsync", manifest.Id);
        Assert.Equal("Room Sync", manifest.Name);
        Assert.Equal("Synchronise room data between Revit and Excel spreadsheets", manifest.Description);
        Assert.Equal("1.2.0", manifest.Version);
        Assert.Equal(ModuleStatus.Production, manifest.Status);
        Assert.Equal("RAD·kit Samples", manifest.Author);
        Assert.Equal("Architecture", manifest.Discipline);
        Assert.Equal("1.0.0", manifest.MinCoreVersion);
        Assert.Equal(2025, manifest.MinRevitVersion);
        Assert.Equal(2026, manifest.MaxRevitVersion);
        Assert.Equal("RadKit.Revit.Modules.Architecture.RoomSync.dll", manifest.Assembly);
        Assert.Equal("RadKit.Revit.Modules.Architecture.RoomSync.RoomSyncModule", manifest.EntryType);
        Assert.Equal(ModuleHighlightMode.New, manifest.Highlight);
    }

    [Fact]
    public void Manifest_RibbonSection_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();

        Assert.Single(manifest.Ribbon);
        var tab = manifest.Ribbon[0];
        Assert.Equal("RAD·kit Architecture", tab.Tab);
        Assert.Equal(2, tab.Panels.Count);
    }

    [Fact]
    public void Manifest_PanelConfig_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var panel = manifest.Ribbon[0].Panels[0];

        Assert.Equal("Room Tools", panel.Name);
        Assert.Equal(20, panel.Order);
        Assert.Equal(2, panel.Buttons.Count);
    }

    [Fact]
    public void Manifest_PushButton_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var button = manifest.Ribbon[0].Panels[0].Buttons[0];

        Assert.Equal(ButtonType.Push, button.Type);
        Assert.Equal("SyncRooms", button.Name);
        Assert.Equal("Sync Rooms", button.Text);
        Assert.Equal("RadKit.Revit.Modules.Architecture.RoomSync.Commands.SyncRoomsCommand", button.Command);
        Assert.Equal("Synchronise room data with Excel", button.Tooltip);
        Assert.Equal("sync", button.Icon);
        Assert.Equal("document-open", button.Availability);
        Assert.Equal("https://example.com/docs/sync-rooms", button.HelpUrl);
        Assert.Empty(button.Items);
    }

    [Fact]
    public void Manifest_PulldownButton_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var button = manifest.Ribbon[0].Panels[0].Buttons[1];

        Assert.Equal(ButtonType.Pulldown, button.Type);
        Assert.Equal("Links", button.Name);
        Assert.Equal("link", button.Icon);
        Assert.Single(button.Items);
    }

    [Fact]
    public void Manifest_ResourceLinkItem_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var item = manifest.Ribbon[0].Panels[0].Buttons[1].Items[0];

        Assert.Equal(ButtonType.ResourceLink, item.Type);
        Assert.Equal("SharePoint", item.Name);
        Assert.Equal("Project SharePoint", item.Text);
        Assert.Equal("https://example.sharepoint.com/sites/project", item.Url);
        Assert.Equal("cloud", item.Icon);
    }

    [Fact]
    public void Manifest_AdvancedPanel_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var panel = manifest.Ribbon[0].Panels[1];

        Assert.Equal("Advanced", panel.Name);
        Assert.Equal(30, panel.Order);
        Assert.Equal(4, panel.Buttons.Count); // split, stack, slideout marker, trailing push
    }

    [Fact]
    public void Manifest_SplitButton_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var button = manifest.Ribbon[0].Panels[1].Buttons[0];

        Assert.Equal(ButtonType.SplitButton, button.Type);
        Assert.Equal("ExportSplit", button.Name);
        Assert.Equal("Export", button.Text);
        Assert.Equal(2, button.Items.Count);
        Assert.Equal(ButtonType.Push, button.Items[0].Type);
        Assert.Equal("ExportPdf", button.Items[0].Name);
        Assert.Equal("RadKit.Revit.Modules.Architecture.RoomSync.Commands.ExportPdfCommand", button.Items[0].Command);
    }

    [Fact]
    public void Manifest_StackButton_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var button = manifest.Ribbon[0].Panels[1].Buttons[1];

        Assert.Equal(ButtonType.Stack, button.Type);
        Assert.Equal("QuickTools", button.Name);
        Assert.Equal(2, button.Stacked.Count);
        Assert.Equal(ButtonType.Push, button.Stacked[0].Type);
        Assert.Equal("QuickOne", button.Stacked[0].Name);
        Assert.Equal("sync", button.Stacked[0].Icon);
        Assert.Equal("QuickTwo", button.Stacked[1].Name);
    }

    [Fact]
    public void Manifest_SlideoutMarker_DeserializesCorrectly()
    {
        var manifest = DeserializeSample();
        var buttons = manifest.Ribbon[0].Panels[1].Buttons;

        Assert.Equal(ButtonType.Slideout, buttons[2].Type);
        Assert.Equal(ButtonType.Push, buttons[3].Type);
        Assert.Equal("RareTool", buttons[3].Name);
    }

    // TASK-058: per-button/per-item `highlight` override deserialization.

    [Fact]
    public void Manifest_PushButton_Highlight_Deserializes()
    {
        var manifest = DeserializeSample();
        var button = manifest.Ribbon[0].Panels[0].Buttons[0]; // SyncRooms — highlight: "new"

        Assert.Equal(ModuleHighlightMode.New, button.Highlight);
    }

    [Fact]
    public void Manifest_StackChild_Highlight_Deserializes()
    {
        // "updated" (renamed from "update-available" in RV1-B — TASK-099). Multi-word kebab
        // mapping is still pinned at converter level with a synthetic enum in
        // HumlConverterDirectTests, since no product enum has a multi-word member any more.
        var manifest = DeserializeSample();
        var quickTwo = manifest.Ribbon[0].Panels[1].Buttons[1].Stacked[1]; // QuickTwo — highlight: "updated"

        Assert.Equal(ModuleHighlightMode.Updated, quickTwo.Highlight);
    }

    [Fact]
    public void Manifest_StackChild_Highlight_IsNull_When_Absent()
    {
        var manifest = DeserializeSample();
        var quickOne = manifest.Ribbon[0].Panels[1].Buttons[1].Stacked[0]; // QuickOne — no highlight field

        Assert.Null(quickOne.Highlight);
    }

    [Fact]
    public void Manifest_PulldownItem_Highlight_ExplicitNone_Deserializes()
    {
        var manifest = DeserializeSample();
        var sharePoint = manifest.Ribbon[0].Panels[0].Buttons[1].Items[0]; // SharePoint — highlight: "none"

        Assert.Equal(ModuleHighlightMode.None, sharePoint.Highlight);
    }

    [Fact]
    public void Manifest_SplitButtonItem_Highlight_Deserializes()
    {
        var manifest = DeserializeSample();
        var exportPdf = manifest.Ribbon[0].Panels[1].Buttons[0].Items[0]; // ExportPdf — highlight: "new"

        Assert.Equal(ModuleHighlightMode.New, exportPdf.Highlight);
    }

    // TASK-060: an unrecognised `highlight:` value must not throw — the lenient converter
    // degrades it to None instead of Huml.Net's native enum parsing throwing
    // HumlDeserializeException and aborting the whole manifest. The fixture's invalid value is
    // "sparkly" ("updated", the original reported typo, became the CANONICAL value when
    // "update-available" was renamed in RV1-B — TASK-099).

    [Fact]
    public void Manifest_InvalidModuleHighlight_DoesNotThrow_AndDefaultsToNone()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-invalid-highlight.huml");
        var huml = File.ReadAllText(humlPath);

        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);

        Assert.Equal(ModuleHighlightMode.None, manifest.Highlight);
    }

    [Fact]
    public void Manifest_InvalidButtonHighlight_DoesNotThrow_AndDefaultsToNone()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-invalid-highlight.huml");
        var huml = File.ReadAllText(humlPath);

        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);
        var button = manifest.Ribbon[0].Panels[0].Buttons[0]; // BadHighlightButton — highlight: "sparkly"

        Assert.Equal(ModuleHighlightMode.None, button.Highlight);
    }

    [Fact]
    public void Manifest_LogLevel_Deserializes_When_Present()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-log-level.huml");
        var huml = File.ReadAllText(humlPath);
        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);

        Assert.Equal(RadKitLogLevel.Debug, manifest.LogLevel);
    }

    [Fact]
    public void Manifest_LogLevel_IsNull_When_Absent()
    {
        var manifest = DeserializeSample(); // sample-module.huml has no log-level field

        Assert.Null(manifest.LogLevel);
    }

    // TASK-061: schema-wide audit against .claude/rules/huml.md's "decide the failure mode" rule.
    // `status` and `log-level` were reclassified from implicit hard-fail (native enum, no converter)
    // to soft-fail, via the shared LenientEnumConverterFactory (which also now produces the
    // highlight converter — see the TASK-060 tests above, unaffected by this refactor). `type`
    // stays a deliberate hard-fail (structural discriminator) — see
    // Manifest_InvalidButtonType_Throws below.

    [Fact]
    public void Manifest_InvalidStatus_DoesNotThrow_AndDefaultsToDevelopment()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-invalid-status.huml");
        var huml = File.ReadAllText(humlPath);

        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);

        Assert.Equal(ModuleStatus.Development, manifest.Status);
    }

    [Fact]
    public void Manifest_InvalidLogLevel_DoesNotThrow_AndDefaultsToNull()
    {
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-invalid-log-level.huml");
        var huml = File.ReadAllText(humlPath);

        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions);

        Assert.Null(manifest.LogLevel);
    }

    [Fact]
    public void Manifest_InvalidButtonType_Throws()
    {
        // `type` is a deliberate, documented hard-fail (structural discriminator — a bad value
        // can't be safely defaulted to some other button behaviour). Unlike status/highlight/
        // log-level, no converter is registered for ButtonType, so Huml.Net's native enum parsing
        // still throws HumlDeserializeException and the module correctly lands in ModuleState.Error
        // (see ModuleLoaderTests for the loader-level assertion that the resulting message is
        // actionable).
        var humlPath = Path.Combine(AppContext.BaseDirectory, "TestData", "module-with-invalid-button-type.huml");
        var huml = File.ReadAllText(humlPath);

        Assert.ThrowsAny<Exception>(() => HumlApi.Deserialize<ModuleManifest>(huml, KebabCaseOptions));
    }

    [Theory]
    [InlineData("development", ModuleStatus.Development)]
    [InlineData("beta", ModuleStatus.Beta)]
    [InlineData("production", ModuleStatus.Production)]
    public void Manifest_Status_AllValidMembers_RoundTrip(string raw, ModuleStatus expected)
    {
        var manifest = HumlApi.Deserialize<ModuleManifest>(MinimalManifest($"status: \"{raw}\""), KebabCaseOptions);

        Assert.Equal(expected, manifest.Status);
    }

    [Theory]
    [InlineData("verbose", RadKitLogLevel.Verbose)]
    [InlineData("debug", RadKitLogLevel.Debug)]
    [InlineData("information", RadKitLogLevel.Information)]
    [InlineData("warning", RadKitLogLevel.Warning)]
    [InlineData("error", RadKitLogLevel.Error)]
    [InlineData("fatal", RadKitLogLevel.Fatal)]
    public void Manifest_LogLevel_AllValidMembers_RoundTrip(string raw, RadKitLogLevel expected)
    {
        var manifest = HumlApi.Deserialize<ModuleManifest>(MinimalManifest($"log-level: \"{raw}\""), KebabCaseOptions);

        Assert.Equal(expected, manifest.LogLevel);
    }

    [Theory]
    [InlineData("none", ModuleHighlightMode.None)]
    [InlineData("new", ModuleHighlightMode.New)]
    [InlineData("updated", ModuleHighlightMode.Updated)]
    public void Manifest_Highlight_AllValidMembers_RoundTrip(string raw, ModuleHighlightMode expected)
    {
        var manifest = HumlApi.Deserialize<ModuleManifest>(MinimalManifest($"highlight: \"{raw}\""), KebabCaseOptions);

        Assert.Equal(expected, manifest.Highlight);
    }

    /// <summary>
    /// Minimal valid manifest (empty ribbon) plus one extra top-level field line, for single-field
    /// round-trip theories that don't need a fixture file on disk. Deliberately omits <c>status:</c>
    /// — callers testing that field supply it via <paramref name="extraField"/>; callers testing a
    /// different field get it for free via <see cref="ModuleStatus"/>'s default (<c>Development</c>,
    /// the first-declared member) applying when the key is absent.
    /// </summary>
    private static string MinimalManifest(string extraField) =>
        $"""
        %HUML v0.2.0
        guid: "FFFFFFFF-0000-1111-2222-333333333333"
        id: "test.minimal"
        name: "Minimal Test Module"
        description: "Minimal module for single-field round-trip theories"
        version: "1.0.0"
        author: "Test"
        min-core-version: "1.0.0"
        min-revit-version: 2026
        assembly: "TestModule.dll"
        entry-type: "TestModule.TestModule"
        {extraField}
        ribbon:: []
        """;
}
