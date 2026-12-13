using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace RadKit.Revit.Bootstrap;

/// <summary>
/// The Bootstrap's hand-off to Core (TASK-165, frozen for 1.x): loads <c>RadKit.Revit.Core.dll</c> into the
/// load context that holds the Bootstrap, resolves Core's own dependencies from the install directory into
/// that same context, and creates <see cref="EntryTypeName"/> through an activation factory.
/// <para>
/// The context is the Bootstrap's, not Default: today both are Default (2025-2027 load add-ins there), but
/// under Revit's native add-in isolation (TASK-218) the Bootstrap is loaded into an add-in context, and Core
/// and its dependencies must follow it. <c>Assembly.LoadFrom</c> always used Default, and its directory
/// probing went with it. The sibling resolver replaces that probing: in Default, which every add-in shares,
/// it serves only a request from an assembly that sits in the install directory (as LoadFrom's did), so
/// another add-in never receives RAD·kit's copies; in a context of RAD·kit's own, it serves any name found
/// in the install directory, through that context's <c>Resolving</c> event (the AppDomain event cannot
/// return an assembly from a collectible context). "Its own": Revit 2027 gives an isolated add-in a
/// context of its own, named after it (<c>RADKIT</c>; measured on 2027.3 in TASK-109's spike,
/// <c>docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md</c>).
/// </para>
/// <para>Revit-free (headless-tested in <c>CoreHandOffTests</c>); the caller casts the instance.</para>
/// </summary>
internal sealed class CoreHandOff : IDisposable
{
    /// <summary>The type every 1.x Bootstrap creates; <c>BootstrapContractTests</c> pin it against Core.</summary>
    public const string EntryTypeName = "RadKit.Revit.Core.App";

    private readonly string _installDir;
    private AssemblyLoadContext? _registeredOn;

    public CoreHandOff(string installDir)
        => _installDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installDir));

    /// <summary>
    /// Loads <paramref name="coreFileName"/> from the install directory and returns
    /// <paramref name="factory"/>'s instance of <paramref name="entryTypeName"/>. The sibling resolver stays
    /// registered for the life of the process (Core loads dependencies late, e.g. at the first Output window).
    /// </summary>
    public object Activate(
        Func<Type, object> factory,
        string coreFileName = CoreStagingLayout.CoreAssemblyFileName,
        string entryTypeName = EntryTypeName)
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(CoreHandOff).Assembly) ?? AssemblyLoadContext.Default;
        if (_registeredOn is null)
        {
            // Default is shared with every other add-in: serve only RAD·kit's own requests, as LoadFrom did.
            // A non-Default context holding the Bootstrap is RAD·kit's own add-in context: all of it is ours.
            if (context == AssemblyLoadContext.Default)
                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            else
                context.Resolving += ResolveInOwnContext;
            _registeredOn = context;
        }

        var core = context.LoadFromAssemblyPath(Path.Combine(_installDir, coreFileName));
        var entryType = core.GetType(entryTypeName, throwOnError: false)
            ?? throw new InvalidOperationException($"{entryTypeName} not found in {coreFileName}.");
        return factory(entryType);
    }

    /// <summary>
    /// Serves <c>{installDir}\{name}.dll</c> into Default, only when the requesting assembly is itself in Default
    /// and sits in the install directory. Everything else returns null, leaving the lookup to the next handler,
    /// as <c>Assembly.LoadFrom</c>'s resolver did (it too refused a requester outside Default: this event may not
    /// return an assembly into a collectible context).
    /// </summary>
    internal Assembly? Resolve(object? sender, ResolveEventArgs args)
    {
        var requester = args.RequestingAssembly;
        if (requester is null || requester.IsDynamic || !IsInInstallDir(requester.Location))
            return null;
        if (AssemblyLoadContext.GetLoadContext(requester) != AssemblyLoadContext.Default)
            return null;

        var name = new AssemblyName(args.Name).Name;
        if (string.IsNullOrEmpty(name))
            return null;
        var candidate = Path.Combine(_installDir, name + ".dll");
        return File.Exists(candidate) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate) : null;
    }

    /// <summary>True when <paramref name="location"/> is a file directly in the install directory: exact directory
    /// equality, so a neighbour add-in's subfolder (<c>Addins\{year}\RvtMcp</c>) or a prefix-named folder is not.</summary>
    internal bool IsInInstallDir(string? location)
        => !string.IsNullOrEmpty(location) &&
           string.Equals(Path.GetDirectoryName(location), _installDir, StringComparison.OrdinalIgnoreCase);

    /// <summary>The resolver for RAD·kit's own context: <c>{installDir}\{name}.dll</c> when it exists.</summary>
    private Assembly? ResolveInOwnContext(AssemblyLoadContext context, AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name))
            return null;
        var candidate = Path.Combine(_installDir, name.Name + ".dll");
        return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
    }

    /// <summary>Unregisters the sibling resolver. Production never calls it; tests do.</summary>
    public void Dispose()
    {
        if (_registeredOn is null)
            return;
        if (_registeredOn == AssemblyLoadContext.Default)
            AppDomain.CurrentDomain.AssemblyResolve -= Resolve;
        else
            _registeredOn.Resolving -= ResolveInOwnContext;
        _registeredOn = null;
    }
}
