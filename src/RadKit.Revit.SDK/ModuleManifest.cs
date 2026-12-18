using System;
using System.Collections.Generic;
using System.IO;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.SDK;

/// <summary>
/// Strongly-typed model for a module's <c>module.huml</c> manifest.
/// Populated by Huml.Net in Core using <c>HumlNamingPolicy.KebabCase</c>
/// (which maps HUML keys like <c>entry-type</c> to C# properties like <c>EntryType</c>).
/// All properties use <c>{ get; set; }</c>. Huml.Net populates <c>init</c>-only setters since 0.2.0-rc.1, but these
/// setters are public API frozen at 1.0: changing one to <c>init</c> breaks modules that set it.
/// </summary>
public class ModuleManifest
{
    /// <summary>
    /// Unique module identifier (GUID). Never changes across versions. Primary deduplication key.
    /// <para><b>Failure mode: hard-fail.</b> Identity field — a malformed value cannot be safely
    /// defaulted (which module would it become?). A bad GUID string fails the parse, with an error naming the value,
    /// and aborts the whole module's load (no safe default exists).</para>
    /// </summary>
    public System.Guid Guid { get; set; }

    /// <summary>
    /// Human-readable dot-separated label (e.g., <c>acme.roomsync</c>). Used for logging and display.
    /// <para><b>Failure mode: hard-fail.</b> Identity field, enforced non-blank by <see cref="Validate"/>.</para>
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Display name shown in the Revit ribbon and module store.
    /// <para><b>Failure mode: n/a (cosmetic string).</b> Cannot fail deserialization; an empty value
    /// just displays as blank.</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Short description of the module's purpose.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Semantic version string (e.g., <c>1.2.0</c>): displayed as-is, and the key update checks compare.
    /// <para><b>Failure mode: soft-fail.</b> A value that is not a semantic version still loads, with a
    /// warning naming the module: update checks cannot compare it and skip the module.</para>
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Release maturity level (Development / Beta / Production).
    /// <para><b>Failure mode: soft-fail.</b> Advisory label used for display/store
    /// filtering only — an unrecognised value logs a warning and falls back to
    /// <see cref="ModuleStatus.Development"/> via the shared
    /// <c>LenientEnumConverterFactory</c>/<c>LenientEnumConverter&lt;TEnum&gt;</c>
    /// (<c>RadKit.Revit.Core.Loader</c>), rather than aborting the module's load.</para>
    /// </summary>
    public ModuleStatus Status { get; set; }

    /// <summary>
    /// Module author name or organisation.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// Optional discipline grouping tag (e.g., <c>Architecture</c>). Used for store filtering.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? Discipline { get; set; }

    /// <summary>
    /// Minimum RAD·kit Core version required (semantic version string, e.g., <c>0.9.0</c>;
    /// short forms like <c>1.0</c> and prerelease tags are accepted).
    /// <para><b>Failure mode: hard-fail.</b> Enforced at load by Core's
    /// <c>ModuleCompatibilityGate</c> (called from <c>ModuleLoader.LoadModule</c> after
    /// <see cref="Validate"/>): an unsatisfied or malformed value lands the module in Error with a
    /// message naming both versions. Deliberately not part of <see cref="Validate"/> — that method
    /// checks manifest <em>shape</em> only; environment comparisons (installed Core version,
    /// running Revit year) live in the loader gate. See <c>docs/conventions/versioning.md</c>.</para>
    /// </summary>
    public string MinCoreVersion { get; set; } = string.Empty;

    /// <summary>
    /// Minimum supported Revit year (e.g., <c>2025</c>). Omit (0) for "no lower bound".
    /// <para><b>Failure mode: hard-fail.</b> Compatibility gate — silently defaulting a wrong
    /// version could load a module against an unsupported Revit API surface. Enforced at load by
    /// Core's <c>ModuleCompatibilityGate</c> against the running Revit year.</para>
    /// </summary>
    public int MinRevitVersion { get; set; }

