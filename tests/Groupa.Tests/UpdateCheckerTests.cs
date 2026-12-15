using System.Text.Json;
using System.Text.RegularExpressions;
using JumpListLauncher.Helpers;

namespace Groupa.Tests;

public class UpdateCheckerTests
{
    private const string Repo = "https://github.com/Oh-JongJin/Groupa/";
    private const string Sha = "0123456789abcdef0123456789ABCDEF0123456789abcdef0123456789abcdef";

    [Theory]
    [InlineData("v1.4.2", "1.4.2")]
    [InlineData("V1.4.2", "1.4.2")]
    [InlineData("1.4.2", "1.4.2")]
    [InlineData(" 1.5 \n", "1.5.0")]
    [InlineData("1.5.4.9", "1.5.4")] // a fourth number is ignored
    public void ParsesVersions(string text, string expected)
    {
        Assert.True(UpdateChecker.TryParseVersion(text, out var version));
        Assert.Equal(Version.Parse(expected), version);
    }

    [Theory]
    [InlineData("v1.5.0-beta")]
    [InlineData("1.5.0+build")]
    [InlineData("nightly")]
    [InlineData("1")]
    [InlineData("1.-2.3")]
    [InlineData("v")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void RejectsTextThatIsNotAVersion(string? text)
    {
        Assert.False(UpdateChecker.TryParseVersion(text, out _));
    }

    [Theory]
    [InlineData("1.5.5", "1.5.4", 1)]
    [InlineData("1.5.10", "1.5.9", 1)] // numbers, not text
    [InlineData("2.0.0", "1.99.99", 1)]
    [InlineData("v1.6", "1.5.9", 1)]
    [InlineData("1.5.4", "1.5.4", 0)]
    [InlineData("1.5", "1.5.0", 0)]
    [InlineData("1.5.4.9", "1.5.4", 0)]
    [InlineData("1.5.3", "1.5.4", -1)]
    public void ComparesVersionsByNumber(string left, string right, int expected)
    {
        Assert.True(UpdateChecker.TryParseVersion(left, out var a));
        Assert.True(UpdateChecker.TryParseVersion(right, out var b));
        Assert.Equal(expected, Math.Sign(a.CompareTo(b)));
    }

    [Fact]
    public void TheRunningVersionHasThreeParts()
    {
        Assert.Matches(new Regex(@"^\d+\.\d+\.\d+$"), UpdateChecker.CurrentVersionText);
    }

    private sealed record Asset(string Name, string? Url = null, long Size = 1234, string? Digest = "sha256:" + Sha);

    private static string Download(string name, string tag = "v1.5.5") => $"{Repo}releases/download/{tag}/{name}";

    private static readonly Asset WindowsZip = new("Groupa_v1.5.5_Windows.zip");
    private static readonly Asset MacZip = new("Groupa_v1.5.5_macOS.zip");

    private static string Release(string tag = "v1.5.5", bool draft = false, bool prerelease = false,
                                  Asset[]? assets = null, string? htmlUrl = Repo + "releases/tag/v1.5.5",
                                  bool withAssets = true)
    {
        var release = new Dictionary<string, object?>
        {
            ["tag_name"] = tag,
            ["draft"] = draft,
            ["prerelease"] = prerelease,
        };
        if (htmlUrl != null) release["html_url"] = htmlUrl;
        if (withAssets)
        {
            release["assets"] = (assets ?? new[] { MacZip, WindowsZip }).Select(a =>
            {
                var asset = new Dictionary<string, object?>
                {
                    ["name"] = a.Name,
                    ["browser_download_url"] = a.Url ?? Download(a.Name),
                    ["size"] = a.Size,
                };
                if (a.Digest != null) asset["digest"] = a.Digest;
                return asset;
            }).ToArray();
        }
        return JsonSerializer.Serialize(release);
    }

    [Fact]
    public void ParsesAUsableRelease()
    {
        var parsed = UpdateChecker.ParseRelease(Release());

        Assert.NotNull(parsed);
        Assert.Equal(new Version(1, 5, 5), parsed.Version);
        Assert.Equal(Repo + "releases/tag/v1.5.5", parsed.ReleaseUrl);
        Assert.Equal(Download("Groupa_v1.5.5_Windows.zip"), parsed.DownloadUrl); // not the macOS zip listed first
        Assert.Equal(1234, parsed.Size);
        Assert.Equal(Sha, parsed.Sha256);
    }

    [Fact]
    public void IgnoresDraftsAndPrereleases()
    {
        Assert.Null(UpdateChecker.ParseRelease(Release(draft: true)));
        Assert.Null(UpdateChecker.ParseRelease(Release(prerelease: true)));
    }

    [Fact]
    public void WaitsForTheWindowsZip()
    {
        Assert.Null(UpdateChecker.ParseRelease(Release(assets: new[] { MacZip })));
        Assert.Null(UpdateChecker.ParseRelease(Release(assets: Array.Empty<Asset>())));
        Assert.Null(UpdateChecker.ParseRelease(Release(withAssets: false)));
    }

    [Fact]
    public void FindsTheWindowsZipWhateverItsCase()
    {
        var parsed = UpdateChecker.ParseRelease(Release(assets: new[] { new Asset("groupa_v1.5.5_WINDOWS.ZIP") }));
        Assert.Equal(Download("groupa_v1.5.5_WINDOWS.ZIP"), parsed?.DownloadUrl);
    }

    [Fact]
    public void IgnoresTagsThatAreNotVersions()
    {
        Assert.Null(UpdateChecker.ParseRelease(Release(tag: "v1.6.0-beta")));
        Assert.Null(UpdateChecker.ParseRelease(Release(tag: "latest")));
    }

    [Fact]
    public void OnlyOpensPagesOfThisRepository()
    {
        Assert.Equal(UpdateChecker.ReleasesPage, UpdateChecker.ParseRelease(Release(htmlUrl: "https://example.com/evil"))?.ReleaseUrl);
        Assert.Equal(UpdateChecker.ReleasesPage, UpdateChecker.ParseRelease(Release(htmlUrl: null))?.ReleaseUrl);
    }

    [Theory]
    [InlineData("https://example.com/Groupa_v1.5.5_Windows.zip")]
    [InlineData("https://github.com/someone-else/Groupa/releases/download/v1.5.5/Groupa_v1.5.5_Windows.zip")]
    [InlineData("https://github.com/Oh-JongJin/Groupa/archive/Groupa_v1.5.5_Windows.zip")]
    public void OnlyDownloadsFromThisRepositorysReleases(string url)
    {
        var assets = new[] { new Asset("Groupa_v1.5.5_Windows.zip", Url: url) };
        Assert.Null(UpdateChecker.ParseRelease(Release(assets: assets)));
    }

    [Theory]
    [InlineData("sha256:" + Sha, Sha)]
    [InlineData("SHA256:" + Sha, Sha)]
    [InlineData("sha256:abc123", null)] // too short
    [InlineData("sha256:" + Sha + "00", null)] // too long
    [InlineData("sha256:zz23456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", null)] // not hex
    [InlineData("md5:0123456789abcdef0123456789abcdef", null)]
    [InlineData(Sha, null)] // no algorithm named
    [InlineData(null, null)]
    public void ReadsTheSha256OnlyInItsExactForm(string? digest, string? expected)
    {
        var assets = new[] { new Asset("Groupa_v1.5.5_Windows.zip", Digest: digest) };
        var parsed = UpdateChecker.ParseRelease(Release(assets: assets));

        Assert.NotNull(parsed); // without a usable digest only the size is checked
        Assert.Equal(expected, parsed.Sha256);
    }

    [Theory]
    [InlineData("\"big\"")]
    [InlineData("12.5")]
    [InlineData("-5")]
    [InlineData("null")]
    public void ASizeThatIsNotAByteCountIsUnknown(string size)
    {
        var json = Release().Replace("\"size\":1234", "\"size\":" + size);

        var parsed = UpdateChecker.ParseRelease(json);
        Assert.NotNull(parsed); // still offered; the download is then checked by its SHA-256 alone
        Assert.Equal(0, parsed.Size);
    }

    [Fact]
    public void RejectsThingsThatAreNotAReleaseObject()
    {
        Assert.Null(UpdateChecker.ParseRelease("[]"));
        Assert.Null(UpdateChecker.ParseRelease("\"v1.5.5\""));
        Assert.Null(UpdateChecker.ParseRelease("{\"tag_name\":\"v1.5.5\"}"));
        // Text that is not JSON at all throws; the check that calls this treats that as a failed check
        Assert.ThrowsAny<JsonException>(() => UpdateChecker.ParseRelease("not json"));
    }
}
