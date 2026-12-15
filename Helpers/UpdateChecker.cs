using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace JumpListLauncher.Helpers;

/// <summary>The latest release seen on GitHub, with its Windows download.</summary>
public sealed record UpdateInfo(Version Version, string ReleaseUrl, string DownloadUrl, long Size, string? Sha256);

/// <summary>
/// Looks for a newer release on GitHub at most once a day and remembers the answer in update.json, so a
/// popup can show the update button from the cached result without touching the network. In non-background
/// mode every taskbar click is a new process: it reads the cache, and re-checks only when it is due.
/// Nothing here installs anything; see <see cref="UpdateInstaller"/>.
/// </summary>
public static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/Oh-JongJin/Groupa/releases/latest";
    private const string RepoPrefix = "https://github.com/Oh-JongJin/Groupa/";
    private const string DownloadPrefix = RepoPrefix + "releases/download/";
    public const string ReleasesPage = RepoPrefix + "releases/latest";
    private const string WindowsAssetSuffix = "_Windows.zip";

    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromHours(1); // failed check, or release still uploading

    public static Version CurrentVersion { get; } =
        ThreeParts(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

    public static string CurrentVersionText => CurrentVersion.ToString(3);

    /// <summary>Raised (on a worker thread) when <see cref="Available"/> changes after a check.</summary>
    public static event Action? AvailableChanged;

    private sealed class State
    {
        public DateTime NextCheckUtc;
        public UpdateInfo? Latest;
    }

    private static readonly object _lock = new();
    private static State? _state;
    private static Task? _running; // the check in flight, if any

    /// <summary>The cached latest release if it is newer than this build, else null. No network access.</summary>
    public static UpdateInfo? Available
    {
        get { lock (_lock) return NewerThanCurrent(GetState().Latest); }
    }

    private static UpdateInfo? NewerThanCurrent(UpdateInfo? latest) =>
        latest != null && latest.Version > CurrentVersion ? latest : null;

    /// <summary>
    /// Start a check on a worker thread if the preference is on and one is due. Returns immediately.
    /// </summary>
    /// <param name="delay">Wait first, to stay out of the way of the popup that is just opening.</param>
    public static void CheckIfDue(TimeSpan delay)
    {
        if (!PreferencesHelper.Load().UpdateCheckEnabled) return;

        lock (_lock)
        {
            if (_running != null) return;
            var now = DateTime.UtcNow;
            var next = GetState().NextCheckUtc;
            // Not due yet. (A time far in the future means the clock was changed: check anyway.)
            if (now < next && next - now <= CheckInterval + TimeSpan.FromHours(1)) return;

            _running = Task.Run(async () =>
            {
                try
                {
                    if (delay > TimeSpan.Zero) await Task.Delay(delay);
                    await CheckAsync();
                }
                catch { }
                finally
                {
                    lock (_lock) _running = null;
                }
            });
        }
    }

    /// <summary>
    /// Completes when no check is running any more, or after <paramref name="timeout"/>. Non-background
    /// mode exits as soon as the popup closes, often within a second of opening: without waiting here
    /// the daily check would be cut off every time and never complete.
    /// </summary>
    public static Task WaitForRunningCheckAsync(TimeSpan timeout)
    {
        Task? running;
        lock (_lock) running = _running;
        return running == null ? Task.CompletedTask : Task.WhenAny(running, Task.Delay(timeout));
    }

    /// <summary>Ask GitHub for the latest release now and store the result. Returns false if that failed.</summary>
    public static async Task<bool> CheckAsync()
    {
        UpdateInfo? latest = null;
        try
        {
            using var http = CreateHttpClient(TimeSpan.FromSeconds(15));
            using var response = await http.GetAsync(LatestReleaseApi);
            response.EnsureSuccessStatusCode();
            latest = ParseRelease(await response.Content.ReadAsStringAsync());
        }
        catch { }

        bool changed;
        lock (_lock)
        {
            var state = GetState();
            var before = NewerThanCurrent(state.Latest);
            if (latest != null) state.Latest = latest;
            state.NextCheckUtc = DateTime.UtcNow + (latest != null ? CheckInterval : RetryInterval);
            SaveState(state);
            changed = before?.Version != NewerThanCurrent(state.Latest)?.Version;
        }

        if (changed)
        {
            try { AvailableChanged?.Invoke(); } catch { }
        }
        return latest != null;
    }

    internal static HttpClient CreateHttpClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        // The GitHub API rejects requests without a User-Agent
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Groupa/" + CurrentVersionText);
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    /// <summary>
    /// Reads a GitHub "release" object. Null if it is not a usable release for Windows: a draft or
    /// pre-release, an unreadable tag, or no Windows zip attached (the release workflow uploads the zips a
    /// few minutes after the release itself appears).
    /// </summary>
    internal static UpdateInfo? ParseRelease(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (IsTrue(root, "draft") || IsTrue(root, "prerelease")) return null;

        if (!TryParseVersion(GetString(root, "tag_name"), out var version)) return null;

        var releaseUrl = GetString(root, "html_url");
        if (releaseUrl == null || !releaseUrl.StartsWith(RepoPrefix, StringComparison.OrdinalIgnoreCase))
            releaseUrl = ReleasesPage;

        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var asset in assets.EnumerateArray())
        {
            var name = GetString(asset, "name");
            var url = GetString(asset, "browser_download_url");
            if (name == null || url == null) continue;
            if (!name.EndsWith(WindowsAssetSuffix, StringComparison.OrdinalIgnoreCase)) continue;
            // Only ever download from this repository's releases
            if (!url.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase)) continue;

            return new UpdateInfo(version, releaseUrl, url, GetSize(asset), ParseSha256(GetString(asset, "digest")));
        }
        return null;
    }

    /// <summary>"v1.4.2" / "1.4.2" → 1.4.2. Suffixes such as "-beta" or "+build" are not accepted.</summary>
    internal static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim();
        if (text[0] is 'v' or 'V') text = text[1..];
        if (!Version.TryParse(text, out var parsed)) return false;
        version = ThreeParts(parsed);
        return true;
    }

    private static Version ThreeParts(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    /// <summary>"sha256:&lt;64 hex&gt;" → the hex part; anything else → null (then only the size is checked).</summary>
    private static string? ParseSha256(string? digest)
    {
        const string prefix = "sha256:";
        if (digest == null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var hex = digest[prefix.Length..];
        return hex.Length == 64 && hex.All(Uri.IsHexDigit) ? hex : null;
    }

    private static bool IsTrue(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    /// <summary>The "size" in bytes; 0 (unknown, so not checked) if it is missing or not a whole number.</summary>
    private static long GetSize(JsonElement obj) =>
        obj.TryGetProperty("size", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out var n) && n > 0
            ? n
            : 0;

    private static string? GetString(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    // === update.json ===
    // Read/written with JsonDocument/Utf8JsonWriter rather than the serializer: this runs while a popup
    // is being built (every launch in non-background mode), where reflection metadata would cost time.

    private static State GetState()
    {
        if (_state != null) return _state;

        var state = new State();
        try
        {
            if (File.Exists(AppPaths.UpdateStatePath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllBytes(AppPaths.UpdateStatePath));
                var root = doc.RootElement;
                if (root.TryGetProperty("next_check_utc", out var next) && next.TryGetDateTime(out var when))
                    state.NextCheckUtc = when.ToUniversalTime();

                var download = GetString(root, "download_url");
                if (TryParseVersion(GetString(root, "latest_version"), out var version) && download != null
                    && download.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    var release = GetString(root, "release_url");
                    if (release == null || !release.StartsWith(RepoPrefix, StringComparison.OrdinalIgnoreCase))
                        release = ReleasesPage;
                    state.Latest = new UpdateInfo(version, release, download, GetSize(root), ParseSha256(GetString(root, "sha256")));
                }
            }
        }
        catch
        {
            state = new State(); // unreadable: check again
        }

        _state = state;
        return state;
    }

    private static void SaveState(State state)
    {
        try
        {
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteString("next_check_utc", state.NextCheckUtc);
                if (state.Latest is { } latest)
                {
                    writer.WriteString("latest_version", latest.Version.ToString(3));
                    writer.WriteString("release_url", latest.ReleaseUrl);
                    writer.WriteString("download_url", latest.DownloadUrl);
                    writer.WriteNumber("size", latest.Size);
                    if (latest.Sha256 != null) writer.WriteString("sha256", "sha256:" + latest.Sha256);
                }
                writer.WriteEndObject();
            }

            // Write-then-rename: the process may be shut down (popup closed) in the middle of this
            var temp = AppPaths.UpdateStatePath + ".tmp";
            File.WriteAllBytes(temp, buffer.ToArray());
            File.Move(temp, AppPaths.UpdateStatePath, overwrite: true);
        }
        catch { }
    }
}
