using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using Material.Icons;
using Material.Icons.WPF;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Small factory helpers shared by the code-only RAD·kit dialogs
/// (<see cref="SelectFromListWindow"/>, <see cref="AlertWindow"/>, <see cref="AskValueWindow"/>,
/// <see cref="ProgressWindow"/>). Buttons use the per-element WPF-UI ControlsDictionary merge
/// (Pattern B) so plain <see cref="TextBox"/> controls in the same window are not styled by
/// WPF-UI implicit styles — see <c>.claude/rules/wpf.md</c>.
/// </summary>
internal static class DialogChrome
{
    private const string WpfUiControlsUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";

    /// <summary>A new instance of WPF-UI's ControlsDictionary, to merge at element scope (Pattern B).</summary>
    public static ResourceDictionary NewControlsDictionary() => new() { Source = new Uri(WpfUiControlsUri, UriKind.Absolute) };

    /// <summary>
    /// Creates a themed WPF-UI button with a per-element ControlsDictionary merge: its own instance, or
    /// <paramref name="controls"/> when many buttons share one (each instance parses the whole dictionary; TASK-193).
    /// </summary>
    public static Wpf.Ui.Controls.Button Button(
        string content, Wpf.Ui.Controls.ControlAppearance appearance, int minWidth = 80, ResourceDictionary? controls = null)
    {
        var btn = new Wpf.Ui.Controls.Button
        {
            Content = content,
            MinWidth = minWidth,
        };
        SetAppearance(btn, appearance);
        btn.Resources.MergedDictionaries.Add(controls ?? NewControlsDictionary());
        return btn;
    }

    /// <summary>
    /// Sets <paramref name="button"/>'s WPF-UI appearance. Every button's appearance goes through here (TASK-324,
    /// <c>WpfAppearanceConventionTests</c>). WPF-UI paints its coloured appearances in bright fixed colours in both
    /// themes (green #4CAF50, red #F44336, orange #FF9800, blue #03A9F4) with the theme's text colour, which leaves white
    /// text at 2.2-3.7:1 in the dark theme and the blue at 2.6:1 in both. So a coloured appearance gets white text on a
    /// deeper shade of its colour, at least 4.5:1 (WCAG) at rest, hovered and pressed. Any other appearance clears the
    /// override, so a button can switch back to Secondary. The white text applies only while the button is enabled: a
    /// local Foreground outranks WPF-UI's disabled trigger, and white on its disabled fill is invisible in the light theme;
    /// a disabled one gets the theme's disabled text instead (TASK-334).
    /// </summary>
    public static void SetAppearance(Wpf.Ui.Controls.Button button, Wpf.Ui.Controls.ControlAppearance appearance)
    {
        button.Appearance = appearance;
        if (ColouredPalette.TryGetValue(appearance, out var palette))
        {
            button.Background = palette.Idle;
            button.MouseOverBackground = palette.Active;
            button.PressedBackground = palette.Active;
        }
        else
        {
            button.ClearValue(Control.BackgroundProperty);
            button.ClearValue(Wpf.Ui.Controls.Button.MouseOverBackgroundProperty);
            button.ClearValue(Wpf.Ui.Controls.Button.PressedBackgroundProperty);
        }
        button.IsEnabledChanged -= OnColouredButtonEnabledChanged; // at most one handler, however often this runs
        button.IsEnabledChanged += OnColouredButtonEnabledChanged;
        ApplyText(button);
    }

    private static void OnColouredButtonEnabledChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        ApplyText((Wpf.Ui.Controls.Button)sender);

    /// <summary>
    /// White text on an enabled coloured button; on a disabled one, the theme's <c>RadDisabledButtonTextBrush</c> on
    /// WPF-UI's disabled fill, at least 3:1 and under 4.5:1 (TASK-334); otherwise WPF-UI's own text.
    /// </summary>
    private static void ApplyText(Wpf.Ui.Controls.Button button)
    {
        if (!ColouredPalette.ContainsKey(button.Appearance))
        {
            button.ClearValue(Control.ForegroundProperty);
            button.ClearValue(Wpf.Ui.Controls.Button.PressedForegroundProperty);
        }
        else if (button.IsEnabled)
        {
            button.Foreground = WhiteText;
            button.PressedForeground = WhiteText;
        }
        else
        {
            button.SetResourceReference(Control.ForegroundProperty, "RadDisabledButtonTextBrush");
            button.ClearValue(Wpf.Ui.Controls.Button.PressedForegroundProperty);
        }
    }

