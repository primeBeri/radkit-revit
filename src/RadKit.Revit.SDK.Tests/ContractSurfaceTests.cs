using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-220 (decision-024): every assembly whose types a module meets through the shared surface must resolve
/// from the Default ALC, or a module's own copy would bind different types (RevitAPI's
/// <c>GetPreviewImage</c> returns <c>System.Drawing.Bitmap</c>: a private System.Drawing.Common gives
/// MissingMethodException at the call). Reads metadata only, so no Revit or WPF assembly is loaded.
/// </summary>
public class ContractSurfaceTests
{
    // AdskRcManaged (a contract name: RevitAPI exposes it) is not scanned: no reference assembly ships for it.
    private static readonly string[] SharedAssemblyPaths =
    [
        Path.Combine(AppContext.BaseDirectory, "RadKit.Revit.SDK.dll"),
        Path.Combine(AppContext.BaseDirectory, "Nice3point.Revit.Toolkit.dll"),
        Path.Combine(AppContext.BaseDirectory, "Nice3point.Revit.Extensions.dll"),
        Path.Combine(AppContext.BaseDirectory, "Wpf.Ui.dll"),
        Path.Combine(AppContext.BaseDirectory, "Wpf.Ui.Abstractions.dll"),
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "RevitApi", "RevitAPI.dll"),
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "RevitApi", "RevitAPIUI.dll"),
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "RevitApi", "AdWindows.dll"),
    ];

    public static TheoryData<string> SharedAssemblies()
    {
        var data = new TheoryData<string>();
        foreach (var path in SharedAssemblyPaths)
            data.Add(path);
        return data;
    }

    [Fact]
    public void SharedAssemblies_IncludeEveryContractAssemblyCoreShips()
    {
        // Core's shared packages are copied into this output with Core. One Core gains later (say a Wpf.Ui.*
        // add-on) must be scanned too, or its public surface goes unchecked.
        var scanned = SharedAssemblyPaths.Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Directory.GetFiles(AppContext.BaseDirectory, "*.dll")
            .Select(Path.GetFileName)
            .Where(file => DefaultContextPolicy.IsContract(Path.GetFileNameWithoutExtension(file))
                && !file!.StartsWith("RadKit.Revit.SDK.", StringComparison.OrdinalIgnoreCase)) // SDK.Testing, the tests
            .Where(file => !scanned.Contains(file))
            .ToList();

        Assert.True(missing.Count == 0,
            $"Contract assemblies in the test output that ContractSurfaceTests does not scan: {string.Join(", ", missing)}. Add them to SharedAssemblyPaths.");
    }

    [Theory]
    [MemberData(nameof(SharedAssemblies))]
    public void PublicSurface_NamesOnlyContractOrPlatformAssemblies(string path)
    {
        Assert.True(File.Exists(path), $"{path} is missing from the test output, so its surface cannot be checked.");

        var outside = PublicSurface.ReferencedAssemblies(path)
            .Where(name => !DefaultContextPolicy.IsContract(name) && !RuntimePlatform.Provides(name))
            .ToList();

        Assert.True(outside.Count == 0,
            $"{Path.GetFileName(path)} exposes types from {string.Join(", ", outside)} in its public API. A module " +
            "could ship its own copy of that assembly and bind different types from the shared one. Add the name to " +
            "DefaultContextPolicy.ContractPrefixes (and _RadKitSharedAssemblyPrefixes in RadKit.Revit.SDK.targets).");
    }

    [Theory]
    [InlineData("RevitAPI.dll")]
    [InlineData("RevitAPIUI.dll")]
    [InlineData("AdWindows.dll")]
    public void RevitApi_IsNotInTheTestOutputRoot(string file)
    {
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, file)),
            $"{file} is in the headless test output, behind the Revit load wall. Copy Revit API reference assemblies " +
            "after the build (CopyRevitApiReferenceAssemblies in the csproj), never as None/Content items: reference " +
            "resolution searches those and then copies the DLL here as a dependency.");
    }

    [Fact]
    public void PublicSurface_SeesThePlatformTypesTheRevitApiExposes()
    {
        // Guards the scanner itself: RevitAPI's public signatures name System.Drawing.Common (Bitmap).
        var path = Path.Combine(AppContext.BaseDirectory, "TestAssets", "RevitApi", "RevitAPI.dll");
        Assert.Contains("System.Drawing.Common", PublicSurface.ReferencedAssemblies(path));
    }
}

