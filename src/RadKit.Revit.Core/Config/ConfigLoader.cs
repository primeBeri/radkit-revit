using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.Core.Config;

/// <summary>
/// Loads Core configuration from config.huml.
/// If the file does not exist, auto-generates it with defaults and loads from the written file.
/// Path fields are expanded via Environment.ExpandEnvironmentVariables() after deserialization.
/// A malformed or invalid file NEVER fails plugin load (TASK-040): parse failures fall back to the
/// full default config, per-field validation problems fall back per field — both are reported via
/// the <c>problems</c> out parameter so the caller can log them once logging is initialised
/// (config is loaded BEFORE <c>AppLog.Initialize</c>, so logging from inside here would be dropped).
/// Schema doc: <c>docs/conventions/core-config.md</c>.
/// </summary>
public static class ConfigLoader
{
    /// <summary>The parse options for config.huml. Internal so the golden corpus (TASK-131) pins these, not a copy.</summary>
    internal static readonly HumlOptions KebabCaseOptions = new() { PropertyNamingPolicy = HumlNamingPolicy.KebabCase };

    /// <summary>Default config.huml path: %APPDATA%\RadKit\Revit\config.huml</summary>
    public static readonly string DefaultConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RadKit", "Revit", "config.huml");

    /// <summary>The machine config (TASK-175): <c>%PROGRAMDATA%\RadKit\Revit\config.huml</c>, read-only to RAD·kit.</summary>
    public static readonly string DefaultMachineConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "RadKit", "Revit", "config.huml");

    /// <summary>
    /// Loads CoreConfig from the given path, discarding the problem report.
    /// Prefer the overload with <c>out problems</c> in startup code so the report reaches the log.
    /// </summary>
    public static CoreConfig Load(string configPath, int? revitYear = null) => Load(configPath, out _, revitYear);

    /// <summary>
    /// Loads CoreConfig from the given path. If the file does not exist, writes a default config
    /// file to disk and loads it. Never throws for a malformed or invalid file — falls back (whole
    /// file on parse failure, per field on validation failure) and reports every problem in
    /// <paramref name="problems"/>. The on-disk file is left untouched so the user can fix it.
    /// <para>
    /// Path fields support a <c>{year}</c> token (MV-03, TASK-081) resolved against
    /// <paramref name="revitYear"/> — the RUNNING Revit's year — so one shared config file stays
    /// valid for side-by-side Revit versions. When the year is unknown (<c>null</c>) the token is
    /// left literal rather than guessed.
    /// </para>
    /// </summary>
    /// <param name="machineConfigPath">The machine config to lay beneath the user's (TASK-175), normally
    /// <see cref="DefaultMachineConfigPath"/>; null reads none, as a test does.</param>
    public static CoreConfig Load(string configPath, out IReadOnlyList<string> problems, int? revitYear = null,
        string? machineConfigPath = null)
        => Load(configPath, out problems, revitYear, machineConfigPath, MachineConfigTrust.Untrusted);

    /// <summary>The load with its trust check as a seam: tests' temp files belong to the test's user.</summary>
    /// <param name="untrusted">Null when the open machine file may be honoured, else why not.</param>
    internal static CoreConfig Load(string configPath, out IReadOnlyList<string> problems, int? revitYear,
        string? machineConfigPath, Func<FileStream, string?> untrusted)
    {
        if (!File.Exists(configPath))
            WriteDefaults(configPath);

        var report = new List<string>();
        CoreConfig config;
        try
        {
            var huml = File.ReadAllText(configPath);
            config = HumlApi.Deserialize<CoreConfig>(huml, KebabCaseOptions)
                ?? throw new InvalidOperationException("config.huml deserialised to null.");
        }
        catch (Exception ex)
        {
            report.Add(
                $"config.huml at \"{configPath}\" could not be parsed — all defaults are in effect. " +
                $"Fix the file (or delete it to regenerate). Parser said: {ex.Message}");
            config = CoreConfig.CreateDefault();
        }

        report.AddRange(config.ApplyFallbacks());
        ApplyMachineConfig(config, machineConfigPath, untrusted, report);
        problems = report;

        ExpandPathTokens(config, revitYear);
        return config;
    }

    /// <summary>
    /// Lays the machine config beneath the user's (TASK-175): its valid sources after the user's (one the user already
    /// lists is not repeated), its <c>updates:</c> policy and its <c>install-from-file:</c> (decision-032). A missing file
    /// changes nothing; RAD·kit never writes it. A file that cannot be read or parsed, one an account other than
    /// Administrators or SYSTEM owns or may change, or an unknown policy, turns updates and Install from file off with a
    /// warning (an unknown <c>install-from-file:</c> only the latter): the rest of the user's config still applies, but a policy an
    /// administrator meant to restrict never opens by a typo, and a file another user planted never adds a source.
    /// </summary>
    private static void ApplyMachineConfig(
        CoreConfig config, string? path, Func<FileStream, string?> untrusted, List<string> report)
    {
        if (path is null || !File.Exists(path))
            return;

        // Everything from the open to the merge is inside the try: nothing in this file may stop the load (AC#3).
        var notes = new List<string>();
        UpdatePolicy policy;
        bool installFromFile;
        var accepted = new List<UpdateSourceConfig>();
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (untrusted(stream) is { } reason)
            {
                config.UpdatePolicy = UpdatePolicy.Off;
                config.InstallFromFileAllowed = false;
                report.Add($"The machine config.huml at \"{path}\" {reason}, so it is not used and updates are off on this " +
                           "computer. Only BUILTIN\\Administrators or SYSTEM may own or change it: redeploy it as the " +
                           "installation guide shows.");
                return;
            }
            using var reader = new StreamReader(stream);
            var machine = HumlApi.Deserialize<MachineConfig>(reader.ReadToEnd(), KebabCaseOptions)
                ?? throw new InvalidOperationException("it deserialised to null.");

            policy = ParsePolicy(machine.Updates, path, notes);
            installFromFile = ParseInstallFromFile(machine.InstallFromFile, policy, path, notes);
            var sources = machine.Sources ?? [];
            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                var problem = source is null ? "the entry deserialised to null" : source.Validate();
                if (problem is not null)
                {
                    notes.Add($"The machine config.huml at \"{path}\": sources:: entry {i + 1} skipped — {problem}.");
                    continue;
                }
                if (!config.Sources.Concat(accepted).Any(own => SameSource(own, source!)))
                    accepted.Add(source!);
            }
        }
        catch (Exception ex)
        {
            config.UpdatePolicy = UpdatePolicy.Off;
            config.InstallFromFileAllowed = false;
            report.Add($"The machine config.huml at \"{path}\" could not be read, so updates are off on this computer until " +
                       $"it is fixed, and its sources are not used. Reason: {ex.Message}");
            return;
        }

        config.UpdatePolicy = policy;
        config.InstallFromFileAllowed = installFromFile;
        config.Sources.AddRange(accepted);
        report.AddRange(notes);
    }

    private static UpdatePolicy ParsePolicy(string? value, string path, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(value))
            return UpdatePolicy.Allow;
        // The three names only: Enum.TryParse would also take "1" or "allow, off".
        UpdatePolicy? known = value.Trim().ToLowerInvariant() switch
        {
            "allow" => UpdatePolicy.Allow,
            "notify" => UpdatePolicy.Notify,
            "off" => UpdatePolicy.Off,
            _ => null,
        };
        if (known is { } policy)
            return policy;
        problems.Add($"The machine config.huml at \"{path}\" has updates: \"{value}\", which is not allow, notify or off, " +
                   "so updates are off on this computer until it is fixed.");
        return UpdatePolicy.Off;
    }

    /// <summary><c>install-from-file:</c> (decision-032): <c>allow</c> or <c>off</c>; absent or blank, it follows
    /// <paramref name="policy"/> (allowed only under <see cref="UpdatePolicy.Allow"/>); any other value blocks it with a
    /// warning, as an administrator who wrote the key meant to restrict.</summary>
    private static bool ParseInstallFromFile(string? value, UpdatePolicy policy, string path, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(value))
            return policy == UpdatePolicy.Allow;
        switch (value.Trim().ToLowerInvariant())
        {
            case "allow": return true;
            case "off": return false;
        }
        problems.Add($"The machine config.huml at \"{path}\" has install-from-file: \"{value}\", which is not allow or off, " +
                     "so Add from zip file is turned off on this computer until it is fixed.");
        return false;
    }

    /// <summary>The same source listed twice: one type, and one repository or location (case ignored, environment
    /// variables expanded, a trailing separator ignored).</summary>
    private static bool SameSource(UpdateSourceConfig a, UpdateSourceConfig b)
    {
        if (a.IsGitHubRepo && b.IsGitHubRepo)
            return string.Equals(a.Repo.Trim(), b.Repo.Trim(), StringComparison.OrdinalIgnoreCase);
        return a.IsPath && b.IsPath && string.Equals(Location(a), Location(b), StringComparison.OrdinalIgnoreCase);

        static string Location(UpdateSourceConfig source)
            => Environment.ExpandEnvironmentVariables(source.Location.Trim()).TrimEnd('\\', '/');
    }

    private static void ExpandPathTokens(CoreConfig config, int? revitYear)
    {
        config.ModulesDirectory = CanonicalDirectory(Expand(config.ModulesDirectory));
        config.LogDirectory = Expand(config.LogDirectory);

        // Source locations get env-var expansion only — NO {year} token: one source serves all
        // years; the per-year filter is the asset name (docs/decisions/2026-07-05-update-sources-model.md).
        foreach (var source in config.Sources)
        {
            if (source is not null && source.IsPath)
                source.Location = Environment.ExpandEnvironmentVariables(source.Location);
        }

        string Expand(string path)
        {
            if (revitYear is int year)
                path = path.Replace("{year}", year.ToString(), StringComparison.OrdinalIgnoreCase);
            return Environment.ExpandEnvironmentVariables(path);
        }
    }

    /// <summary>
    /// One spelling for a directory (TASK-235): full path, backslashes, no <c>.</c>, <c>..</c> or doubled separator, and
    /// no trailing separator except a root's. Module records, the developer-mode watcher and the icon refresh all key
    /// off <see cref="CoreConfig.ModulesDirectory"/> as written, so two spellings of one folder must never reach them.
    /// A path <see cref="Path.GetFullPath(string)"/> rejects is kept as it is: the load never throws for a value.
    /// </summary>
    internal static string CanonicalDirectory(string path)
    {
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return path;
        }
    }

    private static void WriteDefaults(string configPath)
    {
        var dir = Path.GetDirectoryName(configPath)!;
        Directory.CreateDirectory(dir);

        // HUML strings escape backslashes — double them when embedding the raw default paths.
        var modulesDir = CoreConfig.DefaultModulesDirectoryRaw.Replace("\\", "\\\\");
        var logDir = CoreConfig.DefaultLogDirectoryRaw.Replace("\\", "\\\\");

        var defaultContent =
            "%HUML v0.2.0\n" +
            "# RAD·kit Core Configuration\n" +
            "# Generated automatically on first run. Edit to customise.\n" +
            "# {year} in path fields resolves to the running Revit version at load time,\n" +
            "# so this one file serves every installed Revit side by side.\n" +
            $"modules-directory: \"{modulesDir}\"\n" +
            "# Check configured update sources at startup (async, never blocks Revit).\n" +
            "check-for-updates: true\n" +
            "# Update sources (RV1-F). Uncomment and adapt:\n" +
            "# sources::\n" +
            "#   - ::\n" +
            "#     type: \"github-repo\"\n" +
            "#     repo: \"owner/repository\"\n" +
            "#   - ::\n" +
            "#     type: \"path\"\n" +
            "#     location: \"\\\\\\\\server\\\\share\\\\RadKit Modules\"\n" +
            "developer-mode: false\n" +
            "log-buffer-size: 10000\n" +
            "log-to-file: true\n" +
            $"log-directory: \"{logDir}\"\n" +
            "# Output window: number of command blocks kept in history (1–1000).\n" +
            "output-history-size: 20\n" +
            "# Output window: open it for every command's output, not only for errors and the commands that ask for it.\n" +
            "always-open-output: false\n";

        File.WriteAllText(configPath, defaultContent);
    }
}
