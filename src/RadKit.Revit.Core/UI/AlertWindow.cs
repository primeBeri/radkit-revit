using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Themed, code-only message dialog backing <see cref="RadKitUiService.Alert"/> (single button)
/// and <see cref="RadKitUiService.Confirm"/> (confirm + cancel). <c>DialogResult</c> is
/// <see langword="true"/> when the confirm button is clicked.
/// </summary>
internal sealed class AlertWindow : Window
{
    /// <param name="message">The message body.</param>
    /// <param name="title">Window title.</param>
    /// <param name="okText">Text of the confirm/dismiss button.</param>
    /// <param name="cancelText">When non-null, adds a cancel button (confirm mode).</param>
    public AlertWindow(string message, string title, string okText, string? cancelText)
    {
        WpfUiControls.Apply(this); // WPF-UI's look for every control below (TASK-375)
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        MinHeight = 140;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1) };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var dock = new DockPanel { LastChildFill = true, Margin = new Thickness(16) };

        var buttonBar = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(buttonBar, Dock.Bottom);

        var okBtn = DialogChrome.Button(okText, Wpf.Ui.Controls.ControlAppearance.Info, 88);
        okBtn.Margin = new Thickness(6, 0, 0, 0);
        okBtn.IsDefault = true;
        okBtn.Click += (_, _) => { DialogResult = true; Close(); };
        DockPanel.SetDock(okBtn, Dock.Right);

        if (cancelText is not null)
        {
            var cancelBtn = DialogChrome.Button(cancelText, Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
            cancelBtn.Margin = new Thickness(6, 0, 0, 0);
            cancelBtn.IsCancel = true;
            cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
            // Add OK first so it docks rightmost, then Cancel to its left.
            buttonBar.Children.Add(okBtn);
            DockPanel.SetDock(cancelBtn, Dock.Right);
            buttonBar.Children.Add(cancelBtn);
        }
        else
        {
            buttonBar.Children.Add(okBtn);
        }

        dock.Children.Add(buttonBar);

        var body = DialogChrome.Text(message);
        dock.Children.Add(body);

        outer.Child = dock;
        Content = outer;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { DialogResult = false; Close(); }
        };
    }
}
