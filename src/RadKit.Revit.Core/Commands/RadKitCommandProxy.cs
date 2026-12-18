using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Loader;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.Core.UI;
using RadKit.Revit.SDK;
using Serilog;
using Serilog.Context;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Base proxy class for all module push-buttons. Registered in the Default ALC.
/// Revit calls Execute() on a pre-compiled unique subclass (RadKitProxy_XXXX); this class
/// uses <c>this.GetType().FullName</c> as the CommandRegistry lookup key to find
/// and invoke the real <see cref="IExternalCommand"/> from the module's isolated ALC.
/// </summary>
/// <remarks>
/// MUST implement raw <see cref="IExternalCommand"/>, not Nice3point's ExternalCommand: the proxy resolves and runs the
/// module's command itself (<c>ResolveAndInitialize</c>), and a toolkit base class that hosts execution could run it
/// apart from the <see cref="CommandRegistry"/> state it needs.
///
/// <see cref="CommandRegistry"/> and the module ALC table are backed by AppDomain.CurrentDomain data, so every copy of
/// Core.dll in the process sees the same entries, whichever load context it is in. That is a defence: it does not
/// depend on whether Revit loads Core.dll more than once.
/// </remarks>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class RadKitCommandProxy : IExternalCommand
{
    /// <summary>
    /// Seam over command instantiation. Defaults to the production reflection activator; tests may
    /// substitute a fake. Ambient static (not a constructor parameter) because Revit constructs the
    /// proxy itself — consistent with the AppDomain-backed <see cref="CommandRegistry"/>. See
    /// <c>.claude/rules/loader.md</c>.
    /// </summary>
    internal static ICommandActivator CommandActivator { get; set; } = new ReflectionCommandActivator();

    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        // First, before anything that could pump input and let a key-up through: the keys held at the click (TASK-351).
        var modifierKeys = ModifierKeySnapshot.Current();
        var key = this.GetType().FullName!;

        // Keep the active UIApplication fresh for the Output window's element-link click handler
        // (cross-ALC safe via the AppDomain-backed store). Resolve ActiveUIDocument lazily at
        // click time from this reference — never cache the UIDocument itself.
        CommandRegistry.CurrentUiApplication = commandData.Application;

        if (!CommandRegistry.TryGetEntry(key, out var entry))
        {
            message = $"[RadKit] No command registered for proxy key '{key}'.";
            Log.Error("Proxy dispatch failed — no registry entry for key {ProxyKey}", key);
            return Result.Failed;
        }

        if (!CommandRegistry.TryGetModuleAlc(entry.ModuleGuid, out var moduleInfo))
        {
            message = $"[RadKit] Module '{entry.ModuleGuid}' is not active or has no load context.";
            Log.Error("Proxy dispatch failed — module {ModuleGuid} not active", entry.ModuleGuid);
            return Result.Failed;
        }

        var buttonName = entry.ButtonName;
        var userName = commandData.Application.Application.Username;
        var docTitle = commandData.Application.ActiveUIDocument?.Document?.Title ?? "(no document)";

        using (LogContext.PushProperty("CommandName", buttonName))
        using (LogContext.PushProperty("User", userName))
        using (LogContext.PushProperty("Document", docTitle))
        {
            var sw = Stopwatch.StartNew();
            Log.Debug("Executing {CommandName}", buttonName);

            // Captured inside the try if the command is a RadKitCommandBase subclass;
            // used in the catch to route the traceback to the Output pane (TASK-2.2).
            CoreOutputChannel? radkitChannel = null;

            try
            {
                // Resolve the module command (locate type in the module ALC, instantiate, inject
                // services for RadKitCommandBase subclasses). Extracted so the integration tests can
                // drive the same cross-ALC resolution without an ExternalCommandData — see below.
                var instance = ResolveAndInitialize(entry, moduleInfo, commandData.Application, modifierKeys, out radkitChannel);

                // Open an output block for this command. Lazy — emits nothing unless the command writes.
                radkitChannel?.BeginCommand(buttonName);

                var result = instance.Execute(commandData, ref message, elements);

                sw.Stop();
                radkitChannel?.EndCommand(OutcomePhrase(result), EndOf(result));
                switch (result)
                {
                    case Result.Succeeded:
                        Log.Information("Command {CommandName} completed in {Elapsed}ms",
                            buttonName, sw.ElapsedMilliseconds);
                        break;
                    case Result.Cancelled:
                        Log.Debug("Command {CommandName} cancelled by user", buttonName);
                        break;
                    case Result.Failed:
                        Log.Warning("Command {CommandName} returned Failed in {Elapsed}ms",
                            buttonName, sw.ElapsedMilliseconds);
                        break;
                }
                return result;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Log.Error(ex, "Command {CommandName} threw unhandled exception", buttonName);

                if (radkitChannel is not null)
                {
                    // RadKitCommandBase command — write a structured traceback to the Output pane
                    // and auto-open the window on the Output tab (TASK-2.2, AC #1-#3, #5), whatever its output value.
                    radkitChannel.WriteError(ex);
                    radkitChannel.EndCommand("failed", CommandEnd.Threw);
                    OutputWindow.ShowOrActivate(showOutputTab: true);
                    message = "[RadKit] Command failed — see the Output window for details.";
                }
                else
                {
                    // Plain IExternalCommand (non-RadKitCommandBase) or pre-instantiation failure
                    // — keep existing fallback: Revit shows the generic message (AC #6).
                    message = $"[RadKit] Command dispatch failed: {ex.Message}";
                }

                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// Resolves the module command for a dispatch entry: locates the command <see cref="Type"/> in the
    /// module's ALC (loading the shadow-copied assembly if not already loaded), instantiates it via the
    /// <see cref="CommandActivator"/> seam, and — for <see cref="RadKitCommandBase"/> subclasses —
    /// injects the per-module output channel, logger, services and a <see cref="RevitCommandContext"/>.
    /// <para>
    /// Extracted verbatim from <see cref="Execute"/> so the cross-ALC resolution path can be driven by
    /// the in-Revit integration tests (TASK-027): they cannot construct an
    /// <see cref="ExternalCommandData"/> to call <see cref="Execute"/>, so they look up the registry
    /// entry + module ALC themselves and call this directly, then invoke the resolved command. Behaviour
    /// is identical to the inline code it replaced.
    /// </para>
    /// <para><paramref name="modifierKeys"/> is what <see cref="Execute"/> read at the click; tests pass their own.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// A <see cref="RadKitCommandBase"/> command's module has no registered services, so it could not be initialised.
    /// </exception>
    internal static IExternalCommand ResolveAndInitialize(
        (Guid ModuleGuid, string CommandClass, string ButtonName, bool OutputOpensWindow) entry,
        (AssemblyLoadContext Alc, string ShadowCopyPath, string AssemblyFile) moduleInfo,
        UIApplication app,
        CommandModifierKeys modifierKeys,
        out CoreOutputChannel? radkitChannel)
    {
        // Prefer assemblies already loaded in the ALC — avoids redundant loads
        var assembly = moduleInfo.Alc.Assemblies
            .FirstOrDefault(a => a.GetType(entry.CommandClass, throwOnError: false) is not null);

        if (assembly is null)
        {
            // Shared containment guard — the activator load site already enforced this invariant;
            // the dispatch path must enforce the same one (TASK-068, QC-06).
            var assemblyPath = Loader.PathContainment.ResolveContained(
                moduleInfo.ShadowCopyPath, moduleInfo.AssemblyFile, "assembly");
            assembly = moduleInfo.Alc.LoadFromAssemblyPath(assemblyPath);
        }

        var commandType = assembly.GetType(entry.CommandClass)
            ?? throw new InvalidOperationException(
                $"Command type '{entry.CommandClass}' not found in module assembly.");

        var instance = CommandActivator.CreateCommand(commandType);

        // Inject output channel and logger into RadKitCommandBase subclasses.
        // Plain IExternalCommand implementations fail the cast and run unchanged.
        // Capture radkitChannel so the caller's catch block can route a traceback on failure (TASK-2.2).
        radkitChannel = null;
        if (instance is IRadKitCommandInitializer initializer)
        {
            // Uninitialised, the command would write to a null Output with a null context: a click that does nothing
            // (TASK-389). Execute's catch turns this into a failed dispatch Revit shows, and logs it.
            if (!CommandRegistry.TryGetModuleServices(entry.ModuleGuid, out var services) || services is null)
                throw new InvalidOperationException(
                    $"The command '{entry.ButtonName}' cannot run: its module's services are not registered. Reload the module or restart Revit.");

            var channel = services.GetOutputChannel(entry.ButtonName);
            radkitChannel = channel as CoreOutputChannel;
            if (radkitChannel is not null)
                radkitChannel.OpensWindow = entry.OutputOpensWindow; // the command's own output value (TASK-394)
            var context = new RevitCommandContext(app, modifierKeys);
            initializer.Initialize(channel, services.GetLogger(), services, context);
        }

        return instance;
    }

    /// <summary>Maps a command <see cref="Result"/> to how it ended, for the output presentation (TASK-394).</summary>
    private static CommandEnd EndOf(Result result) => result switch
    {
        Result.Succeeded => CommandEnd.Succeeded,
        Result.Cancelled => CommandEnd.Cancelled,
        _ => CommandEnd.Failed,
    };

    /// <summary>Maps a command <see cref="Result"/> to the phrase used in the output-block footer.</summary>
    private static string OutcomePhrase(Result result) => result switch
    {
        Result.Succeeded => "completed successfully",
        Result.Cancelled => "cancelled by user",
        Result.Failed => "failed",
        _ => result.ToString(),
    };
}
