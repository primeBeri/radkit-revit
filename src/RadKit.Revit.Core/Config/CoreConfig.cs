using System;
using System.Collections.Generic;
using System.Linq;
using Huml.Net.Serialization;

namespace RadKit.Revit.Core.Config;

/// <summary>
/// Strongly-typed POCO for Core's config.huml.
/// Populated by ConfigLoader using Huml.Net with <c>HumlNamingPolicy.KebabCase</c>.
/// All path fields (ModulesDirectory, LogDirectory) have environment variables expanded
/// post-deserialization by ConfigLoader — values are always resolved paths when in use.
/// Schema doc: <c>docs/conventions/core-config.md</c>. A malformed or invalid file never fails
/// plugin load — see <see cref="ConfigLoader.Load(string, out IReadOnlyList{string})"/> (TASK-040).
/// </summary>
public class CoreConfig
{
    /// <summary>Absolute path (after env var expansion) to the modules directory scanned at startup.</summary>
    public string ModulesDirectory { get; set; } = string.Empty;

    /// <summary>
    /// When true (default), configured <see cref="Sources"/> are checked for module/core updates at
    /// startup — async, fail-silent, never blocking Revit. Governs only the automatic check;
    /// explicit user-invoked update actions ignore it.
    /// </summary>
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>
    /// Update sources (RV1-F). Invalid entries are soft-skipped with a warning — see
    /// <see cref="UpdateSourceConfig.Validate"/>.
    /// </summary>
    public List<UpdateSourceConfig> Sources { get; set; } = new();

    /// <summary>
    /// The machine's update policy (TASK-175), from <c>%PROGRAMDATA%\RadKit\Revit\config.huml</c> only: ignored in a
    /// user's file, so no user can loosen it. <see cref="UpdatePolicy.Allow"/> without a machine file.
    /// </summary>
    [HumlIgnore]
    public UpdatePolicy UpdatePolicy { get; set; } = UpdatePolicy.Allow;

    /// <summary>
    /// Whether Install from file… may install (TASK-295, decision-032), from the machine config only, like
    /// <see cref="UpdatePolicy"/>: its <c>install-from-file:</c>, or absent, whether <c>updates:</c> is <c>allow</c>.
    /// True without a machine file.
    /// </summary>
    [HumlIgnore]
    public bool InstallFromFileAllowed { get; set; } = true;

    /// <summary>When true, enables developer-mode features (future: file watcher, verbose logging).</summary>
    public bool DeveloperMode { get; set; } = false;

    /// <summary>Maximum number of log entries buffered in memory before flush. Default: 10000.</summary>
    public int LogBufferSize { get; set; } = 10000;

    /// <summary>
    /// Maximum number of command blocks retained in the Output window's history ring.
    /// Clamped to [1, 1000] by <c>OutputHistory</c>. Default: 20.
    /// </summary>
    public int OutputHistorySize { get; set; } = 20;

    /// <summary>
    /// When true, every command's output opens the Output window, whatever its module's <c>output</c> says: for users who
    /// keep the window open to the side (TASK-394). Default false: a command's success shows a toast unless its module
    /// asks for the window; an error opens the window either way.
    /// </summary>
    public bool AlwaysOpenOutput { get; set; }

    /// <summary>When true, writes structured log entries to a rolling file sink.</summary>
    public bool LogToFile { get; set; } = true;

    /// <summary>Absolute path (after env var expansion) to the directory for log files.</summary>
    public string LogDirectory { get; set; } = string.Empty;

    /// <summary>
    /// Raw (pre-expansion) default paths — the single source shared by
    /// <see cref="CreateDefault"/> and <c>ConfigLoader.WriteDefaults</c> so the generated file and
    /// the in-memory fallback can never drift. The <c>{year}</c> token resolves to the RUNNING
    /// Revit year at load time (MV-03, TASK-081) — one shared config.huml stays valid for every
    /// installed Revit version; never bake a year literal here.
    /// </summary>
    internal const string DefaultModulesDirectoryRaw = @"%APPDATA%\RadKit\Revit\{year}\Modules";

