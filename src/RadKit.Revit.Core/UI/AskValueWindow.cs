using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Themed, code-only single-input dialog backing <see cref="RadKitUiService.AskForString"/> and
/// <see cref="RadKitUiService.AskForNumber"/>. The caller supplies the input control (a TextBox,
/// a Slider panel, …) and reads its value after a <see langword="true"/> <c>DialogResult</c>.
/// </summary>
internal sealed class AskValueWindow : Window
{
    /// <param name="title">Window title.</param>
    /// <param name="prompt">Optional prompt shown above the input.</param>
    /// <param name="input">The input control whose value the caller reads on OK.</param>
    public AskValueWindow(string title, string? prompt, FrameworkElement input)
    {
        WpfUiControls.Apply(this); // WPF-UI's look for every control below (TASK-375)
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        MinHeight = 150;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1) };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var dock = new DockPanel { LastChildFill = true, Margin = new Thickness(16) };

        if (!string.IsNullOrEmpty(prompt))
        {
            var promptText = DialogChrome.Text(prompt!);
            promptText.Margin = new Thickness(0, 0, 0, 10);
            DockPanel.SetDock(promptText, Dock.Top);
            dock.Children.Add(promptText);
        }

        var buttonBar = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(buttonBar, Dock.Bottom);

        var okBtn = DialogChrome.Button("OK", Wpf.Ui.Controls.ControlAppearance.Info, 88);
        okBtn.Margin = new Thickness(6, 0, 0, 0);
        okBtn.IsDefault = true;
        okBtn.Click += (_, _) => { DialogResult = true; Close(); };
        var cancelBtn = DialogChrome.Button("Cancel", Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
        cancelBtn.Margin = new Thickness(6, 0, 0, 0);
        cancelBtn.IsCancel = true;
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        DockPanel.SetDock(okBtn, Dock.Right);
        buttonBar.Children.Add(okBtn);
        DockPanel.SetDock(cancelBtn, Dock.Right);
        buttonBar.Children.Add(cancelBtn);

        dock.Children.Add(buttonBar);

        input.VerticalAlignment = VerticalAlignment.Top;
        dock.Children.Add(input);

        outer.Child = dock;
        Content = outer;

        Loaded += (_, _) => { input.Focus(); Keyboard.Focus(input); };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { DialogResult = false; Close(); }
        };
    }
}
