using System;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Writes a metadata-only assembly standing in for a Core of a chosen version (TASK-164): its informational version,
/// the RevitAPI year it references and the minimum Bootstrap it declares, as the Bootstrap and the stager read them.
/// It has no types beyond <c>&lt;Module&gt;</c>, so loading it and asking for <c>RadKit.Revit.Core.App</c> fails as a
/// broken Core's load would. <c>references</c> adds assembly references by name and version, e.g. a
/// <c>RadKit.Revit.SDK</c> reference for the SDK gate (TASK-125).
/// </summary>
internal static class FakeCoreAssembly
{
    public static void Write(string path, string? informationalVersion, int? revitYear = null, string? minBootstrap = null,
        string assemblyName = "RadKit.Revit.Core", params (string Name, Version Version)[] references)
    {
        var md = new MetadataBuilder();
        md.AddModule(0, md.GetOrAddString(assemblyName + ".dll"), md.GetOrAddGuid(Guid.NewGuid()), default, default);
        var assembly = md.AddAssembly(md.GetOrAddString(assemblyName), new Version(1, 0, 0, 0), default, default, default,
            AssemblyHashAlgorithm.Sha1);
        var runtime = md.AddAssemblyReference(md.GetOrAddString("System.Runtime"), new Version(10, 0, 0, 0),
            default, default, default, default);
        if (revitYear is int year)
            md.AddAssemblyReference(md.GetOrAddString("RevitAPI"), new Version(year - 2000, 0, 0, 0), default, default, default, default);
        foreach (var (name, version) in references)
            md.AddAssemblyReference(md.GetOrAddString(name), version, default, default, default, default);

        void Attribute(string typeName, params string[] arguments)
        {
            var type = md.AddTypeReference(runtime, md.GetOrAddString("System.Reflection"), md.GetOrAddString(typeName));
            var signature = new BlobBuilder();
            new BlobEncoder(signature).MethodSignature(isInstanceMethod: true).Parameters(arguments.Length,
                returnType => returnType.Void(),
                parameters => { foreach (var _ in arguments) parameters.AddParameter().Type().String(); });
            var constructor = md.AddMemberReference(type, md.GetOrAddString(".ctor"), md.GetOrAddBlob(signature));
            var value = new BlobBuilder();
            value.WriteUInt16(1); // prolog
            foreach (var argument in arguments)
                value.WriteSerializedString(argument);
            value.WriteUInt16(0); // no named arguments
            md.AddCustomAttribute(assembly, constructor, md.GetOrAddBlob(value));
        }

        if (informationalVersion is not null)
            Attribute(nameof(AssemblyInformationalVersionAttribute), informationalVersion);
        if (minBootstrap is not null)
            Attribute(nameof(AssemblyMetadataAttribute), "RadKit.MinBootstrapVersion", minBootstrap);

        md.AddTypeDefinition(default, default, md.GetOrAddString("<Module>"), default,
            MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        var pe = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.Dll),
            new MetadataRootBuilder(md), new BlobBuilder());
        var image = new BlobBuilder();
        pe.Serialize(image);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, image.ToArray());
    }
}
