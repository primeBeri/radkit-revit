using System;
using System.Collections.Generic;
using System.Diagnostics;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Ribbon;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Handles resource-link ribbon buttons. Opens the configured URL in the default browser
/// or the appropriate system handler. Registered in the Default ALC. Revit calls Execute()
/// on one of the pre-compiled link slot subclasses (<c>RadKitProxySlots.cs</c>); this class uses
/// <c>this.GetType().FullName</c> as the CommandRegistry URL lookup key.
/// No module C# code is required for resource-link buttons — Core handles the click entirely.
/// </summary>
/// <remarks>
/// MUST implement raw <see cref="IExternalCommand"/> — NOT Nice3point's ExternalCommand.
/// URI scheme is validated against an explicit allowlist before opening.
/// Any scheme not on the allowlist is rejected with a logged warning and Result.Failed.
/// </remarks>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class ResourceLinkCommand : IExternalCommand
{
    /// <summary>
    /// Allowed URI schemes. Broad allowlist covers common AEC tooling use cases
    /// (web links, local files, email, Windows Settings, Microsoft apps, mapping, Teams, etc.).
    /// ms-appinstaller is intentionally excluded — it triggers arbitrary package installation.
    /// Any scheme not in this set is rejected.
    /// </summary>
    private static readonly HashSet<string> _allowedSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http",
        "https",
        "file",
        "mailto",
        "ms-settings",
        "microsoft-edge",
        "ms-windows-store",
        "ms-photos",
        "ms-people",
        "ms-chat",
        "msnweather",
        "bingmaps",
        "ms-drive-to",
        "ms-walk-to",
        "ms-clicktodo",
        "xbox",
        "calculator",
        "onenote",
        "msteams",
    };

    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var key = this.GetType().FullName!;

        if (!CommandRegistry.TryGetUrl(key, out var url))
        {
            message = $"[RadKit] No URL registered for resource-link key '{key}'.";
            Log.Error("ResourceLink dispatch failed — no registry entry for key {ProxyKey}", key);
            return Result.Failed;
        }

        // Expand %ENV% placeholders so manifests can use portable paths (e.g. %APPDATA%).
        // Done BEFORE scheme validation so the allowlist still gates the final URL.
        url = Environment.ExpandEnvironmentVariables(url);

        // Security: validate URI scheme against allowlist.
        // Rejects ms-appinstaller (arbitrary package install) and any undiscovered dangerous schemes.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            message = $"[RadKit] Blocked resource-link: invalid URI '{url}'.";
            Log.Warning("ResourceLink blocked invalid URI: {Url}", url);
            return Result.Failed;
        }

        if (!_allowedSchemes.Contains(uri.Scheme))
        {
            message = $"[RadKit] Blocked resource-link URL with disallowed scheme '{uri.Scheme}': '{url}'.";
            Log.Warning("ResourceLink blocked disallowed scheme {Scheme}: {Url}", uri.Scheme, url);
            return Result.Failed;
        }

        try
        {
            // UseShellExecute = true is REQUIRED on .NET 8 to open URLs via the default handler.
            // Without it, Process.Start throws Win32Exception on .NET Core/.NET 8.
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = $"[RadKit] Failed to open URL '{url}': {ex.Message}";
            Log.Error(ex, "ResourceLink Process.Start failed for {Url}", url);
            return Result.Failed;
        }
    }
}
