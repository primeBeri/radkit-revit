using System;
using System.Collections.Generic;
using System.IO;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// QC-19 (TASK-043) characterisation tests for <see cref="DisabledModulesStore"/> — a user's
/// disable choices must survive round-trips and degrade gracefully on missing/malformed files.
/// All tests use the explicit-path overloads against a per-test temp file; the real
/// %APPDATA% store is never touched.
/// </summary>
public class DisabledModulesStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly string _path;

    public DisabledModulesStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_dir, "disabled-modules.txt");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best-effort */ }
    }

    // ---- TASK-081 (MV-03): year-scoped store; TASK-111: no legacy fallback ----

    [Fact]
    public void DefaultPathFor_YearScopesThePath()
        => Assert.EndsWith(Path.Combine("RadKit", "Revit", "2025", "disabled-modules.txt"), DisabledModulesStore.DefaultPathFor(2025));

    [Fact]
    public void FileStore_ScopedFileMissing_StartsEmpty_EvenWhenTheLegacyFileExists()
    {
        // TASK-111: the pre-MV-03 un-scoped file at the RadKit\Revit root is never read, so a fresh year does not pick
        // up years-old disables.
        var legacyPath = _path;
        DisabledModulesStore.Save(new HashSet<Guid> { Guid.NewGuid() }, legacyPath);
        var store = new FileDisabledModulesStore(Path.Combine(_dir, "2026", "disabled-modules.txt"));

        Assert.Empty(store.Load());
    }

    [Fact]
    public void FileStore_ReadsAndWritesOnlyTheScopedFile()
    {
        var scopedPath = Path.Combine(_dir, "2026", "disabled-modules.txt");
        var legacyGuid = Guid.NewGuid();
        DisabledModulesStore.Save(new HashSet<Guid> { legacyGuid }, _path);
        var store = new FileDisabledModulesStore(scopedPath);

        var disabled = Guid.NewGuid();
        store.Save(new HashSet<Guid> { disabled });

        Assert.Equal(new HashSet<Guid> { disabled }, store.Load());
        Assert.Equal(new HashSet<Guid> { legacyGuid }, DisabledModulesStore.Load(_path)); // untouched
    }

    [Fact]
    public void SessionStore_KeepsTheSetForItsLifetime_AndIsolatesCallers()
    {
        // A loader with no year (a test's bare new ModuleLoader()) uses this store, never a file (TASK-111).
        var store = new SessionDisabledModulesStore();
        Assert.Empty(store.Load());

        var guid = Guid.NewGuid();
        var saved = new HashSet<Guid> { guid };
        store.Save(saved);
        saved.Clear();
        store.Load().Add(Guid.NewGuid());

        Assert.Equal(new HashSet<Guid> { guid }, store.Load());
    }

    [Fact]
    public void SaveThenLoad_RoundTripsTheSet()
    {
        var guids = new HashSet<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        DisabledModulesStore.Save(guids, _path);
        var loaded = DisabledModulesStore.Load(_path);

        Assert.Equal(guids, loaded);
    }

    [Fact]
    public void Save_CreatesTheParentDirectory()
    {
        Assert.False(Directory.Exists(_dir));

        DisabledModulesStore.Save(new HashSet<Guid> { Guid.NewGuid() }, _path);

        Assert.True(File.Exists(_path));
    }

    [Fact]
    public void Load_MissingFile_ReturnsEmptySet()
    {
        var loaded = DisabledModulesStore.Load(_path);

        Assert.Empty(loaded);
    }

    [Fact]
    public void Load_MalformedLines_KeepsValidGuidsAndSkipsGarbage()
    {
        var good1 = Guid.NewGuid();
        var good2 = Guid.NewGuid();
        Directory.CreateDirectory(_dir);
        File.WriteAllLines(_path, new[]
        {
            good1.ToString("D"),
            "not-a-guid",
            "",
            "   ",
            $"  {good2:D}  ",       // whitespace-padded — must be trimmed and kept
            "12345",
        });

        var loaded = DisabledModulesStore.Load(_path);

        Assert.Equal(new HashSet<Guid> { good1, good2 }, loaded);
    }

    [Fact]
    public void Load_DuplicateLines_Deduplicate()
    {
        var guid = Guid.NewGuid();
        Directory.CreateDirectory(_dir);
        File.WriteAllLines(_path, new[] { guid.ToString("D"), guid.ToString("D"), guid.ToString("B") });

        var loaded = DisabledModulesStore.Load(_path);

        Assert.Single(loaded);
        Assert.Contains(guid, loaded);
    }

    [Fact]
    public void SaveEmptySet_LoadReturnsEmpty()
    {
        DisabledModulesStore.Save(new HashSet<Guid> { Guid.NewGuid() }, _path);
        DisabledModulesStore.Save(new HashSet<Guid>(), _path);

        Assert.Empty(DisabledModulesStore.Load(_path));
    }
}
