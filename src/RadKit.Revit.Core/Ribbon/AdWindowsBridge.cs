using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK.Config;
using Serilog;
using AW = Autodesk.Windows;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Reflection bridge between the official Revit UI ribbon API and the underlying
/// Autodesk.Windows (AdWindows) ribbon layer. Enables post-startup ribbon mutations:
/// removing buttons, removing panels, and cleaning Revit's internal panel cache.
///
/// All operations must be called on the Revit UI thread.
/// Uses reflection because AdWindows internals are unsupported but stable (~15 years).
/// </summary>
internal static class AdWindowsBridge
{
    // Private field on Autodesk.Revit.UI.RibbonPanel that holds the underlying AW panel.
    private static readonly FieldInfo? AwPanelField = typeof(RibbonPanel)
        .GetField("m_RibbonPanel", BindingFlags.NonPublic | BindingFlags.Instance);

    // TASK-038 (MV-08): every reflection-miss warning names the running Revit, so "the internals
    // moved in Revit 20XX" is diagnosable straight from a user log instead of reproducing.
    // RevitAPIUI's assembly major version is the two-digit year (26 → 2026).
    private static readonly string RevitVersionLabel = BuildRevitVersionLabel();

    private static string BuildRevitVersionLabel()
    {
        var v = typeof(UIApplication).Assembly.GetName().Version;
        return v is null ? "Revit (unknown version)" : $"Revit {2000 + v.Major} (RevitAPIUI {v})";
    }

    // Known private static field names on UIApplication that map panel names → RibbonPanel.
    // Revit 2026 uses "s_itemsToUIRibbonPanelMap"; older versions may use other names.
    private static readonly string[] PanelCacheFieldCandidates =
    [
        "s_itemsToUIRibbonPanelMap",
        "m_ribbonItemDictionary",
        "RibbonItemDictionary",
    ];

