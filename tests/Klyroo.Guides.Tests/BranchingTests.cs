using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class BranchingTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly InMemoryGuideProgressStore _store = new();
    private readonly GuideCatalog _catalog = new();

    private static GuideStep Step(string id, string? next = null, Func<bool>? skip = null, string? route = null, params GuideChoice[] choices) =>
        new(id) { Title = id, NextStepId = next, SkipWhen = skip, Route = route, Choices = choices };

    // ask ─ file ──> import ─> end        (map is only for the import)
    //     └ nowhere ─> create ─> end
    private static Guide Tour(Func<bool>? skipMap = null) => new("tour")
    {
        Title = "Tour",
        Steps =
        [
            Step("ask", choices: [new("file") { Label = "File", NextStepId = "import" }, new("nowhere") { Label = "Nowhere", NextStepId = "create" }, new("later") { Label = "Later", NextStepId = Guide.End }]),
            Step("import", route: "import"),
            Step("map", next: "end", skip: skipMap),
            Step("create", route: "customers"),
            Step("end", choices: [new("again") { Label = "Again", NextStepId = "ask" }, new("done") { Label = "Done" }]),
        ],
    };

    private GuideService Create(Guide guide)
    {
        if (!_catalog.TryGet(guide.Id, out _)) _catalog.Add(guide);
        return new GuideService(_catalog, _store);
    }

    [Fact]
    public async Task A_choice_leads_to_its_step_and_back_returns_to_the_step_that_was_seen()
    {
        var guides = Create(Tour());
        await guides.StartAsync("tour");
        Assert.Equal((1, 4, false), (guides.Position, guides.Count, guides.IsLastStep));
        Assert.True(await guides.ChooseAsync("nowhere"));
        Assert.Equal(("create", 2, 3), (guides.Step!.Id, guides.Position, guides.Count));
        await guides.NextAsync();
        Assert.Equal(("end", 3, 3), (guides.Step!.Id, guides.Position, guides.Count));
        await guides.BackAsync();
        Assert.Equal("create", guides.Step!.Id);
        await guides.BackAsync();
        Assert.Equal(("ask", false), (guides.Step!.Id, guides.CanGoBack));

        // The other way: the path of the first one is forgotten.
        await guides.ChooseAsync("file");
        await guides.NextAsync();
        await guides.NextAsync();
        Assert.Equal(("end", 4), (guides.Step!.Id, guides.Position));
        await guides.BackAsync();
        Assert.Equal("map", guides.Step!.Id);
    }

    [Fact]
    public async Task A_choice_can_end_the_guide_or_go_round()
    {
        var guides = Create(Tour());
        await guides.StartAsync("tour");
        await guides.ChooseAsync("later");
        Assert.Null(guides.Current);
        Assert.Equal(GuideStatus.Completed, guides.ProgressOf("tour")!.Status);

        await guides.StartAsync("tour");
        await guides.ChooseAsync("nowhere");
        await guides.NextAsync();
        Assert.False(guides.IsLastStep);
        await guides.ChooseAsync("again");
        Assert.Equal(("ask", 4), (guides.Step!.Id, guides.Position));
        await guides.BackAsync();
        Assert.Equal("end", guides.Step!.Id);
        await guides.ChooseAsync("done");
        Assert.Null(guides.Current);
    }

    [Fact]
    public async Task A_choice_is_an_event_and_one_the_step_does_not_have_does_nothing()
    {
        var guides = Create(Tour());
        var chosen = new List<string>();
        guides.Occurred += e => { if (e.Kind == GuideEventKind.ChoiceMade) chosen.Add($"{e.Step!.Id}:{e.Choice!.Id}"); };
        Assert.False(await guides.ChooseAsync("file"));
        await guides.StartAsync("tour");
        Assert.False(await guides.ChooseAsync("again"));
        Assert.Equal("ask", guides.Step!.Id);
        await guides.ChooseAsync("file");
        Assert.Equal(["ask:file"], chosen);
    }

    [Fact]
    public async Task A_step_left_out_leads_where_it_leads()
    {
        var guides = Create(Tour(skipMap: () => true));
        await guides.StartAsync("tour");
        await guides.ChooseAsync("file");
        await guides.NextAsync();
        // Not to create, which is below map in the list.
        Assert.Equal("end", guides.Step!.Id);
    }

    [Fact]
    public async Task The_path_survives_a_reload()
    {
        var before = Create(Tour());
        await before.StartAsync("tour");
        await before.ChooseAsync("nowhere");
        await before.NextAsync();
        Assert.Equal(["ask", "create"], (await _store.LoadAsync(Token)).Single().Visited!);

        var after = Create(Tour());
        // The last step has no route: it is on the page of the step the user came from, not of the one above it in the list.
        Assert.False(await after.OpenForPageAsync("import"));
        Assert.True(await after.OpenForPageAsync("customers"));
        Assert.Equal(("end", 3), (after.Step!.Id, after.Position));
        await after.BackAsync();
        Assert.Equal("create", after.Step!.Id);
    }

    [Theory]
    [InlineData("create", "ask")]
    [InlineData("map", "import")]
    [InlineData("end", "create")]
    public async Task A_store_that_loses_the_path_gets_the_shortest_one(string reached, string back)
    {
        await _store.SaveAsync(new("tour", 1, GuideStatus.InProgress, reached, DateTimeOffset.UnixEpoch), Token);
        var guides = Create(Tour());
        await guides.StartAsync("tour", resume: true);
        await guides.BackAsync();
        Assert.Equal(back, guides.Step!.Id);
    }

    [Fact]
    public async Task A_guide_without_branches_stores_no_path()
    {
        _catalog.Add(new Guide("line") { Title = "Line", Steps = [Step("a"), Step("b")] });
        var guides = new GuideService(_catalog, _store);
        await guides.StartAsync("line");
        await guides.NextAsync();
        Assert.Null((await _store.LoadAsync(Token)).Single().Visited);
    }

    [Fact]
    public async Task A_missing_target_goes_back_along_the_path()
    {
        var guides = Create(Tour());
        await guides.StartAsync("tour");
        await guides.ChooseAsync("nowhere");
        await guides.NextAsync();
        await guides.BackAsync();
        await guides.ReportMissingTargetAsync("create");
        Assert.Equal("ask", guides.Step!.Id);
    }
}
