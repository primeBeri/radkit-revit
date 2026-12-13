using System;
using System.IO;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// Shared helpers for the in-Revit integration tests: staging compiled fixture modules into a fresh
/// temp modules directory, building a <see cref="CoreConfig"/>, and tearing a loader down (unregister
/// from the AppDomain-backed <see cref="CommandRegistry"/> + unload its ALCs + delete the temp dir).
/// Used by both <see cref="LoaderIntegrationTests"/> and <see cref="RibbonIntegrationTests"/>.
/// </summary>
internal static class IntegrationTestSupport
{
    public static CoreConfig MakeConfig(string modulesDir) => new()
    {
        ModulesDirectory = modulesDir,
        DeveloperMode = false,
        LogToFile = false,
    };

    /// <summary>
    /// Assembles a fresh temp modules directory containing one subdirectory per named fixture, each
    /// holding that fixture's staged files, subfolders included (a payload's <c>runtimes/{rid}/native</c>, TASK-221),
    /// as the StageFixtureModules and StagePrivateDepFixture MSBuild targets left them.
    /// </summary>
    public static string BuildModulesDir(params string[] fixtureNames)
    {
        var root = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", Guid.NewGuid().ToString("N"));
        foreach (var name in fixtureNames)
        {
            var source = StagedFixtureDir(name);
            var dest = Path.Combine(root, name);
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(dest, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }
        }
        return root;
    }

    /// <summary>
    /// Releases every loaded ALC and removes the module's entries from the process-wide
    /// <see cref="CommandRegistry"/>, then deletes the temp modules directory. Required because the
    /// registry is AppDomain-backed and the collectible ALCs would otherwise leak between tests
    /// (see <c>.claude/rules/loader.md</c>).
    /// </summary>
    public static void CleanUp(ModuleLoader loader, string tempDir)
    {
        foreach (var record in loader.SnapshotModules())
        {
            if (record.Manifest is not null)
                CommandRegistry.UnregisterModule(record.Manifest.Guid);
            record.LoadContext?.Unload();
        }

        try
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
        catch
        {
            // best-effort — a still-loading shadow copy can briefly lock; harmless leftover in %TEMP%
        }
    }

    /// <summary>Absolute path to the staged <c>Fixtures</c> directory in the test output (where the
    /// build copies the fixture modules).</summary>
    public static string FixturesRoot() => Path.Combine(TestBinDir(), "Fixtures");

    public static string StagedFixtureDir(string name)
    {
        var dir = Path.Combine(TestBinDir(), "Fixtures", name);
        if (!Directory.Exists(dir) || !File.Exists(Path.Combine(dir, "module.huml")))
            throw new DirectoryNotFoundException(
                $"Staged fixture '{name}' not found at '{dir}'. Did the StageFixtureModules build target run?");
        return dir;
    }

    private static string TestBinDir()
    {
        var location = typeof(IntegrationTestSupport).Assembly.Location;
        return string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location)!;
    }
}
