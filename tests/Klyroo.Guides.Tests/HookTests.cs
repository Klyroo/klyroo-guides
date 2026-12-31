using Xunit;

namespace Klyroo.Guides.Tests;

public sealed class HookTests
{
    private readonly GuideCatalog _catalog = new();
    private readonly List<string> _said = [];
    private readonly TaskCompletionSource _open = new();
    private readonly TaskCompletionSource _close = new();

    private GuideService Create(params GuideStep[] steps)
    {
        _catalog.Add(new Guide("tour") { Title = "Tour", Steps = steps });
        var guides = new GuideService(_catalog, new InMemoryGuideProgressStore());
        guides.Occurred += e => _said.Add(e.Exception is null ? $"{e.Kind} {e.Step?.Id}".Trim() : $"{e.Kind} {e.Step!.Id} {e.Exception.Message}");
        return guides;
    }

    private static GuideStep Step(string id) => new(id) { Title = id };

    // Says when it starts and when it ends, and ends with the given task, whatever its token says.
    private GuideStep Hooked(string id, Task? before = null, Task? after = null, bool stops = false) => Step(id) with
    {
        OnBeforeShowAsync = async (_, cancellationToken) =>
        {
            _said.Add($"open {id}");
            if (before is not null) await (stops ? before.WaitAsync(cancellationToken) : before);
            _said.Add($"opened {id}");
        },
        OnAfterLeaveAsync = async _ =>
        {
            _said.Add($"close {id}");
            if (after is not null) await after;
            _said.Add($"closed {id}");
        },
    };

    [Fact]
    public async Task A_step_shows_once_its_page_is_ready_and_the_one_before_is_put_back()
    {
        var guides = Create(Hooked("a", after: _close.Task), Hooked("b", _open.Task));
        await guides.StartAsync("tour");
        Assert.False(guides.IsPreparing);
        _said.Clear();
        var changes = new List<bool>();
        guides.Changed += () => changes.Add(guides.IsPreparing);

        var next = guides.NextAsync();
        // The step is the current one at once, and a UI knows that it cannot show it yet.
        Assert.Equal(("b", true), (guides.Step!.Id, guides.IsPreparing));
        Assert.Equal(["close a"], _said);
        _close.SetResult();
        Assert.Equal(["close a", "closed a", "open b"], _said);
        Assert.False(next.IsCompleted);
        _open.SetResult();
        await next;
        Assert.Equal(["close a", "closed a", "open b", "opened b", "StepShown b"], _said);
        Assert.Equal([true, false], changes);
        await guides.NextAsync();
        Assert.Equal(["Completed b", "close b", "closed b"], _said[5..]);
    }

    [Fact]
    public async Task Leaving_a_step_cancels_what_prepares_it_and_puts_it_back()
    {
        var guides = Create(Step("a"), Hooked("b", _open.Task, stops: true), Step("c"));
        await guides.StartAsync("tour");
        _said.Clear();
        var next = guides.NextAsync();
        await guides.DismissAsync();
        await next;
        // It was never shown, and no failure is said: the hook stopped because it was asked to.
        Assert.Equal(["open b", "Dismissed b", "close b", "closed b"], _said);
        Assert.False(guides.IsPreparing);
    }

    [Fact]
    public async Task A_hook_that_goes_on_after_it_was_canceled_ends_before_the_next_ones()
    {
        var guides = Create(Hooked("a", _open.Task), Hooked("b"));
        var start = guides.StartAsync("tour");
        var next = guides.NextAsync();
        Assert.Equal(["Started", "open a"], _said);
        _open.SetResult();
        await start;
        await next;
        Assert.Equal(["Started", "open a", "opened a", "close a", "closed a", "open b", "opened b", "StepShown b"], _said);
        // The user never saw a.
        Assert.False(guides.CanGoBack);
    }

