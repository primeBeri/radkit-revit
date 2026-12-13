using System.Collections.Generic;

namespace RadKit.Revit.Core.Config;

/// <summary>
/// What an administrator may set for every user of a computer (TASK-175, decision-007), in the read-only
/// <c>%PROGRAMDATA%\RadKit\Revit\config.huml</c>. Only these keys are read from it; any other key is skipped. RAD·kit
/// never writes the file. Frozen for 1.x with the user's schema (<c>docs/conventions/core-config.md</c>).
/// </summary>
public sealed class MachineConfig
{
    /// <summary>Sources added beneath each user's own. An invalid entry is skipped with a warning naming this file.</summary>
    public List<UpdateSourceConfig> Sources { get; set; } = new();

    /// <summary><c>allow</c> (absent), <c>notify</c> or <c>off</c>: see <see cref="UpdatePolicy"/>. Any other value turns
    /// updates off with a warning: a policy an administrator wrote is meant to restrict.</summary>
    public string? Updates { get; set; }

    /// <summary><c>allow</c> or <c>off</c>: whether Install from file… may install a zip the user chose (decision-032).
    /// Absent, it follows <see cref="Updates"/>: allowed under <c>allow</c>, blocked under <c>notify</c> and <c>off</c>.
    /// Any other value blocks it with a warning.</summary>
    public string? InstallFromFile { get; set; }
}

/// <summary>The machine's update policy (TASK-175): set only by the machine config, which a user's file cannot override.</summary>
public enum UpdatePolicy
{
    /// <summary>No policy: the user's own config decides (the start-up check per <c>check-for-updates</c>).</summary>
    Allow,

    /// <summary>Checks may run and list updates, but RAD·kit installs none: the administrator does.</summary>
    Notify,

    /// <summary>No start-up check, whatever the user's config says; Update Modules checks nothing.</summary>
    Off,
}
