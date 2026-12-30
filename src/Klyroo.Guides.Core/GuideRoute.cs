namespace Klyroo.Guides;

/// <summary>Compares the addresses of pages.</summary>
internal static class GuideRoute
{
    /// <summary>Whether two addresses, relative to the base address of the app, are the same page: the query, the fragment, the case and the slashes around do not count.</summary>
    public static bool IsSamePage(string left, string right) => Path(left).Equals(Path(right), StringComparison.OrdinalIgnoreCase);

    private static ReadOnlySpan<char> Path(string route)
    {
        var end = route.AsSpan().IndexOfAny('?', '#');
        return (end < 0 ? route : route.AsSpan(0, end)).Trim('/');
    }
}
