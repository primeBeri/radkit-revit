using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.SDK.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-085: <c>docs/conventions/module-manifest.md</c> lists every <c>module.huml</c> key and value. This keeps it from
/// drifting when a manifest property, button type, highlight mode or availability preset is added.
/// </summary>
public class ModuleManifestReferenceTests
{
    private const string PagePath = "docs/conventions/module-manifest.md";

    private static string Page { get; } = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, PagePath));

    private static string Kebab(string name) => HumlNamingPolicy.KebabCase.ConvertName(name);

    private static void AssertDocumented(string key) =>
        Assert.True(Page.Contains($"`{key}`", StringComparison.Ordinal),
            $"{PagePath} does not document `{key}`: add it to the reference (TASK-085)");

    [Fact]
    public void EveryManifestKeyIsDocumented()
    {
        var types = new[] { typeof(ModuleManifest), typeof(RibbonConfig), typeof(PanelConfig), typeof(ButtonConfig), typeof(PulldownItem) };
        var keys = types
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => Kebab(p.Name))
            .Distinct();

        foreach (var key in keys)
            AssertDocumented(key);
    }

    [Fact]
    public void EveryEnumAndAvailabilityValueIsDocumented()
    {
        var values = new List<string>();
        values.AddRange(Enum.GetNames<ButtonType>().Select(Kebab));
        values.AddRange(Enum.GetNames<ModuleHighlightMode>().Select(Kebab));
        values.AddRange(Enum.GetNames<AvailabilityPreset>().Select(Kebab));

        foreach (var value in values.Distinct())
            AssertDocumented(value);
    }
}
