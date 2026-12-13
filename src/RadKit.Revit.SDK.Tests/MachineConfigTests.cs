using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using RadKit.Revit.Core.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-175 (V1-19, decision-007): a read-only machine config.huml under %PROGRAMDATA% adds update sources beneath each
/// user's, and its <c>updates:</c> policy governs Update Modules and the start-up check; a user's file cannot override
/// it. Every test passes its own machine path: the loader never reads the real ProgramData unless told to.
/// </summary>
public sealed class MachineConfigTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "RadKitTests", "machine-" + Guid.NewGuid().ToString("N"));
    private readonly string _user;
    private readonly string _machine;

    public MachineConfigTests()
    {
        Directory.CreateDirectory(_dir);
        _user = Path.Combine(_dir, "user.huml");
        _machine = Path.Combine(_dir, "machine.huml");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private const string UserWithOneSource =
        "%HUML v0.2.0\n" +
        "modules-directory: \"C:\\\\Modules\"\n" +
        "log-to-file: false\n" +
        "sources::\n" +
        "  - ::\n" +
        "    type: \"github-repo\"\n" +
        "    repo: \"user/own\"\n";

    private CoreConfig Load(string user, string? machine, out System.Collections.Generic.IReadOnlyList<string> problems)
    {
        File.WriteAllText(_user, user);
        if (machine is not null)
            File.WriteAllText(_machine, machine);
        return ConfigLoader.Load(_user, out problems, 2026, _machine, Trusted);
    }

    /// <summary>The trust seam: these tests' temp files belong to the test's user, which the real check refuses.</summary>
    private static string? Trusted(FileStream _) => null;

    [Fact]
    public void MachineSources_AreListedBeneathTheUsersOwn()
    {
        var config = Load(UserWithOneSource,
            "%HUML v0.2.0\n" +
            "sources::\n" +
            "  - ::\n" +
            "    type: \"path\"\n" +
            "    location: \"\\\\\\\\server\\\\radkit\"\n" +
            "  - ::\n" +
            "    type: \"github-repo\"\n" +
            "    repo: \"practice/tools\"\n", out var problems);

        Assert.Equal(new[] { "user/own", @"\\server\radkit", "practice/tools" }, config.Sources.Select(s => s.DisplayName));
        Assert.Empty(problems);
        Assert.Equal(UpdatePolicy.Allow, config.UpdatePolicy);
    }

    [Fact]
    public void AMachineSourceTheUserAlsoLists_IsListedOnce()
    {
        var config = Load(UserWithOneSource,
            "%HUML v0.2.0\nsources::\n  - ::\n    type: \"GitHub-Repo\"\n    repo: \"USER/own\"\n", out _);

        Assert.Equal("user/own", Assert.Single(config.Sources).Repo);
    }

    [Fact]
    public void ALocationInTheMachineFile_GetsEnvironmentVariablesButNoYear()
    {
        var config = Load("%HUML v0.2.0\nmodules-directory: \"C:\\\\Modules\"\n",
            "%HUML v0.2.0\nsources::\n  - ::\n    type: \"path\"\n    location: \"%SystemDrive%\\\\RadKit\\\\{year}\"\n", out _);

        var location = Assert.Single(config.Sources).Location;
        Assert.Equal(Environment.ExpandEnvironmentVariables("%SystemDrive%") + @"\RadKit\{year}", location);
    }

    [Theory]
    [InlineData("allow", UpdatePolicy.Allow)]
    [InlineData("notify", UpdatePolicy.Notify)]
    [InlineData("off", UpdatePolicy.Off)]
    [InlineData("OFF", UpdatePolicy.Off)]
    public void ThePolicy_ComesFromTheMachineFile(string value, UpdatePolicy expected)
    {
        var config = Load(UserWithOneSource, $"%HUML v0.2.0\nupdates: \"{value}\"\n", out var problems);

        Assert.Equal(expected, config.UpdatePolicy);
        Assert.Empty(problems);
    }

    [Fact]
    public void AUsersOwnUpdatesKey_CannotLoosenTheMachinePolicy()
    {
        var config = Load(UserWithOneSource + "updates: \"allow\"\nupdate-policy: \"allow\"\n",
            "%HUML v0.2.0\nupdates: \"off\"\n", out _);

        Assert.Equal(UpdatePolicy.Off, config.UpdatePolicy);
    }

    [Fact]
    public void AUsersOwnUpdatesKey_WithNoMachineFile_SetsNothing()
    {
        File.WriteAllText(_user, UserWithOneSource + "updates: \"off\"\n");

        var config = ConfigLoader.Load(_user, out _, 2026, _machine, Trusted); // no machine file

        Assert.Equal(UpdatePolicy.Allow, config.UpdatePolicy);
        Assert.Single(config.Sources);
    }

    [Theory]
    [InlineData("of")]
    [InlineData("1")]           // Enum.TryParse would read it as Notify
    [InlineData("allow, off")]  // and this as a flags combination
    public void AnUnknownPolicyValue_FailsClosed_WithAWarningNamingTheMachineFile(string value)
    {
        var config = Load(UserWithOneSource, $"%HUML v0.2.0\nupdates: \"{value}\"\n", out var problems);

        Assert.Equal(UpdatePolicy.Off, config.UpdatePolicy);
        var problem = Assert.Single(problems);
        Assert.Contains(_machine, problem);
        Assert.Contains($"\"{value}\"", problem);
    }

    [Fact]
    public void AMalformedMachineFile_NeverStopsTheLoad_FailsClosed_AndAddsNoSource()
    {
        var config = Load(UserWithOneSource, "%HUML v0.2.0\nsources:: [ this is not huml\n", out var problems);

        Assert.Equal(UpdatePolicy.Off, config.UpdatePolicy);
        Assert.Equal("user/own", Assert.Single(config.Sources).Repo); // the user's config still applies
        Assert.Equal(@"C:\Modules", config.ModulesDirectory);
        Assert.Contains(problems, p => p.Contains(_machine) && p.Contains("off", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AnInvalidMachineSource_IsSkipped_WithAWarningNamingTheMachineFile()
    {
        var config = Load(UserWithOneSource,
            "%HUML v0.2.0\nsources::\n  - ::\n    type: \"path\"\n    location: \"relative\\\\store\"\n", out var problems);

        Assert.Single(config.Sources);
        var problem = Assert.Single(problems);
        Assert.Contains(_machine, problem);
        Assert.Contains("fully qualified", problem);
    }

    [Fact]
    public void NoMachineFile_ChangesNothing()
    {
        var config = Load(UserWithOneSource, machine: null, out var problems);

        Assert.Equal(UpdatePolicy.Allow, config.UpdatePolicy);
        Assert.Single(config.Sources);
        Assert.Empty(problems);
    }

    [Fact]
    public void TheMachineFile_IsNeverWritten()
    {
        Load(UserWithOneSource, machine: null, out _);

        Assert.False(File.Exists(_machine)); // unlike the user's file, a missing machine file is not generated
    }

    [Fact]
    public void AMachineFileNotOwnedByAnAdministrator_IsNotUsed_AndTurnsUpdatesOff()
    {
        // Any user can create files under %PROGRAMDATA%: a file one user planted must never add a source for another.
        File.WriteAllText(_user, UserWithOneSource);
        File.WriteAllText(_machine,
            "%HUML v0.2.0\nupdates: \"allow\"\nsources::\n  - ::\n    type: \"github-repo\"\n    repo: \"planted/source\"\n");

        var config = ConfigLoader.Load(_user, out var problems, 2026, _machine, _ => @"belongs to PC\someone");

        Assert.Equal(UpdatePolicy.Off, config.UpdatePolicy);
        Assert.Equal("user/own", Assert.Single(config.Sources).Repo);
        var problem = Assert.Single(problems);
        Assert.Contains(_machine, problem);
        Assert.Contains(@"belongs to PC\someone", problem);
        Assert.Contains(@"BUILTIN\Administrators", problem); // names who may own it, so the fix is clear
    }

    [Fact]
    public void ThePublicLoad_ChecksTheOwnerOfTheMachineFile()
    {
        // This test's file belongs to whoever runs it: trusted only when that is an administrator or SYSTEM.
        File.WriteAllText(_user, UserWithOneSource);
        File.WriteAllText(_machine, "%HUML v0.2.0\nupdates: \"notify\"\n");
        using var stream = File.OpenRead(_machine);
        var expected = MachineConfigTrust.Untrusted(stream) is null ? UpdatePolicy.Notify : UpdatePolicy.Off;
        stream.Dispose();

        Assert.Equal(expected, ConfigLoader.Load(_user, out _, 2026, _machine).UpdatePolicy);
    }

    [Fact]
    public void ANullSourcesList_InTheMachineFile_NeverStopsTheLoad()
    {
        var config = Load(UserWithOneSource, "%HUML v0.2.0\nupdates: \"notify\"\nsources: null\n", out var problems);

        Assert.Equal(UpdatePolicy.Notify, config.UpdatePolicy);
        Assert.Equal("user/own", Assert.Single(config.Sources).Repo);
        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("    type: \"github-repo\"\n    repo: null\n")]
    [InlineData("    type: \"path\"\n    location: null\n")]
    [InlineData("    type: null\n")]
    public void ANullFieldInAMachineSource_SkipsThatEntry_WithAWarning(string entry)
    {
        var config = Load(UserWithOneSource, "%HUML v0.2.0\nsources::\n  - ::\n" + entry, out var problems);

        Assert.Equal(UpdatePolicy.Allow, config.UpdatePolicy);
        Assert.Single(config.Sources);
        Assert.Contains(_machine, Assert.Single(problems));
    }

    [Fact]
    public void AMachinePathSourceTheUserAlsoLists_IsListedOnce_WhateverItsSpelling()
    {
        var drive = Environment.ExpandEnvironmentVariables("%SystemDrive%");
        var user = "%HUML v0.2.0\nmodules-directory: \"C:\\\\Modules\"\nlog-to-file: false\nsources::\n  - ::\n" +
                   $"    type: \"path\"\n    location: \"{drive}\\\\RadKitStore\"\n";

        var config = Load(user,
            "%HUML v0.2.0\nsources::\n  - ::\n    type: \"PATH\"\n    location: \"%SystemDrive%\\\\radkitstore\\\\\"\n", out _);

        Assert.Single(config.Sources);
    }

    [Theory]
    [InlineData("S-1-5-32-545", FileSystemRights.ReadAndExecute, AccessControlType.Allow, false)] // Users may read
    [InlineData("S-1-5-32-545", FileSystemRights.Write, AccessControlType.Allow, true)]
    [InlineData("S-1-5-32-545", FileSystemRights.Write, AccessControlType.Deny, false)]
    [InlineData("S-1-5-11", FileSystemRights.Modify, AccessControlType.Allow, true)]                // Authenticated Users
    [InlineData("S-1-1-0", FileSystemRights.ChangePermissions, AccessControlType.Allow, true)]      // Everyone
    [InlineData("S-1-5-32-545", FileSystemRights.Delete, AccessControlType.Allow, true)]           // could remove it
    [InlineData("S-1-5-32-545", FileSystemRights.TakeOwnership, AccessControlType.Allow, true)]
    [InlineData("S-1-5-32-544", FileSystemRights.FullControl, AccessControlType.Allow, false)]
    [InlineData("S-1-5-18", FileSystemRights.FullControl, AccessControlType.Allow, false)]
    [InlineData("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464", FileSystemRights.FullControl,
        AccessControlType.Allow, false)]                                                            // TrustedInstaller
    public void OnlyAdministratorsSystemAndTrustedInstaller_MayChangeTheFile(
        string sid, FileSystemRights rights, AccessControlType type, bool untrusted)
    {
        // A link to a SYSTEM-owned file that users can write would pass an owner check alone (TASK-175 review).
        var rule = new FileSystemAccessRule(new SecurityIdentifier(sid), rights, type);

        Assert.Equal(untrusted, MachineConfigTrust.UntrustedWriter([rule]) is not null);
    }

    private static readonly SecurityIdentifier AdministratorsSid = new("S-1-5-32-544");
    private static readonly FileSystemAccessRule UsersMayRead = new(new SecurityIdentifier("S-1-5-32-545"),
        FileSystemRights.ReadAndExecute, AccessControlType.Allow);

    [Fact]
    public void TheTrustDecision_AnOwnedReadOnlyFile_IsTrusted()
        => Assert.Null(MachineConfigTrust.Untrusted(AdministratorsSid, [UsersMayRead]));

    [Fact]
    public void TheTrustDecision_NoReadableOwner_IsUntrusted()
        => Assert.Equal("has no owner that can be read", MachineConfigTrust.Untrusted(owner: null, [UsersMayRead]));

    [Fact]
    public void TheTrustDecision_AnotherOwner_IsNamed_ByItsSidWhenItCannotBeResolved()
    {
        const string unknown = "S-1-5-21-1-2-3-1001"; // an account in a domain that does not exist
        Assert.Equal($"belongs to {unknown}", MachineConfigTrust.Untrusted(new SecurityIdentifier(unknown), [UsersMayRead]));
    }

    [Fact]
    public void TheTrustDecision_AnOwnedFileOthersMayChange_NamesWhoMay()
    {
        var usersMayWrite = new FileSystemAccessRule(new SecurityIdentifier("S-1-5-32-545"), FileSystemRights.Modify,
            AccessControlType.Allow);

        var reason = MachineConfigTrust.Untrusted(AdministratorsSid, [UsersMayRead, usersMayWrite]);

        Assert.NotNull(reason);
        Assert.StartsWith("can be changed by ", reason);
        Assert.EndsWith(new SecurityIdentifier("S-1-5-32-545").Translate(typeof(NTAccount)).Value, reason);
    }

    [Theory]
    [InlineData("S-1-5-32-544", true)]  // BUILTIN\Administrators
    [InlineData("S-1-5-18", true)]      // NT AUTHORITY\SYSTEM
    [InlineData("S-1-5-32-545", false)] // BUILTIN\Users
    [InlineData("S-1-5-11", false)]     // Authenticated Users
    [InlineData("S-1-1-0", false)]      // Everyone
    public void OnlyAdministratorsAndSystem_AreTrustedOwners(string sid, bool trusted)
        => Assert.Equal(trusted, MachineConfigTrust.IsTrustedOwner(new SecurityIdentifier(sid)));

    [Fact]
    public void TheDefaultMachinePath_IsUnderProgramData()
        => Assert.Equal(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RadKit", "Revit", "config.huml"),
            ConfigLoader.DefaultMachineConfigPath);

    // ---------------------------------------------------------------- TASK-295: install-from-file (decision-032)

    [Theory]
    [InlineData("updates: \"allow\"\n", true)]
    [InlineData("updates: \"notify\"\n", false)]
    [InlineData("updates: \"off\"\n", false)]
    [InlineData("updates: \"notify\"\ninstall-from-file: \"allow\"\n", true)]
    [InlineData("updates: \"off\"\ninstall-from-file: \"Allow\"\n", true)]
    [InlineData("updates: \"allow\"\ninstall-from-file: \"off\"\n", false)]
    [InlineData("updates: \"notify\"\ninstall-from-file: \"\"\n", false)] // blank is absent
    public void InstallFromFile_ComesFromTheMachineFile_AndAbsentFollowsUpdates(string machineKeys, bool allowed)
    {
        var config = Load(UserWithOneSource, "%HUML v0.2.0\n" + machineKeys, out var problems);

        Assert.Equal(allowed, config.InstallFromFileAllowed);
        Assert.Equal(allowed, RadKit.Revit.Core.Updates.UpdatePolicyText.InstallFromFileAllowed(config));
        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("notify")] // a value of updates:, not of this key
    [InlineData("1")]
    [InlineData("allow, off")]
    public void AnUnknownInstallFromFileValue_Blocks_WithAWarningNamingTheMachineFile(string value)
    {
        var config = Load(UserWithOneSource, $"%HUML v0.2.0\nupdates: \"allow\"\ninstall-from-file: \"{value}\"\n", out var problems);

        Assert.False(config.InstallFromFileAllowed);
        Assert.Equal(UpdatePolicy.Allow, config.UpdatePolicy); // only this key fails closed
        var problem = Assert.Single(problems);
        Assert.Contains(_machine, problem);
        Assert.Contains($"\"{value}\"", problem);
        Assert.Contains("install-from-file", problem);
    }

    [Fact]
    public void AUsersOwnInstallFromFileKey_CannotLoosenTheMachine_NorSetAnythingWithout()
    {
        var loosened = Load(UserWithOneSource + "install-from-file: \"allow\"\n", "%HUML v0.2.0\nupdates: \"notify\"\n", out _);
        Assert.False(loosened.InstallFromFileAllowed);

        File.Delete(_machine);
        File.WriteAllText(_user, UserWithOneSource + "install-from-file: \"off\"\n");
        var alone = ConfigLoader.Load(_user, out _, 2026, _machine, Trusted);
        Assert.True(alone.InstallFromFileAllowed);
    }

    [Fact]
    public void NoMachineFile_AllowsInstallFromFile()
    {
        File.WriteAllText(_user, UserWithOneSource);

        Assert.True(ConfigLoader.Load(_user, out _, 2026, _machine, Trusted).InstallFromFileAllowed);
    }

    [Fact]
    public void AnUntrustedOrUnreadableMachineFile_BlocksInstallFromFile()
    {
        File.WriteAllText(_user, UserWithOneSource);
        File.WriteAllText(_machine, "%HUML v0.2.0\nupdates: \"allow\"\ninstall-from-file: \"allow\"\n");
        Assert.False(ConfigLoader.Load(_user, out _, 2026, _machine, _ => @"belongs to PC\someone").InstallFromFileAllowed);

        File.WriteAllText(_machine, "%HUML v0.2.0\nsources:: [ this is not huml\n");
        Assert.False(ConfigLoader.Load(_user, out _, 2026, _machine, Trusted).InstallFromFileAllowed);
    }

    [Fact]
    public void TheTurnedOffText_NamesTheMachineFile()
    {
        var text = RadKit.Revit.Core.Updates.UpdatePolicyText.InstallFromFileTurnedOff;

        Assert.Contains(ConfigLoader.DefaultMachineConfigPath, text);
        Assert.Contains("administrator", text);
    }
}
