using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using Serilog.Events;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-189: a module whose <c>version:</c> is not a semantic version loads, but the update check cannot compare it and
/// skips it, so its updates never arrive. The load says so, once, naming the module, rather than leaving the author to
/// find the update check's skip note.
/// </summary>
public sealed class ModuleVersionCheckTests
{
    [Theory]
    [InlineData("1.2.0")]
    [InlineData("1.0")]          // short forms normalise, as the update check reads them
    [InlineData("2.0.0-beta.1")]
    [InlineData("1.0.0+build.5")]
    public void ASemanticVersion_HasNoWarning(string version)
        => Assert.Null(ModuleVersionCheck.Warning(version));

    [Theory]
    [InlineData("v1.2")]
    [InlineData("1.2.x")]
    [InlineData("latest")]
    [InlineData("")]
    public void AnythingElse_IsWarnedAbout_SayingUpdatesSkipIt(string version)
    {
        var warning = ModuleVersionCheck.Warning(version);
        Assert.NotNull(warning);
        Assert.Contains("semantic version", warning);
        Assert.Contains("update", warning);
        if (version.Length > 0)
            Assert.Contains($"\"{version}\"", warning);
    }

    [Fact]
    public void LoadAll_AModuleWithANonSemVerVersion_LoadsActive_AndLogsOneWarningNamingIt()
    {
        LogCapture.Install();
        const string id = "rad.test.version-check";
        var root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(root, "version-check", "18918918-9189-1891-8918-918918918918", id, version: "v1.2");
        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()));
        try
        {
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());

            Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
            var warning = Assert.Single(LogCapture.Matching("ModuleId", id), e => e.Level == LogEventLevel.Warning
                && e.RenderMessage().Contains("semantic version", StringComparison.Ordinal));
            Assert.Contains("\"v1.2\"", warning.RenderMessage());
        }
        finally
        {
            CleanUp(loader, root);
        }
    }
}
