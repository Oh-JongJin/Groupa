using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace JumpListLauncher.Helpers;

public enum UpdateFailure
{
    /// <summary>Could not download the release (offline, timeout, HTTP error).</summary>
    Download,
    /// <summary>The download is not what the release says it is (size, SHA-256, contents, version).</summary>
    Verify,
    /// <summary>The exe's folder can't be written, or the exe couldn't be swapped.</summary>
    Write,
}

public sealed class UpdateException : Exception
{
    public UpdateFailure Reason { get; }

    public UpdateException(UpdateFailure reason, string message, Exception? inner = null) : base(message, inner)
    {
        Reason = reason;
    }
}

/// <summary>
/// Replaces the running exe with the one from a release zip.
/// A running exe can't be overwritten or deleted, but it can be renamed: the current exe becomes
/// "Groupa.old.exe", the new one takes its name, and the app restarts. The old file is deleted by the next
/// start (<see cref="CleanupLeftovers"/>), once nothing runs from it any more. The path stays the same, so
/// the taskbar pin and jump list keep working. Until the swap itself, any failure leaves the exe untouched.
/// </summary>
public static class UpdateInstaller
{
    /// <summary>Passed (with our process id) to the restarted exe: see <see cref="WaitForPreviousInstance"/>.</summary>
    public const string UpdatedArg = "--updated";

    private const string ExeNameInZip = "Groupa.exe";
    private const long MaxDownloadBytes = 200L * 1024 * 1024;
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(5);

    // Captured once, before any swap: after the running exe is renamed, Windows reports the process
    // under its new file name ("Groupa.old").
    private static readonly string _exePath =
        Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? "";

    public static string ExePath => _exePath;

    private static string OldPathFor(string exePath) => Path.ChangeExtension(exePath, ".old.exe");
    private static string NewPathFor(string exePath) => Path.ChangeExtension(exePath, ".new.exe");

    /// <summary>Download, verify and swap in the new exe. The caller restarts the app afterwards.</summary>
    /// <param name="progress">Download progress, 0..1.</param>
    /// <exception cref="UpdateException">Nothing was changed (or the change was rolled back).</exception>
    /// <exception cref="OperationCanceledException">Cancelled before the swap; nothing was changed.</exception>
    public static Task InstallAsync(UpdateInfo info, IProgress<double>? progress, CancellationToken cancel) =>
        InstallAsync(info, ExePath, progress, cancel);

    internal static async Task InstallAsync(UpdateInfo info, string exePath, IProgress<double>? progress, CancellationToken cancel)
    {
        var exeDir = Path.GetDirectoryName(exePath);
        if (string.IsNullOrEmpty(exeDir) || !File.Exists(exePath))
            throw new UpdateException(UpdateFailure.Write, "The running exe could not be located.");

        // Before downloading anything: e.g. Program Files without admin rights
        EnsureWritable(exeDir);

        var zipPath = Path.Combine(AppPaths.UpdateDownloadDir, "Groupa_update.zip");
        var newPath = NewPathFor(exePath);
        try
        {
            Directory.CreateDirectory(AppPaths.UpdateDownloadDir);
            await DownloadAsync(info, zipPath, progress, cancel);
            await VerifyDownloadAsync(info, zipPath, cancel);
            ExtractExe(zipPath, newPath);
            VerifyExeVersion(info, newPath);

            cancel.ThrowIfCancellationRequested(); // last point where cancelling changes nothing
            Swap(exePath, newPath);
        }
        catch
        {
            TryDelete(newPath);
            throw;
        }
        finally
        {
            TryDelete(zipPath);
            try { Directory.Delete(AppPaths.UpdateDownloadDir); } catch { }
        }
    }

    private static void EnsureWritable(string dir)
    {
        try
        {
            var probe = Path.Combine(dir, $".groupa-update-{Environment.ProcessId}.tmp");
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
        }
        catch (Exception ex)
        {
            throw new UpdateException(UpdateFailure.Write, $"Cannot write to {dir}.", ex);
        }
    }

