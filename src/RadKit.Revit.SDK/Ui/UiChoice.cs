namespace RadKit.Revit.SDK.Ui;

/// <summary>
/// One command link in <see cref="IRadKitUiService.Choose"/>: its text, and an optional dimmed line beneath it.
/// A plain string converts to a choice, so <c>Ui.Choose("Next?", ["Export", new("Print", "to the default printer")])</c>
/// mixes both.
/// </summary>
/// <param name="Text">The link's text.</param>
/// <param name="Detail">An optional line shown dimmed beneath <paramref name="Text"/>.</param>
/// <remarks>
/// The two positional parameters are fixed for 1.x: anything added later is an <c>init</c> property, so the
/// constructor and <c>Deconstruct</c> keep their shape. A <c>string[]</c> does not convert as a whole; spread it,
/// <c>Ui.Choose("Next?", [.. names])</c>, so each string converts.
/// </remarks>
public sealed record UiChoice(string Text, string? Detail = null)
{
    /// <summary>A choice with <paramref name="text"/> and no detail.</summary>
    /// <param name="text">The link's text.</param>
    public static implicit operator UiChoice(string text) => new(text);
}
