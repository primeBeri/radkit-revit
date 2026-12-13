namespace RadKit.Revit.SDK;

/// <summary>
/// Minimum log level for a module. Mirrors Serilog's <c>LogEventLevel</c> integer values
/// so Core can cast directly: <c>(LogEventLevel)(int)radKitLevel</c>.
/// Keeps the SDK free of a Serilog NuGet dependency.
/// </summary>
public enum RadKitLogLevel
{
    /// <summary>Lowest verbosity. Equivalent to Serilog <c>Verbose</c>.</summary>
    Verbose = 0,

    /// <summary>Diagnostic information useful during development.</summary>
    Debug = 1,

    /// <summary>General operational events (module load, command execution).</summary>
    Information = 2,

    /// <summary>Unexpected but recoverable situations.</summary>
    Warning = 3,

    /// <summary>Failures that affect a single operation.</summary>
    Error = 4,

    /// <summary>Critical failures that require immediate attention.</summary>
    Fatal = 5,
}
