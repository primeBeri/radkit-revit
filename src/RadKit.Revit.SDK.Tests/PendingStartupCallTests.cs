using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-150 AC#1: the Revit-free half of <c>RevitHost.WhenReady</c>'s deferred start-up call. It runs at
/// most once, and never once the module's load context has begun to unload (a failed or rolled-back
/// start-up), so a released module never gets a call that would pin its context and double its handlers.
/// <c>WhenReady</c> itself names <c>UIApplication</c> and is covered in-Revit (RevitHostIntegrationTests).
/// </summary>
public sealed class PendingStartupCallTests
{
    [Fact]
    public void TryTake_IsTrueOnce_AndUnsubscribesOnce()
    {
        var unsubscribed = 0;
        var pending = PendingStartupCall.For(() => { }, () => unsubscribed++);

        Assert.True(pending.TryTake());
        Assert.False(pending.TryTake());
        Assert.Equal(1, unsubscribed);
    }

    [Fact]
    public void TheModulesContextUnloadingFirst_CancelsTheCall()
    {
        var (context, entry) = LoadFixtureEntry("pending-startup-call");
        var callback = Delegate.CreateDelegate(typeof(Action), entry, "OnUnload"); // the module's code
        var unsubscribed = 0;
        var pending = PendingStartupCall.For(callback, () => unsubscribed++);

        context.Unload();

        Assert.Equal(1, unsubscribed);      // the Revit handler is gone with the module
        Assert.False(pending.TryTake());    // and a late event cannot run the call
        Assert.Equal(1, unsubscribed);
    }

    [Fact]
    public void ACallTakenBeforeTheUnload_IsNotUnsubscribedTwice()
    {
        var (context, entry) = LoadFixtureEntry("pending-startup-call-taken");
        var unsubscribed = 0;
        var pending = PendingStartupCall.For(Delegate.CreateDelegate(typeof(Action), entry, "OnUnload"), () => unsubscribed++);

        Assert.True(pending.TryTake());
        context.Unload();

        Assert.Equal(1, unsubscribed);
    }

    [Fact]
    public void ACallbackBoundToAModuleObject_IsCancelledWithTheModulesContext()
    {
        // The method is here (Default context), the target is the module's object: its context is the one.
        var (context, entry) = LoadFixtureEntry("pending-startup-call-target");
        var touch = typeof(PendingStartupCallTests).GetMethod(nameof(Touch), BindingFlags.NonPublic | BindingFlags.Static)!;
        var pending = PendingStartupCall.For(Delegate.CreateDelegate(typeof(Action), entry, touch), () => { });

        context.Unload();

        Assert.False(pending.TryTake());
    }

    [Fact]
    public void AFailingUnsubscribe_DoesNotAbortTheUnload()
    {
        var (context, entry) = LoadFixtureEntry("pending-startup-call-throwing");
        var pending = PendingStartupCall.For(
            Delegate.CreateDelegate(typeof(Action), entry, "OnUnload"), () => throw new InvalidOperationException("Revit is gone"));

        context.Unload(); // does not throw

        Assert.False(pending.TryTake());
    }

    /// <summary>A fresh collectible context holding the PrivateDep fixture, and its entry object (module code).</summary>
    private static (AssemblyLoadContext Context, object Entry) LoadFixtureEntry(string contextName)
    {
        var context = new AssemblyLoadContext(contextName, isCollectible: true);
        var assembly = context.LoadFromAssemblyPath(
            Path.Combine(AppContext.BaseDirectory, "TestAssets", "HandOff", "PrivateDepFixtureModule.dll"));
        var type = assembly.GetType("RadKit.Fixtures.PrivateDepFixtureModule.PrivateDepEntry", throwOnError: true)!;
        return (context, Activator.CreateInstance(type)!);
    }

    internal static void Touch(object target) => _ = target;
}