    private static readonly SolidColorBrush WhiteText = Frozen(Colors.White);

    /// <summary>Idle and hovered/pressed shades, each at least 4.5:1 under white text (ButtonContrastTests).</summary>
    private static readonly IReadOnlyDictionary<Wpf.Ui.Controls.ControlAppearance, (SolidColorBrush Idle, SolidColorBrush Active)>
        ColouredPalette = new Dictionary<Wpf.Ui.Controls.ControlAppearance, (SolidColorBrush, SolidColorBrush)>
        {
            [Wpf.Ui.Controls.ControlAppearance.Success] = (Frozen(0x2E, 0x7D, 0x32), Frozen(0x1B, 0x5E, 0x20)),
            [Wpf.Ui.Controls.ControlAppearance.Danger] = (Frozen(0xC6, 0x28, 0x28), Frozen(0xB7, 0x1C, 0x1C)),
            [Wpf.Ui.Controls.ControlAppearance.Caution] = (Frozen(0xC2, 0x41, 0x0C), Frozen(0xA8, 0x43, 0x00)),
            [Wpf.Ui.Controls.ControlAppearance.Info] = (Frozen(0x02, 0x77, 0xBD), Frozen(0x01, 0x57, 0x9B)),
        };

    private static SolidColorBrush Frozen(byte r, byte g, byte b) => Frozen(Color.FromRgb(r, g, b));

    private static SolidColorBrush Frozen(Color colour)
    {
        var brush = new SolidColorBrush(colour);
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Creates a <see cref="Wpf.Ui.Controls.ControlAppearance.Secondary"/> toolbar button with the
    /// per-element ControlsDictionary merge — the safe pattern for the Output &amp; Log window, whose
    /// Log tab's <see cref="ComboBox"/> / <see cref="TextBox"/> controls crash under window-scope
    /// WPF-UI implicit styles in Revit's WPF host. Shared by <see cref="OutputPane"/> and the Log tab
    /// (TASK-30). Do <b>not</b> use <see cref="Wpf.Ui.Controls.ControlAppearance.Primary"/> — the
    /// accent palette is unseeded in Revit's host (see <c>.claude/rules/wpf.md</c>).
    /// </summary>
    public static Wpf.Ui.Controls.Button MakeToolbarButton(string content, int minWidth = 64)
        => Button(content, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth);

    /// <summary>
    /// Creates a <see cref="MaterialIcon"/> vector glyph themed against a <c>Rad*Brush</c> key
    /// (default <c>RadForegroundBrush</c>). Use as button content for in-window icons.
    /// </summary>
    public static MaterialIcon Icon(MaterialIconKind kind, double size = 16, string brushKey = "RadForegroundBrush")
    {
        var icon = new MaterialIcon { Kind = kind, Width = size, Height = size };
        icon.SetResourceReference(Control.ForegroundProperty, brushKey);
        return icon;
    }

    /// <summary>
    /// Makes <paramref name="button"/> an icon button (TASK-347): a 16 px glyph instead of text, <paramref name="tooltip"/>
    /// naming the action first, and <paramref name="name"/> as its UI Automation name, which screen readers say and the
    /// smoke legs find it by. The glyph has no Foreground of its own, so it takes the button's text colour: white on an
    /// enabled coloured button, the theme's disabled text on a disabled one (<see cref="SetAppearance"/>), WPF-UI's own on
    /// Secondary. Unlike <see cref="Icon"/>, whose glyphs sit beside text in a window's own colour.
    /// </summary>
    public static void SetIcon(Wpf.Ui.Controls.Button button, MaterialIconKind kind, string name, string tooltip, bool struck = false)
    {
        var glyph = new MaterialIcon { Kind = kind, Width = IconSize, Height = IconSize };
        button.Content = struck ? StruckThrough(glyph) : glyph;
        button.ToolTip = tooltip;
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        System.Windows.Automation.AutomationProperties.SetHelpText(button, tooltip);
    }

    private const double IconSize = 16;

    /// <summary>
    /// <paramref name="glyph"/> struck through, as Material's own "off" icons are (TASK-366: Material.Icons has no struck
    /// play glyph): a slash from top left to bottom right, and a gap cut from the glyph on both sides of it, so the two
    /// read apart at 16 px. The slash binds to the glyph's Foreground, so it takes whatever text colour the button gives
    /// the glyph: white, the disabled text, or WPF-UI's own.
    /// </summary>
    private static Grid StruckThrough(MaterialIcon glyph)
    {
        glyph.Clip = StruckGlyphClip;
        var slash = new System.Windows.Shapes.Line
        {
            X1 = SlashInset,
            Y1 = SlashInset,
            X2 = IconSize - SlashInset,
            Y2 = IconSize - SlashInset,
            StrokeThickness = SlashThickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        };
        slash.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding(nameof(Control.Foreground)) { Source = glyph });
        var icon = new Grid { Width = IconSize, Height = IconSize };
        icon.Children.Add(glyph);
        icon.Children.Add(slash);
        return icon;
    }

