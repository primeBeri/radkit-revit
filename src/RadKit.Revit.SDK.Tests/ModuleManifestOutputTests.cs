using System.Collections.Generic;
using System.Linq;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK.Config;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-394: <c>output</c> says how a command's output is presented, a toast or the Output window, at module level
/// and per button or dropdown item. Unset inherits (the button the module's, the module Core's default); a misspelt
/// value warns at load and reads as unset, so a typo never takes a module down.
/// </summary>
public sealed class ModuleManifestOutputTests
{
    private static readonly HumlOptions Options = new()
    {
        PropertyNamingPolicy = HumlNamingPolicy.KebabCase,
        Converters = new List<HumlConverter> { new LenientEnumConverterFactory() },
    };

    /// <summary>An empty value leaves an indented blank line, which HUML rejects as trailing whitespace: dropped.</summary>
    private static ModuleManifest Parse(string moduleOutput, string buttonOutput, string itemOutput) =>
        HumlApi.Deserialize<ModuleManifest>(string.Join("\n", Manifest(moduleOutput, buttonOutput, itemOutput)
            .Split('\n').Where(line => line.Trim().Length > 0)) + "\n", Options);

    private static string Manifest(string moduleOutput, string buttonOutput, string itemOutput) => $$"""
            %HUML v0.2.0
            guid: "DDDDDDDD-EEEE-FFFF-0000-394394394394"
            id: "test.output"
            name: "Output Test Module"
            version: "1.0.0"
            author: "Test"
            min-core-version: "1.0.0"
            min-revit-version: 2026
            assembly: "TestModule.dll"
            entry-type: "TestModule.TestModule"
            {{moduleOutput}}
            ribbon::
              - ::
                tab: "Test"
                panels::
                  - ::
                    name: "Panel"
                    buttons::
                      - ::
                        type: "push"
                        name: "Report"
                        command: "TestModule.ReportCommand"
                        {{buttonOutput}}
                      - ::
                        type: "pulldown"
                        name: "Tools"
                        items::
                          - ::
                            type: "push"
                            name: "Tidy"
                            command: "TestModule.TidyCommand"
                            {{itemOutput}}
            """;

    [Fact]
    public void ValuesParse_AtModuleButtonAndItemLevel()
    {
        var manifest = Parse("output: \"toast\"", "output: \"window\"", "output: \"toast\"");

        Assert.Equal(OutputPresentation.Toast, manifest.Output);
        Assert.Equal(OutputPresentation.Window, manifest.Ribbon[0].Panels[0].Buttons[0].Output);
        Assert.Equal(OutputPresentation.Toast, manifest.Ribbon[0].Panels[0].Buttons[1].Items[0].Output);
    }

    [Fact]
    public void Unset_IsNull_Everywhere_SoEachLevelInherits()
    {
        var manifest = Parse("", "", "");

        Assert.Null(manifest.Output);
        Assert.Null(manifest.Ribbon[0].Panels[0].Buttons[0].Output);
        Assert.Null(manifest.Ribbon[0].Panels[0].Buttons[1].Items[0].Output);
    }

    [Fact]
    public void AMisspeltValue_Warns_AndReadsAsUnset()
    {
        LogCapture.Install();

        var manifest = Parse("output: \"toasty-394\"", "output: \"windwo-394\"", "");

        Assert.Null(manifest.Output);
        Assert.Null(manifest.Ribbon[0].Panels[0].Buttons[0].Output);
        foreach (var typo in new[] { "toasty-394", "windwo-394" })
        {
            var warning = Assert.Single(LogCapture.Matching("Value", typo));
            Assert.Equal(Serilog.Events.LogEventLevel.Warning, warning.Level);
            Assert.Contains("output", warning.RenderMessage());
        }
    }
}
