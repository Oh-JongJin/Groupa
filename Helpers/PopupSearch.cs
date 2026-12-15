namespace JumpListLauncher.Helpers;

/// <summary>What the popup lists while something is typed in it. No UI here, so it can be tested.</summary>
internal static class PopupSearch
{
    /// <summary>Spaces alone are not a search.</summary>
    public static bool IsSearching(string? query) => !string.IsNullOrWhiteSpace(query);

    /// <summary>
    /// The matches from every group: names that start with the text first, then names (or what the path
    /// points at, see <see cref="PathKeywords"/>) that contain it; within each, the current group before
    /// the others, in their own order.
    /// </summary>
    public static List<T> Find<T>(IReadOnlyList<IReadOnlyList<T>> groups, int currentGroup, string query,
                                  Func<T, string> name, Func<T, string> path)
    {
        var needle = query.Trim();
        var starting = new List<T>();
        var containing = new List<T>();
        if (needle.Length == 0) return starting;

        var order = new List<int>();
        if (currentGroup >= 0 && currentGroup < groups.Count) order.Add(currentGroup);
        for (int i = 0; i < groups.Count; i++)
            if (i != currentGroup) order.Add(i);

        foreach (var index in order)
        {
            foreach (var item in groups[index])
            {
                var itemName = name(item) ?? "";
                if (SearchText.Matches(itemName, needle, anchored: true))
                    starting.Add(item);
                else if (SearchText.Matches(itemName, needle) || SearchText.Matches(PathKeywords(path(item) ?? ""), needle))
                    containing.Add(item);
            }
        }

        starting.AddRange(containing);
        return starting;
    }

    private static readonly HashSet<string> LaunchedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".lnk", ".bat", ".cmd", ".msc", ".url", ".ps1", ".appref-ms",
    };

    /// <summary>
    /// The part of a path that tells one item from another: the file or folder name without ".exe" and
    /// the like, or a web address without its scheme and "www.". The folders above it are left out: nearly
    /// every app is under "C:\Program Files", so "c" or "pro" would match the whole list.
    /// </summary>
    public static string PathKeywords(string path)
    {
        var text = path.Trim();

        int scheme = text.IndexOf("://", StringComparison.Ordinal);
        if (scheme > 0)
        {
            var address = text[(scheme + 3)..];
            return address.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? address[4..] : address;
        }

        text = text.TrimEnd('\\', '/');
        int separator = text.LastIndexOfAny(new[] { '\\', '/' });
        var last = separator >= 0 ? text[(separator + 1)..] : text;

        int dot = last.LastIndexOf('.');
        if (dot > 0 && LaunchedExtensions.Contains(last[dot..])) last = last[..dot];
        return last;
    }
}