    private const double SlashInset = 2;
    private const double SlashThickness = 1.75;
    private const double SlashGap = 0.75; // cut from the glyph on each side of the slash: keeps more of a 16 px glyph than 1

    /// <summary>The icon's square, less a band along the slash: the slash's width plus the gap on each side.</summary>
    private static readonly Geometry StruckGlyphClip = BuildStruckGlyphClip();

    private static Geometry BuildStruckGlyphClip()
    {
        var half = SlashThickness / 2 + SlashGap;
        var offset = half / Math.Sqrt(2); // the band's half-width, along the normal (1, -1) of the 45° slash
        var band = new StreamGeometry();
        using (var context = band.Open())
        {
            context.BeginFigure(new Point(-1 + offset, -1 - offset), isFilled: true, isClosed: true);
            context.LineTo(new Point(IconSize + 1 + offset, IconSize + 1 - offset), isStroked: false, isSmoothJoin: false);
            context.LineTo(new Point(IconSize + 1 - offset, IconSize + 1 + offset), isStroked: false, isSmoothJoin: false);
            context.LineTo(new Point(-1 - offset, -1 + offset), isStroked: false, isSmoothJoin: false);
        }
        var clip = Geometry.Combine(new RectangleGeometry(new Rect(0, 0, IconSize, IconSize)), band, GeometryCombineMode.Exclude, null);
        clip.Freeze();
        return clip;
    }

    /// <summary>Creates a wrapping <see cref="TextBlock"/> themed against <c>Rad*Brush</c>.</summary>
    public static TextBlock Text(string content, bool dimmed = false)
    {
        var tb = new TextBlock
        {
            Text = content,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, dimmed ? "RadDimmedForegroundBrush" : "RadForegroundBrush");
        return tb;
    }

