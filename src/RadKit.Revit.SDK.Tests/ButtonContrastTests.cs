using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Material.Icons;
using Material.Icons.WPF;
using RadKit.Revit.Core.UI;
using Xunit;
using ControlAppearance = Wpf.Ui.Controls.ControlAppearance;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-324: a coloured WPF-UI button's text must read clearly on its background, in both Revit themes. The owner
/// found black text on the green Update, red Remove and orange Disable buttons hard to read. Each case renders a button
/// the way Core's dialogs do (WPF-UI's theme at app scope, its controls at window scope) and measures the WCAG contrast
/// ratio between the text the template actually draws and the background it actually fills.
/// </summary>
[Collection(WpfApplicationTestGroup.Name)]
public sealed class ButtonContrastTests
{
    private const string ThemeBase = "pack://application:,,,/Wpf.Ui;component/Resources/Theme/";
    private const string ControlsUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";

    /// <summary>WCAG 2's minimum for normal-size text.</summary>
    private const double MinimumContrast = 4.5;

    private readonly ITestOutputHelper _output;

    public ButtonContrastTests(ITestOutputHelper output) => _output = output;

    [StaTheory]
    [InlineData(ControlAppearance.Success, "Dark")]
    [InlineData(ControlAppearance.Success, "Light")]
    [InlineData(ControlAppearance.Danger, "Dark")]
    [InlineData(ControlAppearance.Danger, "Light")]
    [InlineData(ControlAppearance.Caution, "Dark")]
    [InlineData(ControlAppearance.Caution, "Light")]
    [InlineData(ControlAppearance.Info, "Dark")]
    [InlineData(ControlAppearance.Info, "Light")]
    public void AColouredButton_ReadsClearly_InEachTheme(ControlAppearance appearance, string theme)
    {
        var (text, background) = Measure(appearance, theme);
        var ratio = Contrast(text, background);
        _output.WriteLine($"{appearance} {theme}: text {text} on {background}, contrast {ratio:F2}:1");
        Assert.True(ratio >= MinimumContrast,
            $"{appearance} button text {text} on {background} in the {theme} theme has contrast {ratio:F2}:1, below " +
            $"{MinimumContrast}:1. Set its text colour through DialogChrome (TASK-324).");
    }

    [StaTheory]
    [InlineData(ControlAppearance.Success)]
    [InlineData(ControlAppearance.Danger)]
    [InlineData(ControlAppearance.Caution)]
    [InlineData(ControlAppearance.Info)]
    public void AColouredButton_ReadsClearly_WhenHoveredAndPressed(ControlAppearance appearance)
    {
        var button = new Wpf.Ui.Controls.Button();
        DialogChrome.SetAppearance(button, appearance);

        var text = ColourOf(button.Foreground);
        var pressedText = ColourOf(button.PressedForeground);
        foreach (var (state, foreground, background) in new[]
                 {
                     ("hovered", text, ColourOf(button.MouseOverBackground)),
                     ("pressed", pressedText, ColourOf(button.PressedBackground)),
                 })
        {
            var ratio = Contrast(foreground, background);
            Assert.True(ratio >= MinimumContrast,
                $"{appearance} button text {foreground} on {background} when {state} has contrast {ratio:F2}:1, below {MinimumContrast}:1.");
        }
    }

    [StaFact]
    public void AButtonSwitchedBackToSecondary_LosesTheColouredOverride()
    {
        var button = new Wpf.Ui.Controls.Button();
        DialogChrome.SetAppearance(button, ControlAppearance.Info);
        DialogChrome.SetAppearance(button, ControlAppearance.Secondary);

        Assert.Equal(ControlAppearance.Secondary, button.Appearance);
        foreach (var property in new[]
                 {
                     Control.ForegroundProperty, Control.BackgroundProperty, Wpf.Ui.Controls.Button.MouseOverBackgroundProperty,
                     Wpf.Ui.Controls.Button.PressedBackgroundProperty, Wpf.Ui.Controls.Button.PressedForegroundProperty,
                 })
        {
            Assert.True(button.ReadLocalValue(property) == DependencyProperty.UnsetValue,
                $"{property.Name} keeps the Info override after the button went back to Secondary (the regex toggle does this).");
        }
    }

