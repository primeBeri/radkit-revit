using System;
using System.IO;
using System.Linq;

namespace RadKit.Revit.Core.Config;

/// <summary>
/// One entry of the <c>sources::</c> list in config.huml (RV1-F, TASK-083/091). Deliberately a
/// flat POCO — the two source types share one shape and are discriminated by <see cref="Type"/>
/// (no polymorphic HUML deserialisation). All properties are <c>{ get; set; }</c> strings for
/// Huml.Net compatibility; validation happens in <see cref="Validate"/>, and an invalid entry is
/// soft-skipped with a warning by <see cref="CoreConfig"/> — it never fails config load
/// (TASK-040 posture). Schema doc: <c>docs/decisions/2026-07-05-update-sources-model.md</c>.
/// </summary>
public class UpdateSourceConfig
{
    /// <summary>Discriminator: <see cref="GitHubRepoType"/> or <see cref="PathType"/>.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>GitHub repository as <c>owner/name</c> (github-repo sources only).</summary>
    public string Repo { get; set; } = string.Empty;

    /// <summary>
    /// Absolute local or UNC directory (path sources only). Env vars are expanded by ConfigLoader. Missing, or not
    /// fully qualified after expansion: the entry is skipped with a warning (TASK-177).
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Optional display/log label; defaults to <see cref="Repo"/> / <see cref="Location"/>.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The <c>type:</c> value for a GitHub releases source.</summary>
    public const string GitHubRepoType = "github-repo";

    /// <summary>The <c>type:</c> value for a local/UNC directory source.</summary>
    public const string PathType = "path";

    /// <summary>True when <see cref="Type"/> is <see cref="GitHubRepoType"/> (case-insensitive).</summary>
    internal bool IsGitHubRepo => string.Equals(Type, GitHubRepoType, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when <see cref="Type"/> is <see cref="PathType"/> (case-insensitive).</summary>
    internal bool IsPath => string.Equals(Type, PathType, StringComparison.OrdinalIgnoreCase);

    /// <summary>Label used in logs and update notifications.</summary>
    internal string DisplayName
        => !string.IsNullOrWhiteSpace(Name) ? Name
            : IsGitHubRepo ? Repo
            : IsPath ? Location
            : Type;

    /// <summary>Returns null when the entry is usable, otherwise a single problem message.</summary>
    internal string? Validate()
    {
        // A null literal in the file (repo: null) reaches here as null: never let it throw (TASK-175 review).
        Type ??= string.Empty;
        Repo ??= string.Empty;
        Location ??= string.Empty;

        if (string.IsNullOrWhiteSpace(Type))
            return "a sources:: entry is missing 'type' (expected \"github-repo\" or \"path\")";

        if (IsGitHubRepo)
        {
            var parts = Repo.Split('/');
            if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace) || Repo.Any(char.IsWhiteSpace))
                return $"github-repo source '{DisplayName}' needs 'repo' as \"owner/name\" (got \"{Repo}\")";
            return null;
        }

        if (IsPath)
        {
            if (string.IsNullOrWhiteSpace(Location))
                return $"path source '{DisplayName}' needs a non-empty 'location'";
            // TASK-177: a relative or drive-relative location would resolve against Revit's working directory.
            // Expanded here because validation runs before ConfigLoader expands the locations.
            var expanded = Environment.ExpandEnvironmentVariables(Location);
            if (!Path.IsPathFullyQualified(expanded))
                return $"path source '{DisplayName}' needs a fully qualified 'location', such as C:\\Store or " +
                       $"\\\\server\\share (got \"{expanded}\")";
            return null;
        }

        return $"sources:: entry has unknown type \"{Type}\" (expected \"github-repo\" or \"path\")";
    }
}
