using System;
using System.Linq;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// <see cref="EventTracker"/>. Its log calls are structured templates with their values as arguments, never
/// concatenated text (TASK-186 AC#4), so the assertions read the recorded template, arguments and exception.
/// </summary>
public class EventTrackerTests
{
    private const string ReleasedTemplate = "{Count} Revit event subscriptions released";

    [Fact]
    public void Register_then_UnsubscribeAll_invokes_all_lambdas()
    {
        var logger = new FakeRadKitLogger();
        var tracker = new EventTracker(logger);
        var callCount = 0;

        tracker.Register(() => callCount++);
        tracker.Register(() => callCount++);
        tracker.Register(() => callCount++);

        tracker.UnsubscribeAll();

        Assert.Equal(3, callCount);
        var released = Assert.Single(logger.Entries, e => e.Level == RadKitLogLevel.Debug);
        Assert.Equal(ReleasedTemplate, released.Message);
        Assert.Equal(new object[] { 3 }, released.Args);
    }

    [Fact]
    public void UnsubscribeAll_is_idempotent()
    {
        var logger = new FakeRadKitLogger();
        var tracker = new EventTracker(logger);
        var callCount = 0;
        tracker.Register(() => callCount++);

        tracker.UnsubscribeAll(); // first call: invokes lambda, clears list
        tracker.UnsubscribeAll(); // second call: list is empty, logs 0 released

        Assert.Equal(1, callCount);
        var released = logger.Entries.Where(e => e.Level == RadKitLogLevel.Debug).ToList();
        Assert.Equal(2, released.Count);
        Assert.Equal(new object[] { 0 }, released[1].Args);
    }

    [Fact]
    public void UnsubscribeAll_continues_after_failing_lambda_and_logs_the_exception_not_its_text()
    {
        var logger = new FakeRadKitLogger();
        var tracker = new EventTracker(logger);
        var callCount = 0;
        var failure = new InvalidOperationException("event source {disposed}");

        tracker.Register(() => callCount++);
        tracker.Register(() => throw failure);
        tracker.Register(() => callCount++);

        tracker.UnsubscribeAll();

        Assert.Equal(2, callCount); // first and third ran
        var warning = Assert.Single(logger.Entries, e => e.Level == RadKitLogLevel.Warning);
        Assert.Same(failure, warning.Exception);
        // The message (braces included) is never part of the template, where it would be parsed as a property.
        Assert.DoesNotContain("disposed", warning.Message);
        Assert.Single(logger.Entries, e => e.Level == RadKitLogLevel.Debug); // completion log still fires
    }
}
