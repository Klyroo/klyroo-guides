using Klyroo.Guides.Maui.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static Klyroo.Guides.Maui.Tests.TestSupport;

namespace Klyroo.Guides.Maui.Tests;

public sealed class PackageTests
{
    private sealed class Preferences : IPreferences
    {
        public Dictionary<string, object?> Values { get; } = [];
        public bool ContainsKey(string key, string? sharedName = null) => Values.ContainsKey(key);
        public void Remove(string key, string? sharedName = null) => Values.Remove(key);
        public void Clear(string? sharedName = null) => Values.Clear();
        public void Set<T>(string key, T value, string? sharedName = null) => Values[key] = value;
        public T Get<T>(string key, T defaultValue, string? sharedName = null) => Values.TryGetValue(key, out var value) ? (T)value! : defaultValue;
    }

    private static Guide Guide(string id, GuideStep? step = null) => new(id) { Title = $"Title {id}", Description = $"About {id}", Steps = [step ?? new("one") { Title = "One" }] };

    [Fact]
    public async Task The_preferences_keep_the_progress_and_survive_a_text_that_is_not_theirs()
    {
        var preferences = new Preferences();
        var store = new PreferencesGuideProgressStore(preferences, "my-app");
        Assert.Empty(await store.LoadAsync(Ct));
        var a = new GuideProgress("a", 1, GuideStatus.InProgress, "two", DateTimeOffset.UnixEpoch) { Visited = ["one"] };
        await store.SaveAsync(a with { StepId = "one" }, Ct);
        await store.SaveAsync(a, Ct);
        await store.SaveAsync(a with { GuideId = "beacon:b" }, Ct);
        Assert.Equal([a, a with { GuideId = "beacon:b" }], await new PreferencesGuideProgressStore(preferences, "my-app").LoadAsync(Ct));
        await store.RemoveAsync("beacon:b", Ct);
        Assert.Equal([a], await store.LoadAsync(Ct));
        preferences.Values["my-app"] = "{ not ours";
        Assert.Empty(await store.LoadAsync(Ct));
    }

    [Fact]
    public async Task The_registration_adds_up_and_the_store_of_the_app_wins()
    {
        var services = new ServiceCollection();
        var log = new Log();
        services.AddSingleton<ILoggerFactory>(log);
        var went = new List<string>();
        KlyrooGuidesMauiAppBuilderExtensions.AddTo(services, g => g.Add(Guide("a", new("one") { Title = "One", Route = "//far" })));
        services.AddSingleton<IGuideProgressStore>(new InMemoryGuideProgressStore());
        KlyrooGuidesMauiAppBuilderExtensions.AddTo(services, g => g.Add(Guide("b")).AddBeacon(new("c") { Target = "c", Title = "C", Text = "C" }).Navigate = (route, _) =>
        {
            went.Add(route);
            throw new InvalidOperationException("no such page");
        });
        var app = services.BuildServiceProvider();
        var guides = app.GetRequiredService<GuideService>();
        Assert.Equal(["a", "b"], guides.Guides.Select(g => g.Id));
        Assert.Same(guides, app.GetRequiredService<GuideService>());
        Assert.IsType<InMemoryGuideProgressStore>(app.GetRequiredService<IGuideProgressStore>());
        // A page that cannot be opened is said, and the guide goes on.
        await guides.StartAsync("a");
        Assert.Equal(["//far"], went);
        Assert.False(guides.IsPreparing);
        Assert.Contains("'one' of the guide 'a'", Assert.Single(log.Lines));
    }

    private sealed class Log : ILoggerFactory, ILogger
    {
        public List<string> Lines { get; } = [];
        public ILogger CreateLogger(string categoryName) => this;
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }

    [Theory]
    [InlineData("//main/invoices", "invoices", null)]
    [InlineData("//main/invoices?page=2", "//main/invoices", null)]
    [InlineData("//main/invoices", "//main/customers", "//main/customers")]
    [InlineData("//main/invoices", "details", "details")]
    [InlineData("//main/invoices/details", "invoices", "..")]
    [InlineData("//main/invoices/details/edit", "invoices", "../..")]
    [InlineData("//main/old-invoices", "invoices", "invoices")]
    [InlineData("//main", "", "")]
    public void Shell_goes_back_to_a_page_that_is_open_and_forward_to_the_others(string location, string route, string? address) =>
        Assert.Equal(address, GuideRoutes.From(location, route));

