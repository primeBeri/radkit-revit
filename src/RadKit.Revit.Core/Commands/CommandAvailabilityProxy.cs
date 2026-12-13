using System;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Ribbon;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Base proxy class for all HUML-declared command availability rules.
/// Registered in the Default ALC alongside the command proxies.
/// Revit calls <see cref="IsCommandAvailable"/> on a pre-compiled unique subclass
/// (<c>RadKitAvail_XXXX</c>); this class uses <c>this.GetType().FullName</c> as the
/// <see cref="CommandRegistry"/> lookup key to find and evaluate the declared
/// <see cref="AvailabilityPreset"/> at runtime.
/// </summary>
/// <remarks>
/// Implements raw <see cref="IExternalCommandAvailability"/> — NOT a Nice3point base class.
/// <see cref="CommandRegistry"/> state is backed by <see cref="AppDomain.CurrentDomain"/>
/// so it survives when Revit loads Core.dll in a fresh
/// <see cref="System.Runtime.Loader.AssemblyLoadContext"/> for command execution.
/// <para>
/// <see cref="IsCommandAvailable"/> is called on every Revit UI idle/selection tick and must be
/// fast, allocation-light, and exception-safe. An unhandled exception disables the button
/// permanently for the session; always return <see langword="true"/> on unexpected failure.
/// </para>
/// </remarks>
public class CommandAvailabilityProxy : IExternalCommandAvailability
{
    /// <inheritdoc/>
    public bool IsCommandAvailable(UIApplication applicationData, CategorySet selectedCategories)
    {
        try
        {
            var key = GetType().FullName!;

            if (!CommandRegistry.TryGetAvailability(key, out var preset))
                return true;   // No registry entry — default to always-enabled (safe fallback).

            var uidoc = applicationData.ActiveUIDocument;

            return preset switch
            {
                AvailabilityPreset.Always => true,
                AvailabilityPreset.DocumentOpen => uidoc?.Document is not null,
                AvailabilityPreset.NoDocument => uidoc?.Document is null,
                AvailabilityPreset.ActiveView => uidoc?.ActiveGraphicalView is not null,
                AvailabilityPreset.Selection => uidoc is not null
                                                   && uidoc.Selection.GetElementIds().Count > 0,
                _ => true,
            };
        }
        catch (Exception ex)
        {
            Log.Warning(ex,
                "CommandAvailabilityProxy {ProxyType} threw during IsCommandAvailable — defaulting to enabled",
                GetType().Name);
            return true;
        }
    }
}
