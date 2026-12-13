using System;
using System.Collections.Generic;

namespace RadKit.Revit.SDK;

/// <summary>
/// Tracks Revit event subscriptions for a module and releases all of them
/// in a single <see cref="UnsubscribeAll"/> call from <see cref="IRadKitModule.OnUnload"/>.
/// </summary>
/// <remarks>
/// Usage pattern:
/// <code>
/// // In OnRevitStartup():
/// app.DialogBoxShowing += OnDialog;
/// _tracker.Register(() => app.DialogBoxShowing -= OnDialog);
///
/// // In OnUnload():
/// _tracker.UnsubscribeAll();
/// </code>
/// All Revit event subscription and unsubscription occurs on the Revit UI thread;
/// no locking is required. Safe to call <see cref="UnsubscribeAll"/> multiple times.
/// </remarks>
public sealed class EventTracker
{
    private readonly IRadKitLogger _log;
    private readonly List<Action> _unsubscribers = new List<Action>();

    /// <summary>
    /// Initialises a new <see cref="EventTracker"/> scoped to the given module logger.
    /// Diagnostic messages are written via <paramref name="logger"/> so they appear
    /// alongside other module activity in the same log file.
    /// </summary>
    public EventTracker(IRadKitLogger logger)
    {
        _log = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Registers an unsubscribe action for a previously subscribed Revit event.
    /// Call immediately after subscribing: <c>tracker.Register(() => app.Event -= handler);</c>
    /// </summary>
    public void Register(Action unsubscribeAction)
    {
        if (unsubscribeAction is null) throw new ArgumentNullException(nameof(unsubscribeAction));
        _unsubscribers.Add(unsubscribeAction);
    }

    /// <summary>
    /// Invokes all registered unsubscribe actions, clears the list, and logs a diagnostic count.
    /// Safe to call multiple times — subsequent calls are no-ops (list is cleared after first call).
    /// A failing action is caught and logged as a Warning; remaining actions still execute.
    /// </summary>
    public void UnsubscribeAll()
    {
        var count = _unsubscribers.Count;
        foreach (var unsub in _unsubscribers)
        {
            try
            {
                unsub();
            }
            catch (Exception ex)
            {
                _log.Warning(ex, "EventTracker: an unsubscribe action threw");
            }
        }
        _unsubscribers.Clear();
        _log.Debug("{Count} Revit event subscriptions released", count);
    }
}
