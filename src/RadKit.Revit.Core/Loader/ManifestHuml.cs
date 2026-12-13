using System.Collections.Generic;
using Huml.Net.Serialization;
using Huml.Net.Versioning;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// The single source for the Huml.Net options every <c>module.huml</c> parse must use
/// (kebab-case naming + <see cref="GuidConverter"/> + <see cref="LenientEnumConverterFactory"/>).
/// Introduced in TASK-092 so the update-staging reconciler and <see cref="ModuleLoader"/> cannot
/// drift onto different parse behaviour for the same file format. Add any future manifest
/// converter HERE, not at a call site.
/// </summary>
internal static class ManifestHuml
{
    public static readonly HumlOptions Options = new()
    {
        PropertyNamingPolicy = HumlNamingPolicy.KebabCase,
        Converters = new List<HumlConverter> { GuidConverter.Instance, new LenientEnumConverterFactory() }
    };
}
