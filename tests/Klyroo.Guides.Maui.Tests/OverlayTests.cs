using Klyroo.Guides.Maui.Internal;
using static Klyroo.Guides.Maui.Tests.TestSupport;

namespace Klyroo.Guides.Maui.Tests;

public sealed class OverlayTests
{
    private readonly KlyButton _new = Target(new KlyButton { Text = "New" }, "new");
    private readonly Entry _name = Target(new Entry(), "name");

    private static T Target<T>(T view, string name) where T : View
    {
        KlyGuide.SetTarget(view, name);
        return view;
    }

    private TestApp App(params GuideStep[] steps) => App(false, steps);

    private TestApp App(bool autoStart, params GuideStep[] steps)
    {
        var app = new TestApp(g => g.Add(new Guide("tour") { Title = "Tour", AutoStart = autoStart, Steps = steps }));
        app.Add("//home", _new);
        app.Add("//home/form", _name);
        _new.At(20, 100, 120, 40);
        _name.At(20, 300, 360, 40);
        app.Go("//home");
        return app;
    }

    private static GuideStep Step(string id, string? target = null) => new(id) { Title = $"Title {id}", Text = $"Text {id}", Target = target };

    [Fact]
    public async Task A_step_has_a_card_with_what_the_guide_says_and_the_buttons_that_move_it()
    {
        var app = App(Step("a"), Step("b", "new"));
        Assert.Null(app.Stage);
        await app.Guides.StartAsync("tour");
        Assert.Equal(("Title a", "Text a", "Step 1 of 2", "Next"), (TextOf(app.Stage!, "guide-title"), TextOf(app.Stage!, "guide-text"), TextOf(app.Stage!, "guide-progress"), TextOf(app.Stage!, "guide-next")));
        Assert.Null(Named(app.Stage!, "guide-back"));
        Assert.Equal("Close the guide", SemanticProperties.GetDescription(Named(app.Stage!, "guide-close")!));
        Assert.Null(app.Stage!.Hole);

        app.Press("guide-next");
        Assert.Equal(new Rect(14, 94, 132, 52), app.Stage!.Hole);
        Assert.Equal("Done", TextOf(app.Stage!, "guide-next"));
        app.Press("guide-back");
        Assert.Equal("a", app.Guides.Step!.Id);
        app.Press("guide-next");
        app.Press("guide-next");
        Assert.Equal(GuideStatus.Completed, app.Guides.ProgressOf("tour")!.Status);
        Assert.Null(app.Stage);
        Assert.Empty(app.Page.Host.Layers);
    }

    [Fact]
    public async Task A_screen_reader_hears_each_step_once_and_cannot_leave_one_whose_page_is_not_usable()
    {
        var app = App(Step("a", "new"), Step("b", "new") with { Interactive = true });
        await app.Guides.StartAsync("tour");
        _new.At(20, 200, 120, 40);
        Assert.Equal(["Step 1 of 2. Title a. Text a"], Said);
        Assert.True(AutomationProperties.GetExcludedWithChildren(app.Page.Host.Content!));
        app.Press("guide-next");
        Assert.Equal("Step 2 of 2. Title b. Text b", Said[^1]);
        Assert.NotEqual(true, AutomationProperties.GetExcludedWithChildren(app.Page.Host.Content!));
    }

    [Fact]
    public async Task The_page_takes_no_touch_but_on_a_target_the_user_can_use()
    {
        var app = App(Step("a", "new"), Step("b", "new") with { Interactive = true });
        await app.Guides.StartAsync("tour");
        static bool Covers(GuideStage stage, Point point) =>
            stage.Blockers.Any(b => new Rect(b.TranslationX, b.TranslationY, b.WidthRequest, b.HeightRequest).Contains(point));
        Point onTarget = new(80, 120), beside = new(200, 120), below = new(80, 700);
        Assert.True(Covers(app.Stage!, onTarget) && Covers(app.Stage!, beside) && Covers(app.Stage!, below));
        app.Press("guide-next");
        Assert.True(!Covers(app.Stage!, onTarget) && Covers(app.Stage!, beside) && Covers(app.Stage!, below));
        Assert.All(app.Stage!.Blockers, b => Assert.NotEmpty(b.GestureRecognizers));
        // The mask draws over the page and must let the touches of the hole through.
        Assert.True(Walk(app.Stage!).OfType<GuideMask>().Single().InputTransparent);
    }

