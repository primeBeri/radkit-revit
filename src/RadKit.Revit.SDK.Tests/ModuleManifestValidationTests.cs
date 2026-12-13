using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Unit tests for <see cref="ModuleManifest.Validate"/> and <see cref="ModuleManifest.ValidateRibbon"/>.
/// Covers required-field checks, the path-traversal guard on the Assembly field, and the
/// non-fatal ribbon-structure checks (split/stack/slideout invariants, help-url scheme).
/// </summary>
public class ModuleManifestValidationTests
{
    private static ModuleManifest ValidManifest() => new()
    {
        Guid = Guid.Parse("8B013059-428E-4BA0-BBEE-E1A9DDA7E9A9"),
        Id = "rad.architecture.roomsync",
        Assembly = "RadKit.Revit.Modules.Architecture.RoomSync.dll",
        EntryType = "RadKit.Revit.Modules.Architecture.RoomSync.RoomSyncModule",
    };

    private static ModuleManifest WithButtons(params ButtonConfig[] buttons)
    {
        var manifest = ValidManifest();
        manifest.Ribbon = new List<RibbonConfig>
        {
            new()
            {
                Tab = "RAD·kit Test",
                Panels = new List<PanelConfig>
                {
                    new() { Name = "Panel", Order = 10, Buttons = new List<ButtonConfig>(buttons) },
                },
            },
        };
        return manifest;
    }

    // ------------------------------------------------------------------ TASK-215: null ribbon shapes

