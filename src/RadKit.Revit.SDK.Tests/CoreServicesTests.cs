using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.Services;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the <see cref="CoreServices"/> registry that backs
/// <c>IRadKitServiceProvider.GetService&lt;T&gt;()</c>, and the
/// <see cref="OutputEntry.ElementIdValue"/> linkify payload.
/// </summary>
public class CoreServicesTests
{
    private interface IRegisteredService { }
    private sealed class RegisteredService : IRegisteredService { }
    private interface INeverRegisteredService { }

    [Fact]
    public void Get_RegisteredService_ReturnsImplementation()
    {
        var impl = new RegisteredService();
        CoreServices.Register<IRegisteredService>(impl);
        Assert.Same(impl, CoreServices.Get<IRegisteredService>());
    }

    [Fact]
    public void Get_UnregisteredService_ReturnsNull()
        => Assert.Null(CoreServices.Get<INeverRegisteredService>());

    [Fact]
    public void OutputEntry_ElementLink_CarriesIdPayload()
    {
        var link = new OutputEntry("mod", "cmd", "Wall 1234", OutputEntryKind.ElementLink)
        {
            ElementIdValue = 1234,
        };
        Assert.Equal(OutputEntryKind.ElementLink, link.Kind);
        Assert.Equal(1234, link.ElementIdValue);
    }

    [Fact]
    public void OutputEntry_NonLink_HasNullIdPayload()
    {
        var line = new OutputEntry("mod", "cmd", "plain", OutputEntryKind.Line);
        Assert.Null(line.ElementIdValue);
    }
}
