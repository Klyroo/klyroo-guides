using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>
/// Shows the beacons of a page: a dot on each view that a <see cref="GuideBeacon"/> names, which opens a short text or starts a guide. Place one on each page that
/// has beacons, anywhere inside its <see cref="KlyOverlayHost"/>, next to the <see cref="KlyGuideOverlay"/>.
/// </summary>
/// <remarks>
/// The page stays usable: only the dots take touches. A touch elsewhere and the back button of Android close the text, and its button dismisses the beacon for
/// good. A dot follows its view and hides when the view is hidden, scrolled away or under a dialog. There is no dot while a guide runs.
/// </remarks>
public class KlyGuideBeacons : KlyGuidePageView
{
    private const double DotArea = 32;

    private readonly GuideTracker _tracker;
    private readonly Dictionary<string, View> _dots = new(StringComparer.Ordinal);
    private Grid? _stage;
    private KlyOverlayLayer? _layer;
    private KlyOverlayLayer? _open;
    private bool _refreshing;
    private bool _pending;

    /// <summary>Creates the beacons.</summary>
    public KlyGuideBeacons()
    {
        _tracker = new GuideTracker(Schedule);
    }

    internal IReadOnlyDictionary<string, View> Dots => _dots;

    internal View? OpenCard => (_open?.Content as GuideStage)?.Card;

    private protected override void OnEnter()
    {
        Service.Changed += Schedule;
        GuideTargets.Changed += Schedule;
        Host.LayersChanged += OnLayoutChanged;
        Host.SizeChanged += OnLayoutChanged;
        _ = GuidesSupport.ActAsync(() => Service.LoadAsync());
        Schedule();
    }

    private protected override void OnLeave()
    {
        Service.Changed -= Schedule;
        GuideTargets.Changed -= Schedule;
        Host.LayersChanged -= OnLayoutChanged;
        Host.SizeChanged -= OnLayoutChanged;
        _tracker.Stop();
        CloseCard();
        Clear();
    }

    private protected override void OnNavigated() => Schedule();

    private void OnLayoutChanged(object? sender, EventArgs e) => Schedule();

    private void Schedule()
    {
        if (_pending || _refreshing || !IsActive) return;
        _pending = true;
        GuidesSupport.Post(this, () =>
        {
            _pending = false;
            if (!IsActive || _refreshing) return;
            _refreshing = true;
            try
            {
                Update();
            }
            finally
            {
                _refreshing = false;
            }
        });
    }

    private void Update()
    {
        var beacons = Service.BeaconsFor(PageRoute);
        var modal = Host.Layers.LastOrDefault(l => l.Options.Modal && !ReferenceEquals(l, _open));
        var followed = new List<View>();
        var places = new List<(GuideBeacon Beacon, View Target, Point Place)>();
        foreach (var beacon in beacons)
        {
            var views = GuideTargets.In(Host, beacon.Target);
            followed.AddRange(views);
            var target = views.Find(v => GuideTargets.IsVisible(v) && (modal is null || GuideTargets.IsInside(v, modal.Content)));
            if (target is not null && PlaceOf(target) is { } place) places.Add((beacon, target, place));
        }
        _tracker.Follow(followed);

        if (_open is { } open && !places.Exists(p => ReferenceEquals(p.Target, (open.Content as GuideStage)!.Target))) CloseCard();
        else (_open?.Content as GuideStage)?.Arrange();

        if (places.Count == 0)
        {
            Clear();
            return;
        }
        // A dialog that opened since is over the dots of its own views.
        if (_layer is not null && modal is not null && Host.Layers.TakeWhile(l => !ReferenceEquals(l, modal)).Contains(_layer)) Clear();
        if (_stage is null)
        {
            _stage = new Grid { FlowDirection = FlowDirection.LeftToRight, InputTransparent = true, CascadeInputTransparent = false };
            _layer = Host.Show(_stage, new KlyOverlayLayerOptions { Modal = false, Dismissible = false, Transition = KlyOverlayTransition.None });
        }
        foreach (var gone in _dots.Keys.Where(id => !places.Exists(p => p.Beacon.Id == id)).ToList())
        {
            _stage.Remove(_dots[gone]);
            _dots.Remove(gone);
        }
        // The layer is inside the safe area, and the places are those of the whole host.
        var origin = Host.BoundsOf(_stage).Location;
        foreach (var (beacon, target, place) in places)
        {
            if (!_dots.TryGetValue(beacon.Id, out var dot)) _stage.Add(_dots[beacon.Id] = dot = BuildDot(beacon));
            (dot.TranslationX, dot.TranslationY) = (place.X - DotArea / 2 - origin.X, place.Y - DotArea / 2 - origin.Y);
        }
    }

