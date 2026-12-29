using JumpListLauncher.Helpers;
using JumpListLauncher.Models;
using Microsoft.Win32;

namespace Groupa.Tests;

/// <summary>
/// The "Start with Windows" entry after the exe was moved while Groupa kept running. Everything here
/// happens under the tests' own registry key (TestData), never in the real Run key.
/// </summary>
[Collection(SharedStateCollection.Name)]
public class AutostartTests : TempDataTestBase
{
    private static readonly string RunKey = TestData.RegistryRoot + @"\Run";
    private static readonly string ThisExe = UpdateInstaller.ExePath;
    private static readonly string Gone = Path.Combine(Path.GetTempPath(), "groupa-moved-away", "Groupa.exe");

    public AutostartTests()
    {
        Assert.Equal(TestData.RegistryRoot, Autostart.KeyRootOverride); // or these tests would write the real entry
        Autostart.Set(false);
        StartWithWindows(true);
    }

    private static string? Entry()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        return run?.GetValue("Groupa") as string;
    }

    private static void WriteEntry(string command)
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        run.SetValue("Groupa", command, RegistryValueKind.String);
    }

    private static void StartWithWindows(bool on, bool background = true)
    {
        PreferencesHelper.Save(new Preferences { BackgroundEnabled = background, StartWithWindows = on });
        PreferencesHelper.ResetCache();
    }

    private static string CommandFor(string exe) => $"\"{exe}\" {Autostart.StartupArg}";

    [Fact]
    public void AnEntryForAnExeThatIsGoneIsPointedAtThisOne()
    {
        WriteEntry(CommandFor(Gone));

        Autostart.RepairAfterMove();

        Assert.Equal(CommandFor(ThisExe), Entry());
        Assert.True(Autostart.IsEnabled());
    }

    [Fact]
    public void AnEntryForAnExeThatStillExistsIsLeftAlone()
    {
        // A second copy was started: the first one is still there, and still the one that is registered
        var other = Path.Combine(DataDir, "Groupa.exe");
        File.WriteAllText(other, "");
        WriteEntry(CommandFor(other));

        Autostart.RepairAfterMove();

        Assert.Equal(CommandFor(other), Entry());
    }

    [Fact]
    public void AnEntryForThisExeIsLeftAsItIs()
    {
        var command = CommandFor(ThisExe.ToUpperInvariant()); // the same path, written differently
        WriteEntry(command);

        Autostart.RepairAfterMove();

        Assert.Equal(command, Entry());
    }

    [Fact]
    public void NoEntryIsWrittenWhereThereWasNone()
    {
        Autostart.RepairAfterMove();

        Assert.Null(Entry());
    }

    [Theory]
    [InlineData(false, true)]  // the option is off
    [InlineData(true, false)]  // background mode is off, which the option needs
    public void AStaleEntryIsNotRepaired(bool startWithWindows, bool background)
    {
        StartWithWindows(startWithWindows, background);
        WriteEntry(CommandFor(Gone));

        Autostart.RepairAfterMove();

        Assert.Equal(CommandFor(Gone), Entry());
    }

    [Fact]
    public void AnEntryInAFormGroupaDoesNotWriteIsLeftAlone()
    {
        var command = Gone + " " + Autostart.StartupArg; // no quotes: where the path ends is a guess
        WriteEntry(command);

        Autostart.RepairAfterMove();

        Assert.Equal(command, Entry());
    }

    [Theory]
    [InlineData("\"C:\\Apps\\Groupa.exe\" --startup", "C:\\Apps\\Groupa.exe")]
    [InlineData("\"C:\\My Apps\\Groupa.exe\"", "C:\\My Apps\\Groupa.exe")]
    [InlineData("C:\\Apps\\Groupa.exe --startup", null)]
    [InlineData("\"C:\\Apps\\Groupa.exe --startup", null)]
    [InlineData("\"\" --startup", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ReadsTheExeOfAnEntry(string? command, string? expected)
    {
        Assert.Equal(expected, Autostart.ExeOf(command));
    }

    [Fact]
    public void LeftBehindMeansAnotherExeThatIsGone()
    {
        const string here = "C:\\New\\Groupa.exe";
        string command = CommandFor("C:\\Old\\Groupa.exe");

        Assert.True(Autostart.IsLeftBehind(command, here, _ => false));
        Assert.False(Autostart.IsLeftBehind(command, here, _ => true));           // the old exe is still there
        Assert.False(Autostart.IsLeftBehind(CommandFor("c:\\new\\groupa.EXE"), here, _ => false)); // this exe
        Assert.False(Autostart.IsLeftBehind(null, here, _ => false));             // no entry
        Assert.False(Autostart.IsLeftBehind(command, "", _ => false));            // this exe's path is unknown
    }

    [Fact]
    public void TurningTheOptionOnAndOffWritesAndRemovesTheEntry()
    {
        Assert.True(Autostart.Set(true));
        Assert.Equal(CommandFor(ThisExe), Entry());
        Assert.True(Autostart.IsEnabled());

        Assert.True(Autostart.Set(false));
        Assert.Null(Entry());
        Assert.False(Autostart.IsEnabled());
    }
}
