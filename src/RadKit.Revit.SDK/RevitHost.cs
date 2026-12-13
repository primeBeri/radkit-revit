using System;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace RadKit.Revit.SDK;

/// <summary>
/// Removes the type switch from <see cref="IRadKitModule.OnRevitStartup"/> (decision-015). That method
/// receives a <see cref="UIControlledApplication"/> at Revit start-up and a <see cref="UIApplication"/> on
/// every reload; <see cref="WhenReady"/> turns both into one <see cref="UIApplication"/>.
/// </summary>
/// <example>
/// <code>
/// public void OnRevitStartup(object application)
///     => RevitHost.WhenReady(application, uiApp =>
///     {
///         _app = uiApp.Application;
///         _app.DocumentOpened += OnDocumentOpened;   // remove it through _app in OnUnload
///     }, _log);
/// </code>
/// </example>
public static class RevitHost
{
    /// <summary>
    /// Calls <paramref name="ready"/> with a <see cref="UIApplication"/>, whichever host type
    /// <paramref name="application"/> is.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><b>On reload</b> (a <see cref="UIApplication"/>) the call is immediate, inside
    /// <c>OnRevitStartup</c>: an exception propagates to RAD·kit, which puts the module in Error.</item>
    /// <item><b>At start-up</b> (a <see cref="UIControlledApplication"/>) the call waits until Revit has
    /// started (<c>ApplicationInitialized</c>, or the first <c>Idling</c> when the add-in loads late), so it
    /// runs after <c>OnRevitStartup</c> has returned. It is then outside RAD·kit's per-module isolation and
    /// outside a start-up update's rollback: an exception is logged to <paramref name="log"/> at Error and
    /// the module stays Active. Keep what can fail before the call, in <c>OnRevitStartup</c> itself, and
    /// make <c>WhenReady</c> its last statement.</item>
    /// <item>If the module's load context unloads before the deferred call (its start-up failed or rolled
    /// back), the call is cancelled and never runs.</item>
    /// </list>
    /// Subscribe and unsubscribe through the same object: keep the <see cref="UIApplication"/> (or its
    /// <c>Application</c>) and remove your handlers through it in <see cref="IRadKitModule.OnUnload"/>.
    /// </remarks>
    /// <param name="application">The object <see cref="IRadKitModule.OnRevitStartup"/> received.</param>
    /// <param name="ready">What to do with the running Revit: typically subscribe to its events.</param>
    /// <param name="log">The module's logger: where a failure of the deferred start-up call goes.</param>
    /// <exception cref="T:System.ArgumentNullException">An argument is null.</exception>
    /// <exception cref="T:System.ArgumentException"><paramref name="application"/> is neither host type.</exception>
    public static void WhenReady(object application, Action<UIApplication> ready, IRadKitLogger log)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(ready);
        ArgumentNullException.ThrowIfNull(log);

        switch (application)
        {
            case UIApplication uiApplication:
                ready(uiApplication);
                break;

            case UIControlledApplication { IsLateAddinLoading: true } controlled:
                {
                    // ApplicationInitialized has already been raised; Idling's sender is the UIApplication.
                    EventHandler<IdlingEventArgs>? onIdling = null;
                    var pending = PendingStartupCall.For(ready, () => controlled.Idling -= onIdling);
                    onIdling = (sender, _) =>
                    {
                        if (pending.TryTake())
                            Run(ready, (UIApplication)sender!, log);
                    };
                    controlled.Idling += onIdling;
                    break;
                }

            case UIControlledApplication controlled:
                {
                    EventHandler<ApplicationInitializedEventArgs>? onInitialized = null;
                    var pending = PendingStartupCall.For(
                        ready, () => controlled.ControlledApplication.ApplicationInitialized -= onInitialized);
                    onInitialized = (sender, _) =>
                    {
                        if (pending.TryTake())
                            Run(ready, new UIApplication((Application)sender!), log);
                    };
                    controlled.ControlledApplication.ApplicationInitialized += onInitialized;
                    break;
                }

            default:
                throw new ArgumentException(
                    $"OnRevitStartup passes a UIControlledApplication or a UIApplication; this is a {application.GetType().FullName}.",
                    nameof(application));
        }
    }

    private static void Run(Action<UIApplication> ready, UIApplication application, IRadKitLogger log)
    {
        try
        {
            ready(application);
        }
        catch (Exception ex)
        {
            // Never into Revit's event dispatch: the module keeps running, the failure is in its log.
            log.Error(ex, "The module's start-up callback (RevitHost.WhenReady) failed");
        }
    }
}

/// <summary>
/// One deferred start-up call of <see cref="RevitHost.WhenReady"/>: it runs at most once, and never after
/// the load context of the code it calls has begun to unload. Revit-free, so it is tested headless.
/// </summary>
/// <remarks>
/// Without the cancel, a module whose start-up failed or rolled back (its context released) would still
/// get the call when Revit finished starting: code in an unloading context, its handlers subscribed
/// with nothing left to remove them, and that context pinned for the session.
/// </remarks>
internal sealed class PendingStartupCall
{
    private readonly AssemblyLoadContext? _context;
    private Action? _unsubscribe;

    private PendingStartupCall(Action unsubscribe, AssemblyLoadContext? context)
    {
        _unsubscribe = unsubscribe;
        _context = context;
    }

    /// <param name="callback">The module's callback: the collectible context of its method, else of its
    /// target, is the one to watch (neither: nothing to watch, the call is never cancelled).</param>
    /// <param name="unsubscribe">Removes the Revit event handler that would make the call.</param>
    public static PendingStartupCall For(Delegate callback, Action unsubscribe)
    {
        var context = Collectible(callback.Method.Module.Assembly)
                      ?? (callback.Target is { } target ? Collectible(target.GetType().Assembly) : null);
        var pending = new PendingStartupCall(unsubscribe, context);
        if (context is not null)
            context.Unloading += pending.OnUnloading;
        return pending;
    }

    /// <summary>True the first time, when the call should run; it then stops listening for both events.</summary>
    public bool TryTake() => Release();

    private static AssemblyLoadContext? Collectible(Assembly assembly)
        => AssemblyLoadContext.GetLoadContext(assembly) is { IsCollectible: true } context ? context : null;

    private void OnUnloading(AssemblyLoadContext context)
    {
        // Raised inside Unload() (a throw would abort it) or at process exit, off Revit's thread: the context,
        // or the process, is going anyway, so a failing unsubscribe is not worth surfacing.
        try
        {
            Release();
        }
        catch (Exception)
        {
        }
    }

    private bool Release()
    {
        var unsubscribe = Interlocked.Exchange(ref _unsubscribe, null);
        if (unsubscribe is null)
            return false;
        if (_context is not null)
            _context.Unloading -= OnUnloading;
        unsubscribe();
        return true;
    }
}
