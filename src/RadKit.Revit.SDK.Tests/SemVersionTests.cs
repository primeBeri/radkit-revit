using System;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-078 (MV-04): the Revit-free semantic-version helper. SemVersion is internal to Core,
/// reached via InternalsVisibleTo. Covers parse leniency (1–3 core components), malformed input,
/// SemVer 2.0 precedence (including the spec's canonical §11 prerelease chain), equality, and
/// build-metadata stripping.
/// </summary>
public class SemVersionTests
{
    [Theory]
    [InlineData("1.2.3", 1, 2, 3, "")]
    [InlineData("0.9.0", 0, 9, 0, "")]
    [InlineData("1.2", 1, 2, 0, "")]           // lenient: minor-only short form
    [InlineData("2", 2, 0, 0, "")]             // lenient: major-only short form
    [InlineData("1.0.0-beta.2", 1, 0, 0, "beta.2")]
    [InlineData("1.0.0-rc.1+build.99", 1, 0, 0, "rc.1")] // build metadata stripped
    [InlineData("1.0.0+sha.abc123", 1, 0, 0, "")]        // SourceLink-style suffix stripped
    [InlineData(" 1.2.3 ", 1, 2, 3, "")]                 // surrounding whitespace tolerated
    [InlineData("1.0.0-rc.01", 1, 0, 0, "rc.01")]        // leading zeros accepted and kept as written (TASK-256)
    public void TryParse_ValidInput_ParsesComponents(string text, int major, int minor, int patch, string prerelease)
    {
        Assert.True(SemVersion.TryParse(text, out var version));
        Assert.Equal(major, version!.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(patch, version.Patch);
        Assert.Equal(prerelease, version.Prerelease);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1.0.0a")]        // BetaModule's historical malformed value — must NOT parse
    [InlineData("1.2.3.4")]       // four components is a System.Version shape, not SemVer
    [InlineData("1..2")]          // empty component
    [InlineData("-1.0.0")]        // leading dash = empty core
    [InlineData("1.-2.0")]        // negative component
    [InlineData("+1.0.0")]        // leading plus = empty core
    [InlineData("1.0.0-")]        // empty prerelease tag
    [InlineData("1.0.0-beta..1")] // empty prerelease identifier
    [InlineData("1. 2.3")]        // inner whitespace
    public void TryParse_MalformedInput_ReturnsFalse(string? text)
    {
        Assert.False(SemVersion.TryParse(text, out var version));
        Assert.Null(version);
    }

    [Fact]
    public void Parse_MalformedInput_ThrowsFormatException_NamingInput()
    {
        var ex = Assert.Throws<FormatException>(() => SemVersion.Parse("not-a-version"));
        Assert.Contains("not-a-version", ex.Message);
    }

    [Theory]
    [InlineData("1.0.0", "2.0.0")]
    [InlineData("1.0.0", "1.1.0")]
    [InlineData("1.0.0", "1.0.1")]
    [InlineData("0.9.0", "1.0.0")]
    [InlineData("1.0.0-beta", "1.0.0")]         // prerelease < its release
    [InlineData("1.9.9", "1.10.0")]             // numeric, not lexicographic, core compare
    public void CompareTo_LowerVersusHigher_OrdersCorrectly(string lower, string higher)
    {
        var l = SemVersion.Parse(lower);
        var h = SemVersion.Parse(higher);
        Assert.True(l < h);
        Assert.True(h > l);
        Assert.True(l <= h);
        Assert.False(l >= h);
    }

    [Fact]
    public void CompareTo_CanonicalSemVerPrereleaseChain_OrdersPerSpec()
    {
        // SemVer 2.0 §11.4's worked example, in ascending order.
        var chain = new[]
        {
            "1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-alpha.beta", "1.0.0-beta",
            "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0-rc.1", "1.0.0",
        };

        for (var i = 0; i < chain.Length - 1; i++)
        {
            var lower = SemVersion.Parse(chain[i]);
            var higher = SemVersion.Parse(chain[i + 1]);
            Assert.True(lower < higher, $"expected {chain[i]} < {chain[i + 1]}");
        }
    }

    [Theory]
    [InlineData("1.0.0-9999999999999999999", "1.0.0-99999999999999999999")] // past long.MaxValue (Pass 1, M-1)
    [InlineData("1.0.0-rc.9", "1.0.0-rc.10")]
    [InlineData("1.0.0-rc.09", "1.0.0-rc.10")]                              // leading zeros: tolerated, still numeric
    public void CompareTo_NumericPrereleaseIdentifiers_OrderByValue_AtAnyLength(string lower, string higher)
    {
        Assert.True(SemVersion.Parse(lower) < SemVersion.Parse(higher));
        Assert.True(SemVersion.Parse(higher) > SemVersion.Parse(lower));
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2", "1.2.0")]                // short form equals normalised form
    [InlineData("1.0.0+abc", "1.0.0+def")]      // build metadata never affects precedence
    [InlineData("1.0.0-rc.1+abc", "1.0.0-rc.1")]
    [InlineData("1.0.0-rc.01", "1.0.0-rc.1")]   // TASK-256: leading zeros compare by value, so they must hash alike
    [InlineData("1.0.0-rc.000", "1.0.0-rc.0")]
    [InlineData("2.0.0-01.beta.007", "2.0.0-1.beta.7")]
    public void Equals_EquivalentVersions_AreEqual(string a, string b)
    {
        var left = SemVersion.Parse(a);
        var right = SemVersion.Parse(b);
        Assert.True(left.Equals(right));
        Assert.Equal(0, left.CompareTo(right));
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void CompareTo_Null_SortsNullFirst()
    {
        Assert.True(SemVersion.Parse("0.0.0").CompareTo(null) > 0);
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2", "1.2.0")]
    [InlineData("1.0.0-rc.1+build", "1.0.0-rc.1")] // metadata is not round-tripped
    public void ToString_NormalisesToThreeComponents(string input, string expected)
    {
        Assert.Equal(expected, SemVersion.Parse(input).ToString());
    }
}
