using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RadKit.Revit.Core.Loader;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-035: the module template (src/RadKit.Revit.Templates). It pins the same Revit API, test and WPF-UI packages and
/// the same .NET SDK as RAD·kit itself, so a generated repository builds and tests with what RAD·kit's CI proved; and its
/// manifest, filled in as dotnet new fills it, parses, validates and names the types the template generates.
/// tools/ci/Test-ModuleTemplate.ps1 builds and tests what the template generates; these run on every headless run.
/// </summary>
public class ModuleTemplateTests
{
    private static string TemplateRoot => Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Templates", "content", "radkit-family");

    public static TheoryData<string> TemplatePins()
    {
        var data = new TheoryData<string>();
        foreach (var (group, package, _) in ReadPins(Path.Combine(TemplateRoot, "Directory.Packages.props")))
            if (!package.StartsWith("RadKit.", StringComparison.Ordinal))
                data.Add($"{group}|{package}");
        return data;
    }

    [Theory]
    [MemberData(nameof(TemplatePins))]
    public void TemplatePackagePin_EqualsRadKitsOwn(string pin)
    {
        if (pin.Split('|') is not [var group, var package])
            throw new ArgumentException($"Not 'group|package': {pin}", nameof(pin));
        var template = ReadPins(Path.Combine(TemplateRoot, "Directory.Packages.props")).Single(p => p.Group == group && p.Package == package);
        var radkit = ReadPins(Path.Combine(TestAssets.RepoRoot, "Directory.Packages.props"))
            .Where(p => p.Package == package && (p.Group == group || p.Group == "")).ToList();

        Assert.True(radkit.Count == 1 && radkit[0].Version == template.Version,
            $"The module template pins {package} {template.Version} ({Describe(group)}), but RAD·kit's Directory.Packages.props " +
            $"pins {(radkit.Count == 0 ? "nothing" : string.Join(", ", radkit.Select(p => p.Version)))} there. Generated repositories " +
            "must build and test with what RAD·kit's CI proved: change src/RadKit.Revit.Templates/content/radkit-family/" +
            "Directory.Packages.props in the same commit as the root one.");
    }

    [Fact]
    public void TemplatePins_CoverEveryRevitYearAndTestPackage()
    {
        var pins = ReadPins(Path.Combine(TemplateRoot, "Directory.Packages.props")).Select(p => $"{p.Group}|{p.Package}").ToHashSet();
        string[] expected =
        [
            "2025|Nice3point.Revit.Api.RevitAPI", "2025|Nice3point.Revit.Api.RevitAPIUI",
            "2026|Nice3point.Revit.Api.RevitAPI", "2026|Nice3point.Revit.Api.RevitAPIUI",
            "2027|Nice3point.Revit.Api.RevitAPI", "2027|Nice3point.Revit.Api.RevitAPIUI",
            "|Microsoft.NET.Test.Sdk", "|xunit.v3", "|xunit.runner.visualstudio", "|Microsoft.Testing.Extensions.HangDump",
            "|NUnit", "|ricaun.RevitTest.TestAdapter", "|WPF-UI",
        ];

        var missing = expected.Where(e => !pins.Contains(e)).ToList();
        Assert.True(missing.Count == 0,
            $"The module template's Directory.Packages.props has no pin for: {string.Join(", ", missing)} " +
            "(year|package; an empty year is the unconditional group). A supported Revit year or a test package the generated " +
            "projects reference is missing.");
    }

    [Theory]
    [InlineData("global.json", "Microsoft.Testing.Platform")]
    [InlineData("TemplateAuthor.Modules.TemplateModule.RevitTests/global.json", "VSTest")]
    public void TemplateGlobalJson_PinsRadKitsSdk_AndItsRunner(string relative, string runner)
    {
        var rootSdk = ReadJson(Path.Combine(TestAssets.RepoRoot, "global.json"))?["sdk"];
        var template = ReadJson(Path.Combine(TemplateRoot, relative));

        Assert.True(JsonNode.DeepEquals(rootSdk, template?["sdk"]),
            $"The module template's {relative} must pin the same .NET SDK as RAD·kit's global.json. " +
            $"RAD·kit: {rootSdk?.ToJsonString()}  Template: {template?["sdk"]?.ToJsonString()}");
        Assert.Equal(runner, template?["test"]?["runner"]?.GetValue<string>());
    }

