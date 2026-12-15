using JumpListLauncher.Helpers;

namespace Groupa.Tests;

public class InstanceSignalsTests
{
    [Fact]
    public void NoArgumentsMeansShowThePopup()
    {
        Assert.Equal(InstanceSignals.Show, InstanceSignals.EventFor(Array.Empty<string>()));
    }

    [Theory]
    [InlineData("--clear-cache", InstanceSignals.ClearCache)]
    [InlineData("--settings", InstanceSignals.Settings)]
    [InlineData("--preferences", InstanceSignals.Preferences)]
    public void JumpListCommandsHaveTheirOwnSignal(string argument, string expected)
    {
        Assert.Equal(expected, InstanceSignals.EventFor(new[] { argument }));
        Assert.Equal(expected, InstanceSignals.EventFor(new[] { argument, "extra" }));
    }

    [Theory]
    [InlineData("--startup")]
    [InlineData("--updated")]
    [InlineData("--recovered")]
    [InlineData("--SETTINGS")]
    [InlineData("")]
    public void OtherArgumentsAreNotForwarded(string argument)
    {
        Assert.Null(InstanceSignals.EventFor(new[] { argument }));
    }

    [Fact]
    public void TheListenerOrderIsFixed()
    {
        // App's listener maps the index of the signalled event to an action
        Assert.Equal(
            new[] { InstanceSignals.Show, InstanceSignals.ClearCache, InstanceSignals.Settings, InstanceSignals.Preferences },
            InstanceSignals.All);
        Assert.Equal(InstanceSignals.All.Length, InstanceSignals.All.Distinct().Count());
    }
}