    /// <summary>
    /// Maximum supported Revit year (e.g., <c>2026</c>). Omit for "this version and newer".
    /// <para><b>Failure mode: hard-fail (same rationale and mechanism as
    /// <see cref="MinRevitVersion"/>).</b></para>
    /// </summary>
    public int? MaxRevitVersion { get; set; }

    /// <summary>
    /// DLL filename (e.g., <c>RadKit.Revit.Modules.Architecture.RoomSync.dll</c>).
    /// <para><b>Failure mode: hard-fail.</b> Identity field; enforced non-blank and path-safe (no
    /// traversal) by <see cref="Validate"/>.</para>
    /// </summary>
    public string Assembly { get; set; } = string.Empty;

    /// <summary>
    /// Fully-qualified class name implementing <see cref="IRadKitModule"/>.
    /// <para><b>Failure mode: hard-fail.</b> Identity field, enforced non-blank by <see cref="Validate"/>.</para>
    /// </summary>
    public string EntryType { get; set; } = string.Empty;

    /// <summary>
    /// Ribbon tabs and panels declared by this module. Populated from the <c>ribbon:</c> section of <c>module.huml</c>.
    /// <para><b>Failure mode: n/a (structural).</b> Individual button/panel problems are non-fatal —
    /// see <see cref="ValidateRibbon"/>.</para>
    /// </summary>
    public List<Config.RibbonConfig> Ribbon { get; set; } = new();

    /// <summary>
    /// Optional minimum log level for this module. When set, logs below this level are suppressed.
    /// HUML field: <c>log-level: debug</c> (kebab-case, maps via <c>HumlNamingPolicy.KebabCase</c>).
    /// Null when absent — Core falls back to the global level derived from <c>CoreConfig.DeveloperMode</c>.
    /// <para><b>Failure mode: soft-fail.</b> Advisory verbosity control — an unrecognised
    /// value logs a warning and falls back to <see langword="null"/> (the field's own "absent"
    /// semantic — global level) via <c>LenientNullableEnumConverter&lt;RadKitLogLevel&gt;</c>
    /// (<c>RadKit.Revit.Core.Loader</c>), rather than aborting the module's load.</para>
    /// </summary>
    public RadKitLogLevel? LogLevel { get; set; }

    /// <summary>
    /// Optional module-level ribbon highlight badge (e.g. <see cref="Config.ModuleHighlightMode.New"/> to flag a recently
    /// added module), inherited by every one of the module's ribbon buttons — top-level, stacked and dropdown items —
    /// that sets no <c>highlight</c> of its own; a pulldown or split-button face always shows this one.
    /// HUML field: <c>highlight: new</c>. Defaults to <see cref="Config.ModuleHighlightMode.None"/>.
    /// <para><b>Failure mode: soft-fail.</b> Cosmetic badge — an unrecognised value
    /// logs a warning and falls back to <see cref="Config.ModuleHighlightMode.None"/> via the shared
    /// <c>LenientEnumConverterFactory</c> (<c>RadKit.Revit.Core.Loader</c>), rather than aborting the
    /// module's load.</para>
    /// </summary>
    public Config.ModuleHighlightMode Highlight { get; set; }

    /// <summary>
    /// Optional module-level output presentation (TASK-394), inherited by every command button and dropdown item that
    /// sets no <c>output</c> of its own, and by the module's writes outside a command. HUML field: <c>output: window</c>.
    /// Null when absent: Core's default, <see cref="Config.OutputPresentation.Toast"/>.
    /// <para><b>Failure mode: soft-fail.</b> An unrecognised value logs a warning and reads as absent (null) via
    /// <c>LenientNullableEnumConverter&lt;OutputPresentation&gt;</c> (<c>RadKit.Revit.Core.Loader</c>), rather than
    /// aborting the module's load.</para>
    /// </summary>
    public Config.OutputPresentation? Output { get; set; }

