using System;
using System.Runtime.InteropServices;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Reads the modifier keys a command was clicked with (TASK-351), for <see cref="IRevitCommandContext.ModifierKeys"/>.
/// </summary>
/// <remarks>
/// Win32 <c>GetKeyState</c> gives a key's state as of the last input message this thread read, not the keyboard's state
/// now: on Revit's UI thread, the state at the click, unless something read later input before the command ran. pyRevit
/// reads Shift-click the same way. Revit-free, so <see cref="Read"/> is tested headless.
/// </remarks>
internal static class ModifierKeySnapshot
{
    private const int VkShift = 0x10;
    private const int VkControl = 0x11;
    private const int VkMenu = 0x12; // Alt

    /// <summary>The keys held now, by this thread's input state. Call it on Revit's UI thread, first thing in a command.</summary>
    internal static CommandModifierKeys Current() => Read(GetKeyState);

    /// <summary>Maps key states to <see cref="CommandModifierKeys"/>: a key is held when the state's high bit is set.</summary>
    internal static CommandModifierKeys Read(Func<int, short> getKeyState)
    {
        var keys = CommandModifierKeys.None;
        if (IsDown(getKeyState(VkShift))) keys |= CommandModifierKeys.Shift;
        if (IsDown(getKeyState(VkControl))) keys |= CommandModifierKeys.Control;
        if (IsDown(getKeyState(VkMenu))) keys |= CommandModifierKeys.Alt;
        return keys;
    }

    // The low bit is the key's toggle state (meaningful for Caps Lock), not whether it is held.
    private static bool IsDown(short state) => state < 0;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);
}
