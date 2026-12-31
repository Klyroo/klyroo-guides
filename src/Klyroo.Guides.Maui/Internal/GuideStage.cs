namespace Klyroo.Guides.Maui.Internal;

/// <summary>
/// The layer of a step or of an open beacon: what covers the page, the hole around the target, and the card. It covers the whole host, the notch included,
/// and keeps the card in the part of it that is safe.
/// </summary>
internal sealed class GuideStage : Grid
{
    private readonly KlyOverlayHost _host;
    private readonly GuideMask? _mask;
    private readonly BoxView[] _blockers = [NewBlocker(), NewBlocker(), NewBlocker(), NewBlocker()];
    private readonly BoxView _cover = NewBlocker();
    private readonly GuidePlacement _placement;
    private readonly bool _usable;

    /// <summary>Creates the layer.</summary>
    /// <param name="host">The host that shows it.</param>
    /// <param name="card">The card.</param>
    /// <param name="placement">The side of the target the card prefers.</param>
    /// <param name="dim">Darkens the page around the target. Off for a beacon.</param>
    /// <param name="usable">Lets the touches of the user reach the target.</param>
    public GuideStage(KlyOverlayHost host, View card, GuidePlacement placement, bool dim, bool usable)
    {
        (_host, Card, _placement, _usable) = (host, card, placement, usable);
        // Everything here is placed from the left, in the coordinates of the host. Only the card follows the direction of the page.
        FlowDirection = FlowDirection.LeftToRight;
        card.FlowDirection = GuidesSupport.IsRtl(host) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        card.HorizontalOptions = LayoutOptions.Start;
        card.VerticalOptions = LayoutOptions.Start;
        // Until it is measured, it would be seen in a corner of the page.
        card.Opacity = 0;
        InputTransparent = true;
        CascadeInputTransparent = false;

        if (dim) Add(_mask = new GuideMask());
        foreach (var blocker in _blockers) Add(blocker);
        Add(_cover);
        Add(card);
        card.SizeChanged += (_, _) => Arrange();
        SizeChanged += (_, _) => Arrange();
    }

    public View Card { get; }

    /// <summary>The target, or null for a card in the middle of the page.</summary>
    public View? Target { get; set; }

    /// <summary>The hole of the mask in the coordinates of the stage, or null.</summary>
    public Rect? Hole { get; private set; }

    /// <summary>The page around the card was touched.</summary>
    public event Action? TappedAround;

    public IReadOnlyList<BoxView> Blockers => (BoxView[])[.. _blockers.Append(_cover).Where(b => b.IsVisible)];

    /// <summary>Puts every part where the target is now.</summary>
    public void Arrange()
    {
        if (_host.Width <= 0 || _host.Height <= 0) return;
        // The layer is inside the safe area: go over its edges to darken the whole screen.
        var safe = Parent is VisualElement { Width: > 0 } container ? container.Frame : new Rect(0, 0, _host.Width, _host.Height);
        var margin = new Thickness(-Math.Max(0, safe.Left), -Math.Max(0, safe.Top), -Math.Max(0, _host.Width - safe.Right), -Math.Max(0, _host.Height - safe.Bottom));
        if (Margin != margin) Margin = margin;

        var size = new Size(_host.Width, _host.Height);
        Hole = Target is { } target ? GuideGeometry.HoleOf(_host.BoundsOf(target)) : null;
        _mask?.Update(Hole);
        var around = GuideGeometry.Around(size, Hole ?? Rect.Zero);
        if (Hole is null) around = [new Rect(Point.Zero, size), Rect.Zero, Rect.Zero, Rect.Zero];
        for (var i = 0; i < _blockers.Length; i++) Put(_blockers[i], around[i]);
        Put(_cover, Hole is { } hole && !_usable ? hole : Rect.Zero);

        Card.WidthRequest = Math.Min(320, safe.Width - 2 * GuideGeometry.Margin);
        Card.MaximumHeightRequest = Math.Max(0, safe.Height - 2 * GuideGeometry.Margin);
        if (Card.Width <= 0 || Card.Height <= 0) return;
        var place = GuideGeometry.Place(Hole, new Size(Card.Width, Card.Height), safe, _placement, GuidesSupport.IsRtl(_host));
        (Card.TranslationX, Card.TranslationY, Card.Opacity) = (place.X, place.Y, 1);
    }

    private static BoxView NewBlocker()
    {
        var box = new BoxView { Color = Colors.Transparent, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
        AutomationProperties.SetIsInAccessibleTree(box, false);
        // Without a gesture, Android gives the touch to what is under the view.
        var tap = new TapGestureRecognizer();
        tap.Tapped += (sender, _) => (((BoxView)sender!).Parent as GuideStage)?.TappedAround?.Invoke();
        box.GestureRecognizers.Add(tap);
        return box;
    }

    private static void Put(BoxView box, Rect place)
    {
        box.IsVisible = place is { Width: > 0, Height: > 0 };
        if (!box.IsVisible) return;
        (box.WidthRequest, box.HeightRequest, box.TranslationX, box.TranslationY) = (place.Width, place.Height, place.X, place.Y);
    }
}

/// <summary>The dark page with a hole around the target, and a ring in the primary color around the hole. It takes no touch.</summary>
internal sealed class GuideMask : ThemedGraphicsView
{
    private Rect? _hole;

    public GuideMask()
    {
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public void Update(Rect? hole)
    {
        if (hole == _hole) return;
        _hole = hole;
        Invalidate();
    }

    /// <summary>The page minus the hole: filled with the even-odd rule, the second shape is left out of the first.</summary>
    internal static PathF PathOf(RectF page, Rect? hole)
    {
        var path = new PathF();
        path.AppendRectangle(page);
        if (hole is { } h) path.AppendRoundedRectangle((float)h.X, (float)h.Y, (float)h.Width, (float)h.Height, (float)GuideGeometry.Radius);
        return path;
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.Black.WithAlpha(0.5f);
        canvas.FillPath(PathOf(dirtyRect, _hole), WindingMode.EvenOdd);
        if (_hole is not { } hole) return;
        canvas.StrokeColor = KlyMauiTheme.Resolve(KlyColor.Primary).Fill.Resolve();
        canvas.StrokeSize = 2;
        canvas.DrawRoundedRectangle((float)hole.X, (float)hole.Y, (float)hole.Width, (float)hole.Height, (float)GuideGeometry.Radius);
    }
}
