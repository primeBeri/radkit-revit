using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

    [StaTheory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void ADisabledColouredButton_LooksDisabled_LikeWpfUisOwn_AndRecoversWhenEnabled(string theme)
    {
        var wpfUi = Measure(ControlAppearance.Danger, theme, button => button.IsEnabled = false, viaDialogChrome: false);
        var ours = Measure(ControlAppearance.Danger, theme, button => button.IsEnabled = false);
        Assert.True(wpfUi == ours,
            $"A disabled Danger button draws text {ours.Text} on {ours.Background} in the {theme} theme; WPF-UI's own disabled " +
            $"look is {wpfUi.Text} on {wpfUi.Background}. A local white Foreground outranks WPF-UI's disabled trigger, so " +
            "the button looks clickable: apply it only while the button is enabled.");

        var reEnabled = Measure(ControlAppearance.Danger, theme, button => { button.IsEnabled = false; button.IsEnabled = true; });
        Assert.Equal(Colors.White, reEnabled.Text);
    }

    private static (Color Text, Color Background) Measure(
        ControlAppearance appearance, string theme, Action<Wpf.Ui.Controls.Button>? arrange = null, bool viaDialogChrome = true)
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var themeDict = new ResourceDictionary { Source = new Uri($"{ThemeBase}{theme}.xaml", UriKind.Absolute) };
        Application.Current!.Resources.MergedDictionaries.Add(themeDict);
        var window = new Window { Width = 200, Height = 100, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        try
        {
            window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(ControlsUri, UriKind.Absolute) });
            var button = viaDialogChrome
                ? DialogChrome.Button("Update", appearance)
                : new Wpf.Ui.Controls.Button { Content = "Update" };
            if (!viaDialogChrome)
                button.SetValue(Wpf.Ui.Controls.Button.AppearanceProperty, appearance); // WPF-UI's own look, for comparison
            arrange?.Invoke(button);
            window.Content = button;
            window.Show();
            window.UpdateLayout();

            var textBlock = Descendants(button).OfType<TextBlock>().First(t => t.Text == "Update");
            var text = Assert.IsType<SolidColorBrush>(textBlock.Foreground, exactMatch: false).Color;
            var border = Descendants(button).OfType<Border>().First(b => b.Background is SolidColorBrush);
            var background = ((SolidColorBrush)border.Background).Color;
            return (text, background);
        }
        finally
        {
            window.Close();
            Application.Current.Resources.MergedDictionaries.Remove(themeDict);
        }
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
