using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-175 AC#2: the machine's update policy decides whether the start-up check runs and what the notice and
/// Update Modules say. Revit-free, so the decision and the wording are pinned here; the wiring is smoke-tested.</summary>
public sealed class UpdatePolicyTextTests
{
    private static CoreConfig Config(UpdatePolicy policy, bool checkForUpdates = true, int sources = 1)
    {
        var config = new CoreConfig { CheckForUpdates = checkForUpdates, UpdatePolicy = policy };
        for (var i = 0; i < sources; i++)
            config.Sources.Add(new UpdateSourceConfig { Type = "github-repo", Repo = $"owner/repo{i}" });
        return config;
    }

    [Theory]
    [InlineData(UpdatePolicy.Allow, true, 1, true)]
    [InlineData(UpdatePolicy.Notify, true, 1, true)]
    [InlineData(UpdatePolicy.Off, true, 1, false)]   // the machine wins over the user's check-for-updates
    [InlineData(UpdatePolicy.Allow, false, 1, false)] // a user may still be stricter
    [InlineData(UpdatePolicy.Notify, false, 1, false)]
    [InlineData(UpdatePolicy.Allow, true, 0, false)]
    public void TheStartupCheck_RunsOnlyWhenThePolicyAndTheUserBothAllowIt(
        UpdatePolicy policy, bool checkForUpdates, int sources, bool runs)
        => Assert.Equal(runs, UpdatePolicyText.StartupCheckRuns(Config(policy, checkForUpdates, sources)));

    [Fact]
    public void TheNotice_PointsAtUpdateAll_OnlyWhenThisComputerMayInstall()
    {
        Assert.Contains("Modules › Update all", UpdatePolicyText.NoticeInstallLine(UpdatePolicy.Allow)); // the ribbon button (TASK-349)
        var notify = UpdatePolicyText.NoticeInstallLine(UpdatePolicy.Notify);
        Assert.DoesNotContain("Update all", notify);
        Assert.Contains("administrator", notify);
    }

    [Theory]
    [InlineData(UpdatePolicy.Allow, false, 1)]
    [InlineData(UpdatePolicy.Allow, true, 2)]   // rows waiting for the Core can be installed once it runs
    [InlineData(UpdatePolicy.Notify, false, 1)]
    [InlineData(UpdatePolicy.Notify, true, 1)]  // never "can be installed" where nothing is installed here
    public void TheNoticeClosingLines_FollowThePolicy(UpdatePolicy policy, bool awaitingCore, int count)
    {
        var lines = UpdatePolicyText.NoticeClosingLines(policy, awaitingCore).ToList();

        Assert.Equal(count, lines.Count);
        Assert.Equal(UpdatePolicyText.NoticeInstallLine(policy), lines[0]);
    }

    [Fact]
    public void UpdateModules_UnderOff_NamesTheMachineFile()
        => Assert.Contains(ConfigLoader.DefaultMachineConfigPath, UpdatePolicyText.TurnedOff);

    [Fact]
    public void UpdateModules_UnderNotify_SaysNoneCanBeInstalledHere()
    {
        var header = UpdatePolicyText.NotifyHeader(3);
        Assert.StartsWith("3 update(s) available.", header);
        Assert.Contains("administrator", header);
    }
}
