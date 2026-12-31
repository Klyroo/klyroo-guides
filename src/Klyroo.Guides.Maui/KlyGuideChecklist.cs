using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>
/// A list of guides with what the user has done and a button to start, continue or see each one again: the "getting started" card of a home page. It shows
/// nothing when no guide is available. The pages of the guides need a <see cref="KlyGuideOverlay"/>.
/// </summary>
/// <example>
/// <code>
/// &lt;guides:KlyGuideChecklist Title="Set up your workspace" HideWhenCompleted="True" /&gt;
/// </code>
/// </example>
public class KlyGuideChecklist : ContentView
{
    /// <summary>Identifies <see cref="Title"/>.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(KlyGuideChecklist), null, propertyChanged: OnChanged);

    /// <summary>Identifies <see cref="GuideIds"/>.</summary>
    public static readonly BindableProperty GuideIdsProperty = BindableProperty.Create(nameof(GuideIds), typeof(IReadOnlyList<string>), typeof(KlyGuideChecklist), null, propertyChanged: OnChanged);

    /// <summary>Identifies <see cref="HideWhenCompleted"/>.</summary>
    public static readonly BindableProperty HideWhenCompletedProperty = BindableProperty.Create(nameof(HideWhenCompleted), typeof(bool), typeof(KlyGuideChecklist), false, propertyChanged: OnChanged);

    private bool _following;

    /// <summary>Creates the list.</summary>
    public KlyGuideChecklist()
    {
        Loaded += (_, _) => Follow(true);
        Unloaded += (_, _) => Follow(false);
    }

    /// <summary>The title of the list. "Getting started" in the language of the user when it is not set.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>The names of the guides to list, in this order. Every guide of the app when it is not set. A guide the user does not have is left out.</summary>
    public IReadOnlyList<string>? GuideIds { get => (IReadOnlyList<string>?)GetValue(GuideIdsProperty); set => SetValue(GuideIdsProperty, value); }

    /// <summary>Hides the list once every guide in it is completed.</summary>
    public bool HideWhenCompleted { get => (bool)GetValue(HideWhenCompletedProperty); set => SetValue(HideWhenCompletedProperty, value); }

    /// <summary>The guides to list. By default they are the ones of <c>UseKlyrooGuides</c>. Set it before the page appears.</summary>
    public GuideService? Guides { get; set; }

    internal KlyrooGuidesMauiOptions? Options { get; set; }

    private GuideService Service => field ??= GuidesSupport.RequireGuides(Guides);

    private static void OnChanged(BindableObject view, object before, object after) => ((KlyGuideChecklist)view).Refresh();

    /// <summary>The list is on a page or left it. Called by the platform, and by the tests, which have none.</summary>
    internal void Follow(bool loaded)
    {
        if (loaded == _following) return;
        _following = loaded;
        if (!loaded)
        {
            Service.Changed -= OnGuidesChanged;
            return;
        }
        Service.Changed += OnGuidesChanged;
        _ = GuidesSupport.ActAsync(() => Service.LoadAsync());
        Refresh();
    }

    private void OnGuidesChanged() => GuidesSupport.Post(this, Refresh);

    private void Refresh()
    {
        if (!_following) return;
        var available = Service.Guides;
        IReadOnlyList<Guide> guides = GuideIds is null ? available : (Guide[])[.. GuideIds.Select(id => available.FirstOrDefault(g => g.Id == id)).OfType<Guide>()];
        var completed = guides.Count(g => Service.StatusOf(g) == GuideStatus.Completed);
        // Until the progress is read nobody knows whether the list is completed: showing it first would make it flash.
        IsVisible = guides.Count > 0 && !(HideWhenCompleted && (!Service.IsLoaded || completed == guides.Count));
        Content = IsVisible ? Build(guides, completed) : null;
    }

    private Border Build(IReadOnlyList<Guide> guides, int completed)
    {
        var texts = GuidesSupport.Options(Options).CurrentTexts;
        var name = Title ?? texts.Checklist;
        var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
        header.Add(GuidesSupport.Heading(name, 16, "guide-checklist-title"));
        var progress = GuidesSupport.Text(texts.CompletedOf(completed, guides.Count), 12, KlyMauiTheme.TextMuted);
        progress.AutomationId = "guide-checklist-progress";
        progress.VerticalOptions = LayoutOptions.Center;
        header.Add(progress, 1);

        var list = new VerticalStackLayout { Spacing = 12, Children = { header, new KlyProgress { Value = completed, Max = guides.Count, Size = KlySize.Sm, AccessibleName = name } } };
        foreach (var guide in guides) list.Add(BuildItem(guide, texts));
        var card = new Border
        {
            Content = list, Padding = 16, StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = KlyMauiTheme.Radius },
        };
        card.SetThemeColor(BackgroundColorProperty, KlyMauiTheme.Background);
        card.SetStroke(KlyMauiTheme.Border);
        return card;
    }

    private Grid BuildItem(Guide guide, GuidesTexts texts)
    {
        var status = Service.StatusOf(guide);
        var item = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12,
            AutomationId = $"guide-checklist-{guide.Id}",
        };
        item.Add(BuildStatus(status, texts));

        var body = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
        body.Add(GuidesSupport.Text(guide.Title.Value, 14, KlyMauiTheme.TextHighlighted, strong: true));
        if (!guide.Description.IsEmpty) body.Add(GuidesSupport.Text(guide.Description.Value, 12, KlyMauiTheme.TextMuted));
        item.Add(body, 1);

        var action = status switch
        {
            GuideStatus.InProgress => texts.Continue,
            GuideStatus.Completed => texts.Replay,
            _ => texts.Start,
        };
        var start = GuidesSupport.Button(action, $"guide-checklist-start-{guide.Id}", status == GuideStatus.Completed ? KlyButtonVariant.Ghost : KlyButtonVariant.Outline, KlyColor.Neutral,
            () => _ = GuidesSupport.ActAsync(() => Service.StartAsync(guide, resume: true)));
        start.VerticalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(start, $"{action}: {guide.Title.Value}");
        item.Add(start, 2);
        return item;
    }

    private static Border BuildStatus(GuideStatus status, GuidesTexts texts)
    {
        var done = status == GuideStatus.Completed;
        var mark = new Border
        {
            WidthRequest = 24, HeightRequest = 24, StrokeThickness = 1, VerticalOptions = LayoutOptions.Center,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
        };
        if (!done)
        {
            mark.SetStroke(KlyMauiTheme.BorderAccented);
            AutomationProperties.SetIsInAccessibleTree(mark, false);
            return mark;
        }
        var success = KlyMauiTheme.Resolve(KlyColor.Success);
        mark.SetThemeColor(BackgroundColorProperty, success.Fill);
        mark.SetStroke(success.Fill);
        mark.Content = new KlyIcon { Name = KlyIconNames.Check, Size = KlySize.Xs, IconColor = success.Contrast, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(mark, texts.Completed);
        return mark;
    }
}
