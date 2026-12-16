using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// The pack's release-notes sidecar (TASK-249): the SDK's real target writes it on a bare project that imports only the
/// SDK's targets, and the path source reads it back as it reads any sidecar beside a zip.
/// </summary>
public sealed class PackSidecarTests : IDisposable
{
    private const string Zip = "acme.tools-1.2.0-revit2026.zip";
    private const string Sidecar = "acme.tools-1.2.0-revit2026.huml";
    private static readonly Guid ModuleGuid = new("4f1e2d3c-5b6a-4987-8a1b-2c3d4e5f6a7b");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "radkit-sidecar-" + Guid.NewGuid().ToString("N"));
    private readonly string _project;
    private readonly string _output;

    public PackSidecarTests()
    {
        _project = Directory.CreateDirectory(Path.Combine(_root, "Module")).FullName;
        _output = Directory.CreateDirectory(Path.Combine(_root, "Packages")).FullName;
        File.WriteAllText(Path.Combine(_output, Zip), "a zip");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public async Task TheSidecar_ReadsBackThroughThePathSource_WithTheNotesAndTheManifestsFields()
    {
        WriteManifest("""
            min-core-version: "1.0"
            min-revit-version: 2025
            max-revit-version: 2027
            """);
        File.WriteAllText(Path.Combine(_project, "notes.md"),
            "Fixes:\r\n\t- the \"quoted\" path C:\\temp\\x\r\n- café ✓\r\n- \b\f\v kept, a bell\u0001 dropped\r\n\r\n");

        var (exit, log) = Run("-p:RadKitPackReleaseNotes=notes.md");

        Assert.True(exit == 0, $"MSBuild failed ({exit}):\n{log}");
        var entry = Assert.Single(await new FileSystemSource("share", _output).ListAvailableAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Fixes:\n\t- the \"quoted\" path C:\\temp\\x\n- café ✓\n- \b\f\v kept, a bell dropped", entry.Notes);
        Assert.Equal(ModuleGuid, entry.Guid);
        Assert.Equal(("acme.tools", "1.2.0", 2026), (entry.Id, entry.Version.ToString(), entry.RevitYear));
        Assert.Equal(("1.0", 2025, (int?)2027), (entry.MinCoreVersion, entry.MinRevitVersion, entry.MaxRevitVersion));
    }

    [Fact]
    public async Task AManifestWithoutTheOptionalFields_GivesASidecarWithoutThem()
    {
        WriteManifest("");
        File.WriteAllText(Path.Combine(_project, "notes.md"), "One line.");

        var (exit, log) = Run("-p:RadKitPackReleaseNotes=" + Path.Combine(_project, "notes.md"));

        Assert.True(exit == 0, $"MSBuild failed ({exit}):\n{log}");
        var entry = Assert.Single(await new FileSystemSource("share", _output).ListAvailableAsync(TestContext.Current.CancellationToken));
        Assert.Equal("One line.", entry.Notes);
        Assert.Equal(("", 0, (int?)null), (entry.MinCoreVersion, entry.MinRevitVersion, entry.MaxRevitVersion));
    }

    [Fact]
    public void WithoutTheKnob_TheSidecarStepWritesNothing_AndLeavesAHandWrittenOne()
    {
        WriteManifest("");
        var handWritten = Path.Combine(_output, Sidecar);
        File.WriteAllText(handWritten, "%HUML v0.2.0\nrelease-notes: \"by hand\"\n");

        var (exit, log) = Run();

        Assert.True(exit == 0, $"MSBuild failed ({exit}):\n{log}");
        Assert.Equal("%HUML v0.2.0\nrelease-notes: \"by hand\"\n", File.ReadAllText(handWritten));
    }

    [Fact]
    public void AMissingNotesFile_FailsThePack_WithRadKit013NamingIt()
    {
        WriteManifest("");

        var (exit, log) = Run("-p:RadKitPackReleaseNotes=missing-notes.md");

        Assert.NotEqual(0, exit);
        Assert.Contains("RADKIT013", log);
        Assert.Contains("missing-notes.md", log);
        Assert.False(File.Exists(Path.Combine(_output, Sidecar)));
    }

    [Fact]
    public void AMissingNotesFile_StopsTheYearsPack_BeforeItsZip()
    {
        WriteManifest("");

        var (exit, log) = RunTarget("RadKitPackModuleZip", "-p:RadKitPackReleaseNotes=missing-notes.md");

        Assert.NotEqual(0, exit);
        Assert.Contains("RADKIT013", log);
        Assert.Equal("a zip", File.ReadAllText(Path.Combine(_output, Zip)));
    }

    [Fact]
    public void AFolderAsTheNotes_FailsWithRadKit013_NotACrash()
    {
        WriteManifest("");
        Directory.CreateDirectory(Path.Combine(_project, "notes"));

        var (exit, log) = Run("-p:RadKitPackReleaseNotes=notes");

        Assert.NotEqual(0, exit);
        Assert.Contains("RADKIT013", log);
        Assert.DoesNotContain("MSB4018", log);
        Assert.False(File.Exists(Path.Combine(_output, Sidecar)));
    }

    private void WriteManifest(string extra) =>
        File.WriteAllText(Path.Combine(_project, "module.huml"),
            "%HUML v0.2.0\n" +
            $"guid: \"{ModuleGuid}\"\n" +
            "id: \"acme.tools\"\n" +
            "version: \"1.2.0\"\n" +
            (extra.Length > 0 ? extra.Replace("\r\n", "\n") + "\n" : "") +
            "ribbon::\n  - ::\n    tab: \"Acme\"\n");

    /// <summary>Runs the sidecar target (as one year's pack does after its zip) on a project that imports only the SDK's
    /// targets.</summary>
    private (int Exit, string Log) Run(params string[] properties) => RunTarget("_RadKitWritePackSidecar", properties);

    private (int Exit, string Log) RunTarget(string target, params string[] properties)
    {
        var targets = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.SDK", "build", "RadKit.Revit.SDK.targets");
        var project = Path.Combine(_project, "Probe.proj");
        File.WriteAllText(project, $"""
            <Project>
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
        string[] args =
        [
            "msbuild", project, "-t:" + target, "-nologo", "-nodeReuse:false", "-v:m",
            "-p:AssemblyName=Probe", "-p:RadKitModule=true", "-p:RadKitPackModule=true", "-p:RadKitModuleRevitYear=2026", "-p:ProjectDir=" + _project + Path.DirectorySeparatorChar,
            "-p:_RadKitPackageOutputDir=" + _output + Path.DirectorySeparatorChar, .. properties,
        ];
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        // The test host may run under an MSBuild of its own; the child must find the SDK's.
        foreach (var name in start.Environment.Keys.Where(k => k.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        Assert.True(process.WaitForExit(TimeSpan.FromMinutes(2)), "MSBuild did not finish within two minutes");
        return (process.ExitCode, output.Result + error.Result);
    }
}