    [Fact]
    public async Task A_step_left_before_its_turn_runs_no_hook()
    {
        var guides = Create(Hooked("a", after: _close.Task), Hooked("b"), Hooked("c"));
        await guides.StartAsync("tour");
        var first = guides.NextAsync();
        var second = guides.NextAsync();
        _close.SetResult();
        await first;
        await second;
        Assert.DoesNotContain(_said, s => s.EndsWith(" b", StringComparison.Ordinal));
        Assert.Equal("StepShown c", _said[^1]);
        await guides.BackAsync();
        Assert.Equal("a", guides.Step!.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_hook_that_throws_is_said_and_the_guide_goes_on(bool atOnce)
    {
        async Task Fail(string message)
        {
            if (!atOnce) await Task.Yield();
            throw new InvalidOperationException(message);
        }

        var guides = Create(
            Step("a") with { OnAfterLeaveAsync = _ => Fail("stuck") },
            Step("b") with { OnBeforeShowAsync = (_, _) => atOnce ? throw new InvalidOperationException("no drawer") : Fail("no drawer"), OnAfterLeaveAsync = _ => { _said.Add("close b"); return Task.CompletedTask; } });
        await guides.StartAsync("tour");
        // The call does not throw: it can be in the middle of a form of the app.
        await guides.NextAsync();
        Assert.Equal(("b", false), (guides.Step!.Id, guides.IsPreparing));
        await guides.NextAsync();
        Assert.Equal(["Started", "StepShown a", "Failed a stuck", "Failed b no drawer", "StepShown b", "Completed b", "close b"], _said);
    }

    [Fact]
    public async Task Every_way_out_of_a_step_puts_the_page_back()
    {
        foreach (var leave in (Func<GuideService, Task>[])[
            g => g.NextAsync(), g => g.DismissAsync(), g => { g.Pause(); return Task.CompletedTask; }, g => g.ResetAsync("tour"), g => g.ReportMissingTargetAsync("a"), g => g.StartAsync("other")])
        {
            var catalog = new GuideCatalog()
                .Add(new Guide("tour") { Title = "Tour", Steps = [Hooked("a"), Step("b")] })
                .Add(new Guide("other") { Title = "Other", Steps = [Step("x")] });
            var guides = new GuideService(catalog, new InMemoryGuideProgressStore());
            await guides.StartAsync("tour");
            _said.Clear();
            await leave(guides);
            Assert.Equal(["close a", "closed a"], _said);
        }
    }

    [Fact]
    public async Task A_hook_can_move_the_guide_or_start_another_one()
    {
        _catalog.Add(new Guide("second") { Title = "Second", Steps = [Hooked("x")] });
        var guides = Create(
            Step("a") with { OnBeforeShowAsync = async (c, _) => await c.Guides.NextAsync() },
            Step("b") with { OnAfterLeaveAsync = async c => await c.Guides.StartAsync("second") });
        await guides.StartAsync("tour").WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal("b", guides.Step!.Id);
        await guides.NextAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(("second", "x", false), (guides.Current!.Id, guides.Step!.Id, guides.IsPreparing));
        Assert.DoesNotContain("StepShown a", _said);
        Assert.Equal("StepShown x", _said[^1]);
    }

    [Fact]
    public async Task The_page_of_a_step_comes_before_its_hook()
    {
        var guides = Create(Hooked("a") with { Route = "settings" }, Step("b") with { Route = "gone" });
        guides.Navigator = async (route, _) =>
        {
            await Task.Yield();
            if (route == "gone") throw new InvalidOperationException("no page");
            _said.Add($"on {route}");
        };
        await guides.StartAsync("tour");
        Assert.Equal(["Started", "on settings", "open a", "opened a", "StepShown a"], _said);
        await guides.NextAsync();
        Assert.Equal(["Failed b no page", "StepShown b"], _said[^2..]);
    }

    [Fact]
    public async Task A_target_that_is_said_missing_while_the_step_is_prepared_is_ignored()
    {
        var guides = Create(Hooked("a", _open.Task), Step("b"));
        var start = guides.StartAsync("tour");
        await guides.ReportMissingTargetAsync("a");
        Assert.Equal("a", guides.Step!.Id);
        _open.SetResult();
        await start;
    }

    [Fact]
    public async Task A_hook_gets_the_services_of_the_user()
    {
        var services = new Services();
        GuideStepContext? seen = null;
        var guide = new Guide("tour") { Title = "Tour", Steps = [Step("a") with { OnBeforeShowAsync = (c, _) => { seen = c; return Task.CompletedTask; } }] };
        var guides = new GuideService(_catalog.Add(guide), new InMemoryGuideProgressStore(), null, services);
        await guides.StartAsync("tour");
        Assert.Same(services, seen!.Services);
        Assert.Same(guides, seen.Guides);
        Assert.Equal((guide, "a"), (seen.Guide, seen.Step.Id));
    }

    private sealed class Services : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
