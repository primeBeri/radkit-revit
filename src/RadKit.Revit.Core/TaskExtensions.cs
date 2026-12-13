using System.Threading;
using System.Threading.Tasks;

namespace RadKit.Revit.Core;

/// <summary>Task helpers with no Revit or WPF types, so headless-tested code can use them.</summary>
internal static class TaskExtensions
{
    /// <summary>
    /// Observes <paramref name="task"/>'s failure when it ends, so work that is abandoned rather than awaited never
    /// surfaces as an unobserved task exception. Does nothing for a task that succeeds or is cancelled.
    /// </summary>
    public static void ObserveFaults(this Task task)
        => _ = task.ContinueWith(static t => _ = t.Exception, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
