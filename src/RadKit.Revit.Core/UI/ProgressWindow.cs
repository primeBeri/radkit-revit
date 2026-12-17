using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Themed, code-only progress window: modeless, driven by <see cref="ProgressScope"/> (PyRevit
/// <c>forms.ProgressBar</c> equivalent), or modal around background work through <see cref="ModalProgress"/>.
/// Esc presses Cancel when there is one.
/// </summary>
internal sealed class ProgressWindow : Window
{
    private readonly ProgressBar _bar;
    private readonly TextBlock _caption;
    private readonly TextBlock _count;

    /// <summary>Raised when the user clicks the Cancel button (only present when cancellable).</summary>
    public event Action? CancelRequested;

    public ProgressWindow(string title, bool cancellable, bool indeterminate)
    {
        WpfUiControls.Apply(this); // WPF-UI's look for every control below (TASK-375)
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1) };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var panel = new StackPanel { Margin = new Thickness(16) };

        _caption = DialogChrome.Text(title);
        _caption.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(_caption);

        _bar = new ProgressBar
        {
            Height = 18,
            Minimum = 0,
            Maximum = 1,
            IsIndeterminate = indeterminate,
        };
        _bar.SetResourceReference(ForegroundProperty, "RadAccentBrush");
        _bar.SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        _bar.SetResourceReference(BorderBrushProperty, "RadBorderBrush");
        panel.Children.Add(_bar);

        _count = DialogChrome.Text(string.Empty, dimmed: true);
        _count.Margin = new Thickness(0, 6, 0, 0);
        _count.Visibility = indeterminate ? Visibility.Collapsed : Visibility.Visible;
        panel.Children.Add(_count);

        if (cancellable)
        {
            var cancelBtn = DialogChrome.Button("Cancel", Wpf.Ui.Controls.ControlAppearance.Caution, 80);
            cancelBtn.HorizontalAlignment = HorizontalAlignment.Right;
            cancelBtn.Margin = new Thickness(0, 12, 0, 0);
            cancelBtn.IsCancel = true;
            cancelBtn.Click += (_, _) => { cancelBtn.IsEnabled = false; CancelRequested?.Invoke(); };
            panel.Children.Add(cancelBtn);
        }

        outer.Child = panel;
        Content = outer;
    }

    /// <summary>Shows <paramref name="status"/> under the bar, and fills the bar to <paramref name="fraction"/> (0 to 1;
    /// null runs it indeterminate).</summary>
    public void SetStatus(string status, double? fraction)
    {
        _bar.IsIndeterminate = fraction is null;
        _bar.Maximum = 1;
        _bar.Value = Math.Clamp(fraction ?? 0, 0, 1);
        _count.Text = status;
        _count.Visibility = Visibility.Visible;
    }

    /// <summary>Updates the determinate bar and the "value/max" caption.</summary>
    public void SetProgress(int value, int max)
    {
        if (_bar.IsIndeterminate) return;
        _bar.Maximum = max;
        _bar.Value = value;
        _count.Text = value.ToString(CultureInfo.InvariantCulture) + " / "
                     + max.ToString(CultureInfo.InvariantCulture);
    }
}
