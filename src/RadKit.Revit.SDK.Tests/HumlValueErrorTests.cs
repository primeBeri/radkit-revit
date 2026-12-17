using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// How a value Huml.Net cannot convert reaches the user, through the paths the product reads HUML by (TASK-153, Huml.Net
/// 0.2.0-rc.3). An integer field written with a decimal point or exponent is refused, as System.Text.Json refuses it,
/// rather than rounded; and a malformed guid's error names the value.
/// </summary>
public sealed class HumlValueErrorTests
{
    [Theory]
    [InlineData("min-revit-version: 2025.0")]
    [InlineData("min-revit-version: 2.025e3")]
    public void AModulesIntegerFieldWrittenAsAFloat_KeepsTheModuleOut_NamingTheKey(string line)
    {
        var record = LoadOne(Manifest(line));

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("Failed to parse module.huml", record.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("min-revit-version", record.ErrorMessage, StringComparison.Ordinal);
        // As written, so the author sees the decimal point or exponent the error is about (Huml.Net 0.2.0; rc.3 showed 2025).
        Assert.Contains(line["min-revit-version: ".Length..], record.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void AModulesMalformedGuid_KeepsTheModuleOut_NamingTheValue()
    {
        var record = LoadOne(Manifest("min-revit-version: 2025", guid: "1111-not-a-guid"));

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("\"1111-not-a-guid\"", record.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("guid", record.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("output-history-size: 20.0")]
    [InlineData("log-buffer-size: 1e4")]
    public void AConfigIntegerSettingWrittenAsAFloat_IsReportedUnreadable(string line)
    {
        var path = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            File.WriteAllText(path, "%HUML v0.2.0\nmodules-directory: \"C:\\\\Modules\"\n" + line + "\n");

            var config = ConfigLoader.Load(path, out var problems);

            // As for any value config.huml cannot read: every setting falls back to its default, and the report says so.
            var problem = Assert.Single(problems, p => p.Contains("could not be parsed", StringComparison.Ordinal));
            Assert.Contains(line.Split(':')[0], problem, StringComparison.Ordinal);
            Assert.Equal(CoreConfig.CreateDefault().OutputHistorySize, config.OutputHistorySize);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static string Manifest(string extraLine, string guid = "AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA") =>
        "%HUML v0.2.0\n" +
        $"guid: \"{guid}\"\n" +
        "id: \"test.values\"\n" +
        "name: \"Values\"\n" +
        "version: \"1.0.0\"\n" +
        "assembly: \"Values.dll\"\n" +
        "entry-type: \"Test.ValuesEntry\"\n" +
        extraLine + "\n";

    private static ModuleRecordState LoadOne(string manifest)
    {
        var root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        var dir = Path.Combine(root, "values-module");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.huml"), manifest);
        try
        {
            var loader = new ModuleLoader();
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());
            return Assert.Single(loader.Modules);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { /* best-effort */ }
        }
    }
}
