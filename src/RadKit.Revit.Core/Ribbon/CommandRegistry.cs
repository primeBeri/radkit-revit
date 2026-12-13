using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Loader;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Static routing table for RAD·kit command dispatch and resource-link URL lookup.
/// Keys are fully-qualified type names of pre-compiled proxy subclasses.
/// Populated by RibbonBuilder at startup and after each hot-reload.
///
/// All backing stores use AppDomain.CurrentDomain.SetData/GetData so the registry
/// survives when Revit (or Nice3point) loads Core.dll into a fresh AssemblyLoadContext
/// for command execution. Both ALC instances share the single process-global AppDomain,
/// so every ALC sees the same dictionary objects.
/// All operations happen on Revit's UI thread — no locking required.
/// </summary>
internal static class CommandRegistry
{
    private const string ProxyKey = "RadKit.CommandRegistry.ProxyEntries.v2";
    private const string UrlKey = "RadKit.CommandRegistry.UrlEntries.v1";
    private const string AvailabilityKey = "RadKit.CommandRegistry.AvailabilityEntries.v1";
    private const string ModuleKey = "RadKit.CommandRegistry.ModuleAlcs.v1";
    private const string ServicesKey = "RadKit.CommandRegistry.ModuleServices.v1";
    private const string CurrentUiAppKey = "RadKit.CommandRegistry.CurrentUiApplication.v1";

    // ---- AppDomain-backed accessors ----

    private static Dictionary<string, (Guid ModuleGuid, string CommandClass, string ButtonName)> ProxyEntries
        => GetOrCreate<Dictionary<string, (Guid ModuleGuid, string CommandClass, string ButtonName)>>(ProxyKey);

    private static Dictionary<string, string> UrlEntries
        => GetOrCreate<Dictionary<string, string>>(UrlKey);

    private static Dictionary<string, AvailabilityPreset> AvailabilityEntries
        => GetOrCreate<Dictionary<string, AvailabilityPreset>>(AvailabilityKey);

    private static Dictionary<Guid, (AssemblyLoadContext Alc, string ShadowCopyPath, string AssemblyFile)> ModuleAlcs
        => GetOrCreate<Dictionary<Guid, (AssemblyLoadContext Alc, string ShadowCopyPath, string AssemblyFile)>>(ModuleKey);

    private static Dictionary<Guid, IRadKitServiceProvider> ModuleServices
        => GetOrCreate<Dictionary<Guid, IRadKitServiceProvider>>(ServicesKey);

    private static T GetOrCreate<T>(string key) where T : class, new()
    {
        if (AppDomain.CurrentDomain.GetData(key) is T existing)
            return existing;
        var created = new T();
        AppDomain.CurrentDomain.SetData(key, created);
        return created;
    }

    // ---- Proxy (command) entries ----

    public static void RegisterProxy(string proxyTypeName, Guid moduleGuid, string commandClass, string buttonName)
        => ProxyEntries[proxyTypeName] = (moduleGuid, commandClass, buttonName);

    public static bool TryGetEntry(string proxyTypeName,
        out (Guid ModuleGuid, string CommandClass, string ButtonName) entry)
        => ProxyEntries.TryGetValue(proxyTypeName, out entry);

    // ---- URL (resource-link) entries ----

    public static void RegisterUrl(string proxyTypeName, string url)
        => UrlEntries[proxyTypeName] = url;

    public static bool TryGetUrl(string proxyTypeName, out string url)
        => UrlEntries.TryGetValue(proxyTypeName, out url!);

    // ---- Availability (command availability preset) entries ----

    /// <summary>
    /// Registers an <see cref="AvailabilityPreset"/> for an availability proxy slot.
    /// Called by RibbonBuilder when a button declares an <c>availability:</c> value other than
    /// <c>"always"</c>. Slot names carry no module GUID, so on hot-reload
    /// <see cref="UnregisterModule"/> does not remove these entries — RibbonBuilder re-calls
    /// <see cref="RegisterAvailability"/> with the same key, overwriting with fresh values.
    /// </summary>
    public static void RegisterAvailability(string proxyTypeName, AvailabilityPreset preset)
        => AvailabilityEntries[proxyTypeName] = preset;

