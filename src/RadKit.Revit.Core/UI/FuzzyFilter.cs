using System;
using System.Text.RegularExpressions;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Text matcher backing the <see cref="SelectFromListWindow"/> filter box.
/// Supports a PyRevit-style case-insensitive fuzzy (subsequence) match and a
/// regular-expression mode. Pure and side-effect free so it is unit-testable headless.
/// </summary>
internal static class FuzzyFilter
{
    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="text"/> matches <paramref name="pattern"/>.
    /// An empty pattern matches everything. In <paramref name="regex"/> mode an invalid pattern is
    /// treated as "match everything" so a half-typed expression does not hide all rows.
    /// </summary>
    public static bool Matches(string? text, string? pattern, bool regex)
    {
        if (string.IsNullOrEmpty(pattern)) return true;
        if (string.IsNullOrEmpty(text)) return false;

        if (regex)
        {
            try
            {
                return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);
            }
            catch (ArgumentException)
            {
                return true; // invalid/partial regex — do not hide anything
            }
        }

        return IsSubsequence(text, pattern);
    }

    /// <summary>Case-insensitive subsequence test: are all of <paramref name="pattern"/>'s
    /// characters present in <paramref name="text"/> in order (not necessarily contiguous)?</summary>
    private static bool IsSubsequence(string text, string pattern)
    {
        int ti = 0, pi = 0;
        while (ti < text.Length && pi < pattern.Length)
        {
            if (char.ToLowerInvariant(text[ti]) == char.ToLowerInvariant(pattern[pi]))
                pi++;
            ti++;
        }
        return pi == pattern.Length;
    }
}