    /// <summary>
    /// Creates a plain <see cref="TextBox"/> themed against <c>Rad*Brush</c>. Uses a code-only
    /// <see cref="ControlTemplate"/> (see <see cref="BuildTextBoxTemplate"/>) so the dark-mode
    /// Background paints correctly — the Aero2 template ignores it in favour of
    /// <c>SystemColors.WindowBrush</c>, which Revit's WPF host never updates on theme toggle
    /// (same root cause as the ComboBox fix; see <c>.claude/rules/wpf-templates.md</c>).
    /// </summary>
    public static TextBox TextBox(string? text = null)
    {
        var tb = new TextBox
        {
            Text = text ?? string.Empty,
            MinWidth = 200,
            Padding = new Thickness(4, 3, 4, 3),
            BorderThickness = new Thickness(1),
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        tb.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        tb.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");
        tb.SetResourceReference(Control.BorderBrushProperty, "RadBorderBrush");
        tb.Template = BuildTextBoxTemplate();
        return tb;
    }

    /// <summary>Creates a themed <see cref="ComboBox"/> with the dark-mode-safe template applied.</summary>
    public static ComboBox ThemedComboBox()
    {
        var combo = new ComboBox { MinWidth = 120, Padding = new Thickness(4, 2, 4, 2) };
        ApplyComboBoxTheme(combo);
        return combo;
    }

    // -----------------------------------------------------------------------
    // Dark-mode-safe ScrollBar (TASK-277). Aero2's scrollbar paints from SystemColors, so it stays light in Revit's dark
    // theme. A Pattern B window doesn't take WPF-UI's at window scope (wpf.md), so its scrollbars get this implicit style.
    // It is parsed from XAML because a Track's Thumb and RepeatButtons are property values, which a
    // FrameworkElementFactory cannot express; it names no type outside PresentationFramework and resolves every brush
    // with DynamicResource, so it follows a theme switch.
    // -----------------------------------------------------------------------

    /// <summary>The theme brush a dialog scrollbar's thumb paints with: 3:1 or more on the background in both themes
    /// (WCAG 1.4.11), which RadBorderBrush is not.</summary>
    internal const string ScrollThumbBrushKey = "RadDimmedForegroundBrush";

    /// <summary>Gives every scrollbar in <paramref name="scope"/> the theme's thin track and thumb.</summary>
    internal static void ThemeScrollBars(FrameworkElement scope) => scope.Resources[typeof(ScrollBar)] = BuildScrollBarStyle();

    internal static Style BuildScrollBarStyle() => (Style)XamlReader.Parse(ScrollBarStyleXaml);

    private const string ScrollBarStyleXaml = $$"""
        <Style TargetType="ScrollBar" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Style.Resources>
            <ControlTemplate x:Key="Page" TargetType="RepeatButton"><Border Background="Transparent" /></ControlTemplate>
            <ControlTemplate x:Key="Thumb" TargetType="Thumb">
              <Border x:Name="thumb" CornerRadius="3" Margin="2" Background="{DynamicResource {{ScrollThumbBrushKey}}}" />
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                  <Setter TargetName="thumb" Property="Background" Value="{DynamicResource RadForegroundBrush}" />
                </Trigger>
                <Trigger Property="IsDragging" Value="True">
                  <Setter TargetName="thumb" Property="Background" Value="{DynamicResource RadForegroundBrush}" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
          </Style.Resources>
          <Setter Property="Width" Value="10" />
          <Setter Property="MinWidth" Value="10" />
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Border Background="{DynamicResource RadBackgroundBrush}">
                  <Track x:Name="PART_Track" IsDirectionReversed="True">
                    <Track.DecreaseRepeatButton>
                      <RepeatButton Command="ScrollBar.PageUpCommand" Focusable="False" Template="{StaticResource Page}" />
                    </Track.DecreaseRepeatButton>
                    <Track.Thumb><Thumb Template="{StaticResource Thumb}" /></Track.Thumb>
                    <Track.IncreaseRepeatButton>
                      <RepeatButton Command="ScrollBar.PageDownCommand" Focusable="False" Template="{StaticResource Page}" />
                    </Track.IncreaseRepeatButton>
                  </Track>
                </Border>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
          <Style.Triggers>
            <Trigger Property="Orientation" Value="Horizontal">
              <Setter Property="Width" Value="Auto" />
              <Setter Property="MinWidth" Value="0" />
              <Setter Property="Height" Value="10" />
              <Setter Property="MinHeight" Value="10" />
              <Setter Property="Template">
                <Setter.Value>
                  <ControlTemplate TargetType="ScrollBar">
                    <Border Background="{DynamicResource RadBackgroundBrush}">
                      <Track x:Name="PART_Track">
                        <Track.DecreaseRepeatButton>
                          <RepeatButton Command="ScrollBar.PageLeftCommand" Focusable="False" Template="{StaticResource Page}" />
                        </Track.DecreaseRepeatButton>
                        <Track.Thumb><Thumb Template="{StaticResource Thumb}" /></Track.Thumb>
                        <Track.IncreaseRepeatButton>
                          <RepeatButton Command="ScrollBar.PageRightCommand" Focusable="False" Template="{StaticResource Page}" />
                        </Track.IncreaseRepeatButton>
                      </Track>
                    </Border>
                  </ControlTemplate>
                </Setter.Value>
              </Setter>
            </Trigger>
          </Style.Triggers>
        </Style>
        """;

    // -----------------------------------------------------------------------
    // Dark-mode-safe TextBox template.
    //
    // The Aero2 TextBox template paints its chrome with SystemColors.WindowBrush, which Revit's
    // WPF host never refreshes on theme toggle — so SetResourceReference(Background, …) is ignored
    // and the box renders white in dark mode. This replaces the template with a Border (bound to
    // the control's Background/BorderBrush) wrapping the mandatory PART_ContentHost.
    // -----------------------------------------------------------------------

    internal static ControlTemplate BuildTextBoxTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.Name = "border";
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
        border.SetBinding(Border.BackgroundProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BackgroundProperty) });
        border.SetBinding(Border.BorderBrushProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BorderBrushProperty) });
        border.SetBinding(Border.BorderThicknessProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BorderThicknessProperty) });
        border.SetBinding(Border.PaddingProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.PaddingProperty) });

        // PART_ContentHost is mandatory — WPF hosts the editable text/caret here.
        var host = new FrameworkElementFactory(typeof(ScrollViewer));
        host.Name = "PART_ContentHost";
        host.SetValue(UIElement.FocusableProperty, false);
        host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        border.AppendChild(host);

        var template = new ControlTemplate(typeof(TextBox)) { VisualTree = border };

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5, "border"));
        template.Triggers.Add(disabled);

        // Accent the border while focused (the box has keyboard focus).
        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty,
            new DynamicResourceExtension("RadAccentBrush"), "border"));
        template.Triggers.Add(focused);

        template.Seal();
        return template;
    }

    // -----------------------------------------------------------------------
    // Dark-mode-safe ComboBox template (relocated from OutputWindow so the
    // SelectFromList group drop-down can reuse it). Same SystemColors root cause as above.
    // -----------------------------------------------------------------------

    internal static void ApplyComboBoxTheme(ComboBox combo)
    {
        combo.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        combo.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");
        combo.SetResourceReference(Control.BorderBrushProperty, "RadBorderBrush");
        combo.Template = BuildComboBoxTemplate();
        combo.ItemContainerStyle = BuildComboBoxItemStyle();
    }

    internal static ControlTemplate BuildComboBoxTemplate()
    {
        // Root: Grid (single implicit cell).
        // Layer 0: OuterBorder — visual chrome only; IsHitTestVisible=false so it doesn't
        //          absorb clicks. Contains the DockPanel with arrow + ContentPresenter.
        // Layer 1: ToggleButton — transparent, spans the whole control, handles all clicks
        //          by toggling IsDropDownOpen (same pattern as the Aero2 template).
        // Layer 2: Popup — floats outside the window chrome (zero layout footprint).
        var root = new FrameworkElementFactory(typeof(Grid));

        // Outer border — visual chrome only; click handling is delegated to ToggleButton below
        var outerBorder = new FrameworkElementFactory(typeof(Border));
        outerBorder.Name = "OuterBorder";
        outerBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        outerBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
        outerBorder.SetValue(UIElement.IsHitTestVisibleProperty, false);
        outerBorder.SetBinding(Border.BackgroundProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BackgroundProperty) });
        outerBorder.SetBinding(Border.BorderBrushProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BorderBrushProperty) });

        // DockPanel: arrow glyph (right) + selected-item presenter (fills left).
        // Entire subtree is non-interactive (IsHitTestVisible=false on the parent border above).
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.SetValue(DockPanel.LastChildFillProperty, true);

        var arrowBorder = new FrameworkElementFactory(typeof(Border));
        arrowBorder.Name = "ArrowBorder";
        arrowBorder.SetValue(DockPanel.DockProperty, Dock.Right);
        arrowBorder.SetValue(FrameworkElement.WidthProperty, 18.0);
        arrowBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1, 0, 0, 0));
        arrowBorder.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        arrowBorder.SetBinding(Border.BorderBrushProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.BorderBrushProperty) });

        var arrowGlyph = new FrameworkElementFactory(typeof(TextBlock));
        arrowGlyph.SetValue(TextBlock.TextProperty, "▾");
        arrowGlyph.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        arrowGlyph.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrowGlyph.SetValue(TextBlock.FontSizeProperty, 10.0);
        arrowGlyph.SetBinding(TextBlock.ForegroundProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(Control.ForegroundProperty) });
        arrowBorder.AppendChild(arrowGlyph);

        // ContentPresenter — renders the selected item text
        var contentSite = new FrameworkElementFactory(typeof(ContentPresenter));
        contentSite.Name = "ContentSite";
        contentSite.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentSite.SetValue(ContentPresenter.MarginProperty, new Thickness(6, 2, 2, 2));
        contentSite.SetBinding(ContentPresenter.ContentProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(ComboBox.SelectionBoxItemProperty) });
        contentSite.SetBinding(ContentPresenter.ContentTemplateProperty, new Binding
        { RelativeSource = RelativeSource.TemplatedParent, Path = new PropertyPath(ComboBox.SelectionBoxItemTemplateProperty) });

        dock.AppendChild(arrowBorder);
        dock.AppendChild(contentSite);
        outerBorder.AppendChild(dock);

        // Transparent ToggleButton — the actual click target; sits on top of OuterBorder
        // in Z-order. ClickMode=Press means IsDropDownOpen toggles on mouse-down (not mouse-up),
        // matching the Aero2 ComboBox ToggleButton behaviour.
        var toggleBtnTemplate = new ControlTemplate(typeof(ToggleButton));
        var toggleRect = new FrameworkElementFactory(typeof(Border));
        toggleRect.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        toggleBtnTemplate.VisualTree = toggleRect;
        toggleBtnTemplate.Seal();

        var toggleBtn = new FrameworkElementFactory(typeof(ToggleButton));
        toggleBtn.Name = "ToggleButton";
        toggleBtn.SetValue(Control.TemplateProperty, toggleBtnTemplate);
        toggleBtn.SetValue(ToggleButton.FocusableProperty, false);
        toggleBtn.SetValue(ToggleButton.ClickModeProperty, ClickMode.Press);
        toggleBtn.SetBinding(ToggleButton.IsCheckedProperty, new Binding
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent),
            Path = new PropertyPath(ComboBox.IsDropDownOpenProperty),
            Mode = BindingMode.TwoWay,
        });

        // Popup — named PART_Popup so ComboBox manages IsOpen / keyboard navigation.
        var popup = new FrameworkElementFactory(typeof(Popup));
        popup.Name = "PART_Popup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetBinding(Popup.IsOpenProperty, new Binding
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent),
            Path = new PropertyPath(ComboBox.IsDropDownOpenProperty),
            Mode = BindingMode.TwoWay,
        });
        popup.SetBinding(Popup.PlacementTargetProperty, new Binding
        { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });

        var dropBorder = new FrameworkElementFactory(typeof(Border));
        dropBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        dropBorder.SetResourceReference(Border.BackgroundProperty, "RadBackgroundBrush");
        dropBorder.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");
        dropBorder.SetBinding(FrameworkElement.MinWidthProperty, new Binding
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent),
            Path = new PropertyPath(FrameworkElement.ActualWidthProperty),
        });

        var dropScroll = new FrameworkElementFactory(typeof(ScrollViewer));
        dropScroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        dropScroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        dropScroll.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
        dropScroll.SetBinding(FrameworkElement.MaxHeightProperty, new Binding
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent),
            Path = new PropertyPath(ComboBox.MaxDropDownHeightProperty),
        });
        dropScroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));

        dropBorder.AppendChild(dropScroll);
        popup.AppendChild(dropBorder);

        root.AppendChild(outerBorder);
        root.AppendChild(toggleBtn);
        root.AppendChild(popup);

        var template = new ControlTemplate(typeof(ComboBox)) { VisualTree = root };

        // IsEnabled=false: dim the visual chrome
        var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5, "OuterBorder"));
        template.Triggers.Add(disabledTrigger);

        // IsDropDownOpen=true: shade the arrow border to signal the open state
        var openTrigger = new Trigger { Property = ComboBox.IsDropDownOpenProperty, Value = true };
        openTrigger.Setters.Add(new Setter(Border.BackgroundProperty,
            new DynamicResourceExtension("RadBorderBrush"), "ArrowBorder"));
        template.Triggers.Add(openTrigger);

        template.Seal();
        return template;
    }

    internal static Style BuildComboBoxItemStyle()
    {
        var itemBorder = new FrameworkElementFactory(typeof(Border));
        itemBorder.Name = "ItemBorder";
        itemBorder.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        itemBorder.SetValue(Border.PaddingProperty, new Thickness(6, 3, 6, 3));

        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        itemBorder.AppendChild(cp);

        var itemTemplate = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = itemBorder };

        // IsHighlighted=true: RadBorderBrush hover — avoids SystemColors.HighlightBrush
        var hoverTrigger = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty,
            new DynamicResourceExtension("RadBorderBrush"), "ItemBorder"));
        itemTemplate.Triggers.Add(hoverTrigger);

        itemTemplate.Seal();

        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadForegroundBrush")));
        style.Setters.Add(new Setter(Control.TemplateProperty, itemTemplate));
        style.Seal();

        return style;
    }
}