    /// <inheritdoc cref="DefaultModulesDirectoryRaw"/>
    internal const string DefaultLogDirectoryRaw = @"%APPDATA%\RadKit\Revit\Logs";

    /// <summary>
    /// The configuration the auto-generated first-run config.huml describes — used as the safe
    /// fallback when the on-disk file cannot be parsed (TASK-040). Paths are raw (env vars
    /// unexpanded); <c>ConfigLoader</c> expands them exactly as it does for deserialised values.
    /// </summary>
    internal static CoreConfig CreateDefault() => new()
    {
        ModulesDirectory = DefaultModulesDirectoryRaw,
        LogDirectory = DefaultLogDirectoryRaw,
    };

    /// <summary>
    /// Reports every problem with the current values at once (mirrors
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.Validate"/> — never first-error-fatal).
    /// Empty list = valid. Note <see cref="OutputHistorySize"/> is deliberately not range-checked
    /// here: <c>OutputHistory</c> clamps to [1, 1000] and owns that policy (single source of truth).
    /// </summary>
    public IReadOnlyList<string> Validate() => Normalize(applyFallbacks: false);

    /// <summary>
    /// Same checks as <see cref="Validate"/>, but each invalid field is also reset to its default
    /// so the rest of the load can proceed safely. Returns the problem messages (empty = nothing
    /// was wrong). Called by <c>ConfigLoader.Load</c>.
    /// </summary>
    internal IReadOnlyList<string> ApplyFallbacks() => Normalize(applyFallbacks: true);

    private List<string> Normalize(bool applyFallbacks)
    {
        var problems = new List<string>();
        var defaults = CreateDefault();

        // `key: null` in the file sets these to null (TASK-282), which nothing below or downstream expects: read it as an
        // absent key. ModulesDirectory needs no line here; its required check below gives it the default.
        Sources ??= [];
        LogDirectory ??= string.Empty;

        if (string.IsNullOrWhiteSpace(ModulesDirectory))
        {
            problems.Add($"'modules-directory' is required — using default \"{defaults.ModulesDirectory}\".");
            if (applyFallbacks) ModulesDirectory = defaults.ModulesDirectory;
        }

        if (LogBufferSize < 1)
        {
            problems.Add($"'log-buffer-size' must be at least 1 (got {LogBufferSize}) — using default {defaults.LogBufferSize}.");
            if (applyFallbacks) LogBufferSize = defaults.LogBufferSize;
        }

        if (LogToFile && string.IsNullOrWhiteSpace(LogDirectory))
        {
            problems.Add($"'log-directory' is required when 'log-to-file' is true — using default \"{defaults.LogDirectory}\".");
            if (applyFallbacks) LogDirectory = defaults.LogDirectory;
        }

        // Invalid source entries are soft-skipped (never fail config load) — one warning each.
        for (var i = Sources.Count - 1; i >= 0; i--)
        {
            var problem = Sources[i] is null ? "the entry deserialised to null" : Sources[i].Validate();
            if (problem is null)
                continue;
            problems.Add($"sources:: entry {i + 1} skipped — {problem}.");
            if (applyFallbacks) Sources.RemoveAt(i);
        }

        // TASK-177: downloads are still routed by display name (TASK-237 fixes that), so two usable sources sharing one
        // name can download from the wrong one. One warning names every shared name.
        var shared = Sources
            .Where(s => s is not null && s.Validate() is null)
            .GroupBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => $"'{g.Key}' ({g.Count()} entries)")
            .ToList();
        if (shared.Count > 0)
            problems.Add("sources:: more than one entry has the display name " + string.Join(", ", shared) +
                         ". Give each source a distinct 'name:'; until then an update may download from the wrong one.");

        return problems;
    }
}
