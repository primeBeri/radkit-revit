using System.Collections.Generic;
using RadKit.Revit.Core.Commands;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-351: a command can tell which modifier keys were held when its button was clicked (pyRevit's Shift-click).
/// The proxy reads Win32 key state through <see cref="ModifierKeySnapshot.Read"/>; these pin the mapping. The context
/// types name Revit types, so their defaults and the fake are proved in Revit (<c>CommandRunnerIntegrationTests</c>,
/// <c>RibbonIntegrationTests</c>); <see cref="CommandModifierKeys"/> itself loads headless, so a command's pure core
/// can take it.
/// </summary>
public sealed class ModifierKeysTests
{
    private const int VkShift = 0x10, VkControl = 0x11, VkMenu = 0x12;

    // GetKeyState sets the high bit (a negative short) for a key that is down; the low bit is the toggle state.
    private static short Down => unchecked((short)0x8000);

    private static System.Func<int, short> KeysDown(params int[] virtualKeys)
    {
        var down = new HashSet<int>(virtualKeys);
        return vk => down.Contains(vk) ? Down : (short)0;
    }

    [Theory]
    [InlineData(new int[0], CommandModifierKeys.None)]
    [InlineData(new[] { VkShift }, CommandModifierKeys.Shift)]
    [InlineData(new[] { VkControl }, CommandModifierKeys.Control)]
    [InlineData(new[] { VkMenu }, CommandModifierKeys.Alt)]
    [InlineData(new[] { VkShift, VkControl, VkMenu }, CommandModifierKeys.Shift | CommandModifierKeys.Control | CommandModifierKeys.Alt)]
    public void Read_MapsEachHeldKey(int[] held, CommandModifierKeys expected)
        => Assert.Equal(expected, ModifierKeySnapshot.Read(KeysDown(held)));

    [Fact]
    public void Read_IgnoresTheToggleBit_OnlyTheHighBitMeansHeld()
        => Assert.Equal(CommandModifierKeys.None, ModifierKeySnapshot.Read(_ => 1));

    [Fact]
    public void Read_IgnoresOtherBitsBesideTheHighBit()
        => Assert.Equal(CommandModifierKeys.Shift,
            ModifierKeySnapshot.Read(vk => vk == VkShift ? unchecked((short)0xFF81) : (short)0x7FFE));
}