    /// <summary>
    /// Validates that the required manifest fields are present and that the
    /// <see cref="Assembly"/> filename is a bare filename (no path separators or
    /// traversal) so it cannot escape the module's shadow-copy directory.
    /// Returns an empty list when the manifest is valid; otherwise one message per problem.
    /// </summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (Guid == System.Guid.Empty)
            errors.Add("'guid' is required and must be a non-empty GUID.");
        if (string.IsNullOrWhiteSpace(Id))
            errors.Add("'id' is required.");
        else if (!IsUsableFolderName(Id))
            errors.Add("'id' must be a name Windows can use as a folder: no path separators, traversal or root; none of " +
                       "< > : \" | ? * or control characters; not a reserved device name (CON, PRN, AUX, NUL, COM1-9, " +
                       $"LPT1-9), alone or before a dot; not ending in a dot or space (got '{Id}') — it names the " +
                       "module's shadow-copy and data directories.");
        else if (Id.StartsWith(ReservedFolderPrefix, StringComparison.OrdinalIgnoreCase))
            errors.Add($"'id' must not start with '{ReservedFolderPrefix}' (got '{Id}'): RAD·kit names an update's temporary " +
                       "folders in the Modules folder that way, and the module scan skips them, so the module would install " +
                       "but never load.");
        if (string.IsNullOrWhiteSpace(Assembly))
            errors.Add("'assembly' is required.");
        else if (Assembly != Path.GetFileName(Assembly))
            errors.Add($"'assembly' must be a bare filename with no path separators (got '{Assembly}').");
        if (string.IsNullOrWhiteSpace(EntryType))
            errors.Add("'entry-type' is required.");

        // TASK-215: a literal `null` in module.huml gives a null list or entry, not an empty one. Report it, and skip
        // the ribbon checks below: they walk those lists.
        if (AddNullRibbonErrors(errors))
            return errors;

        AddBlankRibbonNameErrors(errors);
        AddDuplicateRibbonNameErrors(errors);

