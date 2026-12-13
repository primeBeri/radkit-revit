using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Names the WPF classes from a module's assemblies that WPF keeps for the rest of the process (TASK-312).
/// </summary>
/// <remarks>
/// WPF registers every <c>DependencyObject</c> class it uses in <c>DependencyObjectType</c>'s static map and never
/// removes it; its event and property caches key on the same types. A module that defines its own window class (or any
/// WPF class) and shows it therefore can't unload until Revit restarts. Nothing can be released here, unlike the
/// assembly caches <see cref="WpfAssemblyCacheScrubber"/> clears: this only reads the map, so an unload that timed out
/// can say why. Reflection only, so the loader stays headless-safe (loader.md); a WPF update that moves the field is
/// logged as the scrubber's are, and the check then finds nothing.
/// </remarks>
internal static class WpfTypeCachePins
{
    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;
    private const string Consequence = "an unload that times out will not name the WPF classes holding it (TASK-312)";

    /// <summary>The full names of the classes WPF holds from <paramref name="assemblies"/>, sorted; empty when none.</summary>
    public static IReadOnlyList<string> FindModuleTypes(IReadOnlyCollection<Assembly> assemblies)
    {
        if (assemblies.Count == 0)
            return [];
        try
        {
            var registry = WpfAssemblyCacheScrubber.FindLoaded("WindowsBase")?.GetType("System.Windows.DependencyObjectType");
            if (registry is null)
                return [];
            if (WpfAssemblyCacheScrubber.Field(registry, "DTypeFromCLRType", StaticNonPublic, Consequence)?.GetValue(null)
                is not IDictionary map)
                return [];
            var sync = WpfAssemblyCacheScrubber.Field(registry, "_lock", StaticNonPublic, Consequence)?.GetValue(null) ?? map;

            var targets = new HashSet<Assembly>(assemblies);
            lock (sync)
            {
                return map.Keys.OfType<Type>()
                    .Where(type => targets.Contains(type.Assembly))
                    .Select(type => type.FullName ?? type.Name)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToList();
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "WpfTypeCachePins: could not read WPF's type registry");
            return [];
        }
    }
}
