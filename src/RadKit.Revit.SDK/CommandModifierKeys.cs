using System;

namespace RadKit.Revit.SDK;

/// <summary>
/// The modifier keys held when a command started: for a ribbon click, the keys held as the button was clicked.
/// Read it from <see cref="IRevitCommandContext.ModifierKeys"/>, e.g. to give a Shift-click an alternative behaviour.
/// </summary>
/// <remarks>
/// Its own enum, not WPF's <c>ModifierKeys</c>, so the SDK's signatures stay free of <c>System.Windows</c>. The Windows key
/// is not reported. See <c>docs/conventions/command-authoring.md</c> › <i>Modifier keys (Shift-click)</i>.
/// </remarks>
[Flags]
public enum CommandModifierKeys
{
    /// <summary>No modifier key was held: a plain click.</summary>
    None = 0,

    /// <summary>A Shift key was held.</summary>
    Shift = 1,

    /// <summary>A Ctrl key was held.</summary>
    Control = 2,

    /// <summary>An Alt key was held. Revit shows its key tips when Alt is released, so prefer Shift or Ctrl.</summary>
    Alt = 4,
}
