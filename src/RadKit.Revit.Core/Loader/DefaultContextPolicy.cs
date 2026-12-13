using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Which assembly names a module's <see cref="ModuleLoadContext"/> sends to the Default ALC
/// (decision-024, which supersedes decision-014). Revit-free and pure, so it is tested headless.
/// <list type="bullet">
/// <item>The <see cref="ContractPrefixes"/> always go to Default: a module's copy would load into its
/// collectible ALC and break type identity with Core's (the SDK contract, Revit, WPF, WPF-UI).</item>
/// <item>Revit's .NET platform (<see cref="RuntimePlatform"/>) goes to Default whenever the runtime's copy is at
/// least as new as the copy the module ships: the Revit API and the shared libraries exchange its types
/// (<c>System.Drawing.Bitmap</c>, <c>ImmutableDictionary</c>). A shipped copy newer than the runtime (a module
/// on <c>Microsoft.Extensions.*</c> 11 under .NET 10) serves every reference to that name instead, because the
/// runtime's binder would refuse the newer ones. Keyed on the shipped copy, never on each reference, so one
/// module never holds two copies of a name.</item>
/// <item>Any other name the module ships loads from the module's folder, even when Default holds it:
/// deciding per name by what Default holds could split a package family across the two contexts.</item>
/// <item>A name the module does not ship goes to Default.</item>
/// </list>
/// </summary>
internal static class DefaultContextPolicy
{
    /// <summary>
    /// Names (prefix match, case-insensitive) that always resolve from the Default ALC. Mirrored by
    /// <c>_RadKitSharedAssemblyPrefixes</c> in <c>RadKit.Revit.SDK.targets</c>, which keeps them out of
    /// every module folder and zip; <c>DefaultContextPolicyTests</c> fails if the two lists drift.
    /// </summary>
    internal static readonly string[] ContractPrefixes =
    [
        "RadKit.Revit.SDK",
        "RevitAPI", "RevitAPIUI", "AdWindows",
        "AdskRcManaged", // Autodesk ReCap: RevitAPI's public API exposes its types (ContractSurfaceTests)
        "Nice3point.Revit",
        "Wpf.Ui",       // WPF-UI — shared with modules; see .claude/rules/wpf.md split-scope pattern
        "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml",
        "netstandard", "mscorlib"
    ];

    private static readonly string[] FrameworkPrefixes = ["System.", "Microsoft."];

    internal static bool IsContract(string? name) => StartsWithAny(name, ContractPrefixes);

    internal static bool IsFramework(string? name) => StartsWithAny(name, FrameworkPrefixes);

    /// <summary>
    /// True when the module ALC should return null (delegate to Default) for <paramref name="requested"/>.
    /// </summary>
    /// <param name="requested">The reference being resolved.</param>
    /// <param name="hasPrivateCopy">Whether the module's own folder holds the assembly.</param>
    /// <param name="shippedVersion">The version of the module's own copy, when it has one and the name is platform.</param>
    /// <param name="platformVersion">
    /// The version Revit's .NET platform has of a simple name, or null when the name is not platform.
    /// Production: <see cref="RuntimePlatform.VersionOf"/>.
    /// </param>
    internal static bool ShouldDelegate(
        AssemblyName requested, bool hasPrivateCopy, Version? shippedVersion, Func<string, Version?> platformVersion)
    {
        var name = requested.Name;
        if (name is null || IsContract(name) || !hasPrivateCopy)
            return true;

        var platform = platformVersion(name);
        return platform is not null && (shippedVersion is null || platform >= shippedVersion);
    }

    private static bool StartsWithAny(string? name, string[] prefixes)
    {
        if (name is null)
            return false;
        foreach (var prefix in prefixes)
        {
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

/// <summary>
/// Revit's .NET platform: the assemblies of the base and Windows desktop shared frameworks, which are what a
/// <c>net*-windows</c> WPF project targets. Read from the trusted-platform-assemblies (TPA) list by folder
/// (<c>dotnet\shared\{framework}\{version}\</c>), so it is fixed for the process and does not depend on what
/// has loaded. Other shared frameworks on Revit's list (ASP.NET Core, carrying most
/// <c>Microsoft.Extensions.*</c>) are not platform: modules ship those packages themselves.
/// </summary>
internal static class RuntimePlatform
{
    private static readonly string[] Frameworks = ["Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App"];

    private static readonly Lazy<Dictionary<string, string>> Paths = new(ReadProcess);

    private static readonly ConcurrentDictionary<string, Version?> Versions = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the platform provides the assembly with this simple name.</summary>
    internal static bool Provides(string? simpleName) => simpleName is not null && Paths.Value.ContainsKey(simpleName);

    /// <summary>The platform's version of a simple name, or null when the name is not platform.</summary>
    internal static Version? VersionOf(string simpleName) =>
        Paths.Value.TryGetValue(simpleName, out var path) ? Versions.GetOrAdd(simpleName, _ => ReadVersion(path)) : null;

    /// <summary>The simple names on a TPA list whose file sits in a platform shared framework, with their paths.</summary>
    internal static Dictionary<string, string> FromTpa(string? tpaList)
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (tpaList is null)
            return paths;

        foreach (var path in tpaList.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var frameworkDir = Path.GetDirectoryName(Path.GetDirectoryName(path)); // ...\shared\{framework}
            if (frameworkDir is null
                || !string.Equals(Path.GetFileName(Path.GetDirectoryName(frameworkDir)), "shared", StringComparison.OrdinalIgnoreCase))
                continue;

            var framework = Path.GetFileName(frameworkDir);
            foreach (var platform in Frameworks)
            {
                if (string.Equals(framework, platform, StringComparison.OrdinalIgnoreCase))
                    paths.TryAdd(Path.GetFileNameWithoutExtension(path), path);
            }
        }
        return paths;
    }

    private static Dictionary<string, string> ReadProcess()
    {
        var paths = FromTpa(AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string);
        // A host whose runtime is not under dotnet\shared would make every name non-platform, and a module's
        // own System.Drawing.Common would then bind a Bitmap the Revit API does not use: say so once.
        if (!paths.ContainsKey("System.Private.CoreLib"))
            Log.Warning("Revit's .NET platform could not be read from the trusted-platform list ({Count} entries found); modules' copies of framework assemblies will load privately", paths.Count);
        return paths;
    }

    private static Version? ReadVersion(string path)
    {
        try
        {
            return AssemblyName.GetAssemblyName(path).Version;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException)
        {
            return null; // an unreadable entry cannot be relied on: treat the name as not platform
        }
    }
}
