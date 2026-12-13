using System;

namespace RadKit.Revit.Bootstrap;

/// <summary>
/// The Bootstrap's .NET floor (decision-023): the Bootstrap is built for .NET 8 on 2025 and 2026 so that a
/// Revit below the .NET 10 point releases can still load it and say why RAD·kit cannot start, instead of
/// failing inside Core. Revit-free; frozen for 1.x.
/// </summary>
internal static class RuntimeFloor
{
    /// <summary>The .NET major version Core needs.</summary>
    public const int RequiredMajor = 10;

    /// <summary>The message to show when <paramref name="runtime"/> is below the floor; null when it is not.</summary>
    public static string? Problem(Version runtime)
        => runtime.Major >= RequiredMajor
            ? null
            : $"RAD·kit needs Revit 2025.5 / 2026.5 or later. This Revit runs .NET {runtime.Major}.{runtime.Minor}; " +
              $"RAD·kit needs .NET {RequiredMajor}. Update Revit, then start it again.";
}
