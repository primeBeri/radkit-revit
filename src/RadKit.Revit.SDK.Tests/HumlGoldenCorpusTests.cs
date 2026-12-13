using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-131 AC#3: the module.huml, config.huml and update-sidecar schemas are frozen for 1.x, and Huml.Net does the parsing, so
/// these tests pin what representative files parse to. A Huml.Net upgrade or a manifest/config model change that
/// alters any result fails here instead of changing module behaviour silently. Each input's parse result is
/// serialised to JSON and compared with <c>GoldenCorpus/{name}.json</c>.
/// </summary>
public class HumlGoldenCorpusTests
{
    private const string UpdateVariable = "RADKIT_UPDATE_GOLDEN";

    private static readonly JsonSerializerOptions SnapshotOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Golden name → the repo-relative module.huml it pins.</summary>
    private static readonly Dictionary<string, string> Manifests = new()
    {
        ["alpha-module"] = "src/modules/AlphaModule/module.huml",
        ["beta-module"] = "src/modules/BetaModule/module.huml",
        ["fixture-happy"] = "src/RadKit.Revit.SDK.IntegrationTests/Fixtures/HappyFixtureModule/module.huml",
        ["fixture-private-dep"] = "src/RadKit.Revit.SDK.IntegrationTests/Fixtures/PrivateDepFixtureModule/module.huml",
        ["fixture-ribbon"] = "src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/module.huml",
        ["fixture-throwing"] = "src/RadKit.Revit.SDK.IntegrationTests/Fixtures/ThrowingFixtureModule/module.huml",
        ["full-manifest"] = "src/RadKit.Revit.SDK.Tests/GoldenCorpus/full-manifest.huml",
        ["full-featured"] = "src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml",
        ["minimal"] = "src/RadKit.Revit.SDK.Tests/TestData/valid-module.huml",
        ["log-level"] = "src/RadKit.Revit.SDK.Tests/TestData/module-with-log-level.huml",
        ["lenient-button-type"] = "src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-button-type.huml",
        ["lenient-highlight"] = "src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-highlight.huml",
        ["lenient-log-level"] = "src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-log-level.huml",
        ["lenient-status"] = "src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-status.huml",
        ["malformed"] = "src/RadKit.Revit.SDK.Tests/TestData/malformed-module.huml",
    };

    /// <summary>Golden name → the repo-relative config.huml it pins; <c>null</c> is the file Core writes on first run.</summary>
    private static readonly Dictionary<string, string?> Configs = new()
    {
        ["config-default"] = null,
        ["config-full"] = "src/RadKit.Revit.SDK.Tests/GoldenCorpus/full-config.huml",
    };

    /// <summary>Golden name → the repo-relative machine config.huml (TASK-175, <c>%PROGRAMDATA%</c>) it pins.</summary>
    private static readonly Dictionary<string, string> MachineConfigs = new()
    {
        ["machine-config-full"] = "src/RadKit.Revit.SDK.Tests/GoldenCorpus/full-machine-config.huml",
    };

    /// <summary>Golden name → the repo-relative update sidecar (<c>{asset}.huml</c> beside a path source's zip) it pins.</summary>
    private static readonly Dictionary<string, string> Sidecars = new()
    {
        ["sidecar-full"] = "src/RadKit.Revit.SDK.Tests/GoldenCorpus/full-sidecar.huml",
    };

    private static IEnumerable<string> Names => Manifests.Keys.Concat(Configs.Keys).Concat(MachineConfigs.Keys).Concat(Sidecars.Keys);

    public static TheoryData<string> Corpus => new(Names.Order(StringComparer.Ordinal));

    private static string CorpusDir => Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.SDK.Tests", "GoldenCorpus");

    [Theory]
    [MemberData(nameof(Corpus))]
    public void Parse_result_matches_the_golden_file(string name)
    {
        var actual = Snapshot(name).ReplaceLineEndings("\n");
        var goldenPath = Path.Combine(CorpusDir, name + ".json");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            var changed = !File.Exists(goldenPath) || File.ReadAllText(goldenPath).ReplaceLineEndings("\n") != actual;
            if (changed)
                File.WriteAllText(goldenPath, actual);
            // Never green in update mode: a variable left set would otherwise turn every check into a rewrite.
            Assert.Fail($"{UpdateVariable}=1: {(changed ? "rewrote" : "checked, unchanged:")} {goldenPath}. Unset it and run again.");
        }