    private static async Task DownloadAsync(UpdateInfo info, string zipPath, IProgress<double>? progress, CancellationToken cancel)
    {
        // HttpClient.Timeout only covers the response headers when streaming; bound the whole download
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(DownloadTimeout);
        try
        {
            using var http = UpdateChecker.CreateHttpClient(Timeout.InfiniteTimeSpan);
            using var response = await http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();

            long total = info.Size > 0 ? info.Size : response.Content.Headers.ContentLength ?? 0;
            await using var source = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using var target = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[81920];
            long done = 0;
            progress?.Report(0);
            int read;
            while ((read = await source.ReadAsync(buffer, timeout.Token)) > 0)
            {
                done += read;
                if (done > MaxDownloadBytes) throw new InvalidDataException("The download is larger than expected.");
                await target.WriteAsync(buffer.AsMemory(0, read), timeout.Token);
                if (total > 0) progress?.Report(Math.Min(1.0, done / (double)total));
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            throw; // the user cancelled
        }
        catch (Exception ex)
        {
            throw new UpdateException(UpdateFailure.Download, "The update could not be downloaded.", ex);
        }
    }

    private static async Task VerifyDownloadAsync(UpdateInfo info, string zipPath, CancellationToken cancel)
    {
        long length = new FileInfo(zipPath).Length;
        if (info.Size > 0 && length != info.Size)
            throw new UpdateException(UpdateFailure.Verify, $"Downloaded {length} bytes, expected {info.Size}.");

        if (info.Sha256 != null)
        {
            await using var stream = File.OpenRead(zipPath);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancel));
            if (!hash.Equals(info.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new UpdateException(UpdateFailure.Verify, "The download does not match the release's SHA-256.");
        }
    }

    private static void ExtractExe(string zipPath, string newPath)
    {
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals(ExeNameInZip, StringComparison.OrdinalIgnoreCase))
                        ?? throw new InvalidDataException($"{ExeNameInZip} is not in the zip.");
            entry.ExtractToFile(newPath, overwrite: true);
        }
        catch (Exception ex) when (ex is InvalidDataException)
        {
            throw new UpdateException(UpdateFailure.Verify, "The downloaded zip is not a Groupa release.", ex);
        }
        catch (Exception ex)
        {
            throw new UpdateException(UpdateFailure.Write, "The new exe could not be written.", ex);
        }
    }

    /// <summary>The exe in the zip must be the version the release claims (not, say, an older build).</summary>
    private static void VerifyExeVersion(UpdateInfo info, string newPath)
    {
        var file = FileVersionInfo.GetVersionInfo(newPath);
        var version = new Version(file.FileMajorPart, file.FileMinorPart, file.FileBuildPart);
        if (version != info.Version)
            throw new UpdateException(UpdateFailure.Verify, $"The zip contains version {version}, expected {info.Version}.");
    }

    private static void Swap(string exePath, string newPath)
    {
        var oldPath = OldPathFor(exePath);
        try
        {
            if (File.Exists(oldPath)) File.Delete(oldPath); // left by an earlier update that never restarted
            File.Move(exePath, oldPath);
            try
            {
                File.Move(newPath, exePath);
            }
            catch
            {
                File.Move(oldPath, exePath); // put the running exe back under its name
                throw;
            }
        }
        catch (Exception ex)
        {
            throw new UpdateException(UpdateFailure.Write, "The exe could not be replaced.", ex);
        }
    }

    /// <summary>Start the (now replaced) exe; the caller then shuts this process down.</summary>
    public static void StartUpdatedInstance()
    {
        var exePath = ExePath;
        Process.Start(new ProcessStartInfo(exePath)
        {
            Arguments = $"{UpdatedArg} {Environment.ProcessId}",
            WorkingDirectory = Path.GetDirectoryName(exePath) ?? "",
            UseShellExecute = false,
        })?.Dispose();
    }

    /// <summary>
    /// First thing in the restarted exe: wait for the instance that installed the update (or crashed, see
    /// <see cref="CrashHandler"/>) to be gone. Its single-instance mutex and signal events live until it
    /// exits, and so does its lock on the old exe.
    /// </summary>
    public static void WaitForPreviousInstance(string[] args)
    {
        if (args.Length < 2 || (args[0] != UpdatedArg && args[0] != CrashHandler.RecoveredArg)
            || !int.TryParse(args[1], out var pid)) return;
        try
        {
            using var previous = Process.GetProcessById(pid);
            // Its exe was renamed while running, so it now shows up as "Groupa.old" rather than "Groupa".
            // The name is only checked to rule out an unrelated process that reused the id.
            var name = Path.GetFileNameWithoutExtension(ExePath);
            if (previous.ProcessName.StartsWith(name, StringComparison.OrdinalIgnoreCase))
                previous.WaitForExit(5000);
        }
        catch { } // already gone
    }

    /// <summary>
    /// Delete what an update leaves next to the exe. Run on a worker thread at startup: right after an
    /// update the previous instance may still be exiting, so the old exe is retried for a few seconds.
    /// </summary>
    public static void CleanupLeftovers() => CleanupLeftovers(ExePath);

    internal static void CleanupLeftovers(string exePath)
    {
        try
        {
            if (string.IsNullOrEmpty(exePath)) return;
            var oldPath = OldPathFor(exePath);
            var newPath = NewPathFor(exePath);

            // A half-written new exe / download belongs to an update that may be running right now in
            // another process (non-background mode): only clear them when they are clearly abandoned.
            if (IsStale(newPath)) TryDelete(newPath);
            if (Directory.Exists(AppPaths.UpdateDownloadDir) && IsStale(AppPaths.UpdateDownloadDir))
            {
                try { Directory.Delete(AppPaths.UpdateDownloadDir, recursive: true); } catch { }
            }

            for (int attempt = 0; attempt < 5 && File.Exists(oldPath); attempt++)
            {
                if (TryDelete(oldPath)) break;
                Thread.Sleep(1500);
            }
        }
        catch { }
    }

    private static bool IsStale(string path)
    {
        try
        {
            var written = File.GetLastWriteTimeUtc(path); // year 1601 if it doesn't exist
            return written.Year > 1601 && DateTime.UtcNow - written > TimeSpan.FromMinutes(10);
        }
        catch { return false; }
    }

    private static bool TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
            return true;
        }
        catch { return false; }
    }
}
