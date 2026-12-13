using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using RadKit.Revit.SDK;

namespace BetaModule;

/// <summary>
/// Builds Beta's info window: a plain <see cref="Window"/> composed in code, never a subclass of a WPF type.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why not <c>class BetaWindow : Window</c>:</b> WPF caches every <see cref="DependencyObject"/> class it has shown
/// for the rest of the process (TASK-312). A window class defined in the module's assembly keeps the module loaded until
/// Revit restarts, so an in-session update or reload of the module is staged for a restart instead. A plain
/// <see cref="Window"/> is WPF's own type, so nothing of the module's is cached.
/// </para>
/// <para>
/// <b>Why no XAML:</b> WPF resolves pack URIs (<c>/BetaModule;component/BetaWindow.xaml</c>) only for assemblies in
/// the default context, and a module runs in a collectible one, so <c>InitializeComponent()</c> would throw
/// "Cannot locate resource".
/// </para>
/// <para>
/// <b>Handlers, and a binding to a view model that reports its changes:</b> the Refresh button's Click handler, the
/// window's Loaded handler and the <c>Refreshed</c> and <c>Count</c> rows' bindings to <see cref="BetaInfoViewModel"/> are
/// module code on purpose. Smoke leg 312-1 clicks Refresh, then updates the module in session, proving they let it
/// unload: RAD·kit clears WPF's binding-engine cache of the module's types before the unload (TASK-327). Only this form
/// of binding is safe: a source that doesn't implement <c>INotifyPropertyChanged</c>, or a property of a module type
/// (an enum, say), keeps the module loaded until Revit restarts (wpf.md).
/// </para>
/// </remarks>
internal static class BetaWindow
{
    public static Window Create(string name, string version, string id, string guid, IRadKitLogger? log)
    {
        var window = new Window
        {
            Title         = "Beta Module Info",
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode    = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar = false,
            MinWidth      = 300,
        };
        window.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");

        var border = new Border
        {
            Padding         = new Thickness(16),
            BorderThickness = new Thickness(1),
        };
        border.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        AddRow(grid, 0, "Name",    name);
        AddRow(grid, 1, "Version", version);
        AddRow(grid, 2, "ID",      id);
        AddRow(grid, 3, "GUID",    guid);

        var viewModel = new BetaInfoViewModel();
        var refreshedRow = AddRow(grid, 4, "Refreshed", string.Empty);
        refreshedRow.SetBinding(TextBlock.TextProperty, new Binding(nameof(BetaInfoViewModel.Refreshed)) { Source = viewModel });
        var countRow = AddRow(grid, 5, "Count", string.Empty);
        countRow.SetBinding(TextBlock.TextProperty, new Binding(nameof(BetaInfoViewModel.Count)) { Source = viewModel });

        // IsDefault: Enter clicks it, which is how smoke leg 312-1 clicks it without UI Automation.
        var refresh = new Button { Content = "Refresh", IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        refresh.Click += (_, _) =>
        {
            viewModel.Refresh();
            // What the bound row shows, not the view model: smoke leg 312-1 matches it, so a binding that silently
            // failed (and so cached nothing) fails the leg instead of passing it vacuously.
            log?.Info("Beta info window refreshed {Count} time(s); the bound Count row shows {Shown}", viewModel.Count, countRow.Text);
        };
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 80 };
        close.Click += (_, _) => window.Close();
        var buttons = new StackPanel
        {
            Orientation         = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin              = new Thickness(0, 16, 0, 0),
        };
        buttons.Children.Add(refresh);
        buttons.Children.Add(close);

        var content = new StackPanel();
        content.Children.Add(grid);
        content.Children.Add(buttons);
        border.Child   = content;
        window.Content = border;
        window.Loaded += (_, _) => viewModel.Refresh();
        return window;
    }

    private static TextBlock AddRow(Grid grid, int rowIndex, string label, string value)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        if (rowIndex > 0)
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });

        int gridRow = rowIndex > 0 ? rowIndex * 2 : 0;

        var labelBlock = new TextBlock { Text = label, FontWeight = FontWeights.SemiBold };
        var valueBlock = new TextBlock { Text = value };
        labelBlock.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");
        valueBlock.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        Grid.SetRow(labelBlock, gridRow);
        Grid.SetColumn(labelBlock, 0);
        Grid.SetRow(valueBlock, gridRow);
        Grid.SetColumn(valueBlock, 2);

        grid.Children.Add(labelBlock);
        grid.Children.Add(valueBlock);
        return valueBlock;
    }
}

