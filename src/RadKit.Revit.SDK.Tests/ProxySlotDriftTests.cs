using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RadKit.Revit.Core.Commands;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Drift guard (TASK-075, ARCH-08 hardening): the generated <c>RadKitProxySlots.cs</c> must match
/// <see cref="ProxySlotPoolSpec"/>'s prefixes and counts exactly. <c>ProxyTypePool</c> resolves
/// every slot type from those constants at Revit static-init and throws on the first miss — so
/// generator/constant drift used to surface only as a startup crash inside Revit. This test reads
/// the generated source (linked into TestData as <c>RadKitProxySlots.generated.txt</c>) because
/// <c>ProxyTypePool</c> itself cannot load headless (its slot types derive from
/// <c>RadKitCommandProxy</c> → RevitAPIUI — see .claude/rules/testing.md).
/// </summary>
public class ProxySlotDriftTests
{
    private static string GeneratedSource() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "RadKitProxySlots.generated.txt"));

    private static HashSet<int> DeclaredIndices(string source, string classPrefix) =>
        Regex.Matches(source, $@"\bclass {Regex.Escape(classPrefix)}(\d{{4}})\b")
            .Select(m => int.Parse(m.Groups[1].Value))
            .ToHashSet();

    [Theory]
    [InlineData(ProxySlotPoolSpec.CommandClassPrefix, ProxySlotPoolSpec.CommandSlotCount)]
    [InlineData(ProxySlotPoolSpec.LinkClassPrefix, ProxySlotPoolSpec.LinkSlotCount)]
    [InlineData(ProxySlotPoolSpec.AvailabilityClassPrefix, ProxySlotPoolSpec.AvailabilitySlotCount)]
    public void GeneratedFile_DeclaresExactlyTheSpecifiedSlotRange(string classPrefix, int count)
    {
        var declared = DeclaredIndices(GeneratedSource(), classPrefix);

        // Exactly 0000..count-1 — no gaps (ProxyTypePool throws at Revit static-init on a gap)
        // and no extras (silent dead weight the counters would never hand out).
        var expected = Enumerable.Range(0, count).ToHashSet();
        Assert.True(declared.SetEquals(expected),
            $"{classPrefix} slots drifted: expected exactly 0..{count - 1}, " +
            $"missing [{string.Join(",", expected.Except(declared).Take(5))}], " +
            $"unexpected [{string.Join(",", declared.Except(expected).Take(5))}]");
    }

    [Fact]
    public void LinkPool_IsAtLeastAsLargeAsTheCommandPool()
    {
        // TASK-238: the pools are global and the ribbon builds by tab, so a link-heavy module whose tab
        // builds first can grey out another module's links. Keeping the link pool as large as the command
        // pool makes that unreachable for realistic modules; shrinking it brings the unfairness back.
        Assert.True(ProxySlotPoolSpec.LinkSlotCount >= ProxySlotPoolSpec.CommandSlotCount,
            $"The link pool ({ProxySlotPoolSpec.LinkSlotCount}) is smaller than the command pool " +
            $"({ProxySlotPoolSpec.CommandSlotCount}). TASK-238 sized it to match so that one module's links cannot " +
            "exhaust the pool and grey out another module's: keep it at least as large, and regenerate " +
            "RadKitProxySlots.cs with it.");
    }

    [Fact]
    public void GeneratedFile_UsesTheSpecifiedNamespace()
    {
        // ProxyTypePool resolves "{SlotNamespace}.{prefix}{i:D4}" — a namespace change in the
        // generator without a spec change would make every lookup miss.
        Assert.Contains($"namespace {ProxySlotPoolSpec.SlotNamespace};", GeneratedSource());
    }
}
