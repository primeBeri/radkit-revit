using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-190 AC#2: authors copy the sample modules, so every icon a sample's <c>module.huml</c> names must have its PNGs
/// beside it: <c>icons/{name}_{16|32}_{D|L}.png</c>, the files Core's icon resolver looks for.
/// </summary>
public class SampleModuleIconTests
{
    private static readonly Regex IconField = new(@"^\s*icon:\s*""([^""]+)""", RegexOptions.Multiline);

    public static TheoryData<string> SampleModules()
    {
        var data = new TheoryData<string>();
        foreach (var manifest in Directory.GetFiles(Path.Combine(TestAssets.RepoRoot, "src", "modules"), "module.huml", SearchOption.AllDirectories)
                     .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                     .Order(StringComparer.Ordinal))
            data.Add(Path.GetRelativePath(TestAssets.RepoRoot, manifest).Replace('\\', '/'));
        return data;
    }

    [Fact]
    public void TheSamplesAreFound() => Assert.True(SampleModules().Count >= 2, "expected AlphaModule and BetaModule under src/modules");

    [Theory]
    [MemberData(nameof(SampleModules))]
    public void EveryIconTheManifestNames_HasItsFourPngs(string manifest)
    {
        var path = Path.Combine(TestAssets.RepoRoot, manifest);
        var icons = Path.Combine(Path.GetDirectoryName(path)!, "icons");
        var missing = IconField.Matches(File.ReadAllText(path))
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .SelectMany(name => new[] { "16_D", "16_L", "32_D", "32_L" }.Select(variant => $"{name}_{variant}.png"))
            .Where(file => !File.Exists(Path.Combine(icons, file)))
            .ToList();

        Assert.True(missing.Count == 0,
            $"{manifest} names icons whose PNGs are missing from its icons folder: {string.Join(", ", missing)}. Generate them with " +
            $"dotnet run --project tools/RadKit.Revit.IconHelper -- generate --manifest {manifest} --output {Path.GetDirectoryName(manifest)!.Replace('\\', '/')}/icons");
    }
}
