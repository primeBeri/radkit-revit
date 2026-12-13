using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using RadKit.Revit.Core.Services;
using Xunit;

[assembly: AssemblyFixture(typeof(RadKit.Revit.SDK.Tests.ProfileIsolationCleanup))]

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-276: the headless suite never writes module data into the real profile. Every loader that runs a module's
/// OnLoad builds its service provider, which creates the module's data directory under
/// <see cref="RadKitServiceProvider.DefaultDataRoot"/>; before this, a run left a folder per test module in
/// <c>%APPDATA%\RadKit\Revit\Data</c>. The suite points that root at a folder of its own process, deleted at the end.
/// </summary>
internal static class ProfileIsolation
{
    /// <summary>This process's data root: per process, since CI runs three suites at once on one machine (testing.md).</summary>
    internal static readonly string DataRoot = Path.Combine(
        Path.GetTempPath(), "radkit-tests-data", Environment.ProcessId.ToString(CultureInfo.InvariantCulture));

    [ModuleInitializer]
    internal static void Install() => RadKitServiceProvider.DataRootOverride = DataRoot;
}

/// <summary>Deletes this process's data root once every test has run.</summary>
public sealed class ProfileIsolationCleanup : IDisposable
{
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(ProfileIsolation.DataRoot))
                Directory.Delete(ProfileIsolation.DataRoot, recursive: true);
        }
        catch (IOException) { } // a file still held: the folder is this process's own and is left in %TEMP%
        catch (UnauthorizedAccessException) { }
    }
}

public sealed class ProfileIsolationTests
{
    [Fact]
    public void ModuleData_GoesToThisProcesssTempFolder_NeverTheRealProfile()
    {
        var real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadKit");
        Assert.Equal(ProfileIsolation.DataRoot, RadKitServiceProvider.DefaultDataRoot);
        Assert.False(RadKitServiceProvider.DefaultDataRoot.StartsWith(real, StringComparison.OrdinalIgnoreCase),
            $"Module data would be written under the real profile ({real}): set the data root in ProfileIsolation.");
    }
}