    /// <summary>
    /// Returns the underlying <see cref="AW.RibbonPanel"/> for the given official API panel,
    /// or null if the reflection fails (e.g., future Revit version renames the field).
    /// </summary>
    public static AW.RibbonPanel? GetAwPanel(RibbonPanel uiPanel)
    {
        if (AwPanelField is null)
        {
            Log.Warning("AdWindowsBridge: field 'm_RibbonPanel' not found on RibbonPanel in " +
                        "{RevitVersion} — its internal structure has changed; ribbon " +
                        "removal/highlight degrades gracefully (buttons are hidden, not removed)",
                        RevitVersionLabel);
            return null;
        }

        try
        {
            return AwPanelField.GetValue(uiPanel) as AW.RibbonPanel;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "AdWindowsBridge: failed to read 'm_RibbonPanel' from {Panel} in {RevitVersion}",
                uiPanel.Name, RevitVersionLabel);
            return null;
        }
    }

    /// <summary>
    /// Removes a ribbon button from the AdWindows panel by its internal ID (proxy type name).
    /// Revit 2026 prefixes the AdWindows Id with a path segment:
    ///   CustomCtrl_%CustomCtrl_%{tab}%{panel}%{buttonId}
    /// so matching is done against the suffix after the last '%' rather than exact equality.
    /// Falls back to nested-container search in case Revit changes the structure in future versions.
    /// Returns true if the button was found and removed. The button disappears from the UI immediately.
    ///
    /// WARNING: Revit's button name registry is session-global and append-only. Removing a button
    /// via this method does NOT free its name — calling panel.AddItem() with the same proxy name
    /// later in the session will throw ArgumentException "The name already exists". Only use this
    /// method for permanent, session-lifetime removals. For hide/show cycles (hot-reload, disable/
    /// enable), use ribbonItem.Visible = false / true instead (see L-08-01 in 08-LEARNINGS.md).
    /// </summary>
    public static bool RemoveButtonFromPanel(AW.RibbonPanel awPanel, string buttonId)
    {
        // TASK-038: the whole walk is guarded — an incompatible AW object model in a future Revit
        // must degrade to "button not removed" (visible-but-stale), never throw out of a reload.
        try
        {
            var item = awPanel.Source.Items
                .FirstOrDefault(i => AdWindowsIdMatchesButtonId(i.Id, buttonId));

            if (item is not null)
            {
                awPanel.Source.Items.Remove(item);
                Log.Debug("AdWindowsBridge: removed button '{ButtonId}' from panel '{PanelTitle}'",
                    buttonId, awPanel.Source.Title);
                return true;
            }

            // Nested container fallback — Revit may wrap buttons in row-panels or groups in future versions.
            foreach (var container in awPanel.Source.Items)
            {
                var nestedItems = container.GetType()
                    .GetProperty("Items", BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(container) as IEnumerable<AW.RibbonItem>;

                if (nestedItems is null) continue;

                var nested = nestedItems.FirstOrDefault(i => AdWindowsIdMatchesButtonId(i.Id, buttonId));
                if (nested is null) continue;

                var removeMethod = nestedItems.GetType()
                    .GetMethod("Remove", new[] { typeof(AW.RibbonItem) });

                if (removeMethod is not null)
                {
                    removeMethod.Invoke(nestedItems, new object[] { nested });
                    Log.Debug("AdWindowsBridge: removed nested button '{ButtonId}' from panel '{PanelTitle}'",
                        buttonId, awPanel.Source.Title);
                    return true;
                }
            }

            Log.Warning("AdWindowsBridge: button '{ButtonId}' not found in panel '{PanelTitle}'",
                buttonId, awPanel.Source.Title);
            return false;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "AdWindowsBridge: removing button '{ButtonId}' failed in {RevitVersion} — " +
                "the AdWindows internals are incompatible; the button remains visible until restart",
                buttonId, RevitVersionLabel);
            return false;
        }
    }

    /// <summary>
    /// Diagnostic probe (TASK-104): whether the AW presentation model of <paramref name="uiPanel"/>
    /// currently contains an item matching <paramref name="itemName"/> (top level or nested in a
    /// row container). Post-startup <c>panel.AddItem</c> lands in Revit's API model
    /// (<c>GetItems()</c> sees it) but may never reach the AW ribbon — the button stays invisible
    /// until restart. This probe tells the hot-reload smoke definitively which side the item is on.
    /// </summary>
    public static bool PanelContainsItem(RibbonPanel uiPanel, string itemName)
    {
        var awPanel = GetAwPanel(uiPanel);
        if (awPanel is null) return false;

        try
        {
            foreach (var item in awPanel.Source.Items)
            {
                if (AdWindowsIdMatchesButtonId(item.Id, itemName)) return true;

                var nested = item.GetType()
                    .GetProperty("Items", BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(item) as IEnumerable<AW.RibbonItem>;
                if (nested is null) continue;
                foreach (var child in nested)
                    if (AdWindowsIdMatchesButtonId(child.Id, itemName)) return true;
            }
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "AdWindowsBridge: PanelContainsItem probe failed for '{ItemName}'", itemName);
        }

        return false;
    }

    /// <summary>
    /// Applies each item's EFFECTIVE highlight badge across a panel's whole AW item tree
    /// (TASK-058), recursing into nested containers (stacked rows, pulldown/split dropdowns).
    /// An item whose live Revit name (proxy-slot full name) matches a key in
    /// <paramref name="highlightByProxyName"/> gets that resolved value; anything with no match
    /// (composite Pulldown/SplitButton parent faces, separators, anything not individually
    /// tracked) falls back to <paramref name="moduleDefault"/> — this is what preserves the
    /// pre-TASK-058 blanket-apply behaviour for those items. Sets
    /// <c>Autodesk.Windows.RibbonItem.Highlight</c> (type
    /// <c>Autodesk.Internal.Windows.HighlightMode</c>, members <c>None, New, Updated</c>) via
    /// reflection so it degrades to "no badge" — never a crash — if a future Revit renames the
    /// enum members.
    /// </summary>
    public static void ApplyPanelHighlight(
        RibbonPanel uiPanel,
        IReadOnlyDictionary<string, ModuleHighlightMode> highlightByProxyName,
        ModuleHighlightMode moduleDefault)
    {
        var awPanel = GetAwPanel(uiPanel);
        if (awPanel is null)
        {
            Log.Warning("AdWindowsBridge: cannot highlight panel '{PanelName}' — AW panel reference unavailable", uiPanel.Name);
            return;
        }

        try
        {
            foreach (var item in awPanel.Source.Items)
                ApplyResolvedHighlight(item, highlightByProxyName, moduleDefault);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "AdWindowsBridge: failed to apply highlight to panel '{PanelTitle}'", awPanel.Source.Title);
        }
    }

    private static void ApplyResolvedHighlight(
        AW.RibbonItem item,
        IReadOnlyDictionary<string, ModuleHighlightMode> highlightByProxyName,
        ModuleHighlightMode fallback)
    {
        var resolved = fallback;
        foreach (var (proxyName, mode) in highlightByProxyName)
        {
            if (AdWindowsIdMatchesButtonId(item.Id, proxyName))
            {
                resolved = mode;
                break;
            }
        }

        var memberName = resolved switch
        {
            ModuleHighlightMode.New => "New",
            ModuleHighlightMode.Updated => "Updated",
            _ => "None",
        };

        var prop = item.GetType().GetProperty("Highlight", BindingFlags.Public | BindingFlags.Instance);
        if (prop is not null && prop.CanWrite)
        {
            try
            {
                prop.SetValue(item, Enum.Parse(prop.PropertyType, memberName));
            }
            catch
            {
                // Enum member not present in this Revit's HighlightMode — skip silently (degrade to no badge).
            }
        }

        // Recurse into nested containers (stacked rows, pulldown/split dropdown items).
        var nested = item.GetType()
            .GetProperty("Items", BindingFlags.Public | BindingFlags.Instance)
            ?.GetValue(item) as IEnumerable<AW.RibbonItem>;

        if (nested is null) return;
        foreach (var child in nested)
            ApplyResolvedHighlight(child, highlightByProxyName, fallback);
    }

    /// <summary>
    /// Matches a raw AdWindows ribbon item Id against our short <paramref name="buttonId"/>.
    /// Revit 2026 stores Ids as "CustomCtrl_%CustomCtrl_%{tab}%{panel}%{buttonId}" so we
    /// check both exact equality and the suffix after the last '%'.
    /// </summary>
    private static bool AdWindowsIdMatchesButtonId(string ribbonItemId, string buttonId)
    {
        if (string.Equals(ribbonItemId, buttonId, StringComparison.Ordinal)) return true;
        var lastPct = ribbonItemId.LastIndexOf('%');
        return lastPct >= 0 &&
               ribbonItemId.AsSpan(lastPct + 1).Equals(buttonId, StringComparison.Ordinal);
    }

    /// <summary>
    /// Fully removes a ribbon panel from the Revit ribbon.
    /// Finds the panel in the AdWindows tab collection, removes it, then cleans Revit's
    /// internal panel cache so a subsequent <see cref="UIApplication.CreateRibbonPanel"/> with
    /// the same name does not throw a duplicate-key exception (RBN-03).
    /// </summary>
    public static void RemovePanel(RibbonPanel uiPanel, string panelName)
    {
        var awPanel = GetAwPanel(uiPanel);
        if (awPanel is null)
        {
            Log.Warning("AdWindowsBridge: cannot remove panel '{PanelName}' — AW panel reference unavailable", panelName);
            return;
        }

        // Find the tab that contains this panel
        AW.RibbonTab? owningTab = null;
        foreach (var tab in AW.ComponentManager.Ribbon.Tabs)
        {
            if (tab.Panels.Contains(awPanel))
            {
                owningTab = tab;
                break;
            }
        }

        if (owningTab is null)
        {
            Log.Warning("AdWindowsBridge: panel '{PanelName}' not found in any AdWindows tab", panelName);
            return;
        }

        try
        {
            owningTab.Panels.Remove(awPanel);
            Log.Information("AdWindowsBridge: removed panel '{PanelName}' from tab '{TabTitle}'",
                panelName, owningTab.Title);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "AdWindowsBridge: failed to remove panel '{PanelName}' from tab '{TabTitle}'",
                panelName, owningTab.Title);
            return;
        }

        CleanRevitPanelCache(panelName);
    }

    /// <summary>
    /// Removes the given panel name from Revit's internal panel registry so a subsequent
    /// CreateRibbonPanel with the same name does not throw a duplicate-key exception.
    /// Uses reflection with multiple field-name candidates for cross-version resilience.
    /// </summary>
    private static void CleanRevitPanelCache(string panelName)
    {
        foreach (var fieldName in PanelCacheFieldCandidates)
        {
            try
            {
                var field = typeof(UIApplication)
                    .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);

                if (field is null)
                    continue;

                if (field.GetValue(null) is IDictionary dict && dict.Contains(panelName))
                {
                    dict.Remove(panelName);
                    Log.Debug("AdWindowsBridge: cleaned Revit panel cache entry '{PanelName}' via field '{Field}'",
                        panelName, fieldName);
                    return;
                }
            }
            catch
            {
                // Field exists but access failed or wrong type — try next candidate
            }
        }

        Log.Warning("AdWindowsBridge: could not clean Revit panel cache for '{PanelName}' in " +
                    "{RevitVersion} — no known cache field matched. Re-adding a panel with this " +
                    "name in the same session may throw a duplicate-key exception.",
                    panelName, RevitVersionLabel);
    }
}
