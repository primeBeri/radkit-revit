namespace RadKit.Revit.SDK.Config;

/// <summary>
/// Discriminates the button type in a module's ribbon configuration.
/// Used by <see cref="ButtonConfig.Type"/> and <see cref="PulldownItem.Type"/>.
/// </summary>
public enum ButtonType
{
    /// <summary>A standard push button that invokes a single <c>IExternalCommand</c>.</summary>
    Push,

    /// <summary>A pulldown button containing a nested list of items.</summary>
    Pulldown,

    /// <summary>
    /// A resource-link button that opens a URL in the default browser.
    /// No module C# code required — Core handles the click via <c>Process.Start</c>.
    /// </summary>
    ResourceLink,

    /// <summary>A visual separator in a pulldown list.</summary>
    Separator,

    /// <summary>
    /// A split button: a primary push command plus a dropdown of related actions.
    /// Like <see cref="Pulldown"/>, the dropdown actions come from <see cref="ButtonConfig.Items"/>;
    /// the last-clicked action becomes the primary button face (synchronised).
    /// </summary>
    SplitButton,

    /// <summary>
    /// A column of 2 or 3 small stacked buttons. The stacked children come from
    /// <see cref="ButtonConfig.Stacked"/> (each a full <see cref="ButtonConfig"/>: push,
    /// resource-link, pulldown, or split). Only valid at panel level.
    /// </summary>
    Stack,

    /// <summary>
    /// A marker (no button of its own) in a panel's flat button list. Every button declared
    /// <em>after</em> the marker is placed in the panel's slideout — the expandable area
    /// revealed by the panel's bottom-corner arrow. At most one marker per panel.
    /// </summary>
    Slideout
}