    /// <summary>A manifest whose one panel holds a stack (two children) and a pulldown (one item), so every list
    /// Validate walks is present and can be nulled.</summary>
    private static ModuleManifest FullRibbon() => WithButtons(
        new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "Stack",
            Stacked = [new() { Type = ButtonType.Push, Name = "A", Command = "Ns.A" }, new() { Type = ButtonType.Push, Name = "B", Command = "Ns.B" }],
        },
        new ButtonConfig { Type = ButtonType.Pulldown, Name = "Drop", Items = [new() { Name = "Item", Command = "Ns.C" }] });

    public static TheoryData<string, Action<ModuleManifest>, string> NullShapes => new()
    {
        { "ribbon", m => m.Ribbon = null!, "'ribbon' is null" },
        { "ribbon entry", m => m.Ribbon[0] = null!, "ribbon entry 1 is null" },
        { "panels", m => m.Ribbon[0].Panels = null!, "ribbon entry 1 (tab 'RAD·kit Test'): 'panels' is null" },
        { "panel", m => m.Ribbon[0].Panels[0] = null!, "panel 1 in tab 'RAD·kit Test' is null" },
        { "buttons", m => m.Ribbon[0].Panels[0].Buttons = null!, "panel 'Panel': 'buttons' is null" },
        { "button", m => m.Ribbon[0].Panels[0].Buttons[1] = null!, "button 2 in panel 'Panel' is null" },
        { "stacked", m => m.Ribbon[0].Panels[0].Buttons[0].Stacked = null!, "button 'Stack' in panel 'Panel': 'stacked' is null" },
        { "stacked child", m => m.Ribbon[0].Panels[0].Buttons[0].Stacked[1] = null!, "stacked child 2 of 'Stack' in panel 'Panel' is null" },
        { "items", m => m.Ribbon[0].Panels[0].Buttons[1].Items = null!, "button 'Drop' in panel 'Panel': 'items' is null" },
        { "item", m => m.Ribbon[0].Panels[0].Buttons[1].Items[0] = null!, "item 1 of 'Drop' in panel 'Panel' is null" },
        { "stacked child's items", m => m.Ribbon[0].Panels[0].Buttons[0].Stacked[0].Items = null!, "stacked child 'A' of 'Stack' in panel 'Panel': 'items' is null" },
    };

    [Theory]
    [MemberData(nameof(NullShapes))]
    public void Validate_NullRibbonShape_IsAnErrorNamingIt_NeverThrows(string shape, Action<ModuleManifest> makeNull, string expected)
    {
        var manifest = FullRibbon();
        Assert.Empty(manifest.Validate()); // the base is valid: only the null makes it fail
        makeNull(manifest);

        var errors = manifest.Validate();

        Assert.True(errors.Count > 0, $"a null {shape} must be a validation error");
        Assert.Contains(errors, e => e.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(NullShapes))]
    public void ValidateRibbon_NullRibbonShape_SkipsIt_NeverThrows(string shape, Action<ModuleManifest> makeNull, string expected)
    {
        _ = shape;
        _ = expected;
        var manifest = FullRibbon();
        makeNull(manifest);

        var warnings = manifest.ValidateRibbon(); // Validate reports the null; this tier only must not throw

        Assert.NotNull(warnings);
    }

    /// <summary>Every ribbon object <see cref="FullRibbon"/> holds, by a path that finds it again in a fresh copy.</summary>
    public static TheoryData<string> RibbonObjects => new() { "tab", "panel", "stack", "pulldown", "stacked child", "item" };

    private static object RibbonObject(ModuleManifest m, string which) => which switch
    {
        "tab" => m.Ribbon[0],
        "panel" => m.Ribbon[0].Panels[0],
        "stack" => m.Ribbon[0].Panels[0].Buttons[0],
        "pulldown" => m.Ribbon[0].Panels[0].Buttons[1],
        "stacked child" => m.Ribbon[0].Panels[0].Buttons[0].Stacked[0],
        "item" => m.Ribbon[0].Panels[0].Buttons[1].Items[0],
        _ => throw new ArgumentOutOfRangeException(nameof(which)),
    };

    [Theory]
    [MemberData(nameof(RibbonObjects))]
    public void Validate_EveryListPropertyOfEveryRibbonObject_WhenNull_IsAnError(string which)
    {
        // Guards the next list a ribbon type gains: HUML gives a literal `null` for it, and Validate must report it
        // rather than throw (TASK-215).
        var lists = RibbonObject(FullRibbon(), which).GetType().GetProperties()
            .Where(p => p.CanWrite && p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>));
        foreach (var list in lists)
        {
            var manifest = FullRibbon();
            list.SetValue(RibbonObject(manifest, which), null);

            IReadOnlyList<string> errors;
            try
            {
                errors = manifest.Validate();
                manifest.ValidateRibbon();
            }
            catch (Exception ex)
            {
                throw new Xunit.Sdk.XunitException(
                    $"{which}.{list.Name} = null made validation throw ({ex.GetType().Name}). Walk the new list in " +
                    "ModuleManifest.AddNullRibbonErrors (and report it as null) before the ribbon checks dereference it.");
            }
            Assert.True(errors.Any(e => e.Contains($"'{ToKebab(list.Name)}' is null", StringComparison.Ordinal)),
                $"{which}.{list.Name} = null must be a validation error naming '{ToKebab(list.Name)}'. Add it to " +
                "ModuleManifest.AddNullRibbonErrors.");
        }
    }

    private static string ToKebab(string pascal) =>
        string.Concat(pascal.Select((c, i) => char.IsUpper(c) ? (i > 0 ? "-" : "") + char.ToLowerInvariant(c) : c.ToString()));

    [Fact]
    public void Validate_LiteralPanelsNullInHuml_IsAnErrorNamingTheEntry()
    {
        // The shape found in TASK-145: the parser gives a literal null for the list, not an empty one.
        var manifest = Huml.Net.HumlSerializer.Deserialize<ModuleManifest>(
            "guid: \"8B013059-428E-4BA0-BBEE-E1A9DDA7E9A9\"\nid: \"rad.test.nulls\"\nassembly: \"A.dll\"\n" +
            "entry-type: \"Ns.Entry\"\nribbon::\n  - ::\n    tab: \"Probe\"\n    panels: null\n",
            RadKit.Revit.Core.Loader.ManifestHuml.Options)!;

        Assert.Contains(manifest.Validate(), e => e.Contains("ribbon entry 1 (tab 'Probe'): 'panels' is null", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------ TASK-145: blank tab / panel names

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankTabName_ReportsError(string blank)
    {
        var manifest = WithButtons(new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" });
        manifest.Ribbon[0].Tab = blank;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'tab'") && e.Contains("ribbon entry 1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankPanelName_ReportsError(string blank)
    {
        var manifest = WithButtons(new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" });
        manifest.Ribbon[0].Panels[0].Name = blank;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("panel 1") && e.Contains("tab 'RAD·kit Test'") && e.Contains("'name'"));
    }

    // ------------------------------------------------------------------ TASK-103: name uniqueness

    [Fact]
    public void Validate_DuplicateTopLevelButtonNames_SamePanel_ReportsError()
    {
        var manifest = WithButtons(
            new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" },
            new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.B" });

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("Duplicate name 'Hello'") && e.Contains("panel 'Panel'"));
    }

    [Fact]
    public void Validate_StackChildDuplicatesTopLevelName_ReportsError()
    {
        // The proxy-slot key is (module, panel, name) — a stacked child silently DEDUPES onto a
        // same-named top-level button's slot, cross-wiring dispatch and crashing AddStackedItems
        // at startup ("The name already exists") — the RV1-B smoke finding.
        var manifest = WithButtons(
            new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" },
            new ButtonConfig
            {
                Type = ButtonType.Stack,
                Name = "TheStack",
                Stacked =
                [
                    new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.B" },
                    new ButtonConfig { Type = ButtonType.Push, Name = "Other", Command = "Ns.C" },
                ],
            });

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("Duplicate name 'Hello'"));
    }

    [Fact]
    public void Validate_DropdownItemDuplicatesTopLevelName_ReportsError()
    {
        var manifest = WithButtons(
            new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" },
            new ButtonConfig
            {
                Type = ButtonType.Pulldown,
                Name = "More",
                Items = [new PulldownItem { Type = ButtonType.Push, Name = "Hello", Command = "Ns.B" }],
            });

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("Duplicate name 'Hello'"));
    }

    [Fact]
    public void Validate_SameNameInDifferentPanels_IsValid()
    {
        var manifest = ValidManifest();
        manifest.Ribbon =
        [
            new RibbonConfig
            {
                Tab = "RAD·kit Test",
                Panels =
                [
                    new PanelConfig
                    {
                        Name = "Panel A",
                        Buttons = [new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" }],
                    },
                    new PanelConfig
                    {
                        Name = "Panel B",
                        Buttons = [new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.B" }],
                    },
                ],
            },
        ];

        Assert.Empty(manifest.Validate());
    }

    [Fact]
    public void Validate_SamePanelNameAcrossTabs_SharesTheNameKeyspace()
    {
        // The slot key is (module, PANEL name, item name) — the tab is not part of it, so two
        // same-named panels on different tabs share one keyspace.
        var manifest = ValidManifest();
        manifest.Ribbon =
        [
            new RibbonConfig
            {
                Tab = "Tab One",
                Panels = [new PanelConfig { Name = "Panel", Buttons = [new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.A" }] }],
            },
            new RibbonConfig
            {
                Tab = "Tab Two",
                Panels = [new PanelConfig { Name = "Panel", Buttons = [new ButtonConfig { Type = ButtonType.Push, Name = "Hello", Command = "Ns.B" }] }],
            },
        ];

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("Duplicate name 'Hello'"));
    }

    [Fact]
    public void Validate_MultipleUnnamedSeparators_AreValid()
    {
        // Markers carry no identity — repeated blank-named separators must not trip the check.
        var manifest = WithButtons(
            new ButtonConfig
            {
                Type = ButtonType.Pulldown,
                Name = "More",
                Items =
                [
                    new PulldownItem { Type = ButtonType.Push, Name = "One", Command = "Ns.A" },
                    new PulldownItem { Type = ButtonType.Separator },
                    new PulldownItem { Type = ButtonType.Push, Name = "Two", Command = "Ns.B" },
                    new PulldownItem { Type = ButtonType.Separator },
                ],
            });

        Assert.Empty(manifest.Validate());
    }

    [Fact]
    public void Validate_ValidManifest_ReturnsNoErrors()
    {
        var errors = ValidManifest().Validate();

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_MissingGuid_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.Guid = Guid.Empty;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("guid"));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("rooms.")]
    [InlineData("rooms ")]
    public void Validate_AnIdWindowsWouldResolveElsewhere_ReportsError(string id)
    {
        // '.' and '..' name the parent folders; Windows trims a trailing dot or space, so 'rooms.' shares 'rooms'
        // (TASK-086: the id names the module's data directory).
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Contains(manifest.Validate(), e => e.Contains("'id'"));
    }

    [Fact]
    public void Validate_EmptyId_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.Id = string.Empty;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'id'"));
    }

    [Theory]
    [InlineData(@"..\evil")]
    [InlineData("../evil")]
    [InlineData(@"sub\dir")]
    [InlineData("sub/dir")]
    [InlineData(@"C:\absolute")]
    public void Validate_PathUnsafeId_ReportsError(string hostileId)
    {
        // QC-05 (TASK-067): id names the shadow-copy directory, so it must be a plain name —
        // mirroring the existing Assembly rule.
        var manifest = ValidManifest();
        manifest.Id = hostileId;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'id'") && e.Contains(hostileId));
    }

    [Theory]
    [InlineData("ab:c")]     // a drive or stream separator
    [InlineData("a*b")]      // wildcards
    [InlineData("a?b")]
    [InlineData("a<b")]      // redirection
    [InlineData("a>b")]
    [InlineData("a|b")]      // a pipe
    [InlineData("a\"b")]    // a quote
    [InlineData("a\tb")]    // a control character
    public void Validate_IdWithACharacterWindowsForbidsInFileNames_IsAnErrorNamingIt(string id)
    {
        // TASK-275: the id names the module's shadow-copy and data directories, so an id Windows cannot use as a folder
        // name failed later, in OnLoad, as an IO error instead of a manifest error.
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Contains(manifest.Validate(), e => e.Contains("'id'") && e.Contains(id));
    }

    [Theory]
    [InlineData("nul")]         // CreateDirectory fails
    [InlineData("CON")]         // CreateDirectory makes a folder Explorer cannot open or delete
    [InlineData("com1")]
    [InlineData("LPT9")]
    [InlineData("Aux")]
    [InlineData("prn")]
    [InlineData("con.tools")]   // a reserved name before a dot is reserved too
    public void Validate_IdThatIsAWindowsReservedDeviceName_IsAnErrorNamingIt(string id)
    {
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Contains(manifest.Validate(), e => e.Contains("'id'") && e.Contains(id));
    }

    [Theory]
    [InlineData("console")]
    [InlineData("com10")]
    [InlineData("lpt")]
    [InlineData("author.con-tools")]
    [InlineData("nul-check")]
    public void Validate_IdThatOnlyResemblesAReservedName_IsValid(string id)
    {
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Empty(manifest.Validate());
    }

    // TASK-286: RAD·kit names an update's temporary folders in the modules directory '.radkit-*', and the module scan
    // skips every such folder: a module with that id installed, reported applied, and then never loaded.
    public static TheoryData<string> ReservedPrefixIds => new() { ".radkit-x", ".RADKIT-incoming-1", ".radkit-consumed-1" };
    public static TheoryData<string> ReservedPrefixLookAlikes => new() { ".hidden-module", "author.radkit-tools", "x.radkit-y" };

    [Theory]
    [MemberData(nameof(ReservedPrefixIds))]
    public void Validate_IdWithTheReservedTransientPrefix_IsAnErrorNamingIt(string id)
    {
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Contains(manifest.Validate(), e => e.Contains("'id'") && e.Contains(id) && e.Contains(".radkit-"));
    }

    [Theory]
    [MemberData(nameof(ReservedPrefixLookAlikes))]
    public void Validate_IdThatOnlyResemblesTheReservedPrefix_IsValid(string id)
    {
        var manifest = ValidManifest();
        manifest.Id = id;

        Assert.Empty(manifest.Validate());
    }

    [Fact]
    public void TheRefusedIds_AreExactlyTheFolderNamesTheScanSkips()
    {
        // The SDK cannot see Core's prefix constant: this ties the manifest rule to the scan's own.
        foreach (var id in ReservedPrefixIds.Select(row => row.Data))
            Assert.True(RadKit.Revit.Core.Updates.UpdateStaging.IsTransientModulesFolder(id), $"the scan loads a folder named '{id}'");
        foreach (var id in ReservedPrefixLookAlikes.Select(row => row.Data))
            Assert.False(RadKit.Revit.Core.Updates.UpdateStaging.IsTransientModulesFolder(id), $"the scan skips a folder named '{id}'");
    }

    [Fact]
    public void Validate_DottedId_IsValid()
    {
        // The naming convention is dot-separated ("rad.architecture.roomsync") — dots must pass.
        var manifest = ValidManifest();
        manifest.Id = "author.family.submodule";

        Assert.Empty(manifest.Validate());
    }

    [Fact]
    public void Validate_EmptyAssembly_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.Assembly = string.Empty;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'assembly'"));
    }

    [Fact]
    public void Validate_AssemblyWithTraversal_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.Assembly = @"..\evil.dll";

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'assembly'") && e.Contains("bare filename"));
    }

    [Fact]
    public void Validate_AssemblyWithAbsolutePath_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.Assembly = @"C:\evil.dll";

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'assembly'") && e.Contains("bare filename"));
    }

    [Fact]
    public void Validate_MissingEntryType_ReportsError()
    {
        var manifest = ValidManifest();
        manifest.EntryType = string.Empty;

        var errors = manifest.Validate();

        Assert.Contains(errors, e => e.Contains("'entry-type'"));
    }

    [Fact]
    public void Validate_MultipleErrors_ReportsAll()
    {
        var manifest = new ModuleManifest(); // all defaults — Guid.Empty, empty strings

        var errors = manifest.Validate();

        // At minimum: guid, id, assembly, entry-type
        Assert.True(errors.Count >= 4);
    }

    // ---- ValidateRibbon ----

    [Fact]
    public void ValidateRibbon_ValidRibbon_ReturnsNoErrors()
    {
        var manifest = WithButtons(
            new ButtonConfig
            {
                Type = ButtonType.SplitButton,
                Name = "Split",
                Items = new List<PulldownItem>
                {
                    new() { Type = ButtonType.Push, Name = "A", Command = "M.A" },
                },
            },
            new ButtonConfig
            {
                Type = ButtonType.Stack,
                Name = "Stack",
                Stacked = new List<ButtonConfig>
                {
                    new() { Type = ButtonType.Push, Name = "S1", Command = "M.S1" },
                    new() { Type = ButtonType.Push, Name = "S2", Command = "M.S2" },
                },
            },
            new ButtonConfig { Type = ButtonType.Slideout, Name = "marker" },
            new ButtonConfig
            {
                Type = ButtonType.Push,
                Name = "Help",
                Command = "M.Help",
                HelpUrl = "https://example.com/help",
            });

        Assert.Empty(manifest.ValidateRibbon());
    }

    [Fact]
    public void ValidateRibbon_StackWithOneChild_ReportsError()
    {
        var manifest = WithButtons(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "Stack",
            Stacked = new List<ButtonConfig>
            {
                new() { Type = ButtonType.Push, Name = "S1", Command = "M.S1" },
            },
        });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("Stack") && e.Contains("2 or 3"));
    }

    [Fact]
    public void ValidateRibbon_StackWithFourChildren_ReportsError()
    {
        var children = new List<ButtonConfig>();
        for (var i = 0; i < 4; i++)
            children.Add(new ButtonConfig { Type = ButtonType.Push, Name = $"S{i}", Command = $"M.S{i}" });

        var manifest = WithButtons(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "Stack",
            Stacked = children,
        });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("Stack") && e.Contains("2 or 3"));
    }

    [Fact]
    public void ValidateRibbon_SplitWithNoItems_ReportsError()
    {
        var manifest = WithButtons(new ButtonConfig { Type = ButtonType.SplitButton, Name = "Split" });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("Split") && e.Contains("at least one item"));
    }

    [Fact]
    public void ValidateRibbon_PulldownWithNoItems_ReportsError()
    {
        // TASK-341: an empty pulldown builds a face with nothing behind it, as silently as an empty split used to.
        var manifest = WithButtons(new ButtonConfig { Type = ButtonType.Pulldown, Name = "Tools" });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("Pulldown") && e.Contains("'Tools'") && e.Contains("at least one item"));
    }

    [Theory]
    [InlineData(ButtonType.Pulldown)]
    [InlineData(ButtonType.SplitButton)]
    public void ValidateRibbon_StackedDropdownWithNoItems_ReportsError(ButtonType type)
    {
        var manifest = WithButtons(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "Stack",
            Stacked = { new ButtonConfig { Type = type, Name = "Empty" }, new ButtonConfig { Type = ButtonType.Push, Name = "Go", Command = "X" } },
        });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("stacked child 'Empty'") && e.Contains("at least one item"));
    }

    [Fact]
    public void ValidateRibbon_NonHttpHelpUrl_ReportsError()
    {
        var manifest = WithButtons(new ButtonConfig
        {
            Type = ButtonType.Push,
            Name = "Bad",
            Command = "M.Bad",
            HelpUrl = "file:///C:/docs.html",
        });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("help-url"));
    }

    [Fact]
    public void ValidateRibbon_TwoSlideoutMarkers_ReportsError()
    {
        var manifest = WithButtons(
            new ButtonConfig { Type = ButtonType.Slideout, Name = "m1" },
            new ButtonConfig { Type = ButtonType.Slideout, Name = "m2" });

        Assert.Contains(manifest.ValidateRibbon(), e => e.Contains("slideout"));
    }

    [Fact]
    public void Validate_IgnoresRibbonStructure()
    {
        // A structurally-invalid ribbon must NOT make the fatal Validate() fail —
        // ribbon issues are surfaced (non-fatally) by ValidateRibbon() instead.
        var manifest = WithButtons(new ButtonConfig { Type = ButtonType.SplitButton, Name = "Split" });

        Assert.Empty(manifest.Validate());
        Assert.NotEmpty(manifest.ValidateRibbon());
    }
}