    // The top corner of the view, at the end of the line. Null when the page or a view that scrolls cuts it off.
    private Point? PlaceOf(View target)
    {
        var box = Host.BoundsOf(target);
        var corner = new Point(GuidesSupport.IsRtl(Host) ? box.Left : box.Right, box.Top);
        if (corner.X < 0 || corner.Y < 0 || corner.X > Host.Width || corner.Y > Host.Height) return null;
        for (Element? element = target.Parent; element is not null && !ReferenceEquals(element, Host); element = element.Parent)
        {
            if (element is not ScrollView { Width: > 0 } scroll) continue;
            var view = Host.BoundsOf(scroll);
            if (corner.X < view.Left || corner.Y < view.Top || corner.X > view.Right || corner.Y > view.Bottom) return null;
        }
        return corner;
    }

    private Grid BuildDot(GuideBeacon beacon)
    {
        var dot = new Border
        {
            WidthRequest = 14, HeightRequest = 14, StrokeThickness = 2, InputTransparent = true,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
        };
        dot.SetThemeColor(BackgroundColorProperty, KlyMauiTheme.Resolve(KlyColor.Primary).Fill);
        dot.SetStroke(KlyMauiTheme.Background);
        var area = new Grid
        {
            WidthRequest = DotArea, HeightRequest = DotArea, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start,
            BackgroundColor = Colors.Transparent, AutomationId = $"guide-beacon-{beacon.Id}", Children = { dot },
        };
        SemanticProperties.SetDescription(area, Settings.CurrentTexts.Tip(beacon.Title.Value));
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Open(beacon);
        area.GestureRecognizers.Add(tap);
        return area;
    }

    private void Open(GuideBeacon beacon)
    {
        var guide = Service.GuideOf(beacon);
        if (beacon.Text.IsEmpty && guide is not null)
        {
            _ = GuidesSupport.ActAsync(() => Service.StartAsync(guide, resume: true));
            return;
        }
        if (GuideTargets.In(Host, beacon.Target).Find(GuideTargets.IsVisible) is not { } target) return;

        CloseCard();
        var texts = Settings.CurrentTexts;
        var title = GuidesSupport.Heading(beacon.Title.Value, 14, "guide-beacon-title");
        var text = GuidesSupport.Text(beacon.Text.Value, 14, KlyMauiTheme.Text);
        text.AutomationId = "guide-beacon-text";
        var footer = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.End };
        footer.Add(GuidesSupport.Button(texts.GotIt, "guide-beacon-dismiss", guide is null ? KlyButtonVariant.Solid : KlyButtonVariant.Ghost, guide is null ? KlyColor.Primary : KlyColor.Neutral, () =>
        {
            CloseCard();
            GuidesSupport.FocusSemantics(target);
            _ = GuidesSupport.ActAsync(() => Service.DismissBeaconAsync(beacon.Id));
        }));
        if (guide is not null)
        {
            footer.Add(GuidesSupport.Button(texts.ShowMe, "guide-beacon-start", KlyButtonVariant.Solid, KlyColor.Primary, () =>
            {
                CloseCard();
                _ = GuidesSupport.ActAsync(() => Service.StartAsync(guide, resume: true));
            }));
        }
        var card = GuidesSupport.Card(new ScrollView { Content = new VerticalStackLayout { Spacing = 8, Children = { title, text, footer } } });
        card.AutomationId = "guide-beacon-card";
        var stage = new GuideStage(Host, card, beacon.Placement, dim: false, usable: false) { Target = target };
        stage.TappedAround += () => CloseAndReturn(beacon);
        // Modal: a touch elsewhere closes the text, and a screen reader stays in it.
        _open = Host.Show(stage, new KlyOverlayLayerOptions { Modal = true, Dim = false, Dismissible = true, Transition = KlyOverlayTransition.None });
        _open.Dismissed += (_, _) => CloseAndReturn(beacon);
        stage.Arrange();
        GuidesSupport.FocusSemantics(title);
        GuidesSupport.Announcer(title.Handler is null ? $"{beacon.Title.Value}. {beacon.Text.Value}" : beacon.Text.Value);
    }

    private void CloseAndReturn(GuideBeacon beacon)
    {
        CloseCard();
        GuidesSupport.FocusSemantics(_dots.GetValueOrDefault(beacon.Id));
    }

    private void CloseCard()
    {
        if (_open is not { } open) return;
        _open = null;
        Host.Hide(open);
    }

    private void Clear()
    {
        if (_layer is { } layer) Host.Hide(layer);
        (_layer, _stage) = (null, null);
        _dots.Clear();
    }
}
