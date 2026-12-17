using System.Collections.Generic;
using Huml.Net.Serialization;
using Huml.Net.Versioning;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// The single source for the Huml.Net options every <c>module.huml</c> parse must use
/// (kebab-case naming + <see cref="LenientEnumConverterFactory"/>; Huml.Net reads the <c>guid</c> itself, and since 0.2.0-rc.3
/// its error names a malformed value, huml-dotnet #63, so RAD·kit's own GuidConverter is gone: TASK-153).
/// Introduced in TASK-092 so the update-staging reconciler and <see cref="ModuleLoader"/> cannot
/// drift onto different parse behaviour for the same file format. Add any future manifest
/// converter HERE, not at a call site.
/// </summary>
internal static class ManifestHuml
{
    public static readonly HumlOptions Options = new()
    {
        PropertyNamingPolicy = HumlNamingPolicy.KebabCase,
        Converters = new List<HumlConverter> { new LenientEnumConverterFactory() }
    };
}
