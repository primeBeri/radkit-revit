using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Names the types from a module's assemblies that .NET's <see cref="TypeDescriptor"/> keeps for the rest of the process
/// (TASK-335).
/// </summary>
/// <remarks>
/// A WPF binding to an object without INotifyPropertyChanged, through a property of a module enum, or to a module object
/// shown as content or as an item without DisplayMemberPath, describes the type through <see cref="TypeDescriptor"/>.
/// Its <c>ReflectTypeDescriptionProvider</c> caches each type's properties, events and attributes in static, strong
/// tables, and <c>TypeDescriptor</c>'s provider table keeps every type it looked up; nothing removes them (TASK-327's heap
/// dumps), so the module can't unload until Revit restarts. This only reads those tables, so an unload that times out can
/// say which type. Reflection only, as <see cref="WpfTypeCachePins"/>: a .NET update that moves a field is logged as the
/// scrubber's are, and the check then finds less.
/// </remarks>
internal static class TypeDescriptorPins
{
    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;
    private const string Consequence = "an unload that times out will not name the types .NET's TypeDescriptor holds (TASK-335)";

    /// <summary><c>ReflectTypeDescriptionProvider</c>'s static caches, keyed by a type or a member of one.</summary>
    private static readonly string[] ReflectionCaches = ["s_propertyCache", "s_eventCache", "s_attributeCache", "s_extendedPropertyCache"];

    /// <summary>The full names of the types TypeDescriptor holds from <paramref name="assemblies"/>, sorted; empty when none.</summary>
    public static IReadOnlyList<string> FindModuleTypes(IReadOnlyCollection<Assembly> assemblies)
    {
        if (assemblies.Count == 0)
            return [];
        var targets = new HashSet<Assembly>(assemblies);
        var found = new SortedSet<string>(StringComparer.Ordinal);
        try
        {
            if (typeof(TypeDescriptor).Assembly.GetType("System.ComponentModel.ReflectTypeDescriptionProvider") is { } provider)
                foreach (var name in ReflectionCaches)
                    Collect(WpfAssemblyCacheScrubber.Field(provider, name, StaticNonPublic, Consequence)?.GetValue(null), targets, found);
            Collect(WpfAssemblyCacheScrubber.Field(typeof(TypeDescriptor), "s_providerTypeTable", StaticNonPublic, Consequence)?.GetValue(null),
                targets, found);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "TypeDescriptorPins: could not read TypeDescriptor's caches");
        }
        return [.. found];
    }

    /// <summary>Adds the module types that <paramref name="cache"/>'s keys name. A cache not created yet is null.</summary>
    private static void Collect(object? cache, HashSet<Assembly> targets, SortedSet<string> found)
    {
        if (cache is not IDictionary dictionary)
            return;
        foreach (var key in KeysOf(dictionary))
        {
            var type = key switch
            {
                Type t => t,
                MemberInfo member => member.DeclaringType,
                _ => null,
            };
            if (type is not null)
                foreach (var moduleType in ModuleTypesIn(type, targets))
                    found.Add(moduleType.FullName ?? moduleType.Name);
        }
    }

    /// <summary>
    /// A copy of <paramref name="dictionary"/>'s keys. Another thread may add a description meanwhile (a Hashtable throws
    /// when it changes under a copy), so it is tried a few times; a diagnosis needs no lock on .NET's own tables.
    /// </summary>
    private static object[] KeysOf(IDictionary dictionary)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return dictionary.Keys.Cast<object>().ToArray();
            }
            catch (Exception ex) when (attempt < 2 && ex is InvalidOperationException or ArgumentException)
            {
            }
        }
    }

    /// <summary>The module types <paramref name="type"/> is or is built from (an array element, a generic argument).</summary>
    private static IEnumerable<Type> ModuleTypesIn(Type type, HashSet<Assembly> targets)
    {
        if (type.HasElementType)
            return ModuleTypesIn(type.GetElementType()!, targets);
        if (targets.Contains(type.Assembly))
            return [type];
        return type.IsGenericType && !type.IsGenericTypeDefinition
            ? type.GetGenericArguments().SelectMany(argument => ModuleTypesIn(argument, targets))
            : [];
    }
}
