namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The single description of the pre-compiled proxy-slot pools: namespace, class-name prefixes
/// and counts. <see cref="ProxyTypePool"/> loads slots from these constants at Revit static-init,
/// and the headless drift-guard test (<c>ProxySlotDriftTests</c>) asserts the generated
/// <c>RadKitProxySlots.cs</c> matches them — so generator/constant drift fails in the fast suite
/// instead of as a startup crash inside Revit (TASK-075, ARCH-08 hardening).
/// </summary>
/// <remarks>
/// Keep this type Revit-free (no <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c>): the drift
/// test reads it headless, where <see cref="ProxyTypePool"/> itself cannot load (its slot arrays
/// force <c>RevitAPIUI.dll</c>) — see <c>.claude/rules/testing.md</c>.
/// </remarks>
internal static class ProxySlotPoolSpec
{
    /// <summary>Namespace containing every generated slot class.</summary>
    public const string SlotNamespace = "RadKit.Revit.Core.Commands";

    /// <summary>Class-name prefix for command (push-button) proxy slots.</summary>
    public const string CommandClassPrefix = "RadKitProxy_";

    /// <summary>Number of generated command slots.</summary>
    public const int CommandSlotCount = 256;

    /// <summary>Class-name prefix for resource-link proxy slots.</summary>
    public const string LinkClassPrefix = "RadKitLink_";

    /// <summary>Number of generated link slots: as many as command slots (TASK-238), so one module's links
    /// cannot exhaust the pool and grey out another module's.</summary>
    public const int LinkSlotCount = 256;

    /// <summary>Class-name prefix for availability proxy slots.</summary>
    public const string AvailabilityClassPrefix = "RadKitAvail_";

    /// <summary>Number of generated availability slots.</summary>
    public const int AvailabilitySlotCount = 256;
}
