using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// TASK-189: a module's <c>version:</c> is display text and the update check's comparison key. One that is not a semantic
/// version loads (it gates nothing), but the update check cannot compare it and skips the module, so its updates never
/// arrive. The load warns, naming the module, so the author learns why.
/// </summary>
internal static class ModuleVersionCheck
{
    /// <summary>
    /// The warning for <paramref name="version"/>, or null when it is a semantic version. Reads it as the update check
    /// does (<see cref="SemVersion.TryParse"/>, so <c>1.0</c> passes as <c>1.0.0</c>).
    /// </summary>
    internal static string? Warning(string? version)
    {
        if (SemVersion.TryParse(version, out _))
            return null;

        var shown = string.IsNullOrWhiteSpace(version) ? "is missing, so it" : $"\"{version}\" is not a semantic version and";
        return $"version {shown} cannot be compared: the module loads, but update checks skip it. " +
               "Use a semantic version such as 1.2.0.";
    }
}
