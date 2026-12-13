using System;
using System.IO;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers LOAD-04: Module error isolation — a failing module must not prevent other modules from loading.
/// </summary>
public class ModuleLoaderTests
{
    [Fact]
    public void LoadAll_MalformedModuleYaml_SetsModuleToErrorState()
    {
        // Arrange: create a temp modules directory with one malformed HUML module
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        var malformedDir = Path.Combine(tempRoot, "malformed-module");
        Directory.CreateDirectory(malformedDir);

        // Write malformed HUML — no header, invalid syntax
        File.WriteAllText(
            Path.Combine(malformedDir, "module.huml"),
            "This is not valid HUML\nguid: [unclosed\n  bad-indent::\n   worse:: :::\n");

        // A directory without module.huml — must be ignored (not counted as a module)
        var ignoredDir = Path.Combine(tempRoot, "no-yaml-dir");
        Directory.CreateDirectory(ignoredDir);

        try
        {
            // Act: LoadAll must not throw, even with malformed HUML
            var loader = new ModuleLoader();
            Exception? exception = null;
            try { loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig()); }
            catch (Exception ex) { exception = ex; }

            // Assert: no exception escaped LoadAll
            Assert.Null(exception);

            // Assert: exactly one module record (the malformed one; ignored dir has no module.huml)
            Assert.Single(loader.Modules);

            // Assert: the malformed module must be in Error state with a non-null ErrorMessage
            var record = loader.Modules[0];
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
        }
        finally
        {
            // Cleanup temp directory
            try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ }
        }
    }

    [Fact]
    public void LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState()
    {
        // LOAD-04: A module whose IRadKitModule.OnLoad() throws must end in ModuleState.Error with its
        // ErrorMessage, while every other valid module in the same scan still
        // reaches ModuleState.Active (error isolation).
        //
        // Both the throwing and the healthy IRadKitModule are supplied in-memory via the TASK-021
        // IModuleActivator seam — no compiled module DLL is required. The fake activator skips the
        // assembly load/entry-type resolution entirely, so the temp module dirs need only a valid
        // module.huml.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "throwing-module", "11111111-1111-1111-1111-111111111111", "rad.test.throwing");
        WriteValidModule(tempRoot, "healthy-module", "22222222-2222-2222-2222-222222222222", "rad.test.healthy");

        var loader = new ModuleLoader(new FakeModuleActivator(id =>
            id == "rad.test.throwing" ? new ThrowingModule() : new NoOpModule()));
        try
        {
            // Act: LoadAll must not throw even though one module's OnLoad throws.
            Exception? escaped = null;
            try { loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig()); }
            catch (Exception ex) { escaped = ex; }

            Assert.Null(escaped);
            Assert.Equal(2, loader.Modules.Count);

            // The throwing module ends in Error with the OnLoad failure in its message. The exception itself is
            // logged and then dropped with its released ALC, which it would pin (TASK-207).
            var throwing = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.throwing");
            Assert.Equal(ModuleState.Error, throwing.State);
            Assert.Contains("Simulated OnLoad failure.", throwing.ErrorMessage);

            // Error isolation: the other valid module still reaches Active.
            var healthy = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.healthy");
            Assert.Equal(ModuleState.Active, healthy.State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_ManifestWithAssemblyTraversal_SetsModuleToErrorState()
    {
        // Arrange: create a temp modules directory with a syntactically valid module.huml
        // whose assembly field is a path-traversal value — must be rejected by Validate().
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        var moduleDir = Path.Combine(tempRoot, "traversal-module");
        Directory.CreateDirectory(moduleDir);

        // HUML conventions: 2-space indent, quoted GUID, kebab-case keys.
        // The assembly value uses a relative traversal — Validate() must reject it.
        // Forward slashes are used deliberately: a backslash ("..\\…") is an invalid HUML string
        // escape and would fail at the parse step before Validate() runs. Path.GetFileName treats
        // "../escape.dll" as a non-bare filename, so Validate() rejects it as intended.
        File.WriteAllText(
            Path.Combine(moduleDir, "module.huml"),
            "%HUML v0.2.0\n" +
            "guid: \"AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA\"\n" +
            "id: \"test.traversal\"\n" +
            "assembly: \"../escape.dll\"\n" +
            "entry-type: \"Test.TraversalEntry\"\n");

        try
        {
            // Act: LoadAll must not throw; the validation error must be captured as Error state.
            var loader = new ModuleLoader();
            Exception? ex = null;
            try { loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig()); }
            catch (Exception caught) { ex = caught; }

            // Assert: no exception escaped LoadAll
            Assert.Null(ex);

            // Assert: exactly one module record
            Assert.Single(loader.Modules);

            // Assert: Error state with a non-null ErrorMessage mentioning the assembly/manifest
            var record = loader.Modules[0];
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
            Assert.Contains("Invalid module.huml", record.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ }
        }
    }

    [Fact]
    public void LoadAll_ManifestWithInvalidButtonType_SetsModuleToErrorState_WithActionableMessage()
    {
        // TASK-061 AC #4: the Step-1 deserialize catch must fold the underlying exception's detail
        // into ErrorMessage (not just Error) — that's the field the Module Management dialog
        // actually renders (ModuleManagementDialog.BuildModuleRow binds ErrorMessage only). `type`
        // is a deliberate hard-fail (see .claude/rules/huml.md), so this also doubles as the
        // loader-level companion to ModuleManifestDeserializationTests.Manifest_InvalidButtonType_Throws.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        var moduleDir = Path.Combine(tempRoot, "bad-type-module");
        Directory.CreateDirectory(moduleDir);

        File.WriteAllText(
            Path.Combine(moduleDir, "module.huml"),
            "%HUML v0.2.0\n" +
            "guid: \"AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE\"\n" +
            "id: \"test.badtype\"\n" +
            "name: \"Bad Type Module\"\n" +
            "version: \"1.0.0\"\n" +
            "status: \"development\"\n" +
            "author: \"Test\"\n" +
            "min-core-version: \"0.9.0\"\n" +
            "min-revit-version: 2026\n" +
            "assembly: \"fake.dll\"\n" +
            "entry-type: \"Test.BadType.Entry\"\n" +
            "ribbon::\n" +
            "  - ::\n" +
            "    tab: \"Test Tab\"\n" +
            "    panels::\n" +
            "      - ::\n" +
            "        name: \"Test Panel\"\n" +
            "        order: 10\n" +
            "        buttons::\n" +
            "          - ::\n" +
            "            type: \"pushh\"\n" +
            "            name: \"BadTypeButton\"\n");

        try
        {
            var loader = new ModuleLoader();
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.Error);
            Assert.NotNull(record.ErrorMessage);
            // The enriched message names the bad field and value — not just the generic wrapper.
            Assert.Contains("type", record.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("pushh", record.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ }
        }
    }

    [Fact]
    public void DispatchRevitStartup_ModuleThrows_IsolatesToErrorState()
    {
        // LOAD-04 for the *startup* phase: a module whose OnRevitStartup() throws must end in
        // ModuleState.Error (via SetError), while a sibling healthy module stays Active. This is a
        // distinct code path from the OnLoad-throws test — DispatchRevitStartup + its catch — and
        // had no coverage. Both modules load cleanly (reaching Active) before startup is dispatched.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "startup-throwing-module", "33333333-3333-3333-3333-333333333333", "rad.test.startupthrow");
        WriteValidModule(tempRoot, "healthy-module", "44444444-4444-4444-4444-444444444444", "rad.test.healthy");

        var loader = new ModuleLoader(new FakeModuleActivator(id =>
            id == "rad.test.startupthrow" ? new StartupThrowingModule() : new NoOpModule()));
        try
        {
            var revitApp = new object();
            loader.LoadAllWithoutStartup(tempRoot, revitApp, new CoreConfig());

            // Both modules load cleanly first (OnLoad does not throw for either).
            Assert.Equal(2, loader.LoadedCount);

            // Act: dispatch startup — must not throw even though one module's OnRevitStartup throws.
            Exception? escaped = null;
            try { loader.DispatchRevitStartup(revitApp); }
            catch (Exception ex) { escaped = ex; }
            Assert.Null(escaped);

            var thrower = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.startupthrow");
            Assert.Equal(ModuleState.Error, thrower.State);
            Assert.Null(thrower.Error); // logged, then dropped as it is released: the exception would pin its ALC (TASK-293)
            Assert.NotNull(thrower.ErrorMessage);

            var healthy = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.healthy");
            Assert.Equal(ModuleState.Active, healthy.State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void FindRecord_ReturnsActiveModule_NullForUnknownOrErrored()
    {
        // FindRecord filters on State == Active (the command-dispatch proxy relies on this):
        //  - a known, Active GUID resolves to its record
        //  - an unknown GUID resolves to null
        //  - an Errored module's GUID resolves to null (it is not dispatchable)
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        var activeGuid = new Guid("55555555-5555-5555-5555-555555555555");
        var erroredGuid = new Guid("66666666-6666-6666-6666-666666666666");
        WriteValidModule(tempRoot, "active-module", activeGuid.ToString(), "rad.test.active");
        WriteValidModule(tempRoot, "errored-module", erroredGuid.ToString(), "rad.test.errored");

        var loader = new ModuleLoader(new FakeModuleActivator(id =>
            id == "rad.test.errored" ? new ThrowingModule() : new NoOpModule()));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            // Known Active GUID resolves.
            var found = loader.FindRecord(activeGuid);
            Assert.NotNull(found);
            Assert.Equal("rad.test.active", found!.Manifest?.Id);

            // Unknown GUID → null.
            Assert.Null(loader.FindRecord(Guid.NewGuid()));

            // Errored module's GUID → null (State != Active).
            Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules, m => m.Manifest?.Guid == erroredGuid).State);
            Assert.Null(loader.FindRecord(erroredGuid));
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadedCount_AndFailedCount_ReflectMixedScan()
    {
        // The two count properties must reflect a mixed scan: one healthy module reaches Active
        // and one OnLoad-throwing module ends Error → LoadedCount == 1, FailedCount == 1.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "ok-module", "77777777-7777-7777-7777-777777777777", "rad.test.ok");
        WriteValidModule(tempRoot, "bad-module", "88888888-8888-8888-8888-888888888888", "rad.test.bad");

        var loader = new ModuleLoader(new FakeModuleActivator(id =>
            id == "rad.test.bad" ? new ThrowingModule() : new NoOpModule()));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            Assert.Equal(1, loader.LoadedCount);
            Assert.Equal(1, loader.FailedCount);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_NonexistentDirectory_NoModulesNoThrow()
    {
        // The !Directory.Exists early-return branch: a missing modules directory must yield zero
        // records and must not throw.
        var missing = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"), "does-not-exist");

        var loader = new ModuleLoader();
        Exception? escaped = null;
        try { loader.LoadAllWithoutStartup(missing, new object(), new CoreConfig()); }
        catch (Exception ex) { escaped = ex; }

        Assert.Null(escaped);
        Assert.Empty(loader.Modules);
        Assert.Equal(0, loader.LoadedCount);
    }

    [Fact]
    public void LoadAll_CalledTwice_ResetsModuleList()
    {
        // Each LoadAllWithoutStartup re-scan clears the prior records (_modules.Clear()) — records
        // must not accumulate across scans. This is the invariant the concurrency test leans on.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "solo-module", "99999999-9999-9999-9999-999999999999", "rad.test.solo");

        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()));
        string? firstScanCopy = null;
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Assert.Single(loader.Modules);
            // The second scan clears the records, so CleanUp will never see the FIRST scan's
            // shadow copy — capture it for the explicit delete below.
            firstScanCopy = loader.SnapshotModules().Single().ShadowCopyPath;

            // Second scan of the same directory must not double the record count.
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Assert.Single(loader.Modules);
        }
        finally
        {
            ShadowCopyHelper.TryDeleteCopy(firstScanCopy);
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_ModuleThrowsOutsideTheGuardedSteps_LandsInError_AndLaterModulesStillLoad()
    {
        // TASK-145 (V1-06): LoadModule guards each step it expects to fail, but an exception from
        // anywhere else used to escape the scan loop, so every module after it was never scanned. The
        // scan isolates each module now. The trigger: OnLoad's crash marker is left in a finally outside the guarded
        // steps, so a marker store that throws there escapes LoadModule. (It was `panels: null` until TASK-215, then a
        // module.huml of `null` until TASK-242 made that a parse failure; if this one gets its own error, find another.)
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "a-throws", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD1", "rad.test.throws");
        WriteValidModule(tempRoot, "b-after", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD2", "rad.test.after");
        var markers = new ArmableLoadMarkers { ThrowOnLeave = true, OnlyFor = Guid.Parse("DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD1") };

        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), loadMarkers: markers);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var thrower = Assert.Single(loader.Modules, m => Path.GetFileName(m.DirectoryPath) == "a-throws");
            Assert.Equal(ModuleState.Error, thrower.State);
            Assert.StartsWith("Unexpected failure loading module:", thrower.ErrorMessage);

            var after = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.after");
            Assert.Equal(ModuleState.Active, after.State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_AModuleHumlOfJustNull_IsAParseFailure_AndLaterModulesStillLoad()
    {
        // TASK-242: HUML parses `null` to a null manifest. It used to reach a dereference outside the guarded steps and
        // read 'Unexpected failure loading module: Object reference not set…', which tells the user nothing.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "a-null", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD3", "rad.test.null");
        File.WriteAllText(Path.Combine(tempRoot, "a-null", "module.huml"), "null\n");
        WriteValidModule(tempRoot, "b-after", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD4", "rad.test.after");

        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var nulled = Assert.Single(loader.Modules, m => Path.GetFileName(m.DirectoryPath) == "a-null");
            Assert.Equal(ModuleState.Error, nulled.State);
            Assert.True(nulled.ManifestParseFailed);
            Assert.StartsWith("Failed to parse module.huml:", nulled.ErrorMessage);
            Assert.Contains("null", nulled.ErrorMessage);
            Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.after").State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_DisabledGuidOnScan_EndsDisabledWithoutInstantiation_SiblingActive()
    {
        // TASK-043 (deferred from TASK-022): the disabled-on-scan branch, now deterministic via the
        // IDisabledModulesStore seam — no dependence on the real %APPDATA% file. A module whose GUID
        // is in the disabled set must end Disabled with Module null and must NEVER be instantiated,
        // while a sibling enabled module in the same scan reaches Active.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        var disabledGuid = new Guid("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAA1");
        WriteValidModule(tempRoot, "disabled-module", disabledGuid.ToString(), "rad.test.disabled");
        WriteValidModule(tempRoot, "enabled-module", "BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBB2", "rad.test.enabled");

        var instantiatedIds = new List<string>();
        var loader = new ModuleLoader(
            new FakeModuleActivator(id => { instantiatedIds.Add(id); return new NoOpModule(); }),
            new FakeDisabledModulesStore(disabledGuid));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var disabled = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.disabled");
            Assert.Equal(ModuleState.Disabled, disabled.State);
            Assert.True(disabled.IsDisabled);
            Assert.Null(disabled.Module);
            Assert.DoesNotContain("rad.test.disabled", instantiatedIds); // never instantiated

            var enabled = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.enabled");
            Assert.Equal(ModuleState.Active, enabled.State);
            Assert.Contains("rad.test.enabled", instantiatedIds);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_MinRevitAboveRunningYear_SetsErrorBeforeActivation_SiblingActive()
    {
        // TASK-079 (MV-05): a module declaring min-revit-version above the running year must land
        // in Error BEFORE any activation (the fake activator must never see it), with a message
        // naming both the declared bound and the running year. An in-range sibling still loads.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "future-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC1", "rad.test.future",
            minRevitVersion: 2027);
        WriteValidModule(tempRoot, "in-range-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC2", "rad.test.inrange",
            minRevitVersion: 2025, maxRevitVersion: 2026);

        var instantiatedIds = new List<string>();
        var loader = new ModuleLoader(
            new FakeModuleActivator(id => { instantiatedIds.Add(id); return new NoOpModule(); }),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var future = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.future");
            Assert.Equal(ModuleState.Error, future.State);
            Assert.NotNull(future.ErrorMessage);
            Assert.Contains("2027", future.ErrorMessage);            // the module's declared bound
            Assert.Contains("2026", future.ErrorMessage);            // the running year
            Assert.DoesNotContain("rad.test.future", instantiatedIds); // gated before any load

            var inRange = Assert.Single(loader.Modules, m => m.Manifest?.Id == "rad.test.inrange");
            Assert.Equal(ModuleState.Active, inRange.State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_AssemblyBuiltForOtherRevitYear_SetsErrorBeforeActivation()
    {
        // TASK-127: min-revit-version is only a claim — a module DLL built against another year's
        // RevitAPI (e.g. a 2026 build hand-copied into the 2025 Modules folder, sharing a manifest
        // that allows both years) must land in Error naming both years, before any activation.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "wrong-year-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC6", "rad.test.wrongyear",
            assembly: "HappyFixtureModule.dll");
        var fixtureDll = Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule", "HappyFixtureModule.dll");
        File.Copy(fixtureDll, Path.Combine(tempRoot, "wrong-year-module", "HappyFixtureModule.dll"));

        var builtFor = ReadRevitApiYear(fixtureDll);
        var running = builtFor == 2025 ? 2026 : 2025;
        var instantiatedIds = new List<string>();
        var loader = new ModuleLoader(
            new FakeModuleActivator(id => { instantiatedIds.Add(id); return new NoOpModule(); }),
            runningRevitYear: running, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
            Assert.Contains($"Revit {builtFor}", record.ErrorMessage);
            Assert.Contains($"running Revit is {running}", record.ErrorMessage);
            Assert.Empty(instantiatedIds);                 // gated before any activation
            Assert.True(string.IsNullOrEmpty(record.ShadowCopyPath)); // ...and before shadow copy
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_AssemblyBuiltForRunningRevitYear_LoadsActive()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "right-year-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC7", "rad.test.rightyear",
            assembly: "HappyFixtureModule.dll");
        var fixtureDll = Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule", "HappyFixtureModule.dll");
        File.Copy(fixtureDll, Path.Combine(tempRoot, "right-year-module", "HappyFixtureModule.dll"));

        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()),
            runningRevitYear: ReadRevitApiYear(fixtureDll), loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Theory]
    [InlineData(+1, ModuleState.Error)]  // built on a newer SDK minor than Core's (TASK-125 AC#1)
    [InlineData(0, ModuleState.Active)]  // the same (AC#3)
    [InlineData(-1, ModuleState.Active)] // an older one (0.0): the binder takes Core's copy (AC#3)
    public void LoadAll_AssemblyBuiltAgainstAnotherSdkMinor_IsGatedBeforeActivationOnlyWhenNewer(int minorOffset, ModuleState expected)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "sdk-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC8", "rad.test.sdk", assembly: "Acme.Survey.dll");
        var core = ModuleCompatibilityGate.LoadedSdkVersion;
        var built = minorOffset < 0 ? new Version(0, 0, 0, 0) : new Version(core.Major, core.Minor + minorOffset, 0, 0);
        FakeCoreAssembly.Write(Path.Combine(tempRoot, "sdk-module", "Acme.Survey.dll"), null, assemblyName: "Acme.Survey",
            references: ("RadKit.Revit.SDK", built));
        var instantiatedIds = new List<string>();
        var loader = new ModuleLoader(new FakeModuleActivator(id => { instantiatedIds.Add(id); return new NoOpModule(); }));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(expected, record.State);
            if (expected == ModuleState.Error)
            {
                Assert.Contains($"RadKit.Revit.SDK {built.Major}.{built.Minor}", record.ErrorMessage);
                Assert.Contains($"SDK {core.Major}.{core.Minor}", record.ErrorMessage);
                Assert.Empty(instantiatedIds);                            // gated before any activation
                Assert.True(string.IsNullOrEmpty(record.ShadowCopyPath)); // ...and before shadow copy
            }
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_ActivationFailsBindingTheSdk_IsAnErrorNamingTheSdkAndBothVersions()
    {
        // TASK-125 AC#4: the backstop for a bind failure the metadata gate cannot see (e.g. a private dependency
        // built on a newer SDK).
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        WriteValidModule(tempRoot, "sdk-bind", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC9", "rad.test.sdkbind");
        var core = ModuleCompatibilityGate.LoadedSdkVersion;
        var needed = $"{core.Major}.{core.Minor + 1}";
        var loader = new ModuleLoader(new FakeModuleActivator(_ =>
            throw new FileLoadException("Could not load file or assembly.", $"RadKit.Revit.SDK, Version={needed}.0.0")));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.Contains($"RadKit.Revit.SDK {needed}", record.ErrorMessage);
            Assert.Contains($"SDK {core.Major}.{core.Minor}", record.ErrorMessage);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    private static int ReadRevitApiYear(string dll)
    {
        using var stream = File.OpenRead(dll);
        using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
        var md = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
        foreach (var handle in md.AssemblyReferences)
        {
            var reference = md.GetAssemblyReference(handle);
            if (md.GetString(reference.Name) == "RevitAPI")
                return 2000 + reference.Version.Major;
        }
        throw new InvalidOperationException($"{dll} has no RevitAPI reference");
    }

    [Fact]
    public void LoadAll_MaxRevitBelowRunningYear_SetsError()
    {
        // TASK-079 (MV-05): max-revit-version below the running year → Error naming both sides.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "legacy-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC3", "rad.test.legacy",
            maxRevitVersion: 2025);

        var loader = new ModuleLoader(
            new FakeModuleActivator(_ => new NoOpModule()),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
            Assert.Contains("2025", record.ErrorMessage);
            Assert.Contains("2026", record.ErrorMessage);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_NoRevitBoundsDeclared_LoadsUnchanged()
    {
        // TASK-079 AC #2: a module declaring neither min- nor max-revit-version loads unchanged
        // even when the loader knows the running year.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "unbounded-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC4", "rad.test.unbounded");

        var loader = new ModuleLoader(
            new FakeModuleActivator(_ => new NoOpModule()),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_UnknownRunningYear_SkipsRevitGate()
    {
        // Documents the null-year semantics: when the loader does not know the running Revit
        // year (no runningRevitYear supplied — the pre-TASK-079 constructor shape all existing
        // tests use), the Revit-year gates are skipped rather than failing modules on missing
        // information. Production always supplies the year (App.OnStartup).
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "future-module", "CCCCCCCC-CCCC-CCCC-CCCC-CCCCCCCCCCC5", "rad.test.future",
            minRevitVersion: 2099);

        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()));
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_MinCoreAboveInstalled_SetsErrorNamingBothVersions_BeforeActivation()
    {
        // TASK-062 (MV-06): a module demanding a newer Core than installed must land in Error —
        // before any activation — with a message naming both the required and installed versions.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "needy-module", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD1", "rad.test.needy",
            minCoreVersion: "999.0.0");

        var instantiatedIds = new List<string>();
        var loader = new ModuleLoader(
            new FakeModuleActivator(id => { instantiatedIds.Add(id); return new NoOpModule(); }),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
            Assert.Contains("999.0.0", record.ErrorMessage);   // the module's requirement
            Assert.Contains(RadKit.Revit.Core.Versioning.CoreVersionInfo.Current.ToString(),
                record.ErrorMessage);                          // the installed Core version
            Assert.Empty(instantiatedIds);                     // gated before any load
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_MalformedMinCore_SetsErrorNamingTheValue()
    {
        // TASK-062: a compatibility gate that cannot be read must not be silently ignored —
        // malformed min-core-version is a load error naming the bad value (this was BetaModule's
        // literal historical value).
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "typo-module", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD2", "rad.test.typo",
            minCoreVersion: "1.0.0a");

        var loader = new ModuleLoader(
            new FakeModuleActivator(_ => new NoOpModule()),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.NotNull(record.ErrorMessage);
            Assert.Contains("1.0.0a", record.ErrorMessage);
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }

    [Fact]
    public void LoadAll_MinCoreSatisfiedOrOmitted_LoadsActive()
    {
        // TASK-062 AC #2: satisfied (current Core version) and omitted min-core-version both load
        // unchanged.
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

        WriteValidModule(tempRoot, "satisfied-module", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD3", "rad.test.satisfied",
            minCoreVersion: RadKit.Revit.Core.Versioning.CoreVersionInfo.Current.ToString());
        WriteValidModule(tempRoot, "agnostic-module", "DDDDDDDD-DDDD-DDDD-DDDD-DDDDDDDDDDD4", "rad.test.agnostic",
            minCoreVersion: "");

        var loader = new ModuleLoader(
            new FakeModuleActivator(_ => new NoOpModule()),
            runningRevitYear: 2026, loadMarkers: NoModuleLoadMarkers.Instance);
        try
        {
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());

            Assert.Equal(2, loader.Modules.Count);
            Assert.All(loader.Modules, m => Assert.Equal(ModuleState.Active, m.State));
        }
        finally
        {
            CleanUp(loader, tempRoot);
        }
    }
}
