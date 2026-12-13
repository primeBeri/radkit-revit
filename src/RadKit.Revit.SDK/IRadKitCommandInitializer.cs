namespace RadKit.Revit.SDK;

/// <summary>
/// Infrastructure interface implemented by <see cref="RadKitCommandBase"/> to allow
/// the RAD·kit Core proxy to inject the output channel, logger, service provider, and
/// Revit command context before a command's <see cref="RadKitCommandBase.Run"/> method is invoked.
/// </summary>
/// <remarks>
/// Module code doesn't call it. RAD·kit Core's proxy calls it before each run, and so does
/// <c>RevitCommandRunner</c> in RadKit.Revit.SDK.Testing, which module repositories use to run their
/// commands in in-Revit tests. It is public and frozen across 1.x (decision-025).
/// <see cref="RadKitCommandBase"/> implements it via explicit interface implementation
/// so <c>Initialize</c> is invisible on derived command types but callable by the
/// Core dispatcher via a pattern such as:
/// <code>
/// if (instance is IRadKitCommandInitializer init)
///     init.Initialize(outputChannel, logger, services, context);
/// </code>
/// </remarks>
public interface IRadKitCommandInitializer
{
    /// <summary>
    /// Injects the output channel, logger, service provider, and Revit command context into a
    /// <see cref="RadKitCommandBase"/> instance before its <see cref="RadKitCommandBase.Run"/>
    /// method is called.
    /// </summary>
    /// <param name="output">The output surface scoped to the current command execution.</param>
    /// <param name="log">The logger scoped to the owning module.</param>
    /// <param name="services">The service provider scoped to the owning module.</param>
    /// <param name="context">The Revit command context (document/selection handles and transaction runner).</param>
    void Initialize(IOutputChannel output, IRadKitLogger log, IRadKitServiceProvider services, IRevitCommandContext context);
}
