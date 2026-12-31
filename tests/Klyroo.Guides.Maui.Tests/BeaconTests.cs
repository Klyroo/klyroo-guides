using static Klyroo.Guides.Maui.Tests.TestSupport;

namespace Klyroo.Guides.Maui.Tests;

public sealed class BeaconTests
{
    private readonly KlyButton _export = new() { Text = "Export" };
    private readonly Label _report = new();
    private readonly ScrollView _scroll = new();

    private TestApp App()
    {
        KlyGuide.SetTarget(_export, "export");
        KlyGuide.SetTarget(_report, "report");
        var app = new TestApp(g => g
            .Add(new("reports") { Title = "Reports", Steps = [new("one") { Title = "One" }] })
            .AddBeacon(new("export") { Target = "export", Title = "Export", Text = "To Excel", Route = "home" })
            .AddBeacon(new("report") { Target = "report", Title = "Reports", Text = "Read one", GuideId = "reports" })
            .AddBeacon(new("quick") { Target = "report", Title = "Quick", GuideId = "reports", Route = "//other" }));
        _scroll.Content = new AbsoluteLayout { Children = { _report } };
        app.Add("//home", _export, _scroll);
        app.Add("//other");
        _export.At(20, 100, 120, 40);
        _scroll.At(0, 200, 400, 200);
        ((View)_scroll.Content).At(0, 0, 400, 1000);
        _report.At(20, 100, 60, 20);
        app.Go("//home");
        return app;
    }

    private static string Shown(TestApp app) => string.Join(",", app.Page.Beacons.Dots.Keys.Order());
    private static View Dot(TestApp app, string id) => app.Page.Beacons.Dots[id];

    [Fact]
    public void A_dot_is_on_the_corner_of_its_view_and_follows_it()
    {
        var app = App();
        Assert.Equal("export,report", Shown(app));
        Assert.Equal((140 - 16, 100 - 16), (Dot(app, "export").TranslationX, Dot(app, "export").TranslationY));
        Assert.Equal("Tip: Export", SemanticProperties.GetDescription(Dot(app, "export")));
        // The page stays usable.
        Assert.False(Assert.Single(app.Page.Host.Layers).Options.Modal);

        ((IScrollViewController)_scroll).SetScrolledPosition(0, 50);
        Assert.Equal(200 + 50 - 16, Dot(app, "report").TranslationY);
        ((IScrollViewController)_scroll).SetScrolledPosition(0, 150);
        Assert.Equal("export", Shown(app));
        _export.IsVisible = false;
        Assert.Equal("", Shown(app));
        Assert.Empty(app.Page.Host.Layers);
        _export.IsVisible = true;
        app.Page.Host.FlowDirection = FlowDirection.RightToLeft;
        _export.At(200, 100, 120, 40);
        Assert.Equal(200 - 16, Dot(app, "export").TranslationX);
    }

    [Fact]
    public async Task A_beacon_opens_its_text_and_is_dismissed_only_by_its_button()
    {
        var app = App();
        Tap(Dot(app, "export"));
        var card = app.Page.Beacons.OpenCard!;
        Assert.Equal(("Export", "To Excel", "Got it"), (TextOf(card, "guide-beacon-title"), TextOf(card, "guide-beacon-text"), TextOf(card, "guide-beacon-dismiss")));
        Assert.Null(Named(card, "guide-beacon-start"));
        Assert.Equal(["Export. To Excel"], Said);
        Assert.True(app.Page.Host.DismissTop());
        Assert.Null(app.Page.Beacons.OpenCard);

        Tap(Dot(app, "export"));
        Tap(((Klyroo.Guides.Maui.Internal.GuideStage)app.Page.Host.Layers[^1].Content).Blockers[0]);
        Assert.Null(app.Page.Beacons.OpenCard);
        Assert.Equal("export,report", Shown(app));

        Tap(Dot(app, "export"));
        Click(app.Page.Beacons.OpenCard!, "guide-beacon-dismiss");
        Assert.Equal("report", Shown(app));
        Assert.Equal("beacon:export", Assert.Single(await app.Store.LoadAsync(Ct)).GuideId);
        await app.Guides.ResetBeaconAsync("export");
        Assert.Equal("export,report", Shown(app));
    }

    [Fact]
    public void A_beacon_starts_its_guide_and_goes_away_with_it()
    {
        var app = App();
        Tap(Dot(app, "report"));
        Click(app.Page.Beacons.OpenCard!, "guide-beacon-start");
        Assert.Equal("reports", app.Guides.Current!.Id);
        Assert.Equal("", Shown(app));
        app.Press("guide-next");
        Assert.Equal("export", Shown(app));
    }

    [Fact]
    public void A_beacon_without_a_text_starts_its_guide_at_once()
    {
        var app = App();
        var label = new Label();
        KlyGuide.SetTarget(label, "report");
        ((AbsoluteLayout)app.Pages["//other"].Host.Content!).Add(label);
        label.At(0, 50, 50, 20);
        app.Go("//other");
        Assert.Equal("quick,report", Shown(app));
        Assert.Empty(app.Pages["//home"].Beacons.Dots);
        Tap(Dot(app, "quick"));
        Assert.Equal("reports", app.Guides.Current!.Id);
    }

    [Fact]
    public void Under_a_dialog_only_the_views_of_the_dialog_have_a_dot()
    {
        var app = App();
        var other = new Label();
        KlyGuide.SetTarget(other, "report");
        var dialog = new AbsoluteLayout { Children = { other } };
        dialog.At(0, 0, 200, 200);
        other.At(10, 50, 50, 20);
        var layer = app.Page.Host.Show(dialog);
        Assert.Equal("report", Shown(app));
        Assert.Equal(60 - 16, Dot(app, "report").TranslationX);
        Assert.NotSame(layer, app.Page.Host.Layers[^1]);
        app.Page.Host.Hide(layer);
        Assert.Equal("export,report", Shown(app));
    }
}