        return errors;
    }

    // TASK-286: Core's UpdateStaging.IsTransientModulesFolder skips folders with this prefix (ModuleManifestValidationTests
    // ties the two together).
    private const string ReservedFolderPrefix = ".radkit-";

    // Windows reserves these as device names, alone or before a dot ("con.tools"), in any case. On .NET 10
    // CreateDirectory fails for "nul" and makes folders Explorer cannot open or delete for "CON" and "COM1" (TASK-275).
    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Whether <paramref name="id"/> can name the module's shadow-copy and data directories: a plain name, with none of the characters Windows forbids in file names, not a reserved device name,
    /// and not ending in a dot or space (Windows trims those, so "rooms." would share "rooms").
    /// </summary>
    private static bool IsUsableFolderName(string id)
        => id == Path.GetFileName(id)
           && !Path.IsPathRooted(id)
           && id is not ("." or "..")
           && !id.EndsWith('.') && !id.EndsWith(' ')
           && id.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
           && !ReservedDeviceNames.Contains(id.Split('.')[0]);

    /// <summary>
    /// Fatal check: no ribbon list or entry may be null. A literal <c>null</c> (<c>panels: null</c>) used to
    /// throw a <see cref="NullReferenceException"/> out of <see cref="Validate"/>, which the module scan reported as
    /// "Unexpected failure" and the start-up reconcile did not catch at all. Returns true when it added an error.
    /// </summary>
    private bool AddNullRibbonErrors(List<string> errors)
    {
        var before = errors.Count;
        if (Ribbon is null)
        {
            errors.Add("'ribbon' is null: leave it out, or give it at least one entry.");
            return true;
        }

        for (var t = 0; t < Ribbon.Count; t++)
        {
            var tab = Ribbon[t];
            if (tab is null)
            {
                errors.Add($"ribbon entry {t + 1} is null.");
                continue;
            }
            if (tab.Panels is null)
            {
                errors.Add($"ribbon entry {t + 1} (tab '{tab.Tab}'): 'panels' is null.");
                continue;
            }

            for (var p = 0; p < tab.Panels.Count; p++)
            {
                var panel = tab.Panels[p];
                if (panel is null)
                {
                    errors.Add($"panel {p + 1} in tab '{tab.Tab}' is null.");
                    continue;
                }
                if (panel.Buttons is null)
                {
                    errors.Add($"panel '{panel.Name}': 'buttons' is null.");
                    continue;
                }

                for (var b = 0; b < panel.Buttons.Count; b++)
                {
                    var button = panel.Buttons[b];
                    if (button is null)
                        errors.Add($"button {b + 1} in panel '{panel.Name}' is null.");
                    else
                        AddNullButtonListErrors(button, $"button '{button.Name}' in panel '{panel.Name}'", panel.Name, errors);
                }
            }
        }

        return errors.Count > before;
    }

    private static void AddNullButtonListErrors(ButtonConfig button, string where, string? panelName, List<string> errors)
    {
        if (button.Items is null)
            errors.Add($"{where}: 'items' is null.");
        else
        {
            for (var i = 0; i < button.Items.Count; i++)
            {
                if (button.Items[i] is null)
                    errors.Add($"item {i + 1} of '{button.Name}' in panel '{panelName}' is null.");
            }
        }

        if (button.Stacked is null)
        {
            errors.Add($"{where}: 'stacked' is null.");
            return;
        }
        for (var c = 0; c < button.Stacked.Count; c++)
        {
            var child = button.Stacked[c];
            if (child is null)
                errors.Add($"stacked child {c + 1} of '{button.Name}' in panel '{panelName}' is null.");
            else
                AddNullButtonListErrors(child, $"stacked child '{child.Name}' of '{button.Name}' in panel '{panelName}'", panelName, errors);
        }
    }

    /// <summary>
    /// Fatal check: every <c>tab:</c> and panel <c>name:</c> must be non-blank. Revit
    /// cannot create a tab or panel with an empty name, and before this check a blank one aborted
    /// the whole ribbon build at startup, taking every later module's panels and Core's remaining
    /// startup steps with it.
    /// </summary>
    private void AddBlankRibbonNameErrors(List<string> errors)
    {
        for (var t = 0; t < Ribbon.Count; t++)
        {
            var tab = Ribbon[t];
            if (string.IsNullOrWhiteSpace(tab.Tab))
                errors.Add($"ribbon entry {t + 1}: 'tab' is required (Revit cannot create a tab with a blank name).");

            for (var p = 0; p < tab.Panels.Count; p++)
            {
                if (string.IsNullOrWhiteSpace(tab.Panels[p].Name))
                    errors.Add($"panel {p + 1} in tab '{tab.Tab}': 'name' is required (Revit cannot create a panel with a blank name).");
            }
        }
    }

    /// <summary>
    /// Fatal (not <see cref="ValidateRibbon"/>-tier) check: every named button, stacked child and
    /// pulldown/split item must have a unique <c>name:</c> within its PANEL (panels are keyed by
    /// name across tabs — the proxy-slot key is (module, panel-name, item-name)). A duplicate
    /// silently DEDUPES to one proxy slot, cross-wiring two buttons to whichever command was
    /// registered last, and crashes stack builds with Revit's "The name already exists" — a
    /// dispatch-correctness hazard, so the module must not load.
    /// Markers (separator/slideout) carry no identity and are exempt, as are blank names (the
    /// per-element soft checks already cover those).
    /// </summary>
    private void AddDuplicateRibbonNameErrors(List<string> errors)
    {
        var seen = new HashSet<(string Panel, string Name)>();

        void Check(string panelName, ButtonType type, string? name)
        {
            if (type is ButtonType.Separator or ButtonType.Slideout) return;
            if (string.IsNullOrWhiteSpace(name)) return;
            if (!seen.Add((panelName, name!)))
                errors.Add(
                    $"Duplicate name '{name}' in panel '{panelName}' — button/item names must be unique " +
                    "within a panel (they key command dispatch and Revit's ribbon item registry).");
        }

        foreach (var tab in Ribbon)
        {
            foreach (var panel in tab.Panels)
            {
                foreach (var button in panel.Buttons)
                {
                    Check(panel.Name, button.Type, button.Name);
                    foreach (var child in button.Stacked)
                    {
                        Check(panel.Name, child.Type, child.Name);
                        foreach (var item in child.Items) // a stacked pulldown/split's dropdown items
                            Check(panel.Name, item.Type, item.Name);
                    }
                    foreach (var item in button.Items)
                        Check(panel.Name, item.Type, item.Name);
                }
            }
        }
    }

    /// <summary>
    /// Validates the ribbon structure (button types, pulldown/split/stack/slideout invariants, help-url
    /// scheme). Returns one message per problem; an empty list when the ribbon is valid.
    /// <para>
    /// This is <strong>non-fatal</strong> and is intentionally separate from <see cref="Validate"/>:
    /// a malformed individual button must not abort the whole module load (the ribbon builder
    /// logs and skips bad buttons per-button). Callers should log these as warnings, not errors.
    /// </para>
    /// </summary>
    public IReadOnlyList<string> ValidateRibbon()
    {
        var errors = new List<string>();

        // A null list or entry is Validate's fatal error (TASK-215); this non-fatal tier only must not throw on it.
        if (AddNullRibbonErrors(new List<string>()))
            return errors;

        foreach (var tab in Ribbon)
        {
            foreach (var panel in tab.Panels)
            {
                var slideoutMarkers = 0;
                foreach (var button in panel.Buttons)
                {
                    var where = $"button '{button.Name}' in panel '{panel.Name}'";

                    switch (button.Type)
                    {
                        case ButtonType.Push when string.IsNullOrWhiteSpace(button.Command):
                            errors.Add($"Push {where} requires a 'command'.");
                            break;

                        case ButtonType.ResourceLink when string.IsNullOrWhiteSpace(button.Url):
                            errors.Add($"Resource-link {where} requires a 'url'.");
                            break;

                        case ButtonType.SplitButton when button.Items.Count == 0:
                            errors.Add($"Split {where} requires at least one item.");
                            break;

                        case ButtonType.Pulldown when button.Items.Count == 0:
                            errors.Add($"Pulldown {where} requires at least one item.");
                            break;

                        case ButtonType.Stack when button.Stacked.Count is < 2 or > 3:
                            errors.Add($"Stack {where} requires 2 or 3 stacked children (got {button.Stacked.Count}).");
                            break;

                        case ButtonType.Slideout:
                            if (++slideoutMarkers > 1)
                                errors.Add($"Panel '{panel.Name}' declares more than one slideout marker; only one is allowed.");
                            break;
                    }

                    ValidateHelpUrl(button.HelpUrl, where, errors);

                    // Validate stacked children (full ButtonConfig) as ordinary buttons.
                    foreach (var child in button.Stacked)
                    {
                        var childWhere = $"stacked child '{child.Name}' of '{button.Name}' in panel '{panel.Name}'";
                        if (child.Type == ButtonType.Push && string.IsNullOrWhiteSpace(child.Command))
                            errors.Add($"Push {childWhere} requires a 'command'.");
                        else if (child.Type == ButtonType.ResourceLink && string.IsNullOrWhiteSpace(child.Url))
                            errors.Add($"Resource-link {childWhere} requires a 'url'.");
                        else if (child.Type is ButtonType.Pulldown or ButtonType.SplitButton && child.Items.Count == 0)
                            errors.Add($"{(child.Type == ButtonType.Pulldown ? "Pulldown" : "Split")} {childWhere} requires at least one item.");
                        ValidateHelpUrl(child.HelpUrl, childWhere, errors);
                    }

                    // Validate pulldown/split items.
                    foreach (var item in button.Items)
                    {
                        var itemWhere = $"item '{item.Name}' of '{button.Name}' in panel '{panel.Name}'";
                        if (item.Type == ButtonType.Push && string.IsNullOrWhiteSpace(item.Command))
                            errors.Add($"Push {itemWhere} requires a 'command'.");
                        else if (item.Type == ButtonType.ResourceLink && string.IsNullOrWhiteSpace(item.Url))
                            errors.Add($"Resource-link {itemWhere} requires a 'url'.");
                        ValidateHelpUrl(item.HelpUrl, itemWhere, errors);
                    }
                }
            }
        }

        return errors;
    }

    private static void ValidateHelpUrl(string? helpUrl, string where, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(helpUrl))
            return;

        if (!Uri.TryCreate(helpUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add($"'help-url' on {where} must be an absolute http/https URL (got '{helpUrl}').");
        }
    }
}
