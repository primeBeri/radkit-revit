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
/// Small factory helpers shared by the code-only RAD·kit windows. Every Core window takes WPF-UI's controls dictionary
/// at window scope (<see cref="WpfUiControls.Apply"/>, TASK-375), so these controls take WPF-UI's look from there; none
/// merges a dictionary of its own. See <c>.claude/rules/wpf.md</c>.
/// </summary>
internal static class DialogChrome
{
    /// <summary>
    /// Shows <paramref name="window"/> modally: every Core dialog opens through here (TASK-393). A fault inside the
    /// dialog's frame escapes <c>ShowDialog</c> but leaves the window open, where its next layout pass can throw again
    /// on Revit's dispatcher with no handler, which ends Revit (TASK-392). So the window is closed first, and the fault
    /// goes on to the command, which reports it.
    /// </summary>
    internal static bool? ShowModal(Window window)
    {
        try
        {
            return window.ShowDialog();
        }
        catch
        {
            CloseAfterFault(window);
            throw;
        }
    }

    private static void CloseAfterFault(Window window)
    {
        try
        {
            window.Close();
        }
        catch (InvalidOperationException)
        {
            // Already closing: the dialog's own fault is the one the command reports.
        }
    }

    /// <summary>
    /// Creates a WPF-UI button. It takes its template from its window's WPF-UI dictionary: a dictionary per button was
    /// most of the 21 s that 2,000 selection rows took to open (TASK-193).
    /// </summary>
    public static Wpf.Ui.Controls.Button Button(string content, Wpf.Ui.Controls.ControlAppearance appearance, int minWidth = 80)
    {
        var btn = new Wpf.Ui.Controls.Button
        {
            Content = content,
            MinWidth = minWidth,
        };
        SetAppearance(btn, appearance);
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
    /// Creates a <see cref="Wpf.Ui.Controls.ControlAppearance.Secondary"/> toolbar button, shared by
    /// <see cref="OutputPane"/> and the Log tab (TASK-30). Do <b>not</b> use
    /// <see cref="Wpf.Ui.Controls.ControlAppearance.Primary"/> — the accent palette is unseeded in Revit's host (see
    /// <c>.claude/rules/wpf.md</c>).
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
    /// Creates an editable <see cref="TextBox"/> in the window's colours. It takes WPF-UI's template from its window
    /// (TASK-375), which paints the Background it is given; Aero2's ignored it for <c>SystemColors.WindowBrush</c>.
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
        return tb;
    }

    /// <summary>Creates a <see cref="ComboBox"/> in the window's colours, with WPF-UI's template.</summary>
    public static ComboBox ThemedComboBox()
    {
        var combo = new ComboBox { MinWidth = 120, Padding = new Thickness(4, 2, 4, 2) };
        ApplyComboBoxTheme(combo);
        return combo;
    }

    // -----------------------------------------------------------------------
    // Dark-mode-safe ScrollBar (TASK-277). Aero2's scrollbar paints from SystemColors, so it stays light in Revit's dark
    // theme. The selection and choice dialogs keep this thin bar under WPF-UI (TASK-375): a key in the window's own
    // resources wins over the WPF-UI dictionary merged into them.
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
    // ComboBox colours. WPF-UI's template (from the window, TASK-375) paints them; Aero2's painted SystemColors, which
    // Revit never updates on a theme switch.
    // -----------------------------------------------------------------------

    internal static void ApplyComboBoxTheme(ComboBox combo)
    {
        combo.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        combo.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");
        combo.SetResourceReference(Control.BorderBrushProperty, "RadBorderBrush");
    }

    // -----------------------------------------------------------------------
    // Compact check boxes (TASK-375). WPF-UI's is a 20 px box in a 32 px-high control, which made a selection row 38 px
    // where Aero2's was 22: the owner chose WPF-UI's look with today's density (artifacts/task-375, third column).
    // -----------------------------------------------------------------------

    /// <summary>The compact box's side and its tick, against WPF-UI's 20 and 13.</summary>
    internal const double CompactCheckBoxSize = 16, CompactCheckGlyphSize = 11;

    /// <summary>Makes every WPF-UI check box in <paramref name="scope"/> a 16 px box with an 11 px tick. WPF-UI reads
    /// these sizes as dynamic resources, so a key here wins over its dictionary's.</summary>
    internal static void UseCompactCheckBoxes(FrameworkElement scope)
    {
        scope.Resources["CheckBoxWidth"] = CompactCheckBoxSize;
        scope.Resources["CheckBoxHeight"] = CompactCheckBoxSize;
        scope.Resources["CheckBoxIconSize"] = CompactCheckGlyphSize;
    }

    /// <summary>
    /// A check box for a list row, with no content of its own (the row's label sits beside it): no minimum height or
    /// width and no padding, so the row keeps its own height, and 6 px to the label. Set here, on the control: a local
    /// value outranks the template's trigger that gives a content-less check box a 30 px minimum width.
    /// <para>It takes <paramref name="window"/>'s WPF-UI style as a local value (TASK-392): a box a list removes leaves the
    /// window, and with only the implicit style it would drop WPF-UI's template on the way out, whose held tick animation
    /// on <c>Tag</c> then throws and, on Revit's dispatcher, ends Revit. Null when the window's merge failed: Aero2's
    /// template has no animation.</para>
    /// </summary>
    internal static CheckBox ListCheckBox(FrameworkElement window)
    {
        var check = new CheckBox
        {
            Style = window.TryFindResource(typeof(CheckBox)) as Style,
            MinHeight = 0,
            MinWidth = 0,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        check.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        return check;
    }

    // -----------------------------------------------------------------------
    // Read-only views keep their own look (TASK-375): WPF-UI styles a TextBox, RichTextBox or DataGrid as an input.
    // -----------------------------------------------------------------------

    /// <summary>
    /// Keeps <paramref name="view"/> out of its window's WPF-UI styles: an explicit empty style replaces the implicit
    /// one, so the control has WPF's own template and the values set on it. For read-only text (a selectable label, the
    /// Output pane) and the Log grid, which WPF-UI would draw as input boxes.
    /// </summary>
    internal static void KeepOwnLook(Control view) => view.Style = new Style(view.GetType());
}