    [Fact]
    public void A_page_has_the_name_the_guides_give_it()
    {
        var catalog = new GuideCatalog()
            .Add(Guide("a", new("one") { Title = "One", Route = "invoices" }))
            .AddBeacon(new("b") { Target = "b", Title = "B", Text = "B", Route = "//main/invoices" });
        Assert.Equal("//main/invoices", GuideRoutes.NameOf("//main/invoices", catalog));
        Assert.Equal("invoices", GuideRoutes.NameOf("//other/invoices", catalog));
        Assert.Equal("//main/customers", GuideRoutes.NameOf("//main/customers", catalog));
    }

    // The target has 88 above it, too little for a card of 100: the top gives way to the bottom.
    [Theory]
    [InlineData(GuidePlacement.Bottom, false, 50, 162)]
    [InlineData(GuidePlacement.Top, false, 50, 162)]
    [InlineData(GuidePlacement.End, false, 212, 75)]
    [InlineData(GuidePlacement.Start, true, 212, 75)]
    public void A_card_goes_to_the_side_that_was_asked_for_or_to_one_that_has_room(GuidePlacement placement, bool rtl, double x, double y) =>
        Assert.Equal(new Point(x, y), GuideGeometry.Place(new Rect(100, 100, 100, 50), new Size(200, 100), new Rect(0, 0, 800, 600), placement, rtl));

    [Fact]
    public void The_mask_has_a_hole_and_the_card_stays_in_the_safe_area()
    {
        var path = GuideMask.PathOf(new RectF(0, 0, 400, 800), new Rect(10, 20, 30, 40));
        Assert.Equal(2, path.SubPathCount);
        Assert.Equal(1, GuideMask.PathOf(new RectF(0, 0, 400, 800), null).SubPathCount);
        var around = GuideGeometry.Around(new Size(400, 800), new Rect(-10, 700, 100, 200));
        Assert.Equal(400 * 800 - 90 * 100, around.Sum(r => r.Width * r.Height));
        var place = GuideGeometry.Place(new Rect(0, 0, 400, 100), new Size(300, 200), new Rect(0, 50, 400, 700), GuidePlacement.Top, rtl: false);
        Assert.Equal(new Point(50, 112), place);
    }

    [Fact]
    public async Task The_checklist_says_what_was_done_and_starts_a_guide()
    {
        Install();
        var options = new KlyrooGuidesMauiOptions().Add(Guide("a")).Add(Guide("b")).Texts("en", t => t with { Start = "Go" });
        var guides = new GuideService(options.Catalog, new InMemoryGuideProgressStore());
        var list = new KlyGuideChecklist { Guides = guides, Options = options, GuideIds = ["b", "a", "unknown"] };
        list.Follow(true);
        Assert.Equal(("Getting started", "0 of 2 completed", "Go"), (TextOf(list, "guide-checklist-title"), TextOf(list, "guide-checklist-progress"), TextOf(list, "guide-checklist-start-a")));
        Assert.Equal("Go: Title a", SemanticProperties.GetDescription(Named(list, "guide-checklist-start-a")!));
        Assert.Equal(["guide-checklist-b", "guide-checklist-a"], Walk(list).OfType<Grid>().Select(g => g.AutomationId).Where(id => id is not null));

        Click(list, "guide-checklist-start-a");
        Assert.Equal("a", guides.Current!.Id);
        Assert.Equal("Continue", TextOf(list, "guide-checklist-start-a"));
        await guides.NextAsync();
        Assert.Equal(("1 of 2 completed", "Show again"), (TextOf(list, "guide-checklist-progress"), TextOf(list, "guide-checklist-start-a")));
        list.HideWhenCompleted = true;
        Assert.True(list.IsVisible);
        await guides.StartAsync("b");
        await guides.NextAsync();
        Assert.False(list.IsVisible);
        list.HideWhenCompleted = false;
        Assert.True(list.IsVisible);

        list.Follow(false);
        await guides.ResetAsync("a");
        Assert.Equal("2 of 2 completed", TextOf(list, "guide-checklist-progress"));
    }

    [Fact]
    public void The_texts_follow_the_language_of_the_app()
    {
        Install();
        var options = new KlyrooGuidesMauiOptions().Texts("fr", t => t with { Done = "Fini" });
        System.Globalization.CultureInfo.CurrentUICulture = new("fr-CA");
        Assert.Equal(("Suivant", "Fini"), (options.CurrentTexts.Next, options.CurrentTexts.Done));
        System.Globalization.CultureInfo.CurrentUICulture = new("tr");
        Assert.Equal("Next", options.CurrentTexts.Next);
    }
}
