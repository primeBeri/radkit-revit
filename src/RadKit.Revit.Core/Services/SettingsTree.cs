using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// Maps a module's settings object to and from the shapes Huml.Net reads and writes without knowing the module's
/// types: <c>Dictionary&lt;string, object?&gt;</c>, <c>List&lt;object?&gt;</c> and scalars (TASK-086).
/// </summary>
/// <remarks>
/// <para><b>Why not hand the object to Huml.Net.</b> This mapping gives what the settings contract promises: a value
/// that can't be read costs only its own key, keys match by letters alone, and a save keeps the keys the class lacks.
/// It began because Huml.Net's static <see cref="Type"/>-keyed caches rooted a module's collectible
/// AssemblyLoadContext; 0.2.0-rc.2 holds such types weakly (huml-dotnet #58), but the contract keeps it. Every call
/// here reflects afresh and keeps nothing, so the only state is the runtime's own, collected with the module's types.
/// Do not add a cache. <c>ModuleUnloadCollectionTests</c> proves a module that used its settings still collects.</para>
/// <para>Keys are written in kebab-case and matched on load by their letters and digits alone, so
/// <c>last-folder</c>, <c>LastFolder</c> and <c>last_folder</c> all set <c>LastFolder</c>.</para>
/// </remarks>
internal static class SettingsTree
{
    private const int MaxDepth = 32;

    /// <summary>Called on load for a value that cannot be read as its property's type: key path, type, error.</summary>
    public delegate void UnreadableValue(string key, Type type, Exception error);

    // ------------------------------------------------------------------ to the tree (save)

    /// <summary>The tree for <paramref name="settings"/>. Throws <see cref="NotSupportedException"/> naming the
    /// first property of an unsupported type, before anything is written.</summary>
    public static Dictionary<string, object?> ToTree(object settings)
    {
        var type = settings.GetType();
        Validate(type, type.Name, new HashSet<Type>());
        return ObjectToTree(settings, type, type.Name, depth: 0);
    }