    private static Color ColourOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush, exactMatch: false).Color;

    /// <summary>
    /// The disabled text's band (TASK-334): at least 3:1 on the disabled fill, so it stays legible (the owner found
    /// WPF-UI's own 2.5:1 in the light theme too faint), and under the 4.5:1 enabled text has, so it still reads as
    /// disabled. WCAG exempts disabled controls; 3:1 is its bar for large text and non-text contrast.
    /// </summary>
    private const double DisabledContrastFloor = 3.0;

    [StaTheory]
    [InlineData(ControlAppearance.Success, "Dark")]
    [InlineData(ControlAppearance.Success, "Light")]
    [InlineData(ControlAppearance.Danger, "Dark")]
    [InlineData(ControlAppearance.Danger, "Light")]
    [InlineData(ControlAppearance.Caution, "Dark")]
    [InlineData(ControlAppearance.Caution, "Light")]
    [InlineData(ControlAppearance.Info, "Dark")]
    [InlineData(ControlAppearance.Info, "Light")]
    public void ADisabledColouredButton_IsLegible_AndStillLooksDisabled_InEachTheme(ControlAppearance appearance, string theme)
    {
        var disabled = Measure(appearance, theme, button => button.IsEnabled = false);
        var (text, fill) = Flatten(disabled, theme);
        var ratio = Contrast(text, fill);
        _output.WriteLine($"{theme} {appearance} disabled: {disabled.Text} on {disabled.Background} = {text} on {fill}, {ratio:F2}:1");
        Assert.True(ratio >= DisabledContrastFloor && ratio < MinimumContrast,
            $"A disabled {appearance} button draws {text} on {fill} in the {theme} theme, {ratio:F2}:1: keep it at least " +
            $"{DisabledContrastFloor}:1, to stay legible, and under {MinimumContrast}:1, to still look disabled " +
            "(RadDisabledButtonTextBrush in RadKitTheme_{theme}.xaml).");
    }

    [StaTheory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void ADisabledColouredButton_KeepsWpfUisDisabledFill_AndTheDarkThemesText_AndRecoversWhenEnabled(string theme)
    {
        var wpfUi = Measure(ControlAppearance.Danger, theme, button => button.IsEnabled = false, viaDialogChrome: false);
        var ours = Measure(ControlAppearance.Danger, theme, button => button.IsEnabled = false);
        // A local Foreground outranks WPF-UI's disabled trigger; the fill must still be WPF-UI's disabled one, and the dark
        // theme's text WPF-UI's own, which the owner found fine (TASK-297, TASK-334).
        Assert.Equal(wpfUi.Background, ours.Background);
        if (theme == "Dark")
            Assert.Equal(wpfUi.Text, ours.Text);
        Assert.NotEqual(Colors.White, ours.Text);

        var reEnabled = Measure(ControlAppearance.Danger, theme, button => { button.IsEnabled = false; button.IsEnabled = true; });
        Assert.Equal(Colors.White, reEnabled.Text);
    }

    /// <summary>The text and fill as seen: each composited over what is behind it, ending on the dialogs' window background.</summary>
    private static (Color Text, Color Fill) Flatten((Color Text, Color Background) drawn, string theme)
    {
        var window = ((SolidColorBrush)LoadRadKitTheme(theme)["RadBackgroundBrush"]).Color;
        var fill = Over(drawn.Background, window);
        return (Over(drawn.Text, fill), fill);
    }

    private static Color Over(Color top, Color bottom)
    {
        var a = top.A / 255.0;
        byte Mix(byte t, byte b) => (byte)Math.Round(t * a + b * (1 - a));
        return Color.FromRgb(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    /// <summary>Core's own theme dictionary, as ThemeManager merges it at app scope (read here directly: ThemeManager
    /// names Revit types).</summary>
    private static ResourceDictionary LoadRadKitTheme(string theme)
    {
        using var stream = typeof(DialogChrome).Assembly.GetManifestResourceStream($"RadKit.Revit.Core.Themes.RadKitTheme_{theme}.xaml")
            ?? throw new InvalidOperationException($"RadKitTheme_{theme}.xaml is not embedded in Core");
        return (ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
    }

    private static (Color Text, Color Background) Measure(
        ControlAppearance appearance, string theme, Action<Wpf.Ui.Controls.Button>? arrange = null, bool viaDialogChrome = true,
        bool icon = false, bool struck = false, Action<Wpf.Ui.Controls.Button>? inspect = null)
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var themeDict = new ResourceDictionary { Source = new Uri($"{ThemeBase}{theme}.xaml", UriKind.Absolute) };
        var radKitTheme = LoadRadKitTheme(theme); // Core's own theme, merged at app scope at start-up as WPF-UI's is
        Application.Current!.Resources.MergedDictionaries.Add(radKitTheme);
        Application.Current.Resources.MergedDictionaries.Add(themeDict);
        var window = new Window { Width = 200, Height = 100, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        try
        {
            window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(ControlsUri, UriKind.Absolute) });
            var button = icon ? IconButton(appearance, struck)
                : viaDialogChrome ? DialogChrome.Button("Update", appearance)
                : new Wpf.Ui.Controls.Button { Content = "Update" };
            if (!viaDialogChrome)
                button.SetValue(Wpf.Ui.Controls.Button.AppearanceProperty, appearance); // WPF-UI's own look, for comparison
            arrange?.Invoke(button);
            window.Content = button;
            window.Show();
            window.UpdateLayout();
            inspect?.Invoke(button);

            // The glyph is a MaterialIcon whose path fills with its Foreground; text is the TextBlock the template draws.
            var text = icon
                ? Assert.IsType<SolidColorBrush>(Descendants(button).OfType<MaterialIcon>().First().Foreground, exactMatch: false).Color
                : Assert.IsType<SolidColorBrush>(
                    Descendants(button).OfType<TextBlock>().First(t => t.Text == "Update").Foreground, exactMatch: false).Color;
            var border = Descendants(button).OfType<Border>().First(b => b.Background is SolidColorBrush);
            var background = ((SolidColorBrush)border.Background).Color;
            return (text, background);
        }
        finally
        {
            window.Close();
            Application.Current.Resources.MergedDictionaries.Remove(themeDict);
            Application.Current.Resources.MergedDictionaries.Remove(radKitTheme);
        }
    }

    /// <summary>A button as Module Management builds its icon buttons (TASK-347): the window-scope WPF-UI controls, an
    /// appearance, then <see cref="DialogChrome.SetIcon"/>.</summary>
    private static Wpf.Ui.Controls.Button IconButton(ControlAppearance appearance, bool struck = false)
    {
        var button = new Wpf.Ui.Controls.Button();
        DialogChrome.SetAppearance(button, appearance);
        DialogChrome.SetIcon(button, MaterialIconKind.Update, "Update", "Update to 1.3.0: open Updates", struck);
        return button;
    }

    /// <summary>WCAG 2's minimum for graphical objects, such as an icon that is a button's only label (TASK-347 AC#3).</summary>
    private const double IconMinimumContrast = 3.0;

    [StaTheory]
    [InlineData(ControlAppearance.Secondary, "Dark")]
    [InlineData(ControlAppearance.Secondary, "Light")]
    [InlineData(ControlAppearance.Success, "Dark")]
    [InlineData(ControlAppearance.Success, "Light")]
    [InlineData(ControlAppearance.Danger, "Dark")]
    [InlineData(ControlAppearance.Danger, "Light")]
    [InlineData(ControlAppearance.Caution, "Dark")]
    [InlineData(ControlAppearance.Caution, "Light")]
    [InlineData(ControlAppearance.Info, "Dark")]
    [InlineData(ControlAppearance.Info, "Light")]
    public void AnIconButton_ReadsClearly_AndLooksDisabled_WhenDisabled_InEachTheme(ControlAppearance appearance, string theme)
    {
        var (enabledIcon, enabledFill) = Flatten(Measure(appearance, theme, icon: true), theme);
        var (disabledIcon, disabledFill) = Flatten(Measure(appearance, theme, button => button.IsEnabled = false, icon: true), theme);
        var enabled = Contrast(enabledIcon, enabledFill);
        var disabled = Contrast(disabledIcon, disabledFill);
        _output.WriteLine($"{theme} {appearance} icon: enabled {enabledIcon} on {enabledFill} {enabled:F2}:1, " +
                          $"disabled {disabledIcon} on {disabledFill} {disabled:F2}:1");

        Assert.True(enabled >= IconMinimumContrast,
            $"A {appearance} icon button's glyph {enabledIcon} on {enabledFill} in the {theme} theme is {enabled:F2}:1, below " +
            $"{IconMinimumContrast}:1. The icon must take the button's text colour: give it no Foreground of its own (DialogChrome.SetIcon).");
        Assert.True(disabled < enabled,
            $"A disabled {appearance} icon button ({disabled:F2}:1) does not look fainter than an enabled one ({enabled:F2}:1) in the {theme} theme.");
        if (appearance != ControlAppearance.Secondary)
            Assert.True(disabled >= DisabledContrastFloor,
                $"A disabled {appearance} icon button's glyph is {disabled:F2}:1 in the {theme} theme, under the disabled floor " +
                $"{DisabledContrastFloor}:1 its text keeps (TASK-334).");
    }

    /// <summary>TASK-366: Disable is a play glyph struck through. Material.Icons has no such glyph, so SetIcon draws the
    /// slash; it must take the glyph's colour in every state, or a disabled or coloured button shows a slash of another colour.</summary>
    [StaTheory]
    [InlineData(ControlAppearance.Caution, "Dark", true)]
    [InlineData(ControlAppearance.Caution, "Dark", false)]
    [InlineData(ControlAppearance.Caution, "Light", true)]
    [InlineData(ControlAppearance.Caution, "Light", false)]
    [InlineData(ControlAppearance.Secondary, "Dark", true)]
    [InlineData(ControlAppearance.Secondary, "Light", true)]
    public void AStruckIcon_DrawsItsSlashInTheGlyphsColour(ControlAppearance appearance, string theme, bool enabled)
    {
        Color? glyphColour = null, slashColour = null;
        Geometry? clip = null;
        Measure(appearance, theme, button => button.IsEnabled = enabled, icon: true, struck: true, inspect: button =>
        {
            var glyph = Descendants(button).OfType<MaterialIcon>().Single();
            var slash = Descendants(button).OfType<System.Windows.Shapes.Shape>().Single(s => s.Parent is Panel); // the glyph's own Path is a template part, with no logical parent
            glyphColour = Assert.IsType<SolidColorBrush>(glyph.Foreground, exactMatch: false).Color;
            slashColour = Assert.IsType<SolidColorBrush>(slash.Stroke, exactMatch: false).Color;
            clip = glyph.Clip;
        });

        Assert.Equal(glyphColour, slashColour);
        // The gap beside the slash, so the two read apart at 16 px: the slash's line and 0.75 px each side are cut, the
        // rest of the glyph is kept (distances measured across the 45° slash). An explicit tolerance: FillContains'
        // default, 0.25 px, counts a point that near the band's edge as inside.
        Assert.NotNull(clip);
        bool Kept(double x, double y) => clip!.FillContains(new Point(x, y), 0.01, ToleranceType.Absolute);
        Assert.False(Kept(8, 8), "The clip keeps the glyph under the slash.");
        Assert.False(Kept(10, 8), "The clip keeps the glyph in the gap beside the slash (1.41 px across).");
        Assert.True(Kept(12, 8), "The clip cuts the glyph 2.83 px from the slash, beyond the gap.");
    }

    [StaFact]
    public void SetIcon_Struck_KeepsTheGlyph_AndTheButtonsName()
    {
        var button = new Wpf.Ui.Controls.Button();

        DialogChrome.SetIcon(button, MaterialIconKind.Play, "Disable", "Disable: keep this module unloaded", struck: true);

        var glyph = Assert.Single(LogicalTreeHelper.GetChildren(Assert.IsAssignableFrom<Panel>(button.Content)).OfType<MaterialIcon>());
        Assert.Equal(MaterialIconKind.Play, glyph.Kind);
        Assert.True(glyph.ReadLocalValue(Control.ForegroundProperty) == DependencyProperty.UnsetValue,
            "The struck icon has a Foreground of its own, so it no longer follows the button's text colour.");
        Assert.Equal("Disable", AutomationProperties.GetName(button));
        Assert.Equal("Disable: keep this module unloaded", button.ToolTip);
    }

    [StaFact]
    public void SetIcon_ShowsOnlyTheIcon_AndNamesTheButton_ForUiAutomationAndTheTooltip()
    {
        var button = new Wpf.Ui.Controls.Button();
        DialogChrome.SetAppearance(button, ControlAppearance.Danger);

        DialogChrome.SetIcon(button, MaterialIconKind.DeleteOutline, "Remove", "Remove: take this module out of this Revit year");

        var glyph = Assert.IsType<MaterialIcon>(button.Content);
        Assert.Equal(MaterialIconKind.DeleteOutline, glyph.Kind);
        Assert.True(glyph.ReadLocalValue(Control.ForegroundProperty) == DependencyProperty.UnsetValue,
            "The icon has a Foreground of its own, so it no longer follows the button's text colour (white, or disabled).");
        Assert.Equal("Remove", AutomationProperties.GetName(button));
        Assert.Equal("Remove: take this module out of this Revit year", button.ToolTip);
        Assert.Equal("Remove: take this module out of this Revit year", AutomationProperties.GetHelpText(button));
    }

    private static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    /// <summary>The WCAG 2 contrast ratio of two opaque colours, from 1:1 to 21:1.</summary>
    internal static double Contrast(Color a, Color b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(Color c) =>
        0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

    private static double Channel(byte value)
    {
        var s = value / 255.0;
        return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }
}