/// <summary>
/// The assemblies named by the public and protected signatures of an assembly: base types, interfaces,
/// generic constraints, fields and method signatures (properties and events through their accessors).
/// </summary>
internal static class PublicSurface
{
    internal static SortedSet<string> ReferencedAssemblies(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var collector = new Collector(reader);

        foreach (var handle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(handle);
            if (!IsVisible(reader, type))
                continue;

            collector.Add(type.BaseType);
            foreach (var impl in type.GetInterfaceImplementations())
                collector.Add(reader.GetInterfaceImplementation(impl).Interface);
            collector.AddConstraints(type.GetGenericParameters());

            foreach (var fieldHandle in type.GetFields())
            {
                var field = reader.GetFieldDefinition(fieldHandle);
                if (IsVisibleMember((int)(field.Attributes & FieldAttributes.FieldAccessMask)))
                    field.DecodeSignature(collector, null);
            }

            foreach (var methodHandle in type.GetMethods())
            {
                var method = reader.GetMethodDefinition(methodHandle);
                if (!IsVisibleMember((int)(method.Attributes & MethodAttributes.MemberAccessMask)))
                    continue;
                method.DecodeSignature(collector, null);
                collector.AddConstraints(method.GetGenericParameters());
            }
        }
        return collector.Assemblies;
    }

    // Public, Family (protected) and FamORAssem (protected internal) share their values in both enums.
    private static bool IsVisibleMember(int access) =>
        access is (int)MethodAttributes.Public or (int)MethodAttributes.Family or (int)MethodAttributes.FamORAssem;

    private static bool IsVisible(MetadataReader reader, TypeDefinition type) =>
        (type.Attributes & TypeAttributes.VisibilityMask) switch
        {
            TypeAttributes.Public => true,
            TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem =>
                IsVisible(reader, reader.GetTypeDefinition(type.GetDeclaringType())),
            _ => false,
        };

    private sealed class Collector(MetadataReader reader) : ISignatureTypeProvider<int, object?>
    {
        public SortedSet<string> Assemblies { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void Add(EntityHandle handle)
        {
            if (handle.IsNil)
                return;
            if (handle.Kind == HandleKind.TypeReference)
                AddReference((TypeReferenceHandle)handle);
            else if (handle.Kind == HandleKind.TypeSpecification)
                reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(this, null);
        }

        public void AddConstraints(GenericParameterHandleCollection parameters)
        {
            foreach (var parameter in parameters)
            {
                foreach (var constraint in reader.GetGenericParameter(parameter).GetConstraints())
                    Add(reader.GetGenericParameterConstraint(constraint).Type);
            }
        }

        private void AddReference(TypeReferenceHandle handle)
        {
            var scope = reader.GetTypeReference(handle).ResolutionScope;
            if (scope.Kind == HandleKind.AssemblyReference)
                Assemblies.Add(reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)scope).Name));
            else if (scope.Kind == HandleKind.TypeReference)
                AddReference((TypeReferenceHandle)scope); // a nested type: its outermost type names the assembly
        }

        public int GetTypeFromReference(MetadataReader r, TypeReferenceHandle handle, byte rawTypeKind)
        {
            AddReference(handle);
            return 0;
        }

        public int GetTypeFromSpecification(MetadataReader r, object? context, TypeSpecificationHandle handle, byte rawTypeKind) =>
            r.GetTypeSpecification(handle).DecodeSignature(this, context);

        public int GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle handle, byte rawTypeKind) => 0;
        public int GetPrimitiveType(PrimitiveTypeCode typeCode) => 0;
        public int GetSZArrayType(int elementType) => 0;
        public int GetArrayType(int elementType, ArrayShape shape) => 0;
        public int GetByReferenceType(int elementType) => 0;
        public int GetPointerType(int elementType) => 0;
        public int GetPinnedType(int elementType) => 0;
        public int GetGenericInstantiation(int genericType, ImmutableArray<int> typeArguments) => 0;
        public int GetGenericMethodParameter(object? genericContext, int index) => 0;
        public int GetGenericTypeParameter(object? genericContext, int index) => 0;
        public int GetModifiedType(int modifier, int unmodifiedType, bool isRequired) => 0;
        public int GetFunctionPointerType(MethodSignature<int> signature) => 0;
    }
}
