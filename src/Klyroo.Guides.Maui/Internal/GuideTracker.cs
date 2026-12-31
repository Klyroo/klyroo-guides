using System.ComponentModel;

namespace Klyroo.Guides.Maui.Internal;

/// <summary>
/// Says when a view may have moved, come or gone: it listens to the view and to everything around it. Nothing runs while nothing changes.
/// </summary>
internal sealed class GuideTracker(Action changed)
{
    private HashSet<Element> _followed = [];

    /// <summary>Follows these views, and no longer the ones before.</summary>
    public void Follow(IEnumerable<View> views)
    {
        var next = new HashSet<Element>();
        foreach (var view in views)
        {
            for (Element? element = view; element is not null and not Page && next.Add(element); element = element.Parent) { }
        }
        foreach (var element in _followed.Where(e => !next.Contains(e)))
        {
            element.PropertyChanged -= OnPropertyChanged;
            element.ParentChanged -= OnParentChanged;
        }
        foreach (var element in next.Where(e => !_followed.Contains(e)))
        {
            element.PropertyChanged += OnPropertyChanged;
            element.ParentChanged += OnParentChanged;
        }
        _followed = next;
    }

    public void Stop() => Follow([]);

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(VisualElement.X) or nameof(VisualElement.Y) or nameof(VisualElement.Width) or nameof(VisualElement.Height)
            or nameof(VisualElement.TranslationX) or nameof(VisualElement.TranslationY) or nameof(VisualElement.IsVisible)
            or nameof(ScrollView.ScrollX) or nameof(ScrollView.ScrollY))
        {
            changed();
        }
    }

    private void OnParentChanged(object? sender, EventArgs e) => changed();
}
