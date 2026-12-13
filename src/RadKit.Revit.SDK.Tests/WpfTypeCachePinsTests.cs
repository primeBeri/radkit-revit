using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-312: WPF keeps every <see cref="DependencyObject"/> class it has used for the rest of the process, in
/// <c>DependencyObjectType</c>'s registry. A module's own window class held there pins its ALC, so an unload that times
/// out reads the registry to say so. Read-only reflection, like <see cref="WpfAssemblyCacheScrubber"/>.
/// </summary>
public sealed class WpfTypeCachePinsTests
{
    /// <summary>A WPF class defined in this assembly, standing in for a module's own window class.</summary>
    private sealed class ProbePanel : Panel;

    [Fact]
    public void AClassWpfHasRegistered_IsNamed_ForItsAssembly()
    {
        _ = DependencyObjectType.FromSystemType(typeof(ProbePanel)); // what WPF does when an instance is created

        var found = WpfTypeCachePins.FindModuleTypes([typeof(ProbePanel).Assembly]);

        Assert.Contains(typeof(ProbePanel).FullName, found);
    }

    [Fact]
    public void AnAssemblyWithNoRegisteredClass_HasNone()
    {
        Assert.Empty(WpfTypeCachePins.FindModuleTypes([typeof(Assert).Assembly]));
    }

    [Fact]
    public void NoAssemblies_HasNone()
    {
        Assert.Empty(WpfTypeCachePins.FindModuleTypes(System.Array.Empty<Assembly>()));
    }
}
