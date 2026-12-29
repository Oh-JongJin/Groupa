using System.Windows;
using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>
/// Opened by the hotkey, the popup is placed over Groupa's taskbar button: where the button is now has to
/// be known before the popup is shown, without holding the popup back for a search of the taskbar.
/// The taskbar itself is not touched here: asking the known button and searching are both replaced.
/// </summary>
[Collection(SharedStateCollection.Name)]
public class WindowPositionerTests : IDisposable
{
    private static readonly Rect Old = new(100, 1000, 44, 48);
    private static readonly Rect Asked = new(400, 1000, 44, 48);
    private static readonly Rect Found = new(700, 1000, 44, 48);

    private readonly Func<Rect?> _find = WindowPositioner.FindButton;
    private readonly Func<Rect?> _ask = WindowPositioner.AskButton;
    private readonly int _wait = WindowPositioner.LookupWaitMs;
    private readonly int _askWait = WindowPositioner.AskWaitMs;
    private readonly ManualResetEventSlim _searchMayFinish = new(true);
    private Rect? _asked, _found;

    public WindowPositionerTests()
    {
        WindowPositioner.AskButton = () => _asked;
        WindowPositioner.FindButton = () =>
        {
            _searchMayFinish.Wait(TimeSpan.FromSeconds(10));
            return _found;
        };
        WindowPositioner.LookupWaitMs = 5000;
        WindowPositioner.AskWaitMs = 5000;
        WindowPositioner.CachedButtonRect = Old;
    }

    public void Dispose()
    {
        _searchMayFinish.Set();
        try { WindowPositioner.LastSearch?.Wait(TimeSpan.FromSeconds(10)); } catch { }
        WindowPositioner.FindButton = _find;
        WindowPositioner.AskButton = _ask;
        WindowPositioner.LookupWaitMs = _wait;
        WindowPositioner.AskWaitMs = _askWait;
        WindowPositioner.CachedButtonRect = null;
    }

    [Fact]
    public async Task TheKnownButtonSaysWhereItIsWithoutWaitingForTheSearch()
    {
        _asked = Asked;
        _found = Found;
        _searchMayFinish.Reset(); // the search of the taskbar is still running

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Asked, WindowPositioner.CachedButtonRect);

        // The search goes on behind the popup, and its answer is the one that is kept
        _searchMayFinish.Set();
        await WindowPositioner.LastSearch!;
        Assert.Equal(Found, WindowPositioner.CachedButtonRect);
    }

    [Fact]
    public async Task WithoutAKnownButtonThePopupWaitsForTheSearch()
    {
        _asked = null; // first time, or the button is gone
        _found = Found;

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Found, WindowPositioner.CachedButtonRect);
    }

    [Fact]
    public async Task ASearchThatTakesTooLongDoesNotHoldThePopupBack()
    {
        _asked = null;
        _found = Found;
        _searchMayFinish.Reset();
        WindowPositioner.LookupWaitMs = 30;

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Old, WindowPositioner.CachedButtonRect); // opens where the button was last seen

        _searchMayFinish.Set();
        await WindowPositioner.LastSearch!;
        Assert.Equal(Found, WindowPositioner.CachedButtonRect); // right the next time
    }

    [Fact]
    public async Task AskingThatTakesTooLongDoesNotHoldThePopupBackEither()
    {
        using var askMayFinish = new ManualResetEventSlim(false);
        WindowPositioner.AskButton = () =>
        {
            askMayFinish.Wait(TimeSpan.FromSeconds(10));
            return Asked;
        };
        _found = Found;
        WindowPositioner.AskWaitMs = 30;

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Old, WindowPositioner.CachedButtonRect); // not waited for, and not for the search either

        askMayFinish.Set();
        await WindowPositioner.LastSearch!;
        Assert.Equal(Found, WindowPositioner.CachedButtonRect);
    }

    [Fact]
    public async Task AButtonThatIsNotFoundKeepsItsLastPlace()
    {
        _asked = null;
        _found = null; // e.g. the taskbar could not be read this time

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Old, WindowPositioner.CachedButtonRect);
    }

    [Fact]
    public async Task AskingThatFailsFallsBackToTheSearch()
    {
        WindowPositioner.AskButton = () => throw new InvalidOperationException("the button is gone");
        _found = Found;

        await WindowPositioner.UpdateCursorPositionAsync(byClick: false);

        Assert.Equal(Found, WindowPositioner.CachedButtonRect);
    }
}
