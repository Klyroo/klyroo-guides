using System.Threading.Channels;
using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class GuideServiceTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly InMemoryGuideProgressStore _store = new();
    private readonly GuideCatalog _catalog = new();
    private readonly List<string> _events = [];

    private GuideService Create(IGuideProgressStore? store = null)
    {
        var service = new GuideService(_catalog, store ?? _store);
        service.Occurred += e => _events.Add(e.Step is null ? $"{e.Kind}" : $"{e.Kind} {e.Step.Id}");
        return service;
    }

    private static Guide Tour(string id = "tour", params GuideStep[] steps) => new(id)
    {
        Title = "Tour",
        Steps = steps.Length > 0 ? steps : [Step("a"), Step("b"), Step("c")],
    };

    private static GuideStep Step(string id, string? target = "target", string? route = null, Func<bool>? skip = null) =>
        new(id) { Title = id.ToUpperInvariant(), Target = target, Route = route, SkipWhen = skip };

    private async Task<GuideProgress?> Stored(string id = "tour") => (await _store.LoadAsync()).SingleOrDefault(p => p.GuideId == id);

    [Fact]
    public async Task A_guide_goes_from_the_first_step_to_the_end_and_is_stored_as_completed()
    {
        _catalog.Add(Tour());
        var guides = Create();

        Assert.True(await guides.StartAsync("tour"));
        Assert.Equal(("a", 1, 3, false, false), (guides.Step!.Id, guides.Position, guides.Count, guides.CanGoBack, guides.IsLastStep));
        await guides.NextAsync();
        Assert.Equal("b", (await Stored())!.StepId);
        Assert.Equal(GuideStatus.InProgress, (await Stored())!.Status);
        await guides.NextAsync();
        Assert.True(guides.IsLastStep);
        await guides.NextAsync();

        Assert.Null(guides.Current);
        Assert.Null(guides.Step);
        Assert.Equal(0, guides.Position);
        Assert.Equal(GuideStatus.Completed, (await Stored())!.Status);
        Assert.Equal(["Started", "StepShown a", "StepShown b", "StepShown c", "Completed c"], _events);
    }

    [Fact]
    public async Task Back_returns_to_the_step_before_and_does_nothing_on_the_first_one()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.NextAsync();
        await guides.BackAsync();
        Assert.Equal("a", guides.Step!.Id);
        await guides.BackAsync();
        Assert.Equal("a", guides.Step!.Id);
    }

    [Fact]
    public async Task A_skipped_step_is_left_out_of_the_path_and_of_the_count()
    {
        var skip = true;
        _catalog.Add(Tour("tour", Step("a"), Step("b", skip: () => skip), Step("c")));
        var guides = Create();
        await guides.StartAsync("tour");
        Assert.Equal(2, guides.Count);
        await guides.NextAsync();
        Assert.Equal(("c", 2), (guides.Step!.Id, guides.Position));
        // The user never saw it: Back goes to the step they came from, and the way forward has it now.
        skip = false;
        Assert.Equal((2, 2), (guides.Position, guides.Count));
        await guides.BackAsync();
        Assert.Equal(("a", 3), (guides.Step!.Id, guides.Count));
        await guides.NextAsync();
        Assert.Equal("b", guides.Step!.Id);
        // A step that is left out since the user saw it is passed over.
        await guides.NextAsync();
        skip = true;
        await guides.BackAsync();
        Assert.Equal("a", guides.Step!.Id);
    }

    [Fact]
    public async Task A_guide_without_a_step_to_show_or_not_available_does_not_start()
    {
        _catalog.Add(Tour("empty", Step("a", skip: () => true))).Add(Tour("admin") with { AvailableWhen = () => false });
        var guides = Create();
        Assert.False(await guides.StartAsync("empty"));
        Assert.False(await guides.StartAsync("admin"));
        Assert.Equal("empty", Assert.Single(guides.Guides).Id);
        Assert.Empty(await _store.LoadAsync(Token));
    }

    [Fact]
    public async Task An_unknown_guide_is_an_error_that_says_where_to_add_it()
    {
        var error = await Assert.ThrowsAsync<ArgumentException>(() => Create().StartAsync("nope"));
        Assert.Contains("AddKlyrooGuides", error.Message);
    }

    [Fact]
    public async Task Dismiss_keeps_the_step_and_stops_automatic_starts()
    {
        _catalog.Add(Tour() with { AutoStart = true });
        var guides = Create();
        Assert.True(await guides.OpenForPageAsync(""));
        await guides.NextAsync();
        await guides.DismissAsync();
        Assert.Equal((GuideStatus.Dismissed, "b"), ((await Stored())!.Status, (await Stored())!.StepId));
        Assert.False(await guides.OpenForPageAsync(""));
        Assert.False(await Create().OpenForPageAsync(""));
    }

    [Fact]
    public async Task A_new_version_counts_as_not_started()
    {
        await _store.SaveAsync(new("tour", 1, GuideStatus.Completed, null, DateTimeOffset.UnixEpoch), Token);
        var guide = Tour() with { AutoStart = true };
        _catalog.Add(guide);
        var guides = Create();
        Assert.False(await guides.OpenForPageAsync(""));
        Assert.Equal(GuideStatus.Completed, guides.StatusOf(guide));
        Assert.Equal(GuideStatus.NotStarted, guides.StatusOf(guide with { Version = 2 }));
    }

    [Theory]
    [InlineData("invoices", true)]
    [InlineData("Invoices/?page=2#top", true)]
    [InlineData("invoices/42", false)]
    [InlineData("", false)]
    public async Task An_automatic_guide_starts_on_the_page_of_its_first_step(string page, bool starts)
    {
        _catalog.Add(Tour("tour", Step("a", route: "/invoices"), Step("b")) with { AutoStart = true });
        Assert.Equal(starts, await Create().OpenForPageAsync(page));
    }

    [Fact]
    public async Task A_guide_in_progress_continues_on_the_page_of_its_step_and_only_there()
    {
        _catalog.Add(Tour("tour", Step("a", route: "one"), Step("b", route: "two"), Step("c")));
        var before = Create();
        await before.StartAsync("tour");
        await before.NextAsync();
        await before.NextAsync();

        // Another visit. The last step has no route: it is on the page of the step before it.
        var after = Create();
        Assert.False(await after.OpenForPageAsync("one"));
        Assert.True(await after.OpenForPageAsync("two"));
        Assert.Equal("c", after.Step!.Id);
    }

    [Fact]
    public async Task Start_begins_again_and_resume_continues()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.NextAsync();
        guides.Pause();
        Assert.Null(guides.Current);
        await guides.StartAsync("tour", resume: true);
        Assert.Equal("b", guides.Step!.Id);
        await guides.StartAsync("tour");
        Assert.Equal("a", guides.Step!.Id);
    }

    [Fact]
    public async Task A_step_that_was_removed_since_the_last_visit_resumes_at_the_first_one()
    {
        await _store.SaveAsync(new("tour", 1, GuideStatus.InProgress, "gone", DateTimeOffset.UnixEpoch), Token);
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour", resume: true);
        Assert.Equal("a", guides.Step!.Id);
    }

    [Fact]
    public async Task Starting_a_guide_pauses_the_one_that_runs()
    {
        _catalog.Add(Tour("one")).Add(Tour("two"));
        var guides = Create();
        await guides.StartAsync("one");
        await guides.NextAsync();
        // A handler that reads the service while the second guide starts sees no step of the first one.
        guides.Occurred += e => { if (e.Kind == GuideEventKind.Started) Assert.Null(guides.Step); };
        await guides.StartAsync("two");
        Assert.Equal(("two", "a"), (guides.Current!.Id, guides.Step!.Id));
        Assert.Equal(GuideStatus.InProgress, (await Stored("one"))!.Status);
    }

    [Fact]
    public async Task CompleteStep_moves_only_the_step_it_names()
    {
        _catalog.Add(Tour("tour", Step("a") with { Advance = GuideAdvance.App }, Step("b")));
        var guides = Create();
        Assert.False(await guides.CompleteStepAsync("tour", "a"));
        await guides.StartAsync("tour");
        Assert.False(await guides.CompleteStepAsync("tour", "b"));
        Assert.False(await guides.CompleteStepAsync("other", "a"));
        Assert.True(await guides.CompleteStepAsync("tour", "a"));
        Assert.Equal("b", guides.Step!.Id);
    }

    [Fact]
    public async Task A_missing_target_goes_on_in_the_direction_of_the_user()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.NextAsync();
        await guides.ReportMissingTargetAsync("a");
        Assert.Equal("b", guides.Step!.Id);
        await guides.ReportMissingTargetAsync("b");
        Assert.Equal("c", guides.Step!.Id);
        // The user never saw b.
        await guides.BackAsync();
        Assert.Equal("a", guides.Step!.Id);
        // Nothing before: the user gets back the step they left.
        await guides.ReportMissingTargetAsync("a");
        Assert.Equal("c", guides.Step!.Id);
    }

    [Fact]
    public async Task A_guide_whose_last_targets_are_missing_is_completed()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.NextAsync();
        await guides.ReportMissingTargetAsync("b");
        await guides.ReportMissingTargetAsync("c");
        Assert.Null(guides.Current);
        Assert.Equal(GuideStatus.Completed, (await Stored())!.Status);
    }

    [Fact]
    public async Task A_guide_that_showed_nothing_leaves_the_progress_as_it_was()
    {
        _catalog.Add(Tour("tour", Step("a"), Step("b"))).Add(Tour("done", Step("a")));
        await _store.SaveAsync(new("done", 1, GuideStatus.Completed, null, DateTimeOffset.UnixEpoch), Token);
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.ReportMissingTargetAsync("a");
        await guides.ReportMissingTargetAsync("b");
        Assert.Null(guides.Current);
        Assert.Null(await Stored());
        Assert.DoesNotContain(_events, e => e.StartsWith("Completed", StringComparison.Ordinal));

        await guides.StartAsync("done");
        await guides.ReportMissingTargetAsync("a");
        Assert.Equal((GuideStatus.Completed, DateTimeOffset.UnixEpoch), ((await Stored("done"))!.Status, (await Stored("done"))!.UpdatedAt));
    }

    [Fact]
    public async Task A_resumed_step_whose_target_is_missing_waits_for_its_page()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.NextAsync();
        guides.Pause();
        await guides.OpenForPageAsync("elsewhere");
        await guides.ReportMissingTargetAsync("b");
        Assert.Null(guides.Current);
        Assert.Equal((GuideStatus.InProgress, "b"), ((await Stored())!.Status, (await Stored())!.StepId));
    }

    [Fact]
    public async Task Reset_forgets_the_guide()
    {
        _catalog.Add(Tour());
        var guides = Create();
        await guides.StartAsync("tour");
        await guides.ResetAsync("tour");
        Assert.Null(guides.Current);
        Assert.Null(guides.ProgressOf("tour"));
        Assert.Null(await Stored());
    }

    private sealed class SlowStore : IGuideProgressStore
    {
        /// <summary>The writes in the order they start. Reading one waits for it: nothing says how soon the next write follows the end of the one before.</summary>
        public Channel<TaskCompletionSource> Writes { get; } = Channel.CreateUnbounded<TaskCompletionSource>();
        public List<string?> Kept { get; } = [];
        public bool FailLoad { get; set; }

        public Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default) =>
            FailLoad ? Task.FromException<IReadOnlyList<GuideProgress>>(new IOException("down")) : Task.FromResult<IReadOnlyList<GuideProgress>>([]);

        public async Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
        {
            var write = new TaskCompletionSource();
            Writes.Writer.TryWrite(write);
            await write.Task;
            Kept.Add(progress.StepId);
        }

        public Task RemoveAsync(string guideId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task Writes_are_made_one_after_the_other_and_a_failure_reaches_only_its_caller()
    {
        _catalog.Add(Tour());
        var store = new SlowStore();
        var guides = Create(store);
        var start = guides.StartAsync("tour");
        var next = guides.NextAsync();
        // The step is there at once, whatever the store does.
        Assert.Equal("b", guides.Step!.Id);
        var first = await store.Writes.Reader.ReadAsync(Token);
        Assert.False(store.Writes.Reader.TryRead(out _));
        first.SetException(new IOException("down"));
        await Assert.ThrowsAsync<IOException>(() => start);
        var second = await store.Writes.Reader.ReadAsync(Token);
        second.SetResult();
        await next;
        Assert.Equal(["b"], store.Kept);
    }

    [Fact]
    public async Task A_read_that_failed_is_tried_again()
    {
        _catalog.Add(Tour());
        var store = new SlowStore { FailLoad = true };
        var guides = Create(store);
        await Assert.ThrowsAsync<IOException>(() => guides.LoadAsync(Token));
        Assert.False(guides.IsLoaded);
        store.FailLoad = false;
        await guides.LoadAsync(Token);
        Assert.True(guides.IsLoaded);
    }
}
