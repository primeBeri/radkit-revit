using System;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-186 AC#2 (CQ-22): <c>WriteElementLink(long)</c> is the member an implementer writes, and the
/// <c>ElementId</c> overload is a default interface member. So an <see cref="IOutputChannel"/> implementer
/// names no Revit type, and <see cref="FakeOutputChannel"/> constructs and records links headless
/// (<c>.claude/rules/testing.md</c>).
/// </summary>
public sealed class FakeOutputChannelTests
{
    [Fact]
    public void FakeOutputChannel_RecordsEveryWrite_IncludingElementLinks_Headless()
    {
        var output = new FakeOutputChannel();

        output.WriteHeader("Rooms");
        output.WriteLine("Found 2");
        output.WriteElementLink(42L, "Room 101");
        output.WriteElementLink(43L);

        Assert.Equal(new[] { "Found 2" }, output.Lines);
        var links = output.Entries.Where(e => e.Kind == FakeOutputKind.ElementLink).ToList();
        Assert.Equal(new long?[] { 42L, 43L }, links.Select(l => l.ElementIdValue));
        Assert.Equal(new[] { "Room 101", "43" }, links.Select(l => l.Text));
    }

    [Fact]
    public void ACoreThatWritesThroughIOutputChannel_RunsHeadless_AgainstTheFake()
    {
        // The interface still carries the ElementId overload (a default member); a call through it loads the
        // interface without loading RevitAPI, as IRadKitUiService's Revit-typed defaults do.
        var output = new FakeOutputChannel();

        ReportCore.Write(output, roomCount: 3);

        Assert.Equal(new[] { "3 rooms" }, output.Lines);
        Assert.Equal(FakeOutputKind.Header, output.Entries[0].Kind);
    }

    /// <summary>A Revit-free core of the kind a module writes, taking the output channel as its interface.</summary>
    private static class ReportCore
    {
        public static void Write(IOutputChannel output, int roomCount)
        {
            output.WriteHeader("Rooms");
            output.WriteLine($"{roomCount} rooms");
        }
    }

    [Fact]
    public void NullOutputChannel_AcceptsAnElementLinkById()
        => NullOutputChannel.Instance.WriteElementLink(42L, "ignored");

    [Fact]
    public void AnEmptyLabel_RecordsTheId_AsTheRealChannelShowsIt()
    {
        var output = new FakeOutputChannel();

        output.WriteElementLink(7L, "");

        Assert.Equal("7", Assert.Single(output.Entries).Text);
    }

    [Fact]
    public void ACoreInARevitCompiledAssembly_CallingTheLongOverloadThroughTheInterface_RunsHeadless()
    {
        // The pattern the docs recommend, proved where it matters: the call site is compiled against the SDK
        // with Revit references (so the ElementId overload is in its overload set), JIT-compiled here, with no
        // RevitAPI.dll to load. HappyFixtureModule's OutputProbe is that call site (Pass 1 I2).
        var path = System.IO.Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule", "HappyFixtureModule.dll");
        var context = new System.Runtime.Loader.AssemblyLoadContext("output-probe", isCollectible: true);
        try
        {
            var probe = context.LoadFromAssemblyPath(path).GetType("RadKit.Fixtures.HappyFixtureModule.OutputProbe", throwOnError: true)!;
            var output = new FakeOutputChannel();

            probe.GetMethod("WriteLink")!.Invoke(null, [output]);

            var link = Assert.Single(output.Entries);
            Assert.Equal(42L, link.ElementIdValue);
            Assert.Equal("wall", link.Text);
        }
        finally
        {
            context.Unload();
        }
    }
}
