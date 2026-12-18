using System;
using System.IO;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers CONF-01: CoreConfig deserialisation, environment variable expansion, and
/// auto-generation of config.huml when missing.
/// </summary>
public class CoreConfigTests
{
    [Fact]
    public void Deserialize_ValidConfigYaml_PopulatesAllFields()
    {
        // CONF-01: A valid config.huml containing modules-directory, developer-mode,
        // log-buffer-size, log-to-file, log-directory must deserialise to CoreConfig using
        // HumlNamingPolicy.KebabCase with all fields populated. TASK-117: store-url (deprecated by TASK-083,
        // removed before the 1.0 freeze) is a key a 0.9.x file may still carry: it is skipped, with every other value
        // intact and no problem reported.

        // Write a temp config with known literal values (no env vars so expansion is a no-op)
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\Modules\"\n" +
                "store-url: \"https://store.example.com\"\n" +
                "developer-mode: true\n" +
                "log-buffer-size: 5000\n" +
                "log-to-file: false\n" +
                "log-directory: \"C:\\\\Logs\"\n" +
                "output-history-size: 7\n" +
                "check-for-updates: false\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, out var problems);

            Assert.Equal("C:\\Modules", config.ModulesDirectory);
            Assert.True(config.DeveloperMode);
            Assert.Equal(5000, config.LogBufferSize);
            Assert.False(config.LogToFile);
            Assert.Equal("C:\\Logs", config.LogDirectory);
            Assert.Equal(7, config.OutputHistorySize);
            Assert.False(config.CheckForUpdates);

            Assert.Empty(problems);
            Assert.Null(typeof(CoreConfig).GetProperty("StoreUrl")); // gone from the frozen schema, not merely ignored
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    /// <summary>
    /// TASK-282: <c>key: null</c> sets the property to null, even one C# declares non-nullable. A null the user wrote must
    /// never stop the load (TASK-040's promise): it loads as if the key were absent.
    /// </summary>
    [Theory]
    [InlineData("sources: null\n")]
    [InlineData("log-to-file: false\nlog-directory: null\n")]
    [InlineData("modules-directory: null\n")]
    public void Load_AKeyTheUserSetToNull_LoadsAsIfItWereAbsent(string line)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            var huml = "%HUML v0.2.0\n" +
                       (line.StartsWith("modules-directory", StringComparison.Ordinal) ? "" : "modules-directory: \"C:\\\\Modules\"\n") +
                       line;
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, out var problems);

