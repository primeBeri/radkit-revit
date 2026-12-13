using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace ConsumerModule;

/// <summary>The module entry: compiles against the packed SDK's module contract.</summary>
public sealed class ConsumerModuleEntry : IRadKitModule
{
    private IRadKitLogger? _log;

    public void OnLoad(IRadKitServiceProvider services)
    {
        _log = services.GetLogger();
        _log.Info("Consumer module loaded from {DataDirectory}", services.GetDataDirectory());
    }

    public void OnRevitStartup(object application) { }

    public void OnRevitShutdown(object application) { }

    public void OnUnload() => _log?.Info("Consumer module unloading");
}

/// <summary>A command: compiles against the packed SDK's command contract and the Revit API references.</summary>
[Transaction(TransactionMode.ReadOnly)]
public sealed class HelloCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        Output.WriteLine("Hello from the consumer module.");
        Log.Info("Hello ran in {Version}", data.Application.Application.VersionNumber);
        return Result.Succeeded;
    }
}
