using System.Windows;

namespace RadKit.Revit.Core.Icons;

/// <summary>
/// TASK-298: seeds WPF-UI's <c>DefaultIconFontSize</c> at application scope. WPF-UI's <c>FontIcon</c> constructor (every
/// <c>SymbolIcon</c>: a ScrollBar's arrows, a ComboBox's chevron, a TextBox's clear button) reads it from
/// <c>Application.Current.Resources</c>, while RAD·kit merges the controls dictionary that holds it at window scope only
/// (wpf.md, split scope). Missing, the first such icon throws inside layout and Revit ends. One plain value, no implicit
/// style, so Revit's own controls are untouched. Names no Revit type: headless-tested.
/// </summary>
internal static class WpfUiIconFontSize
{
    public const string Key = "DefaultIconFontSize";

    /// <summary>WPF-UI 4.3's own value (<c>Resources/Wpf.Ui.xaml</c>); a test fails if a WPF-UI update changes it.</summary>
    public static readonly object Value = 16.0;

    /// <summary>Adds the key to <paramref name="appResources"/> unless something (another add-in) already set it.</summary>
    public static void Ensure(ResourceDictionary appResources)
    {
        if (!appResources.Contains(Key))
            appResources[Key] = Value;
    }
}
