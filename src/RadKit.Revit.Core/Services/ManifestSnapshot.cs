using System.Text.Json;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// The deep copy of a <see cref="ModuleManifest"/> that <see cref="IRadKitServiceProvider.GetManifest"/> hands a
/// module (TASK-186), so a module that changes it, ribbon lists included, changes nothing Core holds.
/// </summary>
/// <remarks>
/// A JSON round trip keeps up with the schema by itself: a property added to the manifest or a ribbon type is
/// copied with no change here. <c>ManifestSnapshotTests</c> walks every public property of a full manifest, so a
/// property the round trip cannot write back (a private setter, say) fails a test rather than being dropped.
/// </remarks>
internal static class ManifestSnapshot
{
    public static ModuleManifest Of(ModuleManifest manifest)
        => JsonSerializer.Deserialize<ModuleManifest>(JsonSerializer.SerializeToUtf8Bytes(manifest))!;
}