        Assert.True(File.Exists(goldenPath), $"No golden file for '{name}' at {goldenPath}. {HowToUpdate}");
        var expected = File.ReadAllText(goldenPath).ReplaceLineEndings("\n");
        Assert.True(expected == actual,
            $"The parse result of '{name}' changed.\n--- expected ({goldenPath})\n{expected}\n--- actual\n{actual}\n{HowToUpdate}");
    }

    [Fact]
    public void Every_module_manifest_in_the_repository_is_in_the_corpus_and_every_golden_file_has_an_input()
    {
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        var inRepo = Directory.EnumerateFiles(src, "module.huml", SearchOption.AllDirectories)
            .Where(p => !p.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Select(p => Path.GetRelativePath(TestAssets.RepoRoot, p).Replace('\\', '/'))
            // The module template's manifest is full of dotnet new tokens until it is instantiated; ModuleTemplateTests
            // parses and validates it with the tokens filled in.
            .Where(p => !p.StartsWith("src/RadKit.Revit.Templates/content/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        var missing = inRepo.Except(Manifests.Values).ToList();
        Assert.True(missing.Count == 0,
            $"These module.huml files aren't in the golden corpus: {string.Join(", ", missing)}. Add each to " +
            $"HumlGoldenCorpusTests.Manifests under a new name, then create its golden file. {HowToUpdate}");

        var names = Names.ToHashSet();
        var stale = Directory.EnumerateFiles(CorpusDir, "*.json").Select(Path.GetFileNameWithoutExtension)
            .Where(n => !names.Contains(n!)).ToList();
        Assert.True(stale.Count == 0,
            $"These golden files have no input in HumlGoldenCorpusTests: {string.Join(", ", stale)}. Delete them, or " +
            "restore the entry that named them.");
    }

    private const string HowToUpdate =
        "If the change is intended (you edited the input file, the model changed in a way the 1.x rules allow, or a " +
        "Huml.Net upgrade changed results and you have reviewed each difference), set " + UpdateVariable + "=1, " +
        "run this test class once, and commit the changed GoldenCorpus files with the reason. " +
        "See docs/conventions/compatibility.md, Schemas.";

    private static string Snapshot(string name)
    {
        if (Manifests.TryGetValue(name, out var manifestPath))
        {
            var huml = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, manifestPath));
            ModuleManifest? manifest;
            try
            {
                manifest = HumlApi.Deserialize<ModuleManifest>(huml, ManifestHuml.Options);
            }
            catch (Exception ex)
            {
                // The parser's wording may change between Huml.Net versions; that the file is refused may not.
                return JsonSerializer.Serialize(new { ParseFails = true, Exception = ex.GetType().Name }, SnapshotOptions);
            }
            return JsonSerializer.Serialize(new { Manifest = manifest, Problems = manifest?.Validate() }, SnapshotOptions);
        }

        if (Sidecars.TryGetValue(name, out var sidecarPath))
        {
            var sidecar = HumlApi.Deserialize<UpdateSidecar>(
                File.ReadAllText(Path.Combine(TestAssets.RepoRoot, sidecarPath)), ManifestHuml.Options);
            return JsonSerializer.Serialize(new { Sidecar = sidecar }, SnapshotOptions);
        }

        if (MachineConfigs.TryGetValue(name, out var machinePath))
        {
            var machine = HumlApi.Deserialize<MachineConfig>(
                File.ReadAllText(Path.Combine(TestAssets.RepoRoot, machinePath)), ConfigLoader.KebabCaseOptions);
            return JsonSerializer.Serialize(new { Machine = machine }, SnapshotOptions);
        }

        var configPath = Configs[name];
        string text;
        if (configPath is null)
        {
            var temp = Path.Combine(Path.GetTempPath(), $"radkit-golden-{Guid.NewGuid():N}", "config.huml");
            try
            {
                ConfigLoader.Load(temp); // writes the first-run defaults
                text = File.ReadAllText(temp);
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(temp)!, recursive: true);
            }
        }
        else
        {
            text = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, configPath));
        }

        var config = HumlApi.Deserialize<CoreConfig>(text, ConfigLoader.KebabCaseOptions);
        return JsonSerializer.Serialize(new { Config = config, Problems = config?.Validate() }, SnapshotOptions);
    }
}
