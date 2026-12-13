using System;
using System.IO;
using System.Reflection;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Seam over the assembly-load-and-instantiate step of module loading.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ModuleLoader"/> resolves the module assembly, loads it into a fresh collectible
/// <see cref="ModuleLoadContext"/>, finds the <c>entry-type</c>, and instantiates it as an
/// <see cref="IRadKitModule"/>. The default <see cref="ReflectionModuleActivator"/> performs exactly
/// those steps via reflection. Tests substitute a fake to supply an in-memory
/// <see cref="IRadKitModule"/> (e.g. one whose <see cref="IRadKitModule.OnLoad"/> throws) with no
/// compiled module DLL — see <c>.claude/rules/loader.md</c>.
/// </para>
/// <para>
/// The whole load-and-instantiate sits behind the seam, not just the final
/// <see cref="Activator.CreateInstance(System.Type)"/> call: the assembly load and
/// <see cref="Assembly.GetType(string)"/> happen first, so a seam at instantiation alone would still
/// require a real DLL on disk and defeat headless testing.
/// </para>
/// </remarks>
internal interface IModuleActivator
{
    /// <summary>
    /// Loads the module's assembly into a fresh collectible ALC and instantiates its entry type.
    /// </summary>
    /// <param name="record">
    /// The module record. <see cref="ModuleRecordState.ShadowCopyPath"/> and
    /// <see cref="ModuleRecordState.Manifest"/> are populated by the time this is called.
    /// </param>
    /// <returns>
    /// The load context (stored on the record for cross-ALC command registration) and the module instance.
    /// </returns>
    (ModuleLoadContext LoadContext, IRadKitModule Module) CreateModule(ModuleRecordState record);
}

/// <summary>
/// Production <see cref="IModuleActivator"/>: reproduces the original reflection-based
/// load-and-instantiate path exactly. Behaviour must remain identical to the inline code it replaced.
/// </summary>
internal sealed class ReflectionModuleActivator : IModuleActivator
{
    /// <inheritdoc/>
    public (ModuleLoadContext LoadContext, IRadKitModule Module) CreateModule(ModuleRecordState record)
    {
        // ModuleLoadContext resolver is rooted at the assembly file path (uses .deps.json alongside it).
        // Shared containment guard — same invariant as the dispatch-path load site (TASK-068, QC-06).
        var assemblyPath = PathContainment.ResolveContained(
            record.ShadowCopyPath, record.Manifest!.Assembly, "assembly");

        var loadContext = new ModuleLoadContext(assemblyPath);
        try
        {
            var assembly = loadContext.LoadFromAssemblyPath(assemblyPath);

            var entryType = assembly.GetType(record.Manifest.EntryType)
                ?? throw new InvalidOperationException(
                    $"Entry type '{record.Manifest.EntryType}' not found in assembly.");

            return (loadContext, (IRadKitModule)Activator.CreateInstance(entryType)!);
        }
        catch
        {
            // Nothing else holds the context: unload it now rather than leave it to its finalizer (TASK-267).
            loadContext.Unload();
            throw;
        }
    }
}