    [Fact]
    public async Task The_hole_and_the_card_follow_the_target()
    {
        var scroll = new ScrollView { Content = new AbsoluteLayout { Children = { Target(new Label(), "deep") } } };
        var app = new TestApp(g => g.Add(new Guide("tour") { Title = "Tour", Steps = [Step("a", "deep")] }));
        app.Add("//home", scroll);
        scroll.At(0, 100, 400, 300);
        ((View)scroll.Content).At(0, 0, 400, 2000);
        var deep = (Label)((AbsoluteLayout)scroll.Content).Children[0];
        deep.At(10, 1000, 100, 20);
        app.Go("//home");
        var asked = new List<ScrollToRequestedEventArgs>();
        ((IScrollViewController)scroll).ScrollToRequested += (_, e) => asked.Add(e);
        await app.Guides.StartAsync("tour");
        Assert.Same(deep, Assert.Single(asked).Element);

        ((IScrollViewController)scroll).SetScrolledPosition(0, 900);
        Assert.Equal(new Rect(4, 194, 112, 32), app.Stage!.Hole);
        app.Stage!.Card.At(0, 0, 320, 150);
        Assert.Equal((8, 238, 1), (app.Stage.Card.TranslationX, app.Stage.Card.TranslationY, app.Stage.Card.Opacity));
        deep.At(10, 1050, 100, 20);
        Assert.Equal((244, 288), (app.Stage.Hole!.Value.Y, app.Stage.Card.TranslationY));
        deep.TranslationY = 10;
        Assert.Equal(254, app.Stage.Hole!.Value.Y);
        Assert.Single(asked);
        // The same card all along: a new one would be read again.
        Assert.Single(Said);
    }

    [Fact]
    public async Task The_card_follows_the_direction_of_the_page()
    {
        var app = App(Step("a", "new") with { Placement = GuidePlacement.Start });
        app.Page.Host.FlowDirection = FlowDirection.RightToLeft;
        _new.At(10, 100, 40, 40);
        await app.Guides.StartAsync("tour");
        app.Stage!.Card.At(0, 0, 300, 100);
        // The start of the line is on the right.
        Assert.Equal(50 + 6 + 12, app.Stage.Card.TranslationX);
        Assert.Equal((FlowDirection.LeftToRight, FlowDirection.RightToLeft), (app.Stage.FlowDirection, app.Stage.Card.FlowDirection));
    }

    [Fact]
    public async Task A_target_that_comes_later_is_shown_and_one_that_does_not_is_left_out()
    {
        var app = App(Step("a", "later"), Step("b", "never"), Step("c"));
        await app.Guides.StartAsync("tour");
        Assert.Null(app.Stage);
        var later = Target(new Label(), "later");
        ((AbsoluteLayout)app.Page.Host.Content!).Add(later);
        Assert.Null(app.Stage);
        later.At(0, 0, 50, 20);
        Assert.NotNull(app.Stage);
        Assert.Equal(0, app.Time.Waiting);

        app.Press("guide-next");
        app.Time.Pass(TimeSpan.FromSeconds(4.9));
        Assert.Equal("b", app.Guides.Step!.Id);
        app.Time.Pass(TimeSpan.FromSeconds(0.1));
        Assert.Equal("c", app.Guides.Step!.Id);
        Assert.NotNull(app.Stage);
    }

    [Fact]
    public async Task A_target_that_hides_takes_the_step_with_it_and_pauses_the_guide_when_it_does_not_come_back()
    {
        var app = App(Step("a", "new"));
        await app.Guides.StartAsync("tour");
        app.Page.Host.Content!.IsVisible = false;
        Assert.Null(app.Stage);
        app.Page.Host.Content!.IsVisible = true;
        Assert.NotNull(app.Stage);
        _new.IsVisible = false;
        app.Time.Pass(TimeSpan.FromSeconds(5));
        Assert.Null(app.Guides.Current);
        Assert.Equal(GuideStatus.InProgress, app.Guides.ProgressOf("tour")!.Status);
        Assert.Single(Said);
    }

    [Fact]
    public async Task The_target_ends_the_step_that_waits_for_it()
    {
        var label = Target(new Label(), "label");
        var app = App(Step("a", "new") with { Advance = GuideAdvance.TargetClick }, Step("b", "label") with { Advance = GuideAdvance.TargetClick }, Step("c"));
        ((AbsoluteLayout)app.Page.Host.Content!).Add(label);
        label.At(0, 0, 50, 20);
        await app.Guides.StartAsync("tour");
        Assert.Null(Named(app.Stage!, "guide-next"));
        ((IButtonController)_new).SendClicked();
        Assert.Equal("b", app.Guides.Step!.Id);
        ((IButtonController)_new).SendClicked();
        Assert.Equal("b", app.Guides.Step!.Id);
        Tap(label);
        Assert.Equal("c", app.Guides.Step!.Id);
        Assert.Empty(label.GestureRecognizers);
    }

