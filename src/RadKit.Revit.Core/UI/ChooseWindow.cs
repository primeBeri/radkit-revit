using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Themed, code-only command-link chooser backing <see cref="RadKitUiService.Choose"/> (TASK-087): the prompt, one
/// link per choice (its text, with its detail dimmed beneath), and Cancel. One click chooses; <see cref="ChosenIndex"/>
/// holds the link's index. Holds only strings, so no module type is captured (<c>ui-service.md</c>).
/// </summary>
internal sealed class ChooseWindow : Window
{
    /// <summary>The index of the chosen link, or <see langword="null"/> when the window was cancelled.</summary>
    public int? ChosenIndex { get; private set; }

    /// <summary>
    /// Throws for a null prompt or list, an empty list, or a null choice or choice text, before any window is built. Separate from
    /// the constructor so it can be tested headless: <see cref="RadKitUiService"/> cannot load there.
    /// </summary>
    internal static void CheckArguments(string prompt, IReadOnlyList<UiChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(choices);
        if (choices.Count == 0)
            throw new ArgumentException("Choose needs at least one choice.", nameof(choices));
        for (var i = 0; i < choices.Count; i++)
            if (choices[i]?.Text is null)
                throw new ArgumentException($"Choice {i} is null or has no text.", nameof(choices));
    }

    /// <param name="title">Window title.</param>
    /// <param name="prompt">The question shown above the links.</param>
    /// <param name="choices">The links, in order.</param>
    public ChooseWindow(string title, string prompt, IReadOnlyList<UiChoice> choices)
    {
        CheckArguments(prompt, choices);
        WpfUiControls.Apply(this); // WPF-UI's look for every control below (TASK-375)

        Title = title;
        Width = 440;
        SizeToContent = SizeToContent.Height;
        MinHeight = 150;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        DialogChrome.ThemeScrollBars(this); // Aero2's scrollbar stays light in the dark theme (TASK-277)
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1) };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var dock = new DockPanel { LastChildFill = true, Margin = new Thickness(16) };

        var promptText = DialogChrome.Text(prompt);
        promptText.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(promptText, Dock.Top);
        dock.Children.Add(promptText);

        var buttonBar = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(buttonBar, Dock.Bottom);
        var cancelBtn = DialogChrome.Button("Cancel", Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
        cancelBtn.IsCancel = true; // the cancel button; Escape itself is handled in PreviewKeyDown below
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        DockPanel.SetDock(cancelBtn, Dock.Right);
        buttonBar.Children.Add(cancelBtn);
        dock.Children.Add(buttonBar);

        var links = new StackPanel();
        for (var i = 0; i < choices.Count; i++)
            links.Children.Add(CommandLink(choices[i], i));
        // A long list scrolls rather than growing the window past the screen. WPF's own scroll template, not WPF-UI's,
        // which lays the bar over the links: this window's themed bar is opaque (TASK-375, wpf-templates.md).
        var scroll = new ScrollViewer
        {
            Content = links,
            MaxHeight = 420,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        DialogChrome.KeepOwnLook(scroll);
        dock.Children.Add(scroll);

        outer.Child = dock;
        Content = outer;

        // CheckArguments guarantees a first link. Enter or Space picks it, as in a TaskDialog.
        Loaded += (_, _) => links.Children[0].Focus();
        PreviewKeyDown += (_, e) => // as AlertWindow and AskValueWindow do, beside Cancel's IsCancel
        {
            if (e.Key == Key.Escape) { e.Handled = true; DialogResult = false; Close(); }
        };
    }

    private Wpf.Ui.Controls.Button CommandLink(UiChoice choice, int index)
    {
        var link = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 0);
        link.HorizontalAlignment = HorizontalAlignment.Stretch;
        link.HorizontalContentAlignment = HorizontalAlignment.Left;
        link.Padding = new Thickness(12, 8, 12, 8);
        link.Margin = new Thickness(0, 0, 0, 6);

        var text = DialogChrome.Text(choice.Text);
        text.FontWeight = FontWeights.SemiBold;
        var content = new StackPanel();
        content.Children.Add(text);
        if (!string.IsNullOrEmpty(choice.Detail))
        {
            var detail = DialogChrome.Text(choice.Detail, dimmed: true);
            detail.Margin = new Thickness(0, 2, 0, 0);
            content.Children.Add(detail);
        }
        link.Content = content;
        // The content is a panel, so UI Automation (screen readers, the smoke legs) needs the name set (wpf.md).
        AutomationProperties.SetName(link, choice.Text);

        link.Click += (_, _) =>
        {
            ChosenIndex = index;
            DialogResult = true;
            Close();
        };
        return link;
    }
}
