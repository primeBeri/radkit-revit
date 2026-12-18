using System;
using System.Linq;
using System.Runtime.Loader;
using System.Threading.Tasks;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-374: CommandRegistry's stores live in AppDomain data, so the whole process shares one of each. In Revit only the
/// UI thread writes them, but the headless suite loads modules from parallel test classes at once (ModuleLoaderTests,
/// ModuleIdentityTests, ...). A plain Dictionary written that way was corrupted, and a later serial lifecycle test failed
/// on its next write ("Operations that change non-concurrent collections must have exclusive access").
/// </summary>
public sealed class CommandRegistryConcurrencyTests
{
    [Fact]
    public void ModulesRegisteredAndUnregisteredFromManyThreadsAtOnce_LeaveTheRegistryWhole()
    {
        var modules = Enumerable.Range(0, 64).Select(_ => Guid.NewGuid()).ToArray();

        var failure = Record.Exception(() => Parallel.For(0, modules.Length * 50,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount) }, i =>
            {
                var module = modules[i % modules.Length];
                var proxy = $"RadKit.Test.Proxy_{module:N}_{i % 7}";
                CommandRegistry.RegisterProxy(proxy, module, "Cmd", "Button", outputOpensWindow: false);
                CommandRegistry.RegisterModuleAlc(module, AssemblyLoadContext.Default, "shadow", "module.dll");
                CommandRegistry.RegisterUrl(proxy, "https://example.invalid/");
                CommandRegistry.RegisterAvailability(proxy, AvailabilityPreset.Always);
                _ = CommandRegistry.TryGetEntry(proxy, out _);
                CommandRegistry.UnregisterModule(module);
            }));

        Assert.True(failure is null,
            $"CommandRegistry is written from several threads at once in the headless suite, and one of its stores broke: " +
            $"{failure}. Keep its stores concurrent (TASK-374).");
        Assert.All(modules, module => Assert.False(CommandRegistry.TryGetModuleAlc(module, out _)));
    }
}
