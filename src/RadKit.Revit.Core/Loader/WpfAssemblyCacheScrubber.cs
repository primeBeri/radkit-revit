using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Removes a module's assemblies from WPF's process-wide assembly caches so its collectible
/// <see cref="System.Runtime.Loader.AssemblyLoadContext"/> can actually be collected (TASK-122).
/// </summary>
/// <remarks>
/// <para>
/// WPF records every loaded assembly and, the first time any XAML namespace lookup happens after it
/// loads (Revit's own UI parses XAML constantly — the module need not use WPF at all), caches it with
/// a <b>strong</b> reference. WPF only uses weak references for <c>IsDynamic</c> assemblies, so a
/// collectible assembly loaded from disk is pinned for the life of the process. Found by heap-dump
/// <c>gcroot</c> in a live Revit 2026 session; the caches are:
/// <list type="bullet">
/// <item><c>XamlSchemaContext._xmlnsInfo</c> and <c>_unexaminedAssemblies</c> on WPF's shared schema
/// context (<c>XamlReader.GetWpfSchemaContext()</c>);</item>
/// <item>the static <c>SafeSecurityHelper._assemblies</c> dictionary compiled separately into
/// PresentationCore, WindowsBase and System.Xaml.</item>
/// </list>
/// </para>
/// <para>
/// It also clears the binding engine of the calling (UI) thread (TASK-327): <c>DataBindEngine</c> caches, per thread and
/// with strong references, a property accessor for each binding source type (<c>_accessorTable</c>) and a value converter
/// for each source/target type pair (<c>_valueConverterTable</c>), so a module window bound to a module view model kept
/// the module loaded until Revit restarted (TASK-325, found by heap dump). WPF ages those entries out only as new ones
/// are added, which in a quiet Revit session is never. Entries whose key names a module type, directly or as a generic
/// argument or array element, are removed; WPF recreates any it still needs. Only the calling thread's engine is
/// cleared, so a module window on a thread of its own is not covered. Whatever makes WPF describe a module type through
/// .NET's <c>TypeDescriptor</c> also pins it, in tables this does not clear (owner decision (b), TASK-327): a source
/// without <c>INotifyPropertyChanged</c>, a property of a module enum, a module object shown as content or as an item
/// without <c>DisplayMemberPath</c>, a DataGrid's generated columns. wpf.md forbids those.
/// </para>
/// <para>
/// These are private WPF fields, reached by reflection and by name only — no compile-time WPF
/// dependency, and WPF is never loaded here: if an assembly is not loaded, its cache cannot hold
/// anything. Every lookup is null-safe and the whole call never throws; a missing field (WPF
/// internals changed) is logged at Warning (TASK-152) and the unload proceeds — the loader's existing
/// "did not unload within timeout" warning then surfaces the regression.
/// <c>ModuleUnloadCollectionTests</c> pins the behaviour, including a canary that fails if a future
/// WPF stops pinning collectible assemblies (this class could then go).
/// </para>
/// </remarks>
internal static class WpfAssemblyCacheScrubber
{
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;
    private const string BindingConsequence = "A module window bound to a module view model may keep the module loaded (TASK-327)";

    private static readonly (string Assembly, string Type)[] SafeSecurityHelpers =
    [
        ("PresentationCore", "MS.Internal.PresentationCore.SafeSecurityHelper"),
        ("WindowsBase", "MS.Internal.WindowsBase.SafeSecurityHelper"),
        ("System.Xaml", "System.Xaml.SafeSecurityHelper"),
    ];

    /// <summary>
    /// Removes every cache entry that references one of <paramref name="assemblies"/>. Call it
    /// immediately before <c>AssemblyLoadContext.Unload()</c>. Returns the number of entries removed.
    /// </summary>
    public static int Release(IReadOnlyCollection<Assembly> assemblies)
    {
        if (assemblies.Count == 0)
            return 0;

        var targets = new HashSet<Assembly>(assemblies);
        // Each part on its own: one failing must not stop the others clearing what they hold.
        var removed = Attempt("XAML schema context", () => ReleaseFromSchemaContext(targets));
        foreach (var (assemblyName, typeName) in SafeSecurityHelpers)
            removed += Attempt(typeName, () => ReleaseFromSafeSecurityHelper(assemblyName, typeName, targets));
        removed += Attempt("binding engine", () => ReleaseFromBindingEngine(targets));
        return removed;
    }

