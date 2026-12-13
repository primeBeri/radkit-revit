using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-131 AC#7: authors may implement every public SDK interface and derive from its public abstract classes, so in
/// 1.x those types grow only by default interface members, extension methods or virtual members. The API baseline
/// can't tell an abstract member from a default one (both are one line), so this test pins the abstract members
/// themselves. It reads metadata only: no SDK type is loaded, so the Revit types they name never are.
/// </summary>
public class InterfaceGrowthTests
{
    /// <summary>Every abstract member of a public SDK interface or public abstract class, as of this commit:
    /// <c>{type}.{method}/{parameter count}</c>, so a new overload counts.</summary>
    private static readonly string[] Pinned =
    [
        "RadKit.Revit.SDK.IOutputChannel.Clear/0",
        "RadKit.Revit.SDK.IOutputChannel.Write/1",
        "RadKit.Revit.SDK.IOutputChannel.WriteElementLink/2", // now the long overload (TASK-186); the ElementId one is a default
        "RadKit.Revit.SDK.IOutputChannel.WriteHeader/1",
        "RadKit.Revit.SDK.IOutputChannel.WriteLine/1",
        "RadKit.Revit.SDK.IOutputChannel.WriteSeparator/0",
        "RadKit.Revit.SDK.IRadKitCommandInitializer.Initialize/4",
        "RadKit.Revit.SDK.IRadKitLogger.Debug/2",
        "RadKit.Revit.SDK.IRadKitLogger.Error/2",
        "RadKit.Revit.SDK.IRadKitLogger.Error/3",
        "RadKit.Revit.SDK.IRadKitLogger.Fatal/2",
        "RadKit.Revit.SDK.IRadKitLogger.Fatal/3",
        "RadKit.Revit.SDK.IRadKitLogger.Info/2",
        "RadKit.Revit.SDK.IRadKitLogger.Trace/2",
        "RadKit.Revit.SDK.IRadKitLogger.Warning/2",
        "RadKit.Revit.SDK.IRadKitModule.OnLoad/1",
        "RadKit.Revit.SDK.IRadKitServiceProvider.GetDataDirectory/0",
        "RadKit.Revit.SDK.IRadKitServiceProvider.GetLogger/0",
        "RadKit.Revit.SDK.IRadKitServiceProvider.GetManifest/0",
        "RadKit.Revit.SDK.IRadKitServiceProvider.GetOutputChannel/1",
        "RadKit.Revit.SDK.IRadKitServiceProvider.GetService/0",
        "RadKit.Revit.SDK.IRevitCommandContext.RunTransaction/2",
        "RadKit.Revit.SDK.IRevitCommandContext.get_ActiveDocument/0",
        "RadKit.Revit.SDK.IRevitCommandContext.get_ActiveUiDocument/0",
        "RadKit.Revit.SDK.IRevitCommandContext.get_HasActiveDocument/0",
        "RadKit.Revit.SDK.IRevitCommandContext.get_SelectedIds/0",
        "RadKit.Revit.SDK.IRevitCommandContext.get_Selection/0",
        "RadKit.Revit.SDK.IRevitCommandContext.get_UiApplication/0",
        "RadKit.Revit.SDK.RadKitCommandBase.Run/1",
        "RadKit.Revit.SDK.Ui.IProgressScope.Report/1",
        "RadKit.Revit.SDK.Ui.IProgressScope.Step/0",
        "RadKit.Revit.SDK.Ui.IProgressScope.get_Cancelled/0",
        "RadKit.Revit.SDK.Ui.IProgressScope.get_Maximum/0",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.Alert/2",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.AskForNumber/5",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.AskForOneItem/4",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.AskForString/3",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.BeginProgress/4",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.Confirm/4",
        "RadKit.Revit.SDK.Ui.IRadKitUiService.SelectFromList/1",
    ];

    [Fact]
    public void Public_sdk_types_gain_no_abstract_members()
    {
        var actual = AbstractMembers(Path.Combine(AppContext.BaseDirectory, "RadKit.Revit.SDK.dll"));

        // A new public type may start with abstract members (nobody implements it yet); from then on it is pinned.
        var pinnedTypes = Pinned.Select(TypeOf).ToHashSet();
        var newTypes = actual.Select(TypeOf).Where(t => !pinnedTypes.Contains(t)).Distinct().ToList();
        Assert.True(newTypes.Count == 0,
            $"New public SDK types with abstract members: {string.Join(", ", newTypes)}. A new interface or abstract class " +
            "may have them; add its members to Pinned, and from then on it grows only by default members, extension " +
            "methods or virtual members. See docs/conventions/compatibility.md, Interface growth.");

        var added = actual.Where(m => pinnedTypes.Contains(TypeOf(m))).Except(Pinned).ToList();
        Assert.True(added.Count == 0,
            $"New abstract members on public SDK types: {string.Join(", ", added)}. An author's existing implementation " +
            "wouldn't compile, and a module built against 1.0 would fail to load (TypeLoadException). Give an interface " +
            "member a default body or make it an extension method; make a class member virtual. Before 1.0.0, or in a " +
            "new major, add it to Pinned instead. See docs/conventions/compatibility.md, Interface growth.");

        var gone = Pinned.Except(actual).ToList();
        Assert.True(gone.Count == 0,
            $"Pinned abstract members no longer abstract or gone: {string.Join(", ", gone)}. A removal needs a major " +
            "(the API baseline also catches it). A member given a default body keeps old modules loading, but needs a " +
            "minor version, like an addition: a module built on the new SDK may omit it, and then fails with " +
            "TypeLoadException on an older Core of the same minor. Remove them from Pinned.");
    }

    private static string TypeOf(string member) => member[..member.LastIndexOf('.')];

    private static List<string> AbstractMembers(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();
        var result = new List<string>();
        foreach (var handle in md.TypeDefinitions)
        {
            var type = md.GetTypeDefinition(handle);
            // Interfaces carry the Abstract flag too; static classes are abstract and sealed, with no abstract members.
            if ((type.Attributes & TypeAttributes.Abstract) == 0 || PublicName(md, type) is not { } name)
                continue;
            foreach (var methodHandle in type.GetMethods())
            {
                var method = md.GetMethodDefinition(methodHandle);
                if ((method.Attributes & MethodAttributes.Abstract) == 0)
                    continue;
                var parameters = method.GetParameters().Select(md.GetParameter).Count(p => p.SequenceNumber > 0); // 0 is the return value
                result.Add($"{name}.{md.GetString(method.Name)}/{parameters}");
            }
        }
        result.Sort(StringComparer.Ordinal);
        return result;
    }

    /// <summary>The type's full name (<c>Outer+Inner</c> when nested), or null when it isn't visible outside the SDK.</summary>
    private static string? PublicName(MetadataReader md, TypeDefinition type)
    {
        var visibility = type.Attributes & TypeAttributes.VisibilityMask;
        if (visibility == TypeAttributes.Public)
            return md.GetString(type.Namespace) + "." + md.GetString(type.Name);
        if (visibility != TypeAttributes.NestedPublic)
            return null;
        var outer = PublicName(md, md.GetTypeDefinition(type.GetDeclaringType()));
        return outer is null ? null : outer + "+" + md.GetString(type.Name);
    }
}
