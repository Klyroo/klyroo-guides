using Bunit;
using Klyroo.Guides.Internal;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class BeaconTests : BunitContext
{
    private static CancellationToken Token => Xunit.TestContext.Current.CancellationToken;

    private readonly InMemoryGuideProgressStore _store = new();
    private readonly BunitJSModuleInterop _module;
    private bool _hasGuide = true;
    private bool _hasBeacon = true;

    public BeaconTests()
    {
        Services.AddSingleton<IGuideProgressStore>(_store);
        Services.AddKlyrooGuides(g => g
            .AddBeacon(new("export") { Target = "export-button", Title = "Export", Text = "To Excel", Route = "invoices", AvailableWhen = () => _hasBeacon })
            .AddBeacon(new("report") { Target = "report", Title = "Reports", GuideId = "reports", Placement = GuidePlacement.Start })
            .AddBeacon(new("both") { Target = "filters", Title = "Filters", Text = "Keep the ones you use", GuideId = "reports" })
            .Add(new("reports") { Title = "Reports", AvailableWhen = () => _hasGuide, Steps = [new("one") { Title = "One" }, new("two") { Title = "Two" }] }));
        SetRendererInfo(new RendererInfo("Server", true));
        _module = JSInterop.SetupModule(GuideScript.ModulePath);
        _module.Mode = JSRuntimeMode.Loose;
        Services.GetRequiredService<NavigationManager>().NavigateTo("invoices?page=2");
    }

    private GuideService Guides => Services.GetRequiredService<GuideService>();
    private string[] On(string page) => [.. Guides.BeaconsFor(page).Select(b => b.Id)];
    private static string[] Dots(IRenderedComponent<KlyGuideBeacons> page) => [.. page.FindAll("[data-beacon]").Select(b => b.GetAttribute("data-beacon")!)];

    [Fact]
    public async Task A_page_has_the_beacons_this_user_can_still_discover()
    {
        Assert.Empty(On("invoices"));
        await Guides.LoadAsync(Token);
        Assert.Equal(["export", "report", "both"], On("/Invoices?page=2"));
        Assert.Equal(["report", "both"], On("customers"));
        _hasBeacon = false;
        Assert.Equal(["report", "both"], On("invoices"));
        // Without its guide, a beacon is its text, or nothing.
        _hasGuide = false;
        Assert.Equal(["both"], On("invoices"));
        Assert.Null(Guides.GuideOf(Guides.BeaconsFor("")[0]));
    }

    [Fact]
    public async Task A_beacon_goes_away_with_its_guide_and_waits_while_a_guide_runs()
    {
        await Guides.StartAsync("reports");
        Assert.Empty(On("invoices"));
        Guides.Pause();
        Assert.Equal(["export", "report", "both"], On("invoices"));
        await Guides.StartAsync("reports");
        await Guides.DismissAsync();
        Assert.Equal(["export"], On("invoices"));
    }

    [Fact]
    public async Task A_dismissed_beacon_stays_dismissed_until_a_new_version_or_a_reset()
    {
        await Guides.LoadAsync(Token);
        await Guides.DismissBeaconAsync("export");
        Assert.Equal(["report", "both"], On("invoices"));
        Assert.Equal(("beacon:export", GuideStatus.Dismissed, 1), Assert.Single(await _store.LoadAsync(Token)) is var e ? (e.GuideId, e.Status, e.Version) : default);

        GuideService Next(int version) => new(new GuideCatalog().AddBeacon(new("export") { Target = "x", Title = "x", Text = "x", Version = version }), _store);
        foreach (var (version, shown) in new[] { (1, 0), (2, 1) })
        {
            var later = Next(version);
            await later.LoadAsync(Token);
            Assert.Equal(shown, later.BeaconsFor("").Count);
        }

        await Guides.ResetBeaconAsync("export");
        Assert.Equal(3, On("invoices").Length);
        Assert.Empty(await _store.LoadAsync(Token));
        await Assert.ThrowsAsync<ArgumentException>(() => Guides.DismissBeaconAsync("nothing"));
    }

    [Fact]
    public void A_beacon_that_cannot_work_is_refused()
    {
        var catalog = new GuideCatalog().AddBeacon(new("a") { Target = "a", Title = "A", Text = "A" });
        Assert.Contains("already added", Assert.Throws<ArgumentException>(() => catalog.AddBeacon(new("a") { Target = "b", Title = "A", Text = "A" })).Message);
        Assert.Contains("empty Target", Assert.Throws<ArgumentException>(() => catalog.AddBeacon(new("b") { Target = " ", Title = "B", Text = "B" })).Message);
        Assert.Contains("nothing to open", Assert.Throws<ArgumentException>(() => catalog.AddBeacon(new("b") { Target = "b", Title = "B" })).Message);
        catalog.AddBeacon(new("b") { Target = "b", Title = "B", GuideId = "later" });
        Assert.Contains("'later'", Assert.Throws<ArgumentException>(() => new GuideService(catalog, _store)).Message);
        catalog.Add(new("later") { Title = "Later", Steps = [new("one") { Title = "One" }] });
        _ = new GuideService(catalog, _store);
    }

    [Fact]
    public void Each_dot_is_a_named_button_and_the_script_knows_its_target()
    {
        var page = Render<KlyGuideBeacons>();
        Assert.Equal(["export", "report", "both"], Dots(page));
        var dot = page.Find("[data-beacon=export]");
        Assert.Equal(("Tip: Export", "false"), (dot.GetAttribute("aria-label"), dot.GetAttribute("aria-expanded")));
        Assert.Equal("guide-beacons", Assert.Single(page.Find("[data-slot=guide-beacons-home]").Children).GetAttribute("data-slot"));
        var call = Assert.Single(_module.Invocations, i => i.Identifier == "showBeacons");
        var items = (Dictionary<string, object?>[])call.Arguments[2]!;
        Assert.Equal(("report", "report", "start"), (items[1]["id"], items[1]["target"], items[1]["placement"]));
        Assert.Null(call.Arguments[3]);
        // A render that changes nothing does not call the script.
        page.Render();
        Assert.Single(_module.Invocations, i => i.Identifier == "showBeacons");
    }

    [Fact]
    public async Task A_beacon_opens_its_text_and_closes_without_being_dismissed()
    {
        var page = Render<KlyGuideBeacons>();
        page.Find("[data-beacon=export]").Click();
        var card = page.Find("[role=dialog]");
        Assert.Equal("Export", page.Find($"#{card.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("To Excel", page.Find($"#{card.GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("true", page.Find("[data-beacon=export]").GetAttribute("aria-expanded"));
        Assert.Empty(page.FindAll("[data-slot=guide-beacon-start]"));
        var last = _module.Invocations.Last(i => i.Identifier == "showBeacons");
        Assert.Equal("export", last.Arguments[3]);

        await ((DotNetObjectReference<GuideBeaconScript>)last.Arguments[1]!).Value.Close("export");
        Assert.Empty(page.FindAll("[role=dialog]"));
        Assert.Contains("export", Dots(page));
        page.Find("[data-beacon=export]").Click();
        page.Find("[data-beacon=export]").Click();
        Assert.Empty(page.FindAll("[role=dialog]"));

        page.Find("[data-beacon=export]").Click();
        page.Find("[data-slot=guide-beacon-dismiss]").Click();
        Assert.Equal(["report", "both"], Dots(page));
        Assert.Equal("export-button", Assert.Single(_module.Invocations, i => i.Identifier == "focusTarget").Arguments[0]);
    }

    [Theory]
    [InlineData("report")]
    [InlineData("both")]
    public void A_beacon_starts_its_guide_at_once_or_from_its_text(string beacon)
    {
        var page = Render<KlyGuideBeacons>();
        page.Find($"[data-beacon={beacon}]").Click();
        if (beacon == "both")
        {
            Assert.Null(Guides.Current);
            page.Find("[data-slot=guide-beacon-start]").Click();
        }
        Assert.Equal("reports", Guides.Current!.Id);
        Assert.Equal("", page.Markup.Trim());
        Assert.Contains(_module.Invocations, i => i.Identifier == "hideBeacons");
    }

    [Fact]
    public async Task The_dots_follow_the_page()
    {
        var page = Render<KlyGuideBeacons>(p => p.Add(b => b.Ui, new GuideBeaconUi { Dot = "size-4" }));
        Assert.Contains("size-4", page.Find("[data-beacon=export] span:last-child").ClassList);
        await page.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("customers"));
        Assert.Equal(["report", "both"], Dots(page));
    }
}
