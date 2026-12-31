namespace Klyroo.Guides.Maui.Internal;

/// <summary>The views that have a name, by name. They are held weakly: a page that is closed goes away with its targets.</summary>
internal static class GuideTargets
{
    private static readonly Dictionary<string, List<WeakReference<View>>> Named = new(StringComparer.Ordinal);

    /// <summary>A view got a name, a size or its visibility. The others that matter are followed by <see cref="GuideTracker"/>.</summary>
    public static event Action? Changed;

    public static void Rename(View? view, string? before, string? after)
    {
        if (view is null) return;
        if (before is not null && Named.TryGetValue(before, out var old)) old.RemoveAll(r => !r.TryGetTarget(out var v) || ReferenceEquals(v, view));
        view.SizeChanged -= OnSizeChanged;
        if (after is not null)
        {
            if (!Named.TryGetValue(after, out var views)) Named[after] = views = [];
            views.RemoveAll(r => !r.TryGetTarget(out _));
            views.Add(new(view));
            view.SizeChanged += OnSizeChanged;
        }
        Changed?.Invoke();
    }

    private static void OnSizeChanged(object? sender, EventArgs e) => Changed?.Invoke();

    /// <summary>The views of this name inside a host, visible or not.</summary>
    public static List<View> In(KlyOverlayHost host, string name)
    {
        var found = new List<View>();
        if (!Named.TryGetValue(name, out var views)) return found;
        foreach (var reference in views)
        {
            if (reference.TryGetTarget(out var view) && KlyOverlayHost.TryFind(view, out var parent) && ReferenceEquals(parent, host)) found.Add(view);
        }
        return found;
    }

    /// <summary>Whether the user can see a view that is on the current page: it has a size, and it and its parents are visible.</summary>
    public static bool IsVisible(View view)
    {
        if (view.Width <= 0 || view.Height <= 0) return false;
        for (Element? element = view; element is not null and not Page; element = element.Parent)
        {
            if (element is VisualElement { IsVisible: false }) return false;
        }
        return true;
    }

    public static bool IsInside(Element element, Element parent)
    {
        for (Element? current = element; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, parent)) return true;
        }
        return false;
    }
}
