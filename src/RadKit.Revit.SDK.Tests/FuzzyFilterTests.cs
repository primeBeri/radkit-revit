using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers <see cref="FuzzyFilter"/> — the SelectFromList filter box matcher
/// (fuzzy subsequence + regex modes).
/// </summary>
public class FuzzyFilterTests
{
    [Fact]
    public void EmptyPattern_MatchesEverything()
    {
        Assert.True(FuzzyFilter.Matches("anything", "", regex: false));
        Assert.True(FuzzyFilter.Matches("anything", null, regex: true));
    }

    [Fact]
    public void EmptyText_DoesNotMatchNonEmptyPattern()
    {
        Assert.False(FuzzyFilter.Matches("", "x", regex: false));
        Assert.False(FuzzyFilter.Matches(null, "x", regex: true));
    }

    [Theory]
    [InlineData("GBRENU Architectural GA Plan", "gap", true)]   // subsequence g..a..p, case-insensitive
    [InlineData("GBRENU Architectural GA Plan", "arch", true)]  // contiguous substring is also a subsequence
    [InlineData("Level 1", "l1", true)]
    [InlineData("Level 1", "zz", false)]
    [InlineData("Floor Plan", "fpx", false)]                    // 'x' absent breaks the subsequence
    public void Fuzzy_SubsequenceMatch(string text, string pattern, bool expected)
        => Assert.Equal(expected, FuzzyFilter.Matches(text, pattern, regex: false));

    [Theory]
    [InlineData("Section A", "^Section", true)]
    [InlineData("Section A", "a$", true)]                       // case-insensitive
    [InlineData("Section A", "^Plan", false)]
    public void Regex_Match(string text, string pattern, bool expected)
        => Assert.Equal(expected, FuzzyFilter.Matches(text, pattern, regex: true));

    [Fact]
    public void Regex_InvalidPattern_MatchesEverything()
    {
        // A half-typed expression like "(" must not hide all rows.
        Assert.True(FuzzyFilter.Matches("anything", "(", regex: true));
    }
}
