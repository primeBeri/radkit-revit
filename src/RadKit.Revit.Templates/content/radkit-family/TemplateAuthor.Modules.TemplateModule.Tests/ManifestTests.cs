using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Xunit;

namespace TemplateAuthor.Modules.TemplateModule.Tests;

// module.huml names the module's assembly, its entry type and each button's command, and RAD·kit reads them only in
// Revit: a misspelt one builds and passes, then loads the module in Error or fails when its button is clicked. These
// facts check them against the built assembly, read as metadata, so no module type is loaded and RevitAPI is not needed.
public class ManifestTests
{
    private static readonly string Manifest = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "module.huml"));

    // Any type of the module's assembly that these tests already load: it only says where the built assembly is.
    private static readonly string ModuleAssembly = typeof(HelloLogic).Assembly.Location;

    private static readonly Dictionary<string, TypeShape> Types = ReadTypes(ModuleAssembly);

    [Fact]
    public void TheManifestsAssembly_IsTheBuiltModuleAssembly()
    {
        var assembly = Field("assembly");
        Assert.True(assembly == Path.GetFileName(ModuleAssembly),
            $"module.huml's assembly is \"{assembly}\", but the module builds {Path.GetFileName(ModuleAssembly)}.");
    }

    [Fact]
    public void TheManifestsEntryType_IsAModuleEntryInTheAssembly()
    {
        var entryType = Field("entry-type");
        Assert.True(Types.ContainsKey(entryType),
            $"module.huml's entry-type \"{entryType}\" is not a type in {Path.GetFileName(ModuleAssembly)}: give its full name, namespace included.");
        Assert.True(ImplementsRadKitModule(entryType),
            $"module.huml's entry-type \"{entryType}\" does not implement RadKit.Revit.SDK.IRadKitModule.");
    }

    [Fact]
    public void EveryButtonsCommand_IsATypeInTheAssembly()
    {
        var commands = Regex.Matches(Manifest, "^\\s*command:\\s*\"([^\"]+)\"", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(commands);

        var missing = commands.Where(c => !Types.ContainsKey(c)).ToList();
        Assert.True(missing.Count == 0,
            $"module.huml names command(s) that are not types in {Path.GetFileName(ModuleAssembly)}: {string.Join(", ", missing)}. " +
            "RAD·kit finds a command by its full type name when its button is clicked.");
    }

    private static string Field(string key)
        => Regex.Match(Manifest, $"^{key}:\\s*\"([^\"]+)\"", RegexOptions.Multiline).Groups[1].Value;

    // An entry may implement IRadKitModule itself or through a base class of its own assembly.
    private static bool ImplementsRadKitModule(string? type)
    {
        for (var hops = 0; type is not null && Types.TryGetValue(type, out var shape) && hops < 32; hops++)
        {
            if (shape.Interfaces.Contains("RadKit.Revit.SDK.IRadKitModule"))
                return true;
            type = shape.BaseType;
        }
        return false;
    }

    private static Dictionary<string, TypeShape> ReadTypes(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();

        string? Name(EntityHandle handle) => handle.Kind switch
        {
            HandleKind.TypeDefinition => FullName(md.GetTypeDefinition((TypeDefinitionHandle)handle)),
            HandleKind.TypeReference => md.GetString(md.GetTypeReference((TypeReferenceHandle)handle).Namespace) + "." +
                md.GetString(md.GetTypeReference((TypeReferenceHandle)handle).Name),
            _ => null,
        };
        string FullName(TypeDefinition t) => md.GetString(t.Namespace) + "." + md.GetString(t.Name);

        // Top-level types only: a manifest names a type by namespace and name, and those are unique in an assembly.
        return md.TypeDefinitions.Select(md.GetTypeDefinition)
            .Where(t => t.GetDeclaringType().IsNil)
            .ToDictionary(FullName, t => new TypeShape(
                t.BaseType.IsNil ? null : Name(t.BaseType),
                t.GetInterfaceImplementations().Select(i => Name(md.GetInterfaceImplementation(i).Interface))
                    .OfType<string>().ToHashSet()));
    }

    private sealed record TypeShape(string? BaseType, HashSet<string> Interfaces);
}
