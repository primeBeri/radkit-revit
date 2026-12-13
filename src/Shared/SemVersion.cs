using System;
using System.Linq;

// LINKED SOURCE (TASK-164): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, one copy each; the
// namespace follows the assembly (see CoreStagingLayout). The Bootstrap's copy is frozen for 1.x.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Versioning;
#endif

/// <summary>
/// Small, Revit-free semantic-version value type (TASK-078 / MV-04): parse and precedence-compare
/// <c>major[.minor[.patch]][-prerelease][+build]</c> strings. Used by the module compatibility gate
/// (<c>min-core-version</c>, TASK-062) and the RV1-F updater ("is remote newer?").
/// <para>
/// Deliberately lenient on the numeric core: 1–3 dot-separated components are accepted
/// (<c>"1"</c> ≡ <c>"1.0.0"</c>, <c>"1.2"</c> ≡ <c>"1.2.0"</c>) because manifest authors write
/// short forms; 4+ components are rejected (that is a <see cref="System.Version"/> shape, not
/// SemVer, and truncating silently would mislead). Precedence follows SemVer 2.0 §11: prerelease
/// sorts below its release, prerelease identifiers compare dot-by-dot (numeric identifiers compare
/// numerically and sort below alphanumeric ones), and <c>+build</c> metadata is ignored entirely.
/// </para>
/// <para><b>Keep this type free of <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c></b> — it is
/// unit-tested in the headless suite (<c>SemVersionTests</c>).</para>
/// </summary>
internal sealed class SemVersion : IComparable<SemVersion>, IEquatable<SemVersion>
{
    /// <summary>Major component.</summary>
    public int Major { get; }

    /// <summary>Minor component (0 when omitted).</summary>
    public int Minor { get; }

    /// <summary>Patch component (0 when omitted).</summary>
    public int Patch { get; }

    /// <summary>Prerelease tag without the leading dash (empty for a release version).</summary>
    public string Prerelease { get; }

    /// <summary>True when this is a prerelease version (has a non-empty <see cref="Prerelease"/>).</summary>
    public bool IsPrerelease => Prerelease.Length > 0;

    private SemVersion(int major, int minor, int patch, string prerelease)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = prerelease;
    }

    /// <summary>
    /// Parses <paramref name="text"/> or throws <see cref="FormatException"/> naming the input.
    /// Prefer <see cref="TryParse"/> when the input comes from a manifest.
    /// </summary>
    public static SemVersion Parse(string text)
        => TryParse(text, out var version)
            ? version!
            : throw new FormatException($"'{text}' is not a valid semantic version (expected major[.minor[.patch]][-prerelease]).");

    /// <summary>
    /// Attempts to parse <paramref name="text"/> as a semantic version. Returns false (with a null
    /// <paramref name="version"/>) for null/blank input, a non-numeric or negative core component,
    /// more than three core components, or an empty prerelease identifier.
    /// </summary>
    public static bool TryParse(string? text, out SemVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var span = text!.Trim();

        // Build metadata (+…) never participates in precedence (SemVer 2.0 §10) — strip it.
        var plus = span.IndexOf('+');
        if (plus == 0) return false;
        if (plus > 0) span = span[..plus];

        // First dash separates the numeric core from the prerelease tag.
        var dash = span.IndexOf('-');
        if (dash == 0) return false;
        var core = dash > 0 ? span[..dash] : span;
        var prerelease = dash > 0 ? span[(dash + 1)..] : string.Empty;
        if (dash > 0 && prerelease.Length == 0)
            return false;

        var parts = core.Split('.');
        if (parts.Length is < 1 or > 3)
            return false;

        var numbers = new int[3];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out numbers[i]))
                return false; // NumberStyles.None rejects signs, whitespace and empty components
        }

        // Prerelease identifiers are dot-separated and must be non-empty (SemVer 2.0 §9).
        if (prerelease.Length > 0 && prerelease.Split('.').Any(id => id.Length == 0))
            return false;

        version = new SemVersion(numbers[0], numbers[1], numbers[2], prerelease);
        return true;
    }

    /// <inheritdoc />
    public int CompareTo(SemVersion? other)
    {
        if (other is null) return 1;

        var byCore = Major.CompareTo(other.Major);
        if (byCore == 0) byCore = Minor.CompareTo(other.Minor);
        if (byCore == 0) byCore = Patch.CompareTo(other.Patch);
        if (byCore != 0) return byCore;

        // Same core: a release outranks any prerelease of it.
        if (!IsPrerelease) return other.IsPrerelease ? 1 : 0;
        if (!other.IsPrerelease) return -1;

        return ComparePrerelease(Prerelease, other.Prerelease);
    }

    /// <summary>Two numeric identifiers by value, at any length: no parse, so none overflows.</summary>
    private static int CompareNumeric(string left, string right)
    {
        left = left.TrimStart('0');
        right = right.TrimStart('0');
        return left.Length != right.Length ? left.Length.CompareTo(right.Length) : string.CompareOrdinal(left, right);
    }

    private static int ComparePrerelease(string left, string right)
    {
        var leftIds = left.Split('.');
        var rightIds = right.Split('.');
        var count = Math.Min(leftIds.Length, rightIds.Length);

        for (var i = 0; i < count; i++)
        {
            var l = leftIds[i];
            var r = rightIds[i];
            var lNumeric = l.All(char.IsAsciiDigit);
            var rNumeric = r.All(char.IsAsciiDigit);

            int cmp;
            if (lNumeric && rNumeric)
                cmp = CompareNumeric(l, r);
            else if (lNumeric != rNumeric)
                cmp = lNumeric ? -1 : 1; // numeric identifiers sort below alphanumeric (SemVer 2.0 §11.4.3)
            else
                cmp = string.CompareOrdinal(l, r);

            if (cmp != 0) return cmp;
        }

        // All shared identifiers equal: the longer identifier set has higher precedence (§11.4.4).
        return leftIds.Length.CompareTo(rightIds.Length);
    }

    /// <inheritdoc />
    public bool Equals(SemVersion? other) => other is not null && CompareTo(other) == 0;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SemVersion other && Equals(other);

    /// <summary>
    /// Hashes what <see cref="CompareTo"/> compares: numeric prerelease identifiers without their leading zeros,
    /// as <see cref="CompareNumeric"/> reads them, so <c>1.0.0-rc.01</c> and <c>1.0.0-rc.1</c> hash alike (TASK-256).
    /// </summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Major);
        hash.Add(Minor);
        hash.Add(Patch);
        if (IsPrerelease)
        {
            foreach (var id in Prerelease.Split('.'))
                hash.Add(id.All(char.IsAsciiDigit) ? id.TrimStart('0') : id, StringComparer.Ordinal);
        }
        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString()
        => IsPrerelease ? $"{Major}.{Minor}.{Patch}-{Prerelease}" : $"{Major}.{Minor}.{Patch}";

    public static bool operator <(SemVersion left, SemVersion right) => left.CompareTo(right) < 0;
    public static bool operator >(SemVersion left, SemVersion right) => left.CompareTo(right) > 0;
    public static bool operator <=(SemVersion left, SemVersion right) => left.CompareTo(right) <= 0;
    public static bool operator >=(SemVersion left, SemVersion right) => left.CompareTo(right) >= 0;
}
