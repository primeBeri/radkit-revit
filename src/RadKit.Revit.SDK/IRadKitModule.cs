using System;

namespace RadKit.Revit.SDK;

/// <summary>
/// Defines the lifecycle contract for a RAD·kit module.
/// Implement this interface in the module's entry class (configured via <c>entry-type</c> in module.huml).
/// Only <see cref="OnLoad"/> is required; the other three hooks default to doing nothing, so implement
/// only the ones the module needs.
/// </summary>
/// <remarks>
/// <para><b>Lifecycle order.</b> RAD·kit calls the hooks in this order. One instance of the entry type is
/// created per load, so a reload, update or enable runs <see cref="OnLoad"/> on a new instance.</para>
/// <list type="table">
///   <listheader><term>Event</term><description>Hooks, in order</description></listheader>
///   <item><term>Revit start-up</term><description><see cref="OnLoad"/> for every module, then the ribbon is
///   built, then <see cref="OnRevitStartup"/> with a <c>UIControlledApplication</c>, for every module that
///   loaded (Active).</description></item>
///   <item><term>Reload (ReloadAll, ReloadModule) or an update</term><description><see cref="OnUnload"/> on the
///   running instance, and its AssemblyLoadContext is unloaded. Then, on a new instance, <see cref="OnLoad"/>,
///   the ribbon is synced, and <see cref="OnRevitStartup"/> with a <c>UIApplication</c>. If an update fails
///   to load, the previous version is restored the same way: a new instance of it gets <see cref="OnLoad"/>
///   and <see cref="OnRevitStartup"/> again. <see cref="OnRevitShutdown"/> is not called.</description></item>
///   <item><term>Enable</term><description>A disabled module has no instance. A new instance gets
///   <see cref="OnLoad"/>, its ribbon panels are restored, then <see cref="OnRevitStartup"/> with a
///   <c>UIApplication</c>.</description></item>
///   <item><term>Disable</term><description><see cref="OnUnload"/> (for an instance it still holds), then the
///   AssemblyLoadContext is unloaded.</description></item>
///   <item><term>Revit shutdown</term><description><see cref="OnRevitShutdown"/> with the
///   <c>UIControlledApplication</c>, on every Active module. <see cref="OnUnload"/> is not called: the process
///   is ending and nothing is unloaded.</description></item>
/// </list>
/// <para>A hook that throws is logged and does not stop the other modules. <see cref="OnLoad"/> or
/// <see cref="OnRevitStartup"/> throwing puts the module in the Error state:
/// <list type="bullet">
///   <item><description><see cref="OnLoad"/> throws: the instance is released at once and never gets
///   <see cref="OnUnload"/>, because its <see cref="OnLoad"/> did not finish. Undo any partial work before letting
///   the exception escape.</description></item>
///   <item><description><see cref="OnRevitStartup"/> throws: <see cref="OnLoad"/> finished, so the instance gets
///   <see cref="OnUnload"/> once, straight after the throw: its ribbon panels are hidden, its commands removed and its
///   AssemblyLoadContext unloaded. It gets no other hook, <see cref="OnRevitShutdown"/> included; Retry loads a new
///   instance.</description></item>
/// </list></para>
/// </remarks>
public interface IRadKitModule
{
    /// <summary>
    /// Called when the module assembly is loaded into its isolated AssemblyLoadContext.
    /// Use this method to receive framework services (logger, manifest, data directory).
    /// </summary>
    /// <param name="services">Service locator providing logger, manifest, and data directory.</param>
    void OnLoad(IRadKitServiceProvider services);

    /// <summary>
    /// Called after all modules are loaded and the ribbon is built. Safe to access the Revit API.
    /// <para>
    /// <b>Two host types (decision-015):</b> at Revit start-up <paramref name="application"/> is a
    /// <c>Autodesk.Revit.UI.UIControlledApplication</c>; on every reload (ReloadAll, ReloadModule, an
    /// update or an enable) it is a <c>Autodesk.Revit.UI.UIApplication</c>. Never hard-cast it. Pass it to
    /// <see cref="RevitHost.WhenReady"/>, which hands you a <c>UIApplication</c> either way (at start-up,
    /// once Revit has started, outside RAD·kit's error handling and update rollback, so make it the last call),
    /// and subscribe through that:
    /// <code>
    /// public void OnRevitStartup(object application)
    ///     => RevitHost.WhenReady(application, uiApp => uiApp.Application.DocumentOpened += handler, _log);
    /// </code>
    /// Only something that must happen during start-up itself (registering a dockable pane, say) needs the
    /// <c>UIControlledApplication</c>: test for it with <c>is</c>. The parameter stays <c>object</c>, as
    /// shipped, so the signature never changes.
    /// </para>
    /// </summary>
    void OnRevitStartup(object application) { }

    /// <summary>
    /// Called before Revit shuts down. Clean up Revit event subscriptions and release resources.
    /// Optional: the default does nothing.
    /// </summary>
    /// <param name="application">
    /// Always the <c>Autodesk.Revit.UI.UIControlledApplication</c> RAD·kit received at start-up, typed as
    /// <c>object</c> as shipped.
    /// </param>
    void OnRevitShutdown(object application) { }

    /// <summary>
    /// Called before the module is unloaded from its AssemblyLoadContext.
    /// Dispose resources, close WPF windows, and unsubscribe all Revit events to allow ALC collection.
    /// Optional: the default does nothing, which is right only for a module that subscribes to nothing
    /// and opens no windows.
    /// </summary>
    void OnUnload() { }
}
