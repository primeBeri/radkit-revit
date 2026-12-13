using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the committed {id}-{version}-revit{year}.zip asset-naming rule (UP-01/UP-02) —
/// including the right-anchored parse that keeps hyphenated ids and dotted prerelease tags
/// unambiguous, the one ambiguity it cannot resolve (TASK-248), and every malformed shape TASK-091 AC#3 names.
/// </summary>
public class UpdateAssetNameTests
{
    /// <summary>The failure message of every asset-rule test, here and in <c>CoreBundleAssetNameTests</c>.</summary>
    internal const string FrozenFor1x =
        "Asset names are frozen for 1.x (docs/conventions/compatibility.md, Asset names): every source finds " +
        "modules and RAD·kit releases by these rules, so changing one strands what is already published and " +
        "needs a major version.";

    [Theory]
    [InlineData("alpha-module-1.2.0-revit2026.zip", "alpha-module", "1.2.0", 2026)]
    [InlineData("rad.architecture.roomsync-1.2.0-revit2025.zip", "rad.architecture.roomsync", "1.2.0", 2025)]
    [InlineData("foo-1.2.0-beta.1-revit2026.zip", "foo", "1.2.0-beta.1", 2026)] // dotted prerelease
    [InlineData("foo-1.2.0-rc-beta-revit2026.zip", "foo", "1.2.0-rc-beta", 2026)] // a hyphen, but none before a digit
    [InlineData("my-tool-2-1.0.0-revit2025.zip", "my-tool-2", "1.0.0", 2025)]   // hyphen+digit in id
    [InlineData("foo-revit-tools-1.0.0-revit2026.zip", "foo-revit-tools", "1.0.0", 2026)] // 'revit' inside id
    [InlineData("foo-1.2-revit2026.zip", "foo", "1.2.0", 2026)]                  // lenient short version
    [InlineData("FOO-1.0.0-REVIT2026.ZIP", "FOO", "1.0.0", 2026)]                // case-insensitive tokens
    public void TryParse_ValidNames_ExtractsIdVersionYear(string name, string id, string version, int year)
    {
        var parsed = UpdateAssetName.TryParse(name, out var actualId, out var actualVersion, out var actualYear);
        Assert.True(parsed && (actualId, actualVersion?.ToString(), actualYear) == (id, version, year),
            $"'{name}' parsed {(parsed ? $"as ({actualId}, {actualVersion}, {actualYear})" : "as nothing")}; " +
            $"expected ({id}, {version}, {year}). {FrozenFor1x}");
    }

    /// <summary>
    /// A hyphen before a digit in a prerelease tag reads as the start of the version: the name is ambiguous,
    /// and the frozen rule takes the right-most split. RadKitPack's RADKIT009 refuses to pack such a version
    /// (<c>tools/ci/Test-ConsumerModule.ps1</c> packs this very one).
    /// </summary>
    [Fact]
    public void TryParse_AHyphenBeforeADigitInThePrerelease_SplitsThere_WhichIsWhyThePackRefusesIt()
    {
        Assert.True(UpdateAssetName.TryParse("foo-1.0.0-rc-1-revit2026.zip", out var id, out var version, out _));

        Assert.True((id, version?.ToString()) == ("foo-1.0.0-rc", "1.0.0"),
            $"parsed as ({id}, {version}). {FrozenFor1x}");
    }

    [Theory]
    [InlineData("")]                              // empty
    [InlineData("no-version-revit2026.zip")]      // missing version
    [InlineData("foo-1.0.0.zip")]                 // missing year token
    [InlineData("foo-1.0.0-revit26.zip")]         // 2-digit year
    [InlineData("foo-1.0.0-revit20266.zip")]      // 5-digit year
    [InlineData("-1.0.0-revit2026.zip")]          // empty id
    [InlineData("foo-1.0.0-revit2026.txt")]       // wrong extension
    [InlineData("foo-1.0.0-revit2026")]           // no extension
    [InlineData("RADkit.bundle-0.9.0.zip")]       // the core bundle — deliberately NOT a module asset
    [InlineData("foo-1.2.3.4-revit2026.zip")]     // 4-component version (System.Version shape)
    public void TryParse_MalformedNames_ReturnsFalse(string name)
    {
        Assert.False(UpdateAssetName.TryParse(name, out _, out _, out _),
            $"'{name}' parsed as a module asset, but the rule rejects it. {FrozenFor1x}");
    }

    [Theory]
    [InlineData("rad.test.mod-1.2.0.zip", true)]           // a zip under neither rule
    [InlineData("RAD-kit-0.9.1.zip", true)]
    [InlineData("rad.test.mod-1.2.0-revit2026.zip", false)] // a module asset
    [InlineData("RADkit.bundle-0.9.1.zip", false)]          // the Core bundle
    [InlineData("checksums.txt", false)]                    // not a zip: expected beside the assets
    [InlineData("rad.test.mod-1.2.0-revit2026.huml", false)]
    public void IsUnrecognisedZip_OnlyAZipUnderNeitherRule(string name, bool expected)
    {
        Assert.Equal(expected, UpdateAssetName.IsUnrecognisedZip(name));
    }
}