    [Fact]
    public async Task A_guide_crosses_pages_and_comes_back_to_the_ones_the_user_saw()
    {
        var app = App(true, Step("a", "new") with { Route = "//home" }, Step("b", "name") with { Route = "form" });
        await Task.Yield();
        Assert.Equal("a", app.Guides.Step!.Id);
        var first = app.Page;
        app.Press("guide-next");
        Assert.Equal(("//home/form", "b"), (app.Location, app.Guides.Step!.Id));
        Assert.NotNull(app.Stage);
        Assert.Null(first.Overlay.Stage);
        app.Press("guide-back");
        Assert.Equal("//home", app.Location);
        Assert.NotNull(app.Stage);
    }

    [Fact]
    public async Task Leaving_the_page_pauses_the_guide_and_coming_back_continues_it()
    {
        var app = App(Step("a", "new") with { Route = "//home" }, Step("b", "new"));
        await app.Guides.StartAsync("tour");
        app.Press("guide-next");
        app.Go("//home/form");
        Assert.Null(app.Guides.Current);
        app.Go("//home");
        Assert.Equal("b", app.Guides.Step!.Id);
        Assert.NotNull(app.Stage);
    }

    [Fact]
    public async Task A_step_that_waits_for_an_action_survives_the_page_it_leads_to()
    {
        var app = App(Step("a", "new") with { Advance = GuideAdvance.App }, Step("b", "name"));
        await app.Guides.StartAsync("tour");
        app.Go("//home/form");
        Assert.Equal("a", app.Guides.Step!.Id);
        await app.Guides.CompleteStepAsync("tour", "a");
        Assert.NotNull(app.Stage);
        Assert.Equal("Title b", TextOf(app.Stage!, "guide-title"));
    }

    [Fact]
    public async Task The_back_button_closes_the_guide_unless_the_user_has_to_finish_it()
    {
        var app = App(Step("a"), Step("b"));
        app.Page.Overlay.Dismissible = false;
        await app.Guides.StartAsync("tour");
        Assert.Null(Named(app.Stage!, "guide-close"));
        Assert.True(app.Page.Host.DismissTop());
        Assert.NotNull(app.Stage);
        app.Page.Overlay.Dismissible = true;
        app.Press("guide-next");
        Assert.True(app.Page.Host.DismissTop());
        Assert.Equal(GuideStatus.Dismissed, app.Guides.ProgressOf("tour")!.Status);
        Assert.Null(app.Stage);
    }

    [Fact]
    public async Task A_dialog_hides_the_guide_unless_it_holds_the_target()
    {
        var field = Target(new Entry(), "field");
        var app = App(Step("a", "new"), Step("b", "field"));
        await app.Guides.StartAsync("tour");
        var dialog = new AbsoluteLayout { Children = { field } };
        var layer = app.Page.Host.Show(dialog);
        Assert.Null(app.Stage);
        app.Time.Pass(TimeSpan.FromMinutes(1));
        Assert.Equal("a", app.Guides.Step!.Id);
        app.Page.Host.Hide(layer);
        Assert.NotNull(app.Stage);

        app.Page.Host.Show(dialog);
        dialog.At(50, 200, 300, 200);
        field.At(10, 10, 200, 40);
        await app.Guides.NextAsync();
        Assert.Equal(new Rect(54, 204, 212, 52), app.Stage!.Hole);
        Assert.Same(app.Stage, app.Page.Host.Layers[^1].Content);
    }

    [Fact]
    public async Task Choices_and_content_are_in_the_card_and_a_step_waits_for_its_hook()
    {
        var open = new TaskCompletionSource();
        var app = App(
            Step("a") with { Choices = [new("x") { Label = "X", NextStepId = "c" }, new("y") { Label = "Y" }] },
            Step("b"),
            Step("c") with { OnBeforeShowAsync = (_, _) => open.Task });
        app.Page.Overlay.StepContent = step => step.Id == "c" ? new Label { AutomationId = "picture" } : null;
        await app.Guides.StartAsync("tour");
        Assert.Null(Named(app.Stage!, "guide-next"));
        Assert.Equal("Y", TextOf(app.Stage!, "guide-choice-y"));
        app.Press("guide-choice-x");
        Assert.Null(app.Stage);
        open.SetResult();
        Assert.Equal("Title c", TextOf(app.Stage!, "guide-title"));
        Assert.NotNull(Named(app.Stage!, "picture"));
    }

    [Fact]
    public void A_missing_registration_and_a_missing_host_are_named()
    {
        Install();
        var alone = new KlyGuideOverlay();
        _ = new ContentPage { Content = new KlyOverlayHost { Content = alone } };
        Assert.Contains("UseKlyrooGuides()", Assert.Throws<InvalidOperationException>(() => alone.Follow(true)).Message);
        var lost = new KlyGuideOverlay();
        _ = new ContentPage { Content = lost };
        Assert.Contains("KlyOverlayHost", Assert.Throws<InvalidOperationException>(() => lost.Follow(true)).Message);
    }
}
