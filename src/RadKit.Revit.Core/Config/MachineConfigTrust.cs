using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;

namespace RadKit.Revit.Core.Config;

/// <summary>
/// Whether a machine config.huml may be honoured (TASK-175). Any user can create files under <c>%PROGRAMDATA%</c>, and
/// the machine file's sources install code for every user of the computer, so it is honoured only when an
/// administrator or SYSTEM owns it and nobody else may change it, as for a file an elevated script, Intune or a GPO
/// deploys. Checking who may write, not only the owner, also refuses a link to a SYSTEM-owned file users can write.
/// </summary>
internal static class MachineConfigTrust
{
    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier LocalSystem = new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier TrustedInstaller =
        new("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464");

    /// <summary>GENERIC_ALL, which an ACE may carry unmapped; <see cref="FileSystemRights"/> has no name for it.</summary>
    private const FileSystemRights GenericAll = (FileSystemRights)0x10000000;

    /// <summary>GENERIC_WRITE, likewise.</summary>
    private const FileSystemRights GenericWrite = (FileSystemRights)0x40000000;

    /// <summary>Any right that changes the file's contents, removes it, or changes who may.</summary>
    private const FileSystemRights ChangeRights =
        FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteExtendedAttributes |
        FileSystemRights.WriteAttributes | FileSystemRights.Delete | FileSystemRights.ChangePermissions |
        FileSystemRights.TakeOwnership | GenericAll | GenericWrite;

    /// <summary>Null when the open file may be honoured; otherwise why not, for the warning ("belongs to …" or "can be
    /// changed by …"). Read from the handle the contents are then read from, so the file cannot be swapped between.</summary>
    public static string? Untrusted(FileStream stream)
    {
        var security = stream.GetAccessControl();
        var rules = security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier));
        return Untrusted(security.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier, rules.Cast<FileSystemAccessRule>());
    }

    /// <summary>The decision itself, over a file's owner and access rules; separate so tests can reach every branch
    /// without a file an administrator owns.</summary>
    public static string? Untrusted(SecurityIdentifier? owner, IEnumerable<FileSystemAccessRule> rules)
    {
        if (owner is null)
            return "has no owner that can be read";
        if (!IsTrustedOwner(owner))
            return $"belongs to {NameOf(owner)}";
        var writer = UntrustedWriter(rules);
        return writer is null ? null : $"can be changed by {NameOf(writer)}";
    }

    /// <summary>BUILTIN\Administrators or NT AUTHORITY\SYSTEM.</summary>
    public static bool IsTrustedOwner(SecurityIdentifier owner) => owner == Administrators || owner == LocalSystem;

    /// <summary>A trusted owner, or TrustedInstaller, which Windows grants full control on many system files.</summary>
    private static bool IsTrustedWriter(SecurityIdentifier sid) => IsTrustedOwner(sid) || sid == TrustedInstaller;

    /// <summary>The first principal other than Administrators, SYSTEM or TrustedInstaller that an Allow rule lets change
    /// the file; null when there is none.</summary>
    public static SecurityIdentifier? UntrustedWriter(IEnumerable<FileSystemAccessRule> rules)
        => rules
            .Where(rule => rule.AccessControlType == AccessControlType.Allow && (rule.FileSystemRights & ChangeRights) != 0)
            .Select(rule => rule.IdentityReference as SecurityIdentifier)
            .FirstOrDefault(sid => sid is not null && !IsTrustedWriter(sid));

    /// <summary>The account name when it resolves, else the SID: a lookup that fails for any reason (an offline domain,
    /// a deleted account) only costs the friendlier name.</summary>
    private static string NameOf(SecurityIdentifier sid)
    {
        try
        {
            return sid.Translate(typeof(NTAccount)).Value;
        }
        catch (Exception)
        {
            return sid.Value;
        }
    }
}
