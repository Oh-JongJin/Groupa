using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>What an update leaves next to the exe, in a folder that stands in for the install folder.</summary>
[Collection(SharedStateCollection.Name)]
public class UpdateInstallerTests : TempDataTestBase
{
    private readonly string _installDir;
    private readonly string _exe;
    private readonly string _old;
    private readonly string _new;

    public UpdateInstallerTests()
    {
        _installDir = Path.Combine(DataDir, "install");
        Directory.CreateDirectory(_installDir);
        _exe = Path.Combine(_installDir, "Groupa.exe");
        _old = Path.Combine(_installDir, "Groupa.old.exe");
        _new = Path.Combine(_installDir, "Groupa.new.exe");
        File.WriteAllText(_exe, "current");
    }

    private static void Age(string path, TimeSpan age)
    {
        var when = DateTime.UtcNow - age;
        if (Directory.Exists(path)) Directory.SetLastWriteTimeUtc(path, when);
        else File.SetLastWriteTimeUtc(path, when);
    }

    [Fact]
    public void RemovesTheReplacedExe()
    {
        File.WriteAllText(_old, "previous");

        UpdateInstaller.CleanupLeftovers(_exe);

        Assert.False(File.Exists(_old));
        Assert.Equal("current", File.ReadAllText(_exe));
    }

    [Fact]
    public void RemovesAnAbandonedNewExe()
    {
        File.WriteAllText(_new, "half written");
        Age(_new, TimeSpan.FromMinutes(11));

        UpdateInstaller.CleanupLeftovers(_exe);

        Assert.False(File.Exists(_new));
    }

    [Fact]
    public void KeepsANewExeThatAnotherInstanceMayStillBeWriting()
    {
        File.WriteAllText(_new, "being written");
        Age(_new, TimeSpan.FromMinutes(1));

        UpdateInstaller.CleanupLeftovers(_exe);

        Assert.True(File.Exists(_new));
    }

    [Fact]
    public void RemovesAnAbandonedDownloadFolder()
    {
        Directory.CreateDirectory(AppPaths.UpdateDownloadDir);
        File.WriteAllText(Path.Combine(AppPaths.UpdateDownloadDir, "Groupa_update.zip"), "partial");
        Age(AppPaths.UpdateDownloadDir, TimeSpan.FromMinutes(11));

        UpdateInstaller.CleanupLeftovers(_exe);

        Assert.False(Directory.Exists(AppPaths.UpdateDownloadDir));
    }

    [Fact]
    public void KeepsADownloadInProgress()
    {
        Directory.CreateDirectory(AppPaths.UpdateDownloadDir);
        var zip = Path.Combine(AppPaths.UpdateDownloadDir, "Groupa_update.zip");
        File.WriteAllText(zip, "partial");

        UpdateInstaller.CleanupLeftovers(_exe);

        Assert.True(File.Exists(zip));
    }

    [Fact]
    public void WithNothingLeftOverNothingChanges()
    {
        UpdateInstaller.CleanupLeftovers(_exe);
        UpdateInstaller.CleanupLeftovers("");

        Assert.Equal(new[] { _exe }, Directory.GetFiles(_installDir));
    }

    [Fact]
    public async Task InstallingNeedsTheRunningExe()
    {
        var info = new UpdateInfo(new Version(9, 9, 9), UpdateChecker.ReleasesPage,
            "https://github.com/Oh-JongJin/Groupa/releases/download/v9.9.9/Groupa_v9.9.9_Windows.zip", 1, null);
        var missing = Path.Combine(_installDir, "NotThere.exe");

        // Refused before anything is downloaded
        var error = await Assert.ThrowsAsync<UpdateException>(() =>
            UpdateInstaller.InstallAsync(info, missing, null, CancellationToken.None));

        Assert.Equal(UpdateFailure.Write, error.Reason);
        Assert.False(Directory.Exists(AppPaths.UpdateDownloadDir));
    }
}
