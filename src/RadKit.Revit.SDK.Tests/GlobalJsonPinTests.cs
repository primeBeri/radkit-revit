using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-138: the repo has two global.json files — the root one selects Microsoft.Testing.Platform for
/// the headless suite, the nested one under SDK.IntegrationTests selects VSTest for ricaun. Both also
/// resolve the SDK (dotnet test / out-of-solution project builds read the nearest global.json), so
/// their "sdk" blocks must stay identical or in-Revit runs silently use a different SDK than CI.
/// </summary>
public class GlobalJsonPinTests
{
    [Fact]
    public void NestedIntegrationTestsGlobalJson_PinsTheSameSdkAsTheRoot()
    {
        var root = FindRepoRoot();
        var rootSdk = ReadSdkBlock(Path.Combine(root, "global.json"));
        var nestedSdk = ReadSdkBlock(Path.Combine(root, "src", "RadKit.Revit.SDK.IntegrationTests", "global.json"));

        Assert.True(
            JsonNode.DeepEquals(rootSdk, nestedSdk),
            "The 'sdk' block of src/RadKit.Revit.SDK.IntegrationTests/global.json must equal the root " +
            "global.json's. The nested file exists only to select the VSTest runner for ricaun, but it " +
            "also decides which SDK resolves when the in-Revit suite runs from its folder. Bump both " +
            $"files together. Root: {rootSdk?.ToJsonString()}  Nested: {nestedSdk?.ToJsonString()}");
    }

    // The SDK accepts comments and trailing commas in global.json; so must the parse, or the test
    // fails with a JsonException instead of the message above.
    private static readonly JsonDocumentOptions GlobalJsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static JsonNode? ReadSdkBlock(string path) =>
        JsonNode.Parse(File.ReadAllText(path), documentOptions: GlobalJsonOptions)?["sdk"];

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "RadKit.Revit.sln")))
                return dir.FullName;
        }

        throw new InvalidOperationException(
            $"RadKit.Revit.sln not found above '{AppContext.BaseDirectory}' — the test must run from the repo's bin.");
    }
}
