using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-237: a download goes to the source instance that listed the entry, never to the first source with the same
/// display name. Two sources of different types share the name "Shared" here; each entry must come back with its own
/// source's bytes.
/// </summary>
public sealed class UpdateDownloadsTests : IDisposable
{
    private const string Shared = "Shared";

    private const string ReleasesJson = """
    [
      {
        "tag_name": "v1.0.0",
        "draft": false,
        "prerelease": false,
        "body": "",
        "assets": [
          { "name": "acme.github-1.0.0-revit2026.zip", "browser_download_url": "https://example.test/gh-module.zip" },
          { "name": "RADkit.bundle-9.1.0.zip", "browser_download_url": "https://example.test/gh-core.zip" }
        ]
      }
    ]
    """;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "RadKitTests", "downloads-" + Guid.NewGuid().ToString("N"));

    public UpdateDownloadsTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "acme.path-1.0.0-revit2026.zip"), "PATH-MODULE");
        File.WriteAllText(Path.Combine(_folder, "RADkit.bundle-9.0.0.zip"), "PATH-CORE");
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch { /* best effort */ }
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.RequestUri!.ToString() switch
            {
                "https://example.test/gh-module.zip" => "GH-MODULE",
                "https://example.test/gh-core.zip" => "GH-CORE",
                _ => ReleasesJson,
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8) });
        }
    }

    private static async Task<string> Read(UpdateDownloadItem item)
    {
        var result = Assert.Single(await UpdateDownloads.DownloadAllAsync([item], null, TestContext.Current.CancellationToken));
        Assert.Null(result.Error);
        using var stream = result.Content!;
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Two_sources_with_one_name_each_serve_their_own_entries()
    {
        // GitHub first: a lookup by name would send the path source's entries to GitHub.
        IModuleSource github = new GitHubReleasesSource(Shared, "owner/repo", cacheFilePath: null, new FakeHandler());
        IModuleSource path = new FileSystemSource(Shared, _folder);

        var check = await UpdateCatalogue.CheckAsync([github, path], 2026, SemVersion.Parse("0.9.0"),
            cancellationToken: TestContext.Current.CancellationToken);

        var modules = check.Modules.ToDictionary(e => e.Id);
        Assert.Equal(2, modules.Count);
        Assert.Same(github, modules["acme.github"].Source);
        Assert.Same(path, modules["acme.path"].Source);
        Assert.Equal("GH-MODULE", await Read(UpdateDownloads.Item(modules["acme.github"])));
        Assert.Equal("PATH-MODULE", await Read(UpdateDownloads.Item(modules["acme.path"])));

        var bundles = check.CoreBundles.ToDictionary(b => b.Version.ToString());
        Assert.Equal("GH-CORE", await Read(UpdateDownloads.Item(bundles["9.1.0"])));
        Assert.Equal("PATH-CORE", await Read(UpdateDownloads.Item(bundles["9.0.0"])));
    }

    [Fact]
    public async Task An_entry_no_check_listed_is_refused_naming_it()
    {
        var entry = new ModuleCatalogueEntry
        {
            Id = "acme.orphan",
            Version = SemVersion.Parse("1.0.0"),
            RevitYear = 2026,
            AssetRef = "x.zip",
            SourceName = Shared,
        };

        var result = Assert.Single(await UpdateDownloads.DownloadAllAsync([UpdateDownloads.Item(entry)], null,
            TestContext.Current.CancellationToken));
        Assert.Contains("acme.orphan", Assert.IsType<InvalidOperationException>(result.Error).Message);
    }
}
