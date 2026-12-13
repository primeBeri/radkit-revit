using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using RadKit.Revit.Core.Loader;
using Xunit;

[assembly: AssemblyFixture(typeof(RadKit.Revit.SDK.Tests.RefusedTransitionCheck))]

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Makes every headless test a check of the loader's transition table (TASK-302): a refused transition throws, so a real
/// lifecycle path that the table does not allow fails whichever test drives it. The loader's catch-alls can turn that
/// throw into an ordinary <c>Error</c>, so each refusal is also recorded and <see cref="RefusedTransitionCheck"/> fails
/// the run at the end. A test that means to provoke a refusal opens <see cref="ExpectRefusals"/> (per async flow, so
/// parallel tests are unaffected).
/// </summary>
internal static class RefusedTransitionGuard
{
    private static readonly AsyncLocal<bool> Expected = new();

    internal static readonly ConcurrentQueue<string> Unexpected = new();

    [ModuleInitializer]
    internal static void Install()
        => ModuleRecordState.RefusedTransitionObserver = (record, from, to, reason) =>
        {
            if (Expected.Value)
                return;
            var message = $"The loader made a transition its table refuses: {record.Manifest?.Id ?? record.DirectoryPath} " +
                          $"{from} -> {to} ({reason}), in {TestContext.Current.Test?.TestDisplayName ?? "no test"}. " +
                          "Add it to ModuleStateTransitions if the path is legitimate.";
            Unexpected.Enqueue(message);
            throw new InvalidOperationException(message);
        };

    /// <summary>Lets refusals through (logged, State unchanged) until disposed, in this async flow only.</summary>
    public static IDisposable ExpectRefusals()
    {
        var scope = new Scope(Expected.Value);
        Expected.Value = true;
        return scope;
    }

    private sealed class Scope(bool previous) : IDisposable
    {
        public void Dispose() => Expected.Value = previous;
    }
}

/// <summary>
/// Fails the run when any test made a refused transition, even one a loader catch-all swallowed (TASK-302).
/// </summary>
public sealed class RefusedTransitionCheck : IDisposable
{
    public void Dispose()
    {
        if (!RefusedTransitionGuard.Unexpected.IsEmpty)
            throw new InvalidOperationException(string.Join(Environment.NewLine, RefusedTransitionGuard.Unexpected));
    }
}
