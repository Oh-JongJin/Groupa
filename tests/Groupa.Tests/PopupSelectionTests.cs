using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>The popup's arrow-key rules.</summary>
public class PopupSelectionTests
{
    private static readonly List<FooterStop[]> Footer = PopupSelection.FooterRows(addApp: false, undo: false, update: false);
    private static readonly List<FooterStop[]> FooterWithUpdate = PopupSelection.FooterRows(addApp: false, undo: false, update: true);

    private static PopupSelection OnItem(int index)
    {
        var selection = new PopupSelection();
        selection.SelectItem(index);
        return selection;
    }

    private static PopupSelection OnFooter(FooterStop stop)
    {
        var selection = new PopupSelection();
        selection.SelectFooter(stop);
        return selection;
    }

    [Fact]
    public void TheButtonRowsFollowWhatIsOnScreen()
    {
        Assert.Equal(new[] { new[] { FooterStop.GroupSettings, FooterStop.Preferences } }, Footer);
        Assert.Equal(new[]
        {
            new[] { FooterStop.AddApp },
            new[] { FooterStop.GroupSettings, FooterStop.Preferences },
            new[] { FooterStop.Update },
        }, PopupSelection.FooterRows(addApp: true, undo: false, update: true));
        // The undo bar covers the footer
        Assert.Equal(new[] { new[] { FooterStop.Undo }, new[] { FooterStop.Update } },
            PopupSelection.FooterRows(addApp: false, undo: true, update: true));
    }

    [Fact]
    public void WithNothingHighlightedDownStartsAtTheFirstApp()
    {
        var selection = new PopupSelection();

        Assert.True(selection.Move(+1, 3, Footer));
        Assert.Equal(0, selection.Item);
        Assert.Null(selection.Footer);
    }

    [Fact]
    public void WithNothingHighlightedUpStartsAtTheLastRow()
    {
        var selection = new PopupSelection();
        Assert.True(selection.Move(-1, 3, Footer));
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
        Assert.Null(selection.Item);

        selection = new PopupSelection();
        Assert.True(selection.Move(-1, 3, FooterWithUpdate));
        Assert.Equal(FooterStop.Update, selection.Footer);
    }

    [Fact]
    public void DownGoesThroughTheAppsThenTheFooter()
    {
        var selection = OnItem(0);

        selection.Move(+1, 3, Footer);
        Assert.Equal(1, selection.Item);
        selection.Move(+1, 3, Footer);
        Assert.Equal(2, selection.Item);
        selection.Move(+1, 3, Footer);
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
        Assert.Null(selection.Item);
    }

    [Fact]
    public void DownOnGroupSettingsGoesAcrossToPreferences()
    {
        var selection = OnFooter(FooterStop.GroupSettings);

        Assert.True(selection.Move(+1, 3, Footer));
        Assert.Equal(FooterStop.Preferences, selection.Footer);
    }

    [Fact]
    public void DownOnPreferencesDoesNothingWithoutAnUpdateButton()
    {
        var selection = OnFooter(FooterStop.Preferences);

        Assert.False(selection.Move(+1, 3, Footer)); // no wrapping back to the top
        Assert.Equal(FooterStop.Preferences, selection.Footer);
    }

    [Fact]
    public void DownOnPreferencesReachesTheUpdateButton()
    {
        var selection = OnFooter(FooterStop.Preferences);

        Assert.True(selection.Move(+1, 3, FooterWithUpdate));
        Assert.Equal(FooterStop.Update, selection.Footer);
        Assert.False(selection.Move(+1, 3, FooterWithUpdate));
        Assert.Equal(FooterStop.Update, selection.Footer);
    }

    [Theory]
    [InlineData(FooterStop.GroupSettings)]
    [InlineData(FooterStop.Preferences)]
    public void UpFromEitherFooterButtonGoesToTheLastApp(FooterStop from)
    {
        var selection = OnFooter(from);

        Assert.True(selection.Move(-1, 3, Footer));
        Assert.Equal(2, selection.Item);
        Assert.Null(selection.Footer);
    }

    [Fact]
    public void UpFromTheUpdateButtonGoesToTheFooterRow()
    {
        var selection = OnFooter(FooterStop.Update);

        Assert.True(selection.Move(-1, 3, FooterWithUpdate));
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
    }

    [Fact]
    public void UpOnTheFirstAppDoesNothing()
    {
        var selection = OnItem(0);

        Assert.False(selection.Move(-1, 3, Footer)); // no wrapping to the bottom
        Assert.Equal(0, selection.Item);
    }

    [Fact]
    public void LeftAndRightMoveWithinTheFooterRowAndStopAtItsEnds()
    {
        var selection = OnFooter(FooterStop.GroupSettings);

        Assert.True(selection.MoveWithinFooterRow(-1)); // nothing to the left: stays
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
        Assert.True(selection.MoveWithinFooterRow(+1));
        Assert.Equal(FooterStop.Preferences, selection.Footer);
        Assert.True(selection.MoveWithinFooterRow(+1)); // nothing to the right: stays
        Assert.Equal(FooterStop.Preferences, selection.Footer);
        Assert.True(selection.MoveWithinFooterRow(-1));
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
    }

    [Fact]
    public void ElsewhereLeftAndRightAreLeftToTheGroups()
    {
        Assert.False(new PopupSelection().MoveWithinFooterRow(+1));
        Assert.False(OnItem(1).MoveWithinFooterRow(+1));
        Assert.False(OnFooter(FooterStop.Update).MoveWithinFooterRow(-1));
        Assert.False(OnFooter(FooterStop.Undo).MoveWithinFooterRow(+1));
        Assert.False(OnFooter(FooterStop.AddApp).MoveWithinFooterRow(+1));
    }

    [Fact]
    public void AnEmptyGroupHasTheAddButtonAboveTheFooter()
    {
        var rows = PopupSelection.FooterRows(addApp: true, undo: false, update: false);
        var selection = new PopupSelection();

        selection.Move(+1, 0, rows);
        Assert.Equal(FooterStop.AddApp, selection.Footer);
        selection.Move(+1, 0, rows);
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
        selection.Move(-1, 0, rows);
        Assert.Equal(FooterStop.AddApp, selection.Footer);
        Assert.False(selection.Move(-1, 0, rows));
    }

    [Fact]
    public void TheUndoButtonStandsInForTheFooterRow()
    {
        var rows = PopupSelection.FooterRows(addApp: false, undo: true, update: false);
        var selection = OnItem(1);

        selection.Move(+1, 2, rows);
        Assert.Equal(FooterStop.Undo, selection.Footer);
        Assert.False(selection.Move(+1, 2, rows));
        selection.Move(-1, 2, rows);
        Assert.Equal(1, selection.Item);
    }

    [Fact]
    public void AHighlightThatIsNoLongerOnScreenStartsOver()
    {
        // The list got shorter (a search narrowed it) while row 5 was highlighted
        var selection = OnItem(5);
        Assert.True(selection.Move(+1, 2, Footer));
        Assert.Equal(0, selection.Item);

        // The undo bar went away while its button was highlighted
        selection = OnFooter(FooterStop.Undo);
        Assert.True(selection.Move(-1, 2, Footer));
        Assert.Equal(FooterStop.GroupSettings, selection.Footer);
    }

    [Fact]
    public void SelectingOneKindDropsTheOther()
    {
        var selection = OnItem(2);
        selection.SelectFooter(FooterStop.Preferences);
        Assert.Null(selection.Item);

        selection.SelectItem(0);
        Assert.Null(selection.Footer);

        selection.Clear();
        Assert.Null(selection.Item);
        Assert.Null(selection.Footer);
    }
}
