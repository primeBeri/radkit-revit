using System;
using System.Reflection;
using RadKit.Revit.Core.Loader;
using Serilog.Events;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-152 AC#5: a WPF field the scrubber cannot find means WPF's internals changed and module unloads may stop
/// collecting, so it is logged at Warning, where support sees it, not at Debug.
/// </summary>
public class WpfScrubberLoggingTests
{
    [Fact]
    public void AMissingWpfField_IsNull_AndLoggedAtWarning()
    {
        LogCapture.Install();
        var name = $"NoSuchField_{Guid.NewGuid():N}";

        var field = WpfAssemblyCacheScrubber.Field(typeof(object), name, BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.Null(field);
        var logged = Assert.Single(LogCapture.Matching("Field", name));
        Assert.Equal(LogEventLevel.Warning, logged.Level);
    }
}
