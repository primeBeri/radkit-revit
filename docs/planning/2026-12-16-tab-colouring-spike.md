# Tab Colouring spike (TASK-350.04), 2026-12-16

pyRevit's Toggles › Tab Colouring colours Revit's document tabs, one colour per open document. This spike answers two
questions for the RAD·kit port:

- Can a RAD·kit module, loaded in its collectible ALC, hook Revit's document tabs on 2025, 2026 and 2027?
- Can it undo the hook on unload without pinning that ALC?

It also sets out where the command's settings could live. That is a product decision, for the owner.

## How pyRevit does it

Read from pyRevit's source (`pyrevitlib/pyrevit/revit/tabs.py`, and `dev/pyRevitLabs.PyRevit.Runtime/EventHandling.cs` and
`DocumentTabLocator.cs`, GPL v3).

- **Finding the tabs.**
  - It takes `HwndSource.FromHwnd(uiApp.MainWindowHandle).RootVisual`, which is a `UIFramework.MainWindow`.
  - From there it walks to AvalonDock's `LayoutDocumentPaneGroupControl` and takes the `TabItem`s below it.
- **Matching a tab to its document.**
  - A tab's document is its native MFC document pointer: `((MFCMDIFrameHost)((MFCMDIChildFrameControl)((LayoutDocument)tab.Content).Content).Content).document`.
  - The API document is matched through `Document.getMFCDoc().GetPointerValue()`, both non-public and reached by reflection.
  - It matches on identity, never on the title, since two documents can share one.
- **Colouring.**
  - Each tab gets a new `Style` based on its own: `new Style(typeof(TabItem), tab.Style)`.
  - The new style holds setters for `BorderBrush`, `BorderThickness` and, for the fill styles, `Background`, plus `IsSelected` and `IsMouseOver` triggers.
  - The original style of each tab is kept, so it can be put back.
- **When it runs.**
  - Subscriptions: `DocumentOpened`, `DocumentCreated`, `DocumentClosed`, and the AvalonDock `DockingManager.LayoutUpdated`.
  - A cheap string of tab identities skips the work when nothing changed.
- **Settings.**
  - Stored in pyRevit's central user config, section `[tabcoloring]`:
    - `sort_colorize_docs`;
    - `tabstyle_index` and `family_tabstyle_index`, chosen from 9 styles (top bar light to heavier, border light to heavier, background fill);
    - `tab_colors`: the ordered colours;
    - `tab_filtercolors`: a colour per title regex.
  - They are edited in pyRevit's central Settings window. The toggle button itself only switches colouring on and off.

## The spike

A throwaway module, kept outside the repository: its source is below. It needs no reference to UIFramework or
AvalonDock.

- It finds the tab group by type name, using the WPF base types only.
- It hooks `UIElement.LayoutUpdated` on the main window's root. That is a base WPF event, raised after any layout pass.
- It gives each tab a Style based on its own, with a 3 px Signal Yellow top bar.
- It reads each tab's native document id by reflection, along pyRevit's path.
- `OnUnload` unsubscribes and puts every original Style back.

It was run by script on each year, with no rvt-mcp in those sessions (TASK-154):
1. Start Revit on a scratch model.
2. Capture the window with PrintWindow.
3. In Module Management, sort by name and press the spike row's **Disable**.
4. Read the log, then capture again.
5. Remove the spike, and restore the disabled-modules file.

| Year | Main window root | Tab found and coloured | Document id read | Disable restores the tab | ALC |
|---|---|---|---|---|---|
| 2025.5 | `UIFramework.MainWindow` | yes (header `LayoutDocument`) | yes | yes | collected: row Disabled, no "did not unload" |
| 2026.5 | `UIFramework.MainWindow` | yes | yes | yes | collected |
| 2027.3 | `UIFramework.MainWindow` | yes | yes | yes | collected |

So the hook works on every supported year, and undoing it leaves the module unloadable. Holding `TabItem`s, the root
element and a handler on Revit's tree pins nothing once `OnUnload` drops them. A `Style` and its `Setter`s are WPF types
holding WPF values (a frozen brush, a `Thickness`), so WPF keeps no module type alive through them.

