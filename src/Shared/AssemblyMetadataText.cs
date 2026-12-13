using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

// LINKED SOURCE (TASK-164): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, one copy each; the
// namespace follows the assembly (see CoreStagingLayout). The Bootstrap's copy is frozen for 1.x.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>
/// Reads an assembly's string-valued <c>System.Reflection</c> attributes from its metadata, without loading it: the
/// Bootstrap must never load a Core it has not yet decided to apply, and a staged Core is never loaded at all.
/// Throws for a file that is not a readable assembly.
/// </summary>
internal static class AssemblyMetadataText
{
    /// <summary>The assembly's <c>AssemblyInformationalVersion</c> as written (a <c>+sha</c> suffix included; SemVersion
    /// ignores it), or null when it has none. The same value <c>CoreVersionInfo</c> reports for the running Core.</summary>
    public static string? ReadInformationalVersion(string assemblyPath)
        => Read(assemblyPath, "AssemblyInformationalVersionAttribute", key: null);

    /// <summary>The value of the assembly's <c>AssemblyMetadata(<paramref name="key"/>, …)</c>, or null when it has none.</summary>
    public static string? ReadMetadata(string assemblyPath, string key)
        => Read(assemblyPath, "AssemblyMetadataAttribute", key);

    private static string? Read(string assemblyPath, string attributeName, string? key)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        foreach (var handle in metadata.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = metadata.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference)
                continue;
            var parent = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
            if (parent.Kind != HandleKind.TypeReference)
                continue;
            var type = metadata.GetTypeReference((TypeReferenceHandle)parent);
            if (metadata.GetString(type.Name) != attributeName || metadata.GetString(type.Namespace) != "System.Reflection")
                continue;

            // Blob: prolog 0x0001, then the constructor's string arguments as SerStrings.
            var blob = metadata.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() != 1)
                continue;
            if (key is null)
                return blob.ReadSerializedString();
            if (blob.ReadSerializedString() == key)
                return blob.ReadSerializedString();
        }
        return null;
    }
}