            Assert.NotNull(config.Sources);
            Assert.Empty(config.Sources);
            Assert.NotNull(config.LogDirectory);
            Assert.False(string.IsNullOrWhiteSpace(config.ModulesDirectory));
            Assert.DoesNotContain(problems, p => p.Contains("could not be parsed")); // the user's other values still apply
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void Deserialize_SourcesList_ParsesAndValidates()
    {
        // RV1-F (TASK-091): sources:: parses into UpdateSourceConfig entries; invalid entries are
        // soft-skipped with one warning each and never fail the load (TASK-040 posture).
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\Modules\"\n" +
                "sources::\n" +
                "  - ::\n" +
                "    type: \"github-repo\"\n" +
                "    repo: \"owner/repository\"\n" +
                "  - ::\n" +
                "    type: \"path\"\n" +
                "    location: \"%TEMP%\\\\RadKitStore\"\n" +
                "    name: \"Office share\"\n" +
                "  - ::\n" +
                "    type: \"github-repo\"\n" +
                "    repo: \"not-a-repo\"\n" +
                "  - ::\n" +
                "    type: \"carrier-pigeon\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, out var problems);

            // The two valid entries survive; the malformed repo and unknown type are skipped.
            Assert.Equal(2, config.Sources.Count);
            Assert.True(config.Sources[0].IsGitHubRepo);
            Assert.Equal("owner/repository", config.Sources[0].Repo);
            Assert.Equal("owner/repository", config.Sources[0].DisplayName);
            Assert.True(config.Sources[1].IsPath);
            Assert.Equal("Office share", config.Sources[1].DisplayName);
            // Path-source locations get env expansion (no {year} token — by design).
            Assert.DoesNotContain("%TEMP%", config.Sources[1].Location, StringComparison.OrdinalIgnoreCase);

            Assert.Contains(problems, p => p.Contains("not-a-repo"));
            Assert.Contains(problems, p => p.Contains("carrier-pigeon"));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void Deserialize_PathsWithEnvVars_ExpandsAfterDeserialization()
    {
        // CONF-01: After deserialization, config.ModulesDirectory and config.LogDirectory
        // containing %TEMP% must be expanded to the actual path via
        // Environment.ExpandEnvironmentVariables(). The raw HUML string must NOT appear
        // in the expanded values (i.e., %TEMP% must be replaced).

        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"%TEMP%\\\\Modules\"\n" +
                "store-url: \"\"\n" +
                "developer-mode: false\n" +
                "log-buffer-size: 10000\n" +
                "log-to-file: true\n" +
                "log-directory: \"%TEMP%\\\\Logs\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath);

            // After expansion, %TEMP% must not appear in the path values
            Assert.DoesNotContain("%TEMP%", config.ModulesDirectory, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("%TEMP%", config.LogDirectory, StringComparison.OrdinalIgnoreCase);

            // The expanded path must start with the actual temp directory
            var expanded = Environment.ExpandEnvironmentVariables("%TEMP%");
            // modules-directory is also made canonical (TASK-235): GetFullPath expands a short (8.3) %TEMP%, as a
            // service account's is on the CI runner (C:\WINDOWS\SERVIC~1\NETWOR~1\...).
            Assert.StartsWith(Path.GetFullPath(expanded), config.ModulesDirectory, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith(expanded, config.LogDirectory, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    // ---- TASK-081 (MV-03): {year} token — one shared config serves side-by-side Revit years ----

    [Theory]
    [InlineData(2025)]
    [InlineData(2026)]
    public void Load_MissingFile_DefaultModulesDirectoryResolvesToRunningYear(int year)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        var configPath = Path.Combine(tempDir, "config.huml");
        try
        {
            var config = ConfigLoader.Load(configPath, year); // writes + loads the default
            Assert.EndsWith(Path.Combine("RadKit", "Revit", year.ToString(), "Modules"), config.ModulesDirectory);
            // The FILE keeps the token — the same file must stay valid for the other year's host.
            Assert.Contains("{year}", File.ReadAllText(configPath));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* best-effort */ }
        }
    }

    [Fact]
    public void Load_YearToken_ExpandsInModulesAndLogDirectories()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\RadKit\\\\{year}\\\\Modules\"\n" +
                "log-directory: \"C:\\\\RadKit\\\\{year}\\\\Logs\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, 2025);

            Assert.Equal(@"C:\RadKit\2025\Modules", config.ModulesDirectory);
            Assert.Equal(@"C:\RadKit\2025\Logs", config.LogDirectory);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void Load_YearToken_UnknownYear_LeavesTokenLiteral()
    {
        // No year information → never guess: the token stays literal rather than resolving to a
        // wrong year's directory.
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\RadKit\\\\{year}\\\\Modules\"\n" +
                "log-directory: \"C:\\\\Logs\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath);

            Assert.Equal(@"C:\RadKit\{year}\Modules", config.ModulesDirectory);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    // ---- TASK-235: modules-directory is canonicalised once, so every consumer keys off one spelling ----

    [Theory]
    [InlineData("C:/Temp//RadKit/./x/../{year}/Modules/", 2026, @"C:\Temp\RadKit\2026\Modules")]
    [InlineData(@"C:\Temp\RadKit\{year}\Modules\", 2025, @"C:\Temp\RadKit\2025\Modules")]
    [InlineData("C:/Temp/RadKit/{year}/Modules", null, @"C:\Temp\RadKit\{year}\Modules")]
    public void Load_ModulesDirectory_IsCanonicalised(string written, int? year, string expected)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            var huml = "%HUML v0.2.0\n" + $"modules-directory: \"{written.Replace("\\", "\\\\")}\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, year);

            Assert.Equal(expected, config.ModulesDirectory);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Theory]
    [InlineData(@"C:\", @"C:\")]
    [InlineData("C:/", @"C:\")]
    [InlineData(@"\\server\share\Modules\", @"\\server\share\Modules")]
    public void CanonicalDirectory_KeepsARootsSeparator_AndTrimsOtherTrailingOnes(string path, string expected)
        => Assert.Equal(expected, ConfigLoader.CanonicalDirectory(path));

    [Fact]
    public void CanonicalDirectory_APathItCannotResolve_IsKeptAsWritten()
        => Assert.Equal("C:\\bad\0name", ConfigLoader.CanonicalDirectory("C:\\bad\0name"));

    [Fact]
    public void LoadConfig_MissingConfigYaml_AutoGeneratesFileWithDefaults()
    {
        // CONF-01 + locked decision: If config.huml does not exist at the expected path,
        // ConfigLoader must write a default config.huml to disk and return the defaults.
        // The auto-generated file must contain modules-directory and log-directory fields.
        // Must NOT throw. Must NOT silently use in-memory values without writing a file.

        var tempDir = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}");
        var configPath = Path.Combine(tempDir, "config.huml");
        try
        {
            // Precondition: file does not exist
            Assert.False(File.Exists(configPath));

            var config = ConfigLoader.Load(configPath);

            // File must have been written to disk
            Assert.True(File.Exists(configPath));

            // Returned config must have non-empty path fields
            Assert.False(string.IsNullOrWhiteSpace(config.ModulesDirectory));
            Assert.False(string.IsNullOrWhiteSpace(config.LogDirectory));

            // AC#3: the generated default documents and sets output-history-size.
            var written = File.ReadAllText(configPath);
            Assert.Contains("output-history-size: 20", written);
            Assert.Equal(20, config.OutputHistorySize);
            // TASK-394: and always-open-output, off.
            Assert.Contains("always-open-output: false", written);
            Assert.False(config.AlwaysOpenOutput);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    // ---- TASK-33: output-history-size (AC#4 — default / custom / over-ceiling clamp) -------------

    [Fact]
    public void OutputHistorySize_DefaultsTo20_WhenKeyAbsent()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            // A config that omits output-history-size falls back to the POCO default.
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\Modules\"\n" +
                "log-directory: \"C:\\\\Logs\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath);
            Assert.Equal(20, config.OutputHistorySize);
            Assert.False(config.AlwaysOpenOutput); // TASK-394: absent, toasts as each module says
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void OutputHistorySize_DeserializesCustomValue()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\Modules\"\n" +
                "log-directory: \"C:\\\\Logs\"\n" +
                "output-history-size: 50\n";
            File.WriteAllText(tempPath, huml);

            Assert.Equal(50, ConfigLoader.Load(tempPath).OutputHistorySize);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void OutputHistorySize_OverCeiling_IsClampedByOutputHistory()
    {
        // The config value is clamped where it is consumed (OutputHistory), not on the POCO.
        var config = new CoreConfig { OutputHistorySize = 5000 };
        Assert.Equal(1000, new OutputHistory(config.OutputHistorySize).Capacity);
    }

    // ---- TASK-040: Validate + safe fallback ----

    [Fact]
    public void Validate_ValidConfig_ReturnsNoProblems()
    {
        var config = new CoreConfig
        {
            ModulesDirectory = @"C:\Modules",
            LogDirectory = @"C:\Logs",
        };

        Assert.Empty(config.Validate());
    }

    [Fact]
    public void Validate_MultipleProblems_ReportsAllAtOnce()
    {
        // Never first-error-fatal — every problem is reported in one pass.
        var config = new CoreConfig
        {
            ModulesDirectory = "",
            LogBufferSize = 0,
            LogToFile = true,
            LogDirectory = "  ",
        };

        var problems = config.Validate();

        Assert.Equal(3, problems.Count);
        Assert.Contains(problems, p => p.Contains("modules-directory"));
        Assert.Contains(problems, p => p.Contains("log-buffer-size"));
        Assert.Contains(problems, p => p.Contains("log-directory"));
    }

    [Fact]
    public void Validate_DoesNotMutate()
    {
        var config = new CoreConfig { ModulesDirectory = "", LogBufferSize = -5 };

        _ = config.Validate();

        Assert.Equal("", config.ModulesDirectory);
        Assert.Equal(-5, config.LogBufferSize);
    }

    [Fact]
    public void Load_MalformedFile_FallsBackToDefaultsAndReports()
    {
        // A file that cannot be parsed must NOT throw out of Load (it used to fail the whole
        // plugin start) — the default config is used and the problem is reported to the caller.
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            File.WriteAllText(tempPath, "This is not HUML at all\n:::: {{{{\n");

            var config = ConfigLoader.Load(tempPath, out var problems);

            Assert.Contains(problems, p => p.Contains("could not be parsed"));
            Assert.Contains("Modules", config.ModulesDirectory);       // default, env-expanded
            Assert.DoesNotContain("%APPDATA%", config.ModulesDirectory);
            Assert.Equal(10000, config.LogBufferSize);
            // The broken on-disk file is left for the user to fix — not overwritten.
            Assert.Contains("not HUML", File.ReadAllText(tempPath));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void Load_InvalidField_FallsBackPerFieldAndKeepsGoodValues()
    {
        // Per-field fallback: only the invalid field is defaulted; valid fields survive.
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"\"\n" +
                "developer-mode: true\n" +
                "log-buffer-size: 5000\n" +
                "log-to-file: false\n" +
                "log-directory: \"\"\n";
            File.WriteAllText(tempPath, huml);

            var config = ConfigLoader.Load(tempPath, out var problems);

            var problem = Assert.Single(problems);
            Assert.Contains("modules-directory", problem);
            Assert.Contains("Modules", config.ModulesDirectory);        // defaulted + expanded
            Assert.True(config.DeveloperMode);                          // kept
            Assert.Equal(5000, config.LogBufferSize);                   // kept
            // log-directory blank is fine because log-to-file is false.
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void Load_ValidFile_ReportsNoProblems()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"radkit-test-{Guid.NewGuid()}.huml");
        try
        {
            const string huml =
                "%HUML v0.2.0\n" +
                "modules-directory: \"C:\\\\Modules\"\n" +
                "log-directory: \"C:\\\\Logs\"\n";
            File.WriteAllText(tempPath, huml);

            _ = ConfigLoader.Load(tempPath, out var problems);

            Assert.Empty(problems);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
