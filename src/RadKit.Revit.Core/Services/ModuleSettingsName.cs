using System;
using System.Linq;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// The name of a module's named settings file, <c>settings.{name}.huml</c> (TASK-279). A name is never a path, a dot or
/// an extension: 1 to 64 ASCII letters, digits, <c>-</c> or <c>_</c>. SDK.Testing's fake applies the same rule with the
/// same message (<c>NamedModuleSettingsTests</c> runs both), so a module's test fails where Revit would.
/// </summary>
internal static class ModuleSettingsName
{
    public const int MaxLength = 64;

    /// <summary>The file name for <paramref name="name"/>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> breaks the rule.</exception>
    public static string FileFor(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length is 0 or > MaxLength || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            throw new ArgumentException(
                $"A settings file name is 1 to {MaxLength} characters, each an ASCII letter, a digit, '-' or '_'; " +
                $"'{name}' is not.", nameof(name));
        return $"settings.{name}.huml";
    }
}
