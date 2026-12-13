using System;
using System.Reflection;
using System.Runtime.Loader;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Collectible AssemblyLoadContext that isolates a single module's assemblies.
/// <see cref="DefaultContextPolicy"/> decides which names go to the Default ALC: the shared contracts
/// (SDK, Revit API, WPF, WPF-UI) always and Revit's .NET platform whenever the runtime has the referenced
/// version, preserving type identity across the ALC boundary, and any name the module does not ship.
/// Everything else the module ships loads from its own folder (decision-024).
/// </summary>
internal class ModuleLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;

    /// <summary>
    /// Initialises a new collectible ModuleLoadContext for the module assembly at the given path.
    /// </summary>
    /// <param name="assemblyPath">
    /// Full path to the module assembly in its shadow copy. AssemblyDependencyResolver resolves the
    /// module's dependencies from its <c>.deps.json</c> beside it, or by probing that folder when there
    /// is none.
    /// </param>
    public ModuleLoadContext(string assemblyPath)
        : base(isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(assemblyPath);
    }

    /// <inheritdoc />
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (DefaultContextPolicy.IsContract(assemblyName.Name))
            return null; // null = delegate to Default ALC

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        // decision-024: a platform name is decided by the copy the module ships, so every reference to it lands
        // on the same copy (the runtime's, or the module's when it is newer).
        var shippedVersion = path is not null && RuntimePlatform.Provides(assemblyName.Name)
            ? AssemblyName.GetAssemblyName(path).Version
            : null;
        if (DefaultContextPolicy.ShouldDelegate(assemblyName, hasPrivateCopy: path is not null, shippedVersion, RuntimePlatform.VersionOf))
        {
            // Only Revit's .NET platform reaches here with a private copy (decision-024): say which copy won.
            if (path is not null)
                Log.Debug("Module ships its own {Assembly} {Version}; Revit's .NET runtime has it, so the module uses the runtime's copy",
                    assemblyName.Name, shippedVersion);
            return null;
        }

        // decision-024: a shipped platform copy newer than Revit's runtime must load privately (the runtime's binder
        // would refuse its references), but platform types the module exchanges with the Revit API or Core will not match.
        if (shippedVersion is not null)
            Log.Warning("Module ships {Assembly} {Version}, newer than Revit's .NET runtime ({RuntimeVersion}): it loads its own copy, " +
                "so types from it passed to or from the Revit API or Core (e.g. System.Drawing.Bitmap) will not match",
                assemblyName.Name, shippedVersion, RuntimePlatform.VersionOf(assemblyName.Name!));
        else if (DefaultContextPolicy.IsFramework(assemblyName.Name))
            Log.Debug("Module ALC loads its own {Assembly} {Version}", assemblyName.Name, assemblyName.Version);
        return LoadFromAssemblyPath(path!);
    }

    /// <summary>
    /// A native library a module's <c>[DllImport]</c> names resolves to the copy the module ships under
    /// <c>runtimes/{rid}/native</c>, as its <c>.deps.json</c> lists it (TASK-221); a name the module does not ship
    /// returns <see cref="IntPtr.Zero"/>, which hands it to the runtime's default probing. A native library never
    /// unloads: it stays loaded, and its file in this shadow copy locked, until Revit exits; it does not pin the ALC.
    /// </summary>
    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        if (path is null)
            return IntPtr.Zero;

        Log.Debug("Module ALC loads native {Library} from {Path}", unmanagedDllName, path);
        return LoadUnmanagedDllFromPath(path);
    }
}
