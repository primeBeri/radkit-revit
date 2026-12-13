using System.Runtime.InteropServices;

namespace RadKit.Fixtures.PrivateDepFixtureModule;

/// <summary>
/// TASK-221: a call into the module's private native dependency (e_sqlite3 from SQLitePCLRaw.lib.e_sqlite3). It
/// resolves only if the module's ALC maps the DllImport to the payload's runtimes/{rid}/native copy. Revit-free, so the
/// headless suite can call it through reflection.
/// </summary>
public static class NativeProbe
{
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_libversion_number();

    /// <summary>SQLite's version number, e.g. 3046001 for 3.46.1.</summary>
    public static int SqliteVersion() => sqlite3_libversion_number();
}
