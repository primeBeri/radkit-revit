using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-197 AC#6: the shipped packages' XML docs are read by module authors in their IDE, where a backlog id
/// (<c>TASK-123</c>) or a path into this repository's agent rules (<c>.claude/</c>) means nothing.
/// </summary>
public sealed class SdkXmlDocsTests
{
    private static readonly Regex InternalReference = new(@"TASK-\d|\.claude/", RegexOptions.Compiled);

    [Theory]
    [InlineData("src/RadKit.Revit.SDK")]
    [InlineData("src/RadKit.Revit.SDK.Testing")]
    public void ShippedXmlDocs_NameNoBacklogTaskAndNoAgentRule(string project)
    {
        var offenders = Directory.EnumerateFiles(Path.Combine(TestAssets.RepoRoot, project), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                           && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => (file, line, number: index + 1)))
            .Where(x => x.line.TrimStart().StartsWith("///", StringComparison.Ordinal) && InternalReference.IsMatch(x.line))
            .Select(x => $"{Path.GetRelativePath(TestAssets.RepoRoot, x.file)}:{x.number}: {x.line.Trim()}")
            .ToList();

        Assert.True(offenders.Count == 0,
            "These XML doc lines ship in the package and name a backlog task or an agent rule, which a module author cannot " +
            "look up. Say what the behaviour is instead, and keep the history in a // comment or the task:\n" +
            string.Join("\n", offenders));
    }
}
