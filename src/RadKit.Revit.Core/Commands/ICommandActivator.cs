using System;
using Autodesk.Revit.UI;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Seam over creation of a module command instance from its (already-resolved) command type.
/// </summary>
/// <remarks>
/// <see cref="RadKitCommandProxy.Execute"/> resolves the command <see cref="Type"/> from the module's
/// isolated ALC, then instantiates it. The default <see cref="ReflectionCommandActivator"/> uses
/// <see cref="Activator.CreateInstance(System.Type)"/> — identical to the original inline call.
/// Because Revit constructs the proxy itself (the pre-compiled <c>RadKitProxy_XXXX</c> subclasses),
/// the seam is an ambient static (<see cref="RadKitCommandProxy.CommandActivator"/>) rather than a
/// constructor parameter — consistent with the AppDomain-backed
/// <see cref="Ribbon.CommandRegistry"/>. See <c>.claude/rules/loader.md</c>.
/// </remarks>
internal interface ICommandActivator
{
    /// <summary>Instantiates the command type as an <see cref="IExternalCommand"/>.</summary>
    IExternalCommand CreateCommand(Type commandType);
}

/// <summary>
/// Production <see cref="ICommandActivator"/>: reproduces the original
/// <c>(IExternalCommand)Activator.CreateInstance(commandType)</c> behaviour exactly.
/// </summary>
internal sealed class ReflectionCommandActivator : ICommandActivator
{
    /// <inheritdoc/>
    public IExternalCommand CreateCommand(Type commandType)
        => (IExternalCommand)Activator.CreateInstance(commandType)!;
}