    private static Dictionary<string, object?> ObjectToTree(object value, Type type, string path, int depth)
    {
        if (depth > MaxDepth)
            throw new NotSupportedException($"Settings nest deeper than {MaxDepth} levels at '{path}': is there a cycle?");

        var map = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in SettableProperties(type))
        {
            var propertyPath = path + "." + property.Name;
            object? current;
            try
            {
                current = property.GetValue(value);
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                ExceptionDispatchInfo.Throw(ex.InnerException);
                throw; // unreachable
            }
            // A null is written as null, so it loads as null rather than as the property's default.
            map[ToKebabCase(property.Name)] = ToNode(current, property.PropertyType, propertyPath, depth + 1);
        }
        return map;
    }

    private static object? ToNode(object? value, Type type, string path, int depth) => value switch
    {
        null => null,
        string or bool => value,
        Enum e => e.ToString(),
        Guid g => g.ToString("D"),
        DateTimeOffset d => d.ToString("O", CultureInfo.InvariantCulture),
        TimeSpan t => t.ToString("c", CultureInfo.InvariantCulture),
        // Written as text: nan and inf, an integer beyond long, and every decimal (exact, at full precision). Huml.Net
        // 0.2.0-rc.1 could not read the first two into an untyped value, and one made the whole file unreadable
        // (huml-dotnet #54, #55; fixed in rc.2, which reads both forms). Text keeps such files loadable by an rc.1 Core.
        float f => float.IsFinite(f)
            ? double.Parse(f.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) // 0.1f is 0.1
            : f.ToString(CultureInfo.InvariantCulture),
        double d => double.IsFinite(d) ? d : d.ToString(CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        sbyte or byte or short or ushort or int or uint or long => Convert.ToInt64(value, CultureInfo.InvariantCulture),
        ulong u => u <= long.MaxValue ? (long)u : u.ToString(CultureInfo.InvariantCulture),
        _ => ComplexToNode(value, Nullable.GetUnderlyingType(type) ?? type, path, depth),
    };

    /// <summary>A dictionary, list or array, or a settings class, as a map or list.</summary>
    private static object ComplexToNode(object value, Type target, string path, int depth)
    {
        if (DictionaryValueType(target) is { } valueType)
        {
            if (value is not IDictionary entries)
                throw new NotSupportedException(
                    $"Settings property '{path}' holds a {value.GetType().Name}, which is not an IDictionary: use a Dictionary<string, …>.");
            var map = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in entries)
                map[(string)entry.Key] = ToNode(entry.Value, valueType, $"{path}[{entry.Key}]", depth + 1);
            return map;
        }

        if (ElementType(target) is { } elementType)
        {
            var list = new List<object?>();
            var i = 0;
            foreach (var item in (IEnumerable)value)
                list.Add(ToNode(item, elementType, $"{path}[{i++}]", depth + 1));
            return list;
        }

        var runtimeType = value.GetType();
        if (runtimeType != target)
            Validate(runtimeType, path, new HashSet<Type>()); // a derived class in a base-typed property
        return ObjectToTree(value, runtimeType, path, depth);
    }

    // ------------------------------------------------------------------ from the tree (load)

    /// <summary>
    /// A new <typeparamref name="T"/> with its defaults, overlaid with every value in <paramref name="map"/> that
    /// reads as its property's type. Other values keep their defaults and are reported to <paramref name="unreadable"/>;
    /// keys with no property are ignored.
    /// </summary>
    public static T ToObject<T>(Dictionary<string, object?> map, UnreadableValue unreadable) where T : class, new()
    {
        var settings = new T();
        Overlay(settings, typeof(T), map, keyPath: null, unreadable, depth: 0);
        return settings;
    }

    private static void Overlay(
        object target, Type type, Dictionary<string, object?> map, string? keyPath, UnreadableValue unreadable, int depth)
    {
        var byName = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
        foreach (var property in SettableProperties(type))
            byName.TryAdd(Normalise(property.Name), property);

        foreach (var (key, node) in map)
        {
            if (!byName.TryGetValue(Normalise(key), out var property))
                continue; // a retired or unknown key: ignored
            var path = keyPath is null ? key : keyPath + "." + key;
            try
            {
                property.SetValue(target, FromNode(node, property.PropertyType, path, unreadable, depth + 1));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // Includes the module's own setter or nested constructor throwing (TargetInvocationException):
                // GetSettings never fails the module, so the value keeps its default.
                unreadable(path, property.PropertyType, ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
            }
        }
    }

    private static object? FromNode(object? node, Type type, string path, UnreadableValue unreadable, int depth)
    {
        if (depth > MaxDepth)
            throw new NotSupportedException($"Settings nest deeper than {MaxDepth} levels at '{path}'.");

        if (node is null)
            return type.IsValueType && Nullable.GetUnderlyingType(type) is null
                ? throw new InvalidCastException("null is not a value of " + type.Name + ".")
                : null;
        var target = Nullable.GetUnderlyingType(type) ?? type;

        if (IsScalar(target))
            return ScalarFromNode(node, target);

        if (DictionaryValueType(target) is { } valueType)
        {
            if (node is not Dictionary<string, object?> map)
                throw Mismatch(node, target);
            var result = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), valueType))!;
            foreach (var (key, value) in map)
                result[key] = FromNode(value, valueType, $"{path}[{key}]", unreadable, depth + 1);
            return result;
        }

        if (ElementType(target) is { } elementType)
        {
            if (node is not List<object?> items)
                throw Mismatch(node, target);
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
            for (var i = 0; i < items.Count; i++)
                list.Add(FromNode(items[i], elementType, $"{path}[{i}]", unreadable, depth + 1));
            if (!target.IsArray)
                return list;
            var array = Array.CreateInstance(elementType, list.Count);
            list.CopyTo(array, 0);
            return array;
        }

        if (node is not Dictionary<string, object?> nested || !IsSettingsClass(target))
            throw Mismatch(node, target);
        var instance = Activator.CreateInstance(target)!;
        Overlay(instance, target, nested, path, unreadable, depth);
        return instance;
    }

    /// <summary>A node as one of the types <see cref="IsScalar"/> accepts.</summary>
    private static object ScalarFromNode(object node, Type target)
    {
        if (target == typeof(string))
            return node is string or bool or long or double or decimal
                ? Convert.ToString(node, CultureInfo.InvariantCulture)!
                : throw Mismatch(node, target);
        if (target == typeof(bool))
            return node is bool b ? b : throw Mismatch(node, target);
        if (target.IsEnum)
            // A name (or names, for flags), or the number an undefined value was saved as.
            return node is string name && name.Length > 0 && Enum.TryParse(target, name, ignoreCase: true, out var parsed)
                ? parsed
                : throw new FormatException($"'{node}' is not a name of {target.Name}.");
        if (target == typeof(Guid))
            return Guid.Parse(AsText(node, target));
        if (target == typeof(DateTimeOffset))
            return node is DateTimeOffset d
                ? d
                : DateTimeOffset.Parse(AsText(node, target), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (target == typeof(TimeSpan))
            return node is TimeSpan t ? t : TimeSpan.Parse(AsText(node, target), CultureInfo.InvariantCulture);
        return ToNumber(node, target);
    }

    private static object ToNumber(object node, Type target)
    {
        if (node is string text) // ToNode writes these as text: a ulong above long, a decimal, a NaN or an infinity
            return target switch
            {
                _ when target == typeof(ulong) => ulong.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture),
                _ when target == typeof(decimal) => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ when target == typeof(double) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ when target == typeof(float) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ => throw Mismatch(node, target),
            };
        if (node is not (long or ulong or double or decimal or int)) // a ulong above long since Huml.Net 0.2.0-rc.2 (#55)
            throw Mismatch(node, target);
        var integral = target != typeof(float) && target != typeof(double) && target != typeof(decimal);
        // An integer takes an integer literal only, as Huml.Net 0.2.0 and System.Text.Json do (TASK-384): 3.0 and 1e3 read as
        // doubles, so they are refused with 3.5. The parsed double would print 3.0 as "3", so the reason names the form.
        if (integral && (node is decimal || node is double d && double.IsFinite(d))) // nan and inf fail as overflow, below
            throw new FormatException("the number was written with a decimal point or exponent, which an integer cannot take");
        return Convert.ChangeType(node, target, CultureInfo.InvariantCulture);
    }

    // ------------------------------------------------------------------ types

    private static IEnumerable<PropertyInfo> SettableProperties(Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0 && p.GetMethod?.IsPublic == true && p.SetMethod?.IsPublic == true);

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> for the first unsupported type reachable from
    /// <paramref name="type"/>, or two properties that would share a key. Each class is checked once (<paramref name="seen"/>),
    /// so a class that refers to itself through several properties is not walked path by path.
    /// </summary>
    private static void Validate(Type type, string path, HashSet<Type> seen)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (IsScalar(type))
            return;
        if (DictionaryValueType(type) is { } valueType)
        {
            Validate(valueType, path + "[…]", seen);
            return;
        }
        if (ElementType(type) is { } elementType)
        {
            Validate(elementType, path + "[…]", seen);
            return;
        }
        if (!IsSettingsClass(type))
            throw Unsupported(type, path);
        if (!seen.Add(type))
            return;

        var keys = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in SettableProperties(type))
        {
            if (keys.TryGetValue(Normalise(property.Name), out var other))
                throw new NotSupportedException(
                    $"Settings properties '{path}.{other}' and '{path}.{property.Name}' would share one key in the file. Rename one.");
            keys[Normalise(property.Name)] = property.Name;
            Validate(property.PropertyType, path + "." + property.Name, seen);
        }
    }

    private static bool IsScalar(Type type)
        => type == typeof(string) || type == typeof(bool) || type.IsEnum || type == typeof(Guid)
           || type == typeof(DateTimeOffset) || type == typeof(TimeSpan) || IsNumber(type);

    private static bool IsNumber(Type type)
        => type == typeof(int) || type == typeof(long) || type == typeof(double) || type == typeof(float)
           || type == typeof(decimal) || type == typeof(short) || type == typeof(byte) || type == typeof(sbyte)
           || type == typeof(ushort) || type == typeof(uint) || type == typeof(ulong);

    private static bool IsSettingsClass(Type type)
        => type.IsClass && !type.IsAbstract && type != typeof(object) && !typeof(Delegate).IsAssignableFrom(type)
           && !typeof(IEnumerable).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is not null;

    /// <summary>The element type of <c>T[]</c>, <c>List&lt;T&gt;</c>, or an interface <c>List&lt;T&gt;</c> implements.</summary>
    private static Type? ElementType(Type type)
    {
        if (type.IsArray)
            return type.GetArrayRank() == 1 ? type.GetElementType() : null;
        if (!type.IsGenericType || type.GetGenericArguments().Length != 1)
            return null;
        var element = type.GetGenericArguments()[0];
        var list = typeof(List<>).MakeGenericType(element);
        return type == list || (type.IsInterface && type.IsAssignableFrom(list)) ? element : null;
    }

    /// <summary>The value type of <c>Dictionary&lt;string, T&gt;</c> or an interface it implements.</summary>
    private static Type? DictionaryValueType(Type type)
    {
        if (!type.IsGenericType || type.GetGenericArguments() is not [var key, var value] || key != typeof(string))
            return null;
        var dictionary = typeof(Dictionary<,>).MakeGenericType(key, value);
        return type == dictionary || (type.IsInterface && type.IsAssignableFrom(dictionary)) ? value : null;
    }

    private static string AsText(object node, Type target)
        => node as string ?? throw Mismatch(node, target);

    private static InvalidCastException Mismatch(object node, Type target)
        => new($"'{node}' is not a value of {target.Name}.");

    private static NotSupportedException Unsupported(Type type, string path)
        => new($"Settings property '{path}' is a {type.Name}, which settings cannot store. Use string, bool, a number, " +
               "an enum, Guid, DateTimeOffset, TimeSpan, a nullable of these, a list or array, a Dictionary<string, …>, " +
               "or a class with a public parameterless constructor and public get/set properties.");

    // ------------------------------------------------------------------ names

    /// <summary><c>LastFolder</c> → <c>last-folder</c>; <c>URLPath</c> → <c>url-path</c>.</summary>
    internal static string ToKebabCase(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0
                && (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
                text.Append('-');
            text.Append(char.ToLowerInvariant(c));
        }
        return text.ToString();
    }

    /// <summary>The normalised keys of <paramref name="type"/>'s settable properties: what a save of it writes.</summary>
    internal static HashSet<string> KeysOf(Type type)
        => SettableProperties(type).Select(p => Normalise(p.Name)).ToHashSet(StringComparer.Ordinal);

    /// <summary>A key's letters and digits, lower-cased: <c>last-folder</c>, <c>LastFolder</c> and <c>last_folder</c> match.</summary>
    internal static string Normalise(string key)
    {
        var text = new StringBuilder(key.Length);
        foreach (var c in key)
            if (char.IsLetterOrDigit(c))
                text.Append(char.ToLowerInvariant(c));
        return text.ToString();
    }
}