    public static bool TryGetAvailability(string proxyTypeName, out AvailabilityPreset preset)
        => AvailabilityEntries.TryGetValue(proxyTypeName, out preset);

    // ---- Module ALC entries ----

    /// <summary>
    /// Registers a module's AssemblyLoadContext for cross-ALC command dispatch.
    /// Called by ModuleLoader after a module reaches Active state.
    /// AssemblyLoadContext is a BCL type — safe to store across ALC boundaries.
    /// </summary>
    internal static void RegisterModuleAlc(Guid moduleGuid, AssemblyLoadContext alc, string shadowCopyPath, string assemblyFile)
        => ModuleAlcs[moduleGuid] = (alc, shadowCopyPath, assemblyFile);

    internal static bool TryGetModuleAlc(Guid moduleGuid, out (AssemblyLoadContext Alc, string ShadowCopyPath, string AssemblyFile) info)
        => ModuleAlcs.TryGetValue(moduleGuid, out info);

    // ---- Module service providers (per-module logger + output channel factory) ----

    /// <summary>
    /// Registers the service provider created for a module at OnLoad.
    /// Stored here so <see cref="RadKit.Revit.Core.Commands.RadKitCommandProxy"/> can
    /// retrieve the per-module logger and create scoped output channels at dispatch time.
    /// </summary>
    internal static void RegisterModuleServices(Guid moduleGuid, IRadKitServiceProvider services)
        => ModuleServices[moduleGuid] = services;

    internal static bool TryGetModuleServices(Guid moduleGuid, out IRadKitServiceProvider? services)
    {
        var found = ModuleServices.TryGetValue(moduleGuid, out var value);
        services = value;
        return found;
    }

    // ---- Current UIApplication (for output element-link selection) ----

    /// <summary>
    /// Records the most recent <see cref="UIApplication"/> seen at command dispatch.
    /// Stored in the AppDomain-backed store so the Output window's element-link click handler
    /// can resolve the active document even when it lives in a different ALC than the proxy.
    /// <see cref="UIApplication"/> is a Revit API type — safe to store across ALC boundaries.
    /// Resolve <c>ActiveUIDocument</c> lazily from this at click time; never cache the document.
    /// </summary>
    internal static UIApplication? CurrentUiApplication
    {
        get => AppDomain.CurrentDomain.GetData(CurrentUiAppKey) as UIApplication;
        set => AppDomain.CurrentDomain.SetData(CurrentUiAppKey, value);
    }

    // ---- Bulk unregister (hot-reload) ----

    /// <summary>
    /// Removes all proxy entries and the module ALC for the given module.
    /// Called by ModuleLoader.ReloadAll() before unloading the module's ALC.
    /// Must be called before UnloadModule() so the AppDomain no longer holds a
    /// strong reference to the ALC, allowing GC to collect it.
    /// </summary>
    public static void UnregisterModule(Guid moduleGuid)
    {
        var proxyEntries = ProxyEntries;
        var keysToRemove = proxyEntries
            .Where(kv => kv.Value.ModuleGuid == moduleGuid)
            .Select(kv => kv.Key)
            .ToList();
        foreach (var key in keysToRemove)
            proxyEntries.Remove(key);

        // URL entries use pre-compiled slot names (e.g. RadKitLink_0000) which don't contain
        // the module GUID, so we can't find them by GUID prefix. On a reload or enable, SyncModuleButtons
        // re-calls RegisterUrl with the same slot key, overwriting with fresh values.
        // Stale URL entries for removed modules are harmless (never looked up via dead slots).

        ModuleAlcs.Remove(moduleGuid);
        ModuleServices.Remove(moduleGuid);
    }
}
