using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using RadKit.Revit.Core.Updates;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// A row's release notes (TASK-170, TASK-174): the full text behind a "Show release notes" toggle, collapsed by default,
/// or a dimmed "No release notes". Not an <see cref="Expander"/>: its stock template paints from SystemColors, which
/// Revit's theme never changes (wpf-templates.md).
/// </summary>
internal static class ReleaseNotesView
{
    private const string ShowNotes = "Show release notes";
    private const string HideNotes = "Hide release notes";

    /// <param name="name">The row's name, for the toggle's automation name ("Release notes for {name}").</param>
    /// <param name="controls">One WPF-UI controls dictionary shared by every toggle in the window (TASK-193).</param>
    public static FrameworkElement Build(string? notes, string name, ResourceDictionary controls)
    {
        var panel = new StackPanel();
        if (notes is null)
        {
            panel.Children.Add(DialogChrome.Text(UpdateRow.NoNotes, dimmed: true));
            return panel;
        }

        var text = DialogChrome.Text(notes);
        text.TextWrapping = TextWrapping.Wrap;
        text.Margin = new Thickness(0, 4, 0, 0);
        text.Visibility = Visibility.Collapsed;
        var toggle = DialogChrome.Button(ShowNotes, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 0, controls: controls);
        toggle.Padding = new Thickness(8, 2, 8, 2);
        toggle.HorizontalAlignment = HorizontalAlignment.Left;
        AutomationProperties.SetName(toggle, $"Release notes for {name}");
        toggle.Click += (_, _) =>
        {
            var show = text.Visibility != Visibility.Visible;
            text.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            toggle.Content = show ? HideNotes : ShowNotes;
        };
        panel.Children.Add(toggle);
        panel.Children.Add(text);
        return panel;
    }
}
