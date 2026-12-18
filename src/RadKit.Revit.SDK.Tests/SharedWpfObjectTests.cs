using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-371: a WPF object belongs to the thread that made it, unless it is a frozen Freezable. A static field is shared
/// across threads: Revit has one UI thread, but the headless suite runs each STA test on its own thread, so a shared
/// unfrozen brush or an unsealed Style fails a test at random ("a different thread owns it"), never the same one twice.
/// </summary>
public sealed class SharedWpfObjectTests
{
    /// <summary>Shared on purpose, each with the reason it cannot fail a test.</summary>
    private static readonly Dictionary<string, string> Exempt = new()
    {
        ["RadKit.Revit.Core.UI.OutputWindow._instance"] =
            "Revit's one Output window, opened by ShowOrActivate and EnsureVisible on Revit's UI thread; no headless test opens it",
        ["RadKit.Revit.Core.UI.OutputToast._current"] =
            "The toast up, set only by OutputToast.Show on Revit's UI thread; the headless tests build their own toasts",
        ["RadKit.Revit.Core.UI.OutputToast._waitForFrame"] =
            "Waits for Revit's frame at start-up, made only by OutputToast.Show on Revit's UI thread; no headless test calls it",
    };

    [StaFact]
    public void NoStaticField_HoldsAThreadBoundWpfObject()
    {
        var offenders = new List<string>();
        foreach (var assembly in new[] { typeof(Core.UI.DialogChrome).Assembly, typeof(SharedWpfObjectTests).Assembly })
        {
            foreach (var type in LoadableTypes(assembly))
            {
                try
                {
                    offenders.AddRange(Offenders(type));
                }
                catch (Exception ex) when (ex is TypeLoadException or System.IO.FileNotFoundException or TypeInitializationException)
                {
                    // A type behind the Revit load wall (a field's type, or its static constructor, needs RevitAPI):
                    // it never runs headless, and in Revit there is only one UI thread.
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "A static WPF object is shared by every thread, but belongs to the one that made it unless it is a frozen " +
            "Freezable; the headless suite's STA tests then fail at random:\n  " + string.Join("\n  ", offenders));
    }

    private static IEnumerable<string> Offenders(Type type)
    {
        var fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        foreach (var field in fields.Where(f => typeof(DispatcherObject).IsAssignableFrom(f.FieldType)))
        {
            var name = $"{type.FullName}.{field.Name}";
            if (Exempt.ContainsKey(name))
                continue;
            if (!typeof(Freezable).IsAssignableFrom(field.FieldType))
                yield return $"{name} ({field.FieldType.Name}: make it per instance or per use)";
            else if (field.GetValue(null) is Freezable { IsFrozen: false })
                yield return $"{name} (an unfrozen {field.FieldType.Name}: freeze it)";
        }
    }

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }
}