    [Fact]
    public void TemplateManifest_FilledIn_ParsesValidates_AndNamesTheGeneratedTypes()
    {
        var project = Path.Combine(TemplateRoot, "TemplateAuthor.Modules.TemplateModule");
        // The values dotnet new substitutes for `-n Survey --org Acme` (sub-module Main); the pack fills the versions.
        static string Fill(string text) => text
            .Replace("TemplateAuthor", "Acme").Replace("TemplateModule", "Survey.Main").Replace("TemplateSub", "Main")
            .Replace("TemplateDisplay", "Survey Main").Replace("TemplateTab", "Survey").Replace("template-module-id", "acme.survey.main")
            .Replace("RADKIT_MIN_CORE_VERSION", "0.9.0").Replace("RADKIT_MIN_REVIT", "2025");

        var manifest = HumlApi.Deserialize<ModuleManifest>(Fill(File.ReadAllText(Path.Combine(project, "module.huml"))), ManifestHuml.Options);

        Assert.Empty(manifest.Validate());
        Assert.Empty(manifest.ValidateRibbon());
        Assert.Equal(("acme.survey.main", "0.1.0", "0.9.0", 2025), (manifest.Id, manifest.Version, manifest.MinCoreVersion, manifest.MinRevitVersion));
        // The project file names the assembly; the entry and command classes are the generated files' classes.
        Assert.True(File.Exists(Path.Combine(project, "TemplateAuthor.Modules.TemplateModule.csproj")));
        Assert.Equal("Acme.Modules.Survey.Main.dll", manifest.Assembly);
        Assert.Equal(Fill(TypeIn(Path.Combine(project, "TemplateSubModuleEntry.cs"))), manifest.EntryType);
        var button = Assert.Single(Assert.Single(Assert.Single(manifest.Ribbon).Panels).Buttons);
        Assert.Equal(Fill(TypeIn(Path.Combine(project, "Commands", "HelloCommand.cs"))), button.Command);
        Assert.True(File.Exists(Path.Combine(project, "icons", $"{button.Icon}_32_D.png")), $"No icons/{button.Icon}_32_D.png for the button's icon.");
    }

    // The fully qualified name of the one public class a generated source file declares.
    private static string TypeIn(string path)
    {
        var text = File.ReadAllText(path);
        var ns = Regex.Match(text, @"(?m)^namespace ([\w.]+);").Groups[1].Value;
        var type = Regex.Match(text, @"(?m)^public (?:sealed )?class (\w+)").Groups[1].Value;
        return $"{ns}.{type}";
    }

    private static string Describe(string group) => group.Length == 0 ? "the unconditional group" : $"Revit {group}";

    // (group, package, version): the group is the RevitYear the ItemGroup's condition names, or "" for none.
    private static List<(string Group, string Package, string Version)> ReadPins(string path)
    {
        var pins = new List<(string, string, string)>();
        foreach (var group in XDocument.Load(path).Root!.Elements("ItemGroup"))
        {
            var condition = (string?)group.Attribute("Condition") ?? "";
            var year = Regex.Match(condition, @"'\$\(RevitYear\)'=='(\d{4})'").Groups[1].Value;
            foreach (var pin in group.Elements("PackageVersion"))
                pins.Add((year, (string)pin.Attribute("Include")!, (string)pin.Attribute("Version")!));
        }
        return pins;
    }

    private static JsonNode? ReadJson(string path) => JsonNode.Parse(File.ReadAllText(path),
        documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
}
