using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-297: every text RAD·kit draws in its own theme brushes reads clearly on the dialog background, in both Revit
/// themes. Dimmed text (a status line, a detail under a name) used <c>RadBorderBrush</c>, a border colour at about
/// 2:1, which the owner found near-invisible in the dark theme.
/// </summary>
public sealed class ThemeTextContrastTests
{
    /// <summary>WCAG 2's minimum for normal-size text.</summary>
    private const double MinimumContrast = 4.5;

    [StaTheory]
    [InlineData("Dark", "RadForegroundBrush")]
    [InlineData("Light", "RadForegroundBrush")]
    [InlineData("Dark", "RadDimmedForegroundBrush")]
    [InlineData("Light", "RadDimmedForegroundBrush")]
    [InlineData("Dark", "RadSuccessTextBrush")] // Module Management's Active badge (TASK-340)
    [InlineData("Light", "RadSuccessTextBrush")]
    [InlineData("Dark", "RadErrorTextBrush")] // its Error badge
    [InlineData("Light", "RadErrorTextBrush")]
    public void ATextBrush_ReadsClearlyOnTheBackground_InEachTheme(string theme, string textKey)
    {
        var dictionary = LoadTheme(theme);
        var text = ColourOf(dictionary, textKey);
        var background = ColourOf(dictionary, "RadBackgroundBrush");

        var ratio = ButtonContrastTests.Contrast(text, background);
        Assert.True(ratio >= MinimumContrast,
            $"{textKey} {text} on RadBackgroundBrush {background} in the {theme} theme has contrast {ratio:F2}:1, below " +
            $"{MinimumContrast}:1 (TASK-297).");
    }

    private static Color ColourOf(ResourceDictionary dictionary, string key)
    {
        Assert.True(dictionary.Contains(key), $"The theme has no {key}.");
        return Assert.IsType<SolidColorBrush>(dictionary[key]).Color;
    }

    /// <summary>The embedded dictionary Core's ThemeManager merges (reached through DialogChrome: ThemeManager names Revit types).</summary>
    private static ResourceDictionary LoadTheme(string theme)
    {
        using var stream = typeof(DialogChrome).Assembly.GetManifestResourceStream($"RadKit.Revit.Core.Themes.RadKitTheme_{theme}.xaml")
            ?? throw new InvalidOperationException($"Core embeds no RadKitTheme_{theme}.xaml.");
        return (ResourceDictionary)XamlReader.Load(stream);
    }
}
