namespace RadKit.Revit.SDK;

/// <summary>
/// Indicates the release maturity of a RAD·kit module as declared in <c>module.huml</c>.
/// Huml.Net deserializes the HUML string values using <c>HumlNamingPolicy.KebabCase</c>,
/// which handles enum value mapping automatically (e.g. "development", "beta", "production").
/// </summary>
public enum ModuleStatus
{
    /// <summary>Module is under active development. May be unstable.</summary>
    Development,

    /// <summary>Module is feature-complete but undergoing testing.</summary>
    Beta,

    /// <summary>Module is stable and ready for production use.</summary>
    Production
}
