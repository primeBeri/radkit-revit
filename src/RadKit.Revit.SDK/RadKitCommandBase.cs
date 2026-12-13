using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.SDK;

/// <summary>
/// Optional abstract base class for RAD·kit module commands.
/// Inheriting from this class is not required — plain <see cref="IExternalCommand"/>
/// implementations continue to work unchanged.
/// </summary>
/// <remarks>
/// <para>
/// Deriving from <see cref="RadKitCommandBase"/> gives module commands zero-boilerplate
/// access to <see cref="Output"/>, <see cref="Log"/>, <see cref="Ui"/> and <see cref="Context"/> without constructor parameters
/// or service-locator calls. The RAD·kit proxy injects them (<see cref="Ui"/> resolves through
/// <see cref="Services"/>) before <see cref="Run"/> is called, via the <see cref="IRadKitCommandInitializer"/> contract.
/// </para>
/// <para>
/// If a command is invoked outside the RAD·kit proxy (e.g. by Revit directly during
/// testing), every member falls back to a null object — <see cref="Output"/>, <see cref="Log"/>,
/// <see cref="Services"/>, <see cref="Ui"/> and <see cref="Context"/> default to
/// <see cref="NullOutputChannel.Instance"/>, <see cref="NullLogger.Instance"/>,
/// <see cref="NullRadKitServiceProvider.Instance"/>, <see cref="NullRadKitUiService.Instance"/> and
/// <see cref="NullRevitCommandContext.Instance"/> — so no <see cref="System.NullReferenceException"/> is possible.
/// </para>
/// <para>
/// A module command needs no <c>[Transaction]</c> or <c>[Regeneration]</c> attribute, and one it declares has no
/// effect: Revit runs RAD·kit's proxy command, which runs this one, so every module command runs under
/// <see cref="TransactionMode.Manual"/> and <see cref="RegenerationOption.Manual"/>, the proxy's (and this base
/// class's) attributes. Open and commit transactions yourself, for example with
/// <see cref="IRevitCommandContext.RunTransaction"/>.
/// </para>
/// </remarks>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public abstract class RadKitCommandBase : IExternalCommand, IRadKitCommandInitializer
{
    /// <summary>
    /// Gets the output channel for writing user-facing results and progress.
    /// Defaults to <see cref="NullOutputChannel.Instance"/> until the proxy calls
    /// <see cref="IRadKitCommandInitializer.Initialize"/>.
    /// </summary>
    protected IOutputChannel Output { get; private set; } = NullOutputChannel.Instance;

    /// <summary>
    /// Gets the logger scoped to the owning module.
    /// Defaults to <see cref="NullLogger.Instance"/> until the proxy calls
    /// <see cref="IRadKitCommandInitializer.Initialize"/>.
    /// </summary>
    protected IRadKitLogger Log { get; private set; } = NullLogger.Instance;

    /// <summary>
    /// Gets the service provider scoped to the owning module — the gateway to framework
    /// services (via <see cref="IRadKitServiceProvider.GetService{T}"/>).
    /// </summary>
    /// <remarks>
    /// Never <see langword="null"/>: defaults to <see cref="NullRadKitServiceProvider.Instance"/> until the
    /// proxy calls <see cref="IRadKitCommandInitializer.Initialize"/>, so it stays the null provider only when
    /// a command runs outside the RAD·kit proxy (e.g. directly by Revit during testing).
    /// </remarks>
    protected IRadKitServiceProvider Services { get; private set; } = NullRadKitServiceProvider.Instance;

    /// <summary>
    /// Gets the dialogs and forms service (<see cref="IRadKitUiService"/>): selection lists,
    /// confirmations, prompts and progress.
    /// </summary>
    /// <remarks>
    /// Never <see langword="null"/>: when <see cref="Services"/> has no UI service (the command runs
    /// outside the RAD·kit proxy), this is <see cref="NullRadKitUiService.Instance"/>, which shows
    /// nothing and answers every prompt as cancelled.
    /// </remarks>
    protected IRadKitUiService Ui => Services.GetService<IRadKitUiService>() ?? NullRadKitUiService.Instance;

    /// <summary>
    /// Gets the thin Revit command context — active document/UIDocument handles, the current
    /// selection snapshot, and a named-transaction runner (<see cref="IRevitCommandContext"/>).
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="NullRevitCommandContext.Instance"/> until the proxy calls
    /// <see cref="IRadKitCommandInitializer.Initialize"/> — so it is never <see langword="null"/>.
    /// When the command runs outside the RAD·kit proxy (e.g. directly by Revit during testing),
    /// the null-object reports <c>HasActiveDocument == false</c>; reading
    /// <see cref="IRevitCommandContext.UiApplication"/> or calling
    /// <see cref="IRevitCommandContext.RunTransaction"/> then throws.
    /// </remarks>
    protected IRevitCommandContext Context { get; private set; } = NullRevitCommandContext.Instance;

    /// <summary>
    /// Optional failure message set by <see cref="Run"/> when returning
    /// <see cref="Result.Failed"/>. The value is propagated to Revit's
    /// <c>ref string message</c> parameter and shown to the user.
    /// </summary>
    protected string? ErrorMessage { get; set; }

    /// <inheritdoc/>
    void IRadKitCommandInitializer.Initialize(IOutputChannel output, IRadKitLogger log, IRadKitServiceProvider services, IRevitCommandContext context)
    {
        Output = output ?? NullOutputChannel.Instance;
        Log = log ?? NullLogger.Instance;
        Services = services ?? NullRadKitServiceProvider.Instance;
        Context = context ?? NullRevitCommandContext.Instance;
    }

    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var result = Run(commandData);

        if (result == Result.Failed && !string.IsNullOrEmpty(ErrorMessage))
            message = ErrorMessage!;

        return result;
    }

    /// <summary>
    /// Override this method to implement the command logic.
    /// <see cref="Output"/> and <see cref="Log"/> are ready to use on entry.
    /// </summary>
    /// <param name="data">The Revit external command data provided by the framework.</param>
    /// <returns>
    /// <see cref="Result.Succeeded"/>, <see cref="Result.Cancelled"/>, or
    /// <see cref="Result.Failed"/>. When returning <see cref="Result.Failed"/>,
    /// set <see cref="ErrorMessage"/> to provide a user-visible failure description.
    /// </returns>
    protected abstract Result Run(ExternalCommandData data);
}
