namespace JumpListLauncher.Helpers;

/// <summary>Buttons below the app list that ↑/↓ also reach.</summary>
public enum FooterStop
{
    AddApp,
    Undo,
    GroupSettings,
    Preferences,
    Update,
}

/// <summary>
/// What the keyboard has highlighted in the popup: one app row, one of the buttons below, or nothing.
/// The keyboard focus itself stays in the search box the whole time, so that typing (including a Hangul
/// syllable still being composed) always lands there; this is what ↑/↓/←/→ move instead. No UI here.
/// </summary>
internal sealed class PopupSelection
{
    /// <summary>Index of the highlighted row in the list on screen.</summary>
    public int? Item { get; private set; }

    /// <summary>The highlighted button (never at the same time as a row).</summary>
    public FooterStop? Footer { get; private set; }

    public void SelectItem(int index)
    {
        Item = index;
        Footer = null;
    }

    public void SelectFooter(FooterStop stop)
    {
        Footer = stop;
        Item = null;
    }

    public void Clear()
    {
        Item = null;
        Footer = null;
    }

    /// <summary>
    /// The rows of buttons on screen, top to bottom. The footer's two buttons share one row (←/→ move
    /// between them); the undo bar covers the footer while it is shown, so its button stands in for that row.
    /// </summary>
    public static List<FooterStop[]> FooterRows(bool addApp, bool undo, bool update)
    {
        var rows = new List<FooterStop[]>();
        if (addApp) rows.Add(new[] { FooterStop.AddApp });
        rows.Add(undo ? new[] { FooterStop.Undo } : new[] { FooterStop.GroupSettings, FooterStop.Preferences });
        if (update) rows.Add(new[] { FooterStop.Update });
        return rows;
    }

    /// <summary>
    /// ↑/↓: each app, then the rows of buttons below them. Stops at the first and last rows instead of
    /// wrapping. Returns false when nothing moved.
    /// </summary>
    public bool Move(int delta, int itemCount, IReadOnlyList<FooterStop[]> footerRows)
    {
        // ↓ on 그룹 설정 goes across to 환경 설정 first; the row below comes after that
        if (delta > 0 && Footer == FooterStop.GroupSettings)
        {
            Footer = FooterStop.Preferences;
            return true;
        }

        int count = itemCount + footerRows.Count;
        if (count == 0) return false;

        int? current = null;
        if (Item is int item && item >= 0 && item < itemCount)
        {
            current = item;
        }
        else if (Footer is FooterStop stop)
        {
            for (int row = 0; row < footerRows.Count; row++)
                if (Array.IndexOf(footerRows[row], stop) >= 0) current = itemCount + row;
        }

        int next = current is int from ? from + delta : (delta > 0 ? 0 : count - 1);
        if (next < 0 || next >= count) return false;

        if (next < itemCount) SelectItem(next);
        else SelectFooter(footerRows[next - itemCount][0]);
        return true;
    }

    /// <summary>
    /// ←/→ while the footer row is highlighted: move between its two buttons, nothing past either end.
    /// False when not on that row, so the caller switches groups instead.
    /// </summary>
    public bool MoveWithinFooterRow(int delta)
    {
        if (Footer != FooterStop.GroupSettings && Footer != FooterStop.Preferences) return false;
        Footer = delta > 0 ? FooterStop.Preferences : FooterStop.GroupSettings;
        return true;
    }
}
