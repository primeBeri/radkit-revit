using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-281: the dev deploy's stale-file sweep (<c>RemoveStaleAddinFiles</c>, TASK-112) runs in the Addins folder every
/// add-in shares, so it deletes only names that are plain file names of the kinds the deploy places. Windows resolves an
/// alias, a short 8.3 name or a name ending in a dot, to the file it stands for, so a listed alias would
/// delete a file the deploy still places, or another add-in's. The target runs here through MSBuild against a scratch
/// folder.
/// </summary>
public sealed class DeployListTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "radkit-deploylist-" + Guid.NewGuid().ToString("N"));
    private readonly string _addins;
    private readonly string _build;

    public DeployListTests()
    {
        _addins = Directory.CreateDirectory(Path.Combine(_root, "Addins")).FullName;
        _build = Directory.CreateDirectory(Path.Combine(_root, "bin")).FullName;
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public void TheSweep_DeletesAFileTheDeployNoLongerPlaces()
    {
        File.WriteAllText(Path.Combine(_build, "RadKit.addin"), "manifest");
        File.WriteAllText(Path.Combine(_addins, "RadKit.addin"), "manifest");
        File.WriteAllText(Path.Combine(_addins, "Gone.dll"), "stale");
        File.WriteAllText(Path.Combine(_addins, "Other.dll"), "another add-in's");
        WriteList("RadKit.addin", "Gone.dll");

        RunSweep();

        Assert.False(File.Exists(Path.Combine(_addins, "Gone.dll")));
        Assert.True(File.Exists(Path.Combine(_addins, "RadKit.addin")));
        Assert.True(File.Exists(Path.Combine(_addins, "Other.dll")));
        Assert.Equal(["RadKit.addin"], File.ReadAllLines(Path.Combine(_addins, "RadKit.deployed-files.txt")));
    }

    [Fact]
    public void TheSweep_NeverDeletesThroughAnAlias()
    {
        File.WriteAllText(Path.Combine(_build, "Core.dll"), "core");
        File.WriteAllText(Path.Combine(_addins, "Core.dll"), "core");
        var manifest = Path.Combine(_addins, "RadKit.addin");
        File.WriteAllText(manifest, "a manifest the deploy no longer lists, or another add-in's file");
        var shortName = ShortName(manifest);
        // A trailing space alone is no alias here: MSBuild's ReadLinesFromFile trims each line, so it reads as the name itself.
        string[] aliases = ["RadKit.addin.", "RadKit.addin. .", "RadKit.addin. ", "RADKIT~1.ADD"];
        WriteList(["Core.dll", .. aliases, .. shortName is null ? Array.Empty<string>() : [shortName]]);

        RunSweep();

        Assert.True(File.Exists(manifest),
            $"The sweep deleted RadKit.addin through an alias in the list (8.3 name here: {shortName ?? "none"}). Delete only " +
            "plain file names, never one with a trailing dot or a '~' (RadKit.Revit.Core.DeployList.targets).");
        Assert.True(File.Exists(Path.Combine(_addins, "Core.dll")));
    }

    private void WriteList(params string[] names) =>
        File.WriteAllText(Path.Combine(_addins, "RadKit.deployed-files.txt"), string.Join("\r\n", names) + "\r\n");

    // The target needs only its Addins folder and the files the deploy places now; a project imports it with those.
    private void RunSweep()
    {
        var targets = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Core", "RadKit.Revit.Core.DeployList.targets");
        var project = Path.Combine(_root, "sweep.proj");
        File.WriteAllText(project, $"""
            <Project>
              <PropertyGroup><RadKitAddinsDir>{_addins}\</RadKitAddinsDir></PropertyGroup>
              <ItemGroup><DeployRuntimeFiles Include="{_build}\*" /></ItemGroup>
              <Import Project="{targets}" />
            </Project>
            """);

        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = TestAssets.RepoRoot, // its global.json pins the SDK
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in new[] { "msbuild", project, "-t:RemoveStaleAddinFiles", "-nologo", "-nodeReuse:false", "-v:m" })
            start.ArgumentList.Add(arg);
        // The test host may run under an MSBuild of its own; the child must find the SDK's.
        foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        Assert.True(process.WaitForExit(TimeSpan.FromMinutes(2)), "MSBuild did not finish within two minutes");
        Assert.True(process.ExitCode == 0, $"MSBuild failed ({process.ExitCode}):\n{output.Result}\n{error.Result}");
    }

    /// <summary>The file's 8.3 name, or null when the volume makes none.</summary>
    private static string? ShortName(string path)
    {
        var buffer = new StringBuilder(260);
        var length = GetShortPathName(path, buffer, buffer.Capacity);
        if (length == 0 || length > buffer.Capacity)
            return null;
        var name = Path.GetFileName(buffer.ToString());
        return string.Equals(name, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase) ? null : name;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetShortPathName(string longPath, StringBuilder shortPath, int bufferLength);
}
