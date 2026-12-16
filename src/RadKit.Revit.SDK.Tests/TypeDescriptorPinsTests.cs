using System.ComponentModel;
using System.Reflection;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-335: .NET's <c>TypeDescriptor</c> keeps every type it has described in static, strong caches for the rest of the
/// process. A WPF binding to an object without INotifyPropertyChanged, through a module enum property, or to a module
/// object shown as content, puts a module type there and pins its ALC, so an unload that times out reads those caches
/// to say which type. Read-only reflection, like <see cref="WpfTypeCachePins"/>.
/// </summary>
public sealed class TypeDescriptorPinsTests
{
    /// <summary>Stands in for a module class bound without INotifyPropertyChanged.</summary>
    private sealed class DescribedProbe
    {
        public int X { get; set; }
    }

    /// <summary>Stands in for a module enum shown through a binding.</summary>
    private enum ConvertedProbe
    {
        One,
    }

    [Fact]
    public void ATypeWhosePropertiesWereDescribed_IsNamed_ForItsAssembly()
    {
        _ = TypeDescriptor.GetProperties(typeof(DescribedProbe)); // what a binding to a non-INPC source does

        Assert.Contains(typeof(DescribedProbe).FullName, TypeDescriptorPins.FindModuleTypes([typeof(DescribedProbe).Assembly]));
    }

    [Fact]
    public void AnEnumWhoseConverterWasLookedUp_IsNamed()
    {
        _ = TypeDescriptor.GetConverter(typeof(ConvertedProbe)); // what showing an enum value through a binding does

        Assert.Contains(typeof(ConvertedProbe).FullName, TypeDescriptorPins.FindModuleTypes([typeof(ConvertedProbe).Assembly]));
    }

    [Fact]
    public void AnAssemblyWithNoDescribedType_HasNone()
    {
        Assert.Empty(TypeDescriptorPins.FindModuleTypes([typeof(Assert).Assembly]));
    }

    [Fact]
    public void NoAssemblies_HasNone()
    {
        Assert.Empty(TypeDescriptorPins.FindModuleTypes(System.Array.Empty<Assembly>()));
    }
}
