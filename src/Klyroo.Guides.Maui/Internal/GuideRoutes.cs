namespace Klyroo.Guides.Maui.Internal;

/// <summary>The pages of a Shell app: where the user is, and how to get to the page of a step.</summary>
internal static class GuideRoutes
{
    /// <summary>
    /// The name a page has in the guides: the longest route of the guides that the location of Shell ends with, since "//main/invoices" is the page that a
    /// guide can call "invoices" or "//main/invoices". The location itself when no guide names it.
    /// </summary>
    public static string NameOf(string location, GuideCatalog catalog)
    {
        var routes = catalog.All.SelectMany(g => g.Steps.Select(s => s.Route)).Concat(catalog.Beacons.Select(b => b.Route));
        return routes.OfType<string>().Where(route => EndsWith(location, route)).MaxBy(route => Path(route).Length) ?? location;
    }

    /// <summary>
    /// The address to give to Shell to go from a location to the page of a step, or null when the user is there. A page that is open under the current one is
    /// gone back to, in place of a second one over it.
    /// </summary>
    public static string? From(string location, string route)
    {
        if (EndsWith(location, route)) return null;
        if (route.StartsWith('/')) return route;
        var pages = Path(location);
        for (var (left, back) = (pages, ""); left.LastIndexOf('/') is var cut and > 0; back += "/..")
        {
            left = left[..cut];
            if (EndsWith(left, route)) return (back + "/..").TrimStart('/');
        }
        return route;
    }

    private static bool EndsWith(string location, string route)
    {
        var (page, name) = (Path(location), Path(route));
        return page.Equals(name, StringComparison.OrdinalIgnoreCase) || (name.Length > 0 && page.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase));
    }

    private static string Path(string route)
    {
        var end = route.IndexOfAny(['?', '#']);
        return (end < 0 ? route : route[..end]).Trim('/');
    }

    // Set while Shell goes to a page. Shell does not say when the app cancels it, hence the limit.
    private static readonly TimeSpan LongestMove = TimeSpan.FromSeconds(2);
    private static TaskCompletionSource? Moving { get; set; }

    public static void OnNavigating(object? sender, ShellNavigatingEventArgs e) => Moving ??= new();

    public static void OnNavigated()
    {
        var moved = Moving;
        Moving = null;
        moved?.TrySetResult();
    }

    public static string? CurrentOfShell() => Shell.Current?.CurrentState?.Location.OriginalString;

    /// <summary>
    /// Goes to the page of a step. A click on the target of the step before often opens that page too: a move that is under way ends first, or the page would
    /// be opened twice.
    /// </summary>
    public static async Task GoWithShellAsync(string route, CancellationToken cancellationToken)
    {
        if (Shell.Current is not { } shell)
        {
            throw new InvalidOperationException($"A step is on the page '{route}', and the app has no Shell to go there. Set Navigate and CurrentRoute in UseKlyrooGuides.");
        }
        if (Moving is { } moving)
        {
            await Task.WhenAny(moving.Task, Task.Delay(LongestMove, cancellationToken));
            if (ReferenceEquals(Moving, moving)) Moving = null;
            cancellationToken.ThrowIfCancellationRequested();
        }
        if (From(CurrentOfShell() ?? "", route) is { } address) await shell.GoToAsync(address);
    }
}
