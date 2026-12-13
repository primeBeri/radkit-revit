using System;
using System.IO;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// The single containment guard for every path composed from manifest-supplied segments
/// (TASK-067/068 — QC-05/QC-06). Both ALC load sites (<see cref="ReflectionModuleActivator"/> and
/// <c>RadKitCommandProxy.ResolveAndInitialize</c>) and the shadow-copy destination
/// (<see cref="ShadowCopyHelper.Copy"/>) must resolve through here so they enforce one invariant —
/// previously the activator checked containment and the dispatch path did not.
/// </summary>
internal static class PathContainment
{
    /// <summary>
    /// Resolves <paramref name="relativePath"/> against <paramref name="rootDir"/> and returns the
    /// full path, throwing <see cref="InvalidOperationException"/> when the resolved result escapes
    /// the root (path separators climbing out, traversal segments, or a rooted/absolute value).
    /// Purely lexical — touches no disk.
    /// </summary>
    /// <param name="rootDir">Directory the result must remain strictly inside.</param>
    /// <param name="relativePath">Untrusted relative segment(s), e.g. a manifest field value.</param>
    /// <param name="description">Short noun for the error message, e.g. <c>"assembly"</c>.</param>
    public static string ResolveContained(string rootDir, string relativePath, string description)
    {
        var root = Path.GetFullPath(rootDir);
        var full = Path.GetFullPath(Path.Combine(root, relativePath));

        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Resolved {description} path '{full}' escapes '{root}'.");

        return full;
    }
}