    private static int Attempt(string cache, Func<int> release)
    {
        try
        {
            return release();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "WpfAssemblyCacheScrubber: releasing WPF's {Cache} failed; the module may stay loaded until Revit restarts", cache);
            return 0;
        }
    }

    private static int ReleaseFromSchemaContext(HashSet<Assembly> targets)
    {
        var presentationFramework = FindLoaded("PresentationFramework");
        var xamlReader = presentationFramework?.GetType("System.Windows.Markup.XamlReader");
        var context = xamlReader?.GetMethod("GetWpfSchemaContext", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        if (context is null)
            return 0;

        var schemaContextType = FindLoaded("System.Xaml")?.GetType("System.Xaml.XamlSchemaContext");
        if (schemaContextType is null)
            return 0;

        var removed = 0;

        // ConcurrentDictionary<Assembly, XmlNsInfo> — IDictionary.Remove maps to TryRemove (thread-safe).
        if (Field(schemaContextType, "_xmlnsInfo", InstanceNonPublic)?.GetValue(context) is IDictionary xmlnsInfo)
            removed += RemoveKeys(xmlnsInfo, targets, sync: null);

        if (Field(schemaContextType, "_unexaminedAssemblies", InstanceNonPublic)?.GetValue(context) is IList unexamined)
        {
            var sync = Field(schemaContextType, "_syncAccessingUnexaminedAssemblies", InstanceNonPublic)?.GetValue(context) ?? unexamined;
            lock (sync)
            {
                foreach (var assembly in unexamined.OfType<Assembly>().Where(targets.Contains).ToList())
                {
                    unexamined.Remove(assembly);
                    removed++;
                }
            }
        }

        return removed;
    }

    private static int ReleaseFromSafeSecurityHelper(string assemblyName, string typeName, HashSet<Assembly> targets)
    {
        var helper = FindLoaded(assemblyName)?.GetType(typeName);
        if (helper is null)
            return 0;

        if (Field(helper, "_assemblies", StaticNonPublic)?.GetValue(null) is not IDictionary assemblies)
            return 0;

        var sync = Field(helper, "syncObject", StaticNonPublic)?.GetValue(null) ?? assemblies;
        return RemoveKeys(assemblies, targets, sync);
    }

    /// <summary>
    /// Removes the binding-engine cache entries keyed on a module type. The engine is per thread (a thread-static), so
    /// this clears the calling thread's, which for a module unload is Revit's UI thread, the one module windows run on.
    /// The engine is only read, never created: a thread that never bound has nothing cached.
    /// </summary>
    private static int ReleaseFromBindingEngine(HashSet<Assembly> targets)
    {
        var engineType = FindLoaded("PresentationFramework")?.GetType("MS.Internal.Data.DataBindEngine");
        if (engineType is null)
            return 0;
        var engine = Field(engineType, "_currentEngine", StaticNonPublic, BindingConsequence)?.GetValue(null);
        if (engine is null)
            return 0;

        var removed = 0;
        var accessorTable = Field(engineType, "_accessorTable", InstanceNonPublic, BindingConsequence)?.GetValue(engine);
        if (accessorTable is not null
            && Field(accessorTable.GetType(), "_table", InstanceNonPublic, BindingConsequence)?.GetValue(accessorTable) is IDictionary accessors)
            removed += RemoveKeysNamingTypes(accessors, targets);
        if (Field(engineType, "_valueConverterTable", InstanceNonPublic, BindingConsequence)?.GetValue(engine) is IDictionary converters)
            removed += RemoveKeysNamingTypes(converters, targets);
        return removed;
    }

    /// <summary>Removes each entry whose key (a WPF struct) has a <see cref="Type"/> field naming a module type.</summary>
    private static int RemoveKeysNamingTypes(IDictionary dictionary, HashSet<Assembly> targets)
    {
        var keys = dictionary.Keys.Cast<object>().Where(key => KeyNamesAny(key, targets)).ToList();
        foreach (var key in keys)
            dictionary.Remove(key);
        return keys.Count;
    }

    /// <summary>True if any <see cref="Type"/> field of <paramref name="key"/> (a WPF struct) names a module type.</summary>
    private static bool KeyNamesAny(object key, HashSet<Assembly> targets)
        => key.GetType().GetFields(InstanceNonPublic | BindingFlags.Public)
            .Any(f => f.FieldType == typeof(Type) && f.GetValue(key) is Type type && NamesAny(type, targets));

    /// <summary>True if <paramref name="type"/> is defined in one of <paramref name="targets"/>, or is built from such a
    /// type (a generic argument, an array or pointer element): either way its runtime type keeps that assembly loaded.</summary>
    internal static bool NamesAny(Type type, HashSet<Assembly> targets)
    {
        if (type.HasElementType)
            return NamesAny(type.GetElementType()!, targets);
        if (targets.Contains(type.Assembly))
            return true;
        return type.IsGenericType && !type.IsGenericTypeDefinition
            && type.GetGenericArguments().Any(argument => NamesAny(argument, targets));
    }

    private static int RemoveKeys(IDictionary dictionary, HashSet<Assembly> targets, object? sync)
    {
        lock (sync ?? new object())
        {
            var keys = dictionary.Keys.OfType<Assembly>().Where(targets.Contains).ToList();
            foreach (var key in keys)
                dictionary.Remove(key);
            return keys.Count;
        }
    }

    internal static FieldInfo? Field(Type type, string name, BindingFlags flags,
        string consequence = "Module unloads may stop collecting (TASK-152)")
    {
        var field = type.GetField(name, flags);
        if (field is null)
            Log.Warning("WPF reflection: {Type}.{Field} not found — WPF internals changed? {Consequence}", type.FullName, name, consequence);
        return field;
    }

    internal static Assembly? FindLoaded(string simpleName)
        => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == simpleName);
}