Captures (`artifacts\task-350-04\` in the owner's checkout, not committed): `{year}-1-coloured-zoom.png` shows the bar,
`{year}-2-restored-zoom.png` shows Revit's own tab again. 2026 ran in the Light theme, 2025 and 2027 in Dark, so the bar was seen on both.

### What the port must add beyond the spike

- **One colour per document**, assigned in tab order and freed when a document closes, as pyRevit's rule slots do.
  Match tabs by the native document id. Map an API `Document` to it through `getMFCDoc`, behind a guard: these are
  non-public members, so a missing member logs once and turns colouring off, rather than throwing on every layout pass.
- **Throttling.** `LayoutUpdated` fires on every layout pass in Revit. The spike caches the tab group and walks only below
  it. The port should also skip a pass whose tab set is unchanged, as pyRevit does.
- **pyRevit's triggers.** Styles that change the fill or the selected tab's look need `IsSelected` and `IsMouseOver`
  triggers. A base style's triggers outrank the derived style's plain setters.
- **Unload and reload.** `OnUnload` must run the restore on Revit's UI thread, which is where RAD·kit calls it.
  A reload must not stack styles: the old copy restores first, then the new copy stores Revit's own style.
- **Theme.** The colours sit on Revit's tab chrome in both UI themes. Check the bar and fill styles against the dark
  theme too.

## Where settings live: the options (AC#1, decision-033, accepted: B)

Tab Colouring has about five settings, listed above. The question is wider than this one command: where do a module's
and a command's settings live in v1?

| Option | What it means | For | Against |
|---|---|---|---|
| **A. Per command** | Each command that has options opens its own small window, e.g. a "Tab Colouring Settings…" button next to the toggle. | Self-contained; nothing new in Core or the SDK. | Every module builds its own windows; settings are scattered across buttons. |
| **B. The module's settings, through the SDK** | The family keeps one settings object per module (`GetSettings<T>`/`SaveSettings<T>`, shipped, documented in `module-settings.md`), edited by a settings command the module provides. | Storage exists and is tested; one file per module, shared across years; a later central window can edit the same objects. | Each module still builds its own editing window. |
| **C. A central RAD·kit settings window** | Core hosts one Settings window, and modules contribute pages to it. | One place for users, as pyRevit's Settings window is. | A new SDK contract and a Core window. Today it is post-v1 (m-5), and a contract added before 1.0 is frozen for 1.x. |

**Recommendation** (decision-033; the owner accepted B on 2026-12-16): for v1, B's storage with A's surface. The pyRevit module stores Tab Colouring's options with
`GetSettings<T>`, and offers a "Tab Colouring Settings…" command beside the toggle. Nothing new enters the SDK before the
1.x freeze. C stays post-v1 and can later present the same settings objects without moving them.

## Gaps found

- **No toggle button in `module.huml`.** pyRevit shows a toggle's state on its icon. RAD·kit has `push`, `pulldown`,
  `split-button`, `stack`, `resource-link`, `separator` and `slideout`, and gives a module no way to change its button's
  icon or text from code. The port can work without it: the command's tooltip says on or off, and the Output window says
  so on each press. But a visible state needs either a `toggle` type or an SDK call. Logged as TASK-359.
- **Non-public Revit members.** `Document.getMFCDoc` and the UIFramework/AvalonDock types are internal to Revit and can
  change in any update. The port needs a guard and a log line, and an in-Revit check on each supported year at each RC.

## The spike's source

`src/modules/TabColourSpike/TabColourSpike.cs`. Its csproj was AlphaModule's with `<UseWPF>true</UseWPF>`. Its
`module.huml` had no ribbon.

```csharp
public sealed class TabColourSpikeModule : IRadKitModule
{
    private static readonly Brush Bar = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xC9, 0x33)));
    private IRadKitLogger? _log;
    private UIElement? _root;
    private EventHandler? _onLayout;
    private readonly Dictionary<TabItem, Style?> _original = new();
    private DependencyObject? _group;

    public void OnLoad(IRadKitServiceProvider services) => _log = services.GetLogger();

    public void OnRevitStartup(object application) => RevitHost.WhenReady(application, Hook, _log!);

    private void Hook(UIApplication uiApp)
    {
        _root = HwndSource.FromHwnd(uiApp.MainWindowHandle)?.RootVisual as UIElement; // UIFramework.MainWindow
        if (_root is null) return;
        _onLayout = (_, _) => Colour();
        _root.LayoutUpdated += _onLayout;
        Colour();
    }

    private void Colour()
    {
        if (_group is null || !IsConnected(_group))
            _group = FindFirst(_root!, "LayoutDocumentPaneGroupControl"); // AvalonDock, by name: no reference
        if (_group is null) return;
        foreach (var tab in Descendants<TabItem>(_group))
        {
            if (_original.ContainsKey(tab)) continue;
            _original[tab] = tab.Style;
            var style = new Style(typeof(TabItem), tab.Style);
            style.Setters.Add(new Setter(Control.BorderBrushProperty, Bar));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 3, 0, 0)));
            style.Seal();
            tab.Style = style;
        }
    }

    public void OnUnload()
    {
        if (_root is not null && _onLayout is not null) _root.LayoutUpdated -= _onLayout;
        foreach (var (tab, style) in _original)
            if (style is null) tab.ClearValue(FrameworkElement.StyleProperty); else tab.Style = style;
        _original.Clear();
        _onLayout = null; _root = null; _group = null;
    }

    // DocumentId(tab): tab.Content.Content.Content, then its "document" member (IntPtr), by reflection.
    // FindFirst / Descendants: VisualTreeHelper walks; IsConnected: PresentationSource.FromVisual(v) is not null.
}
```

## What changed in the backlog

- **decision-033** (accepted, B, 2026-12-16): where module and command settings live in v1, with the options above.
- **TASK-350.05** (the port): it now depends on this spike, its description names the findings, and it gains four ACs:
  - one colour per document, matched by native identity;
  - the on or off state persisted and said, with no toggle button type;
  - a guard on the non-public members;
  - no work on an unchanged layout pass.
- **TASK-359**: a ribbon toggle state for modules.
