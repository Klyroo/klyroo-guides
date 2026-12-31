namespace Klyroo.Guides;

/// <summary>
/// Runs the guides of the current user: starts them, moves from step to step, and keeps the progress in the <see cref="IGuideProgressStore"/>.
/// Inject it to start a guide from a button or a menu; <c>KlyGuideProvider</c> draws the current step.
/// </summary>
/// <remarks>
/// The service does not depend on Blazor, so another UI can draw the steps and a test can run a guide without a renderer. One guide runs at a
/// time. It is not thread safe: call it from the thread that owns the UI. A method that changes the step raises <see cref="Changed"/> at once and
/// returns a task that ends when the hooks of the steps have run and the progress is stored, or fails with the exception of the store. Called from
/// inside a hook, it does not wait for the hooks.
/// </remarks>
public sealed class GuideService
{
    private readonly GuideCatalog _catalog;
    private readonly IGuideProgressStore _store;
    private readonly TimeProvider _time;
    private readonly IServiceProvider? _services;
    private readonly Dictionary<string, GuideProgress> _progress = new(StringComparer.Ordinal);
    private Task? _loading;
    private Task _writes = Task.CompletedTask;
    private int _index = -1;

    // The steps the user saw before the current one, in order: where Back goes.
    private readonly List<int> _visited = [];

    // The current step from the moment the guide goes to it, and the hooks of the steps, which run one after the other.
    private Turn? _turn;
    private Task _hooks = Task.CompletedTask;
    private readonly AsyncLocal<bool> _inHook = new();

    // The direction of the last move and the step it left, for a step whose target turns out to be missing.
    private bool _backwards;
    private int _cameFrom = -1;

    // Whether the user has seen a step since the guide started: one that was left by a button and not because its target was missing.
    private bool _seen;
    private bool _resumed;
    private GuideProgress? _before;

    /// <summary>Creates the service of one user.</summary>
    /// <param name="catalog">The guides of the app.</param>
    /// <param name="store">Where the progress of this user is kept.</param>
    /// <param name="time">The clock that dates the progress; the clock of the system when <see langword="null"/>.</param>
    public GuideService(GuideCatalog catalog, IGuideProgressStore store, TimeProvider? time = null)
        : this(catalog, store, time, null)
    {
    }

    /// <summary>Creates the service of one user, and gives the services of this user to the hooks of the steps.</summary>
    /// <param name="catalog">The guides of the app.</param>
    /// <param name="store">Where the progress of this user is kept.</param>
    /// <param name="time">The clock that dates the progress; the clock of the system when <see langword="null"/>.</param>
    /// <param name="services">The services of this user, see <see cref="GuideStepContext.Services"/>.</param>
    public GuideService(GuideCatalog catalog, IGuideProgressStore store, TimeProvider? time, IServiceProvider? services)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(store);
        catalog.ValidateBeacons();
        _catalog = catalog;
        _store = store;
        _time = time ?? TimeProvider.System;
        _services = services;
    }

    /// <summary>Raised when the current step, the progress of a guide or a beacon changes.</summary>
    public event Action? Changed;

    /// <summary>Raised for each thing that happens in a guide, to send it to your analytics. To prepare the page for a step, see <see cref="GuideStep.OnBeforeShowAsync"/>.</summary>
    public event Action<GuideEvent>? Occurred;

    /// <summary>The guides of the app that are available to this user, in the order they were added.</summary>
    public IReadOnlyList<Guide> Guides => [.. _catalog.All.Where(g => g.IsAvailable)];

    /// <summary>The guide that runs, or <see langword="null"/>.</summary>
    public Guide? Current { get; private set; }

    /// <summary>The step to show, or <see langword="null"/> when no guide runs.</summary>
    public GuideStep? Step => _index < 0 ? null : Current?.Steps[_index];

    /// <summary>
    /// Whether the current step is not ready to be shown: the guide is on its way to the page of the step, or one of the hooks of the steps runs. A UI hides
    /// the step before it, and shows this one when <see cref="Changed"/> says that the value is <see langword="false"/> again.
    /// </summary>
    public bool IsPreparing { get; private set; }

    /// <summary>
    /// Goes to the page of a step. The UI that shows the guides sets it (<c>KlyGuideProvider</c> does): it receives the <see cref="GuideStep.Route"/> of each
    /// step that has one, once the progress is on its way to the store and before <see cref="GuideStep.OnBeforeShowAsync"/>, and returns when the page is
    /// there. It does nothing when the user is already on the page. Without it, a UI reads the route of <see cref="Step"/> itself.
    /// </summary>
    public Func<string, CancellationToken, Task>? Navigator { get; set; }

    /// <summary>The position of the current step on the path of the user, from 1. 0 when no guide runs.</summary>
    public int Position => Current is { } guide ? 1 + _visited.Count(i => !Skips(guide.Steps[i])) : 0;

    /// <summary>
    /// The number of steps on the path of the user: the ones already seen, the current one, and the ones that follow when the user chooses nothing. It can
    /// change after a choice (<see cref="GuideStep.Choices"/>). 0 when no guide runs.
    /// </summary>
    public int Count
    {
        get
        {
            if (Current is not { } guide) return 0;
            var count = Position;
            for (var i = Next(guide, _index); i >= 0; i = Next(guide, i)) count++;
            return count;
        }
    }

    /// <summary>Whether the user saw a step before the current one.</summary>
    public bool CanGoBack => Current is { } guide && _visited.Exists(i => !Skips(guide.Steps[i]));

    /// <summary>Whether nothing follows the current step, whatever the user chooses.</summary>
    public bool IsLastStep => Current is { } guide && Step is { } step
        && (step.Choices.Count == 0 ? Next(guide, _index) < 0 : step.Choices.All(c => Next(guide, _index, c) < 0));

    /// <summary>Whether the stored progress was read. Before that, every guide looks not started.</summary>
    public bool IsLoaded { get; private set; }

    /// <summary>Reads the stored progress, once. The methods that need it call it themselves; call it to show the status of the guides on a page of your own.</summary>
    /// <param name="cancellationToken">Stops waiting for the progress. The read itself goes on, since another caller can wait for it.</param>
    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        // A read that failed is tried again by the next call.
        if (_loading is null or { IsFaulted: true } or { IsCanceled: true }) _loading = ReadAsync();
        return _loading.WaitAsync(cancellationToken);
    }

    private async Task ReadAsync()
    {
        var stored = await _store.LoadAsync();
        foreach (var entry in stored)
        {
            // What the user did while the read was running is more recent.
            _progress.TryAdd(entry.GuideId, entry);
        }
        IsLoaded = true;
        Changed?.Invoke();
    }

    /// <summary>The stored progress of a guide, or <see langword="null"/> when the user has not seen it. It can be about an older version, see <see cref="StatusOf"/>.</summary>
    /// <param name="guideId">The name of the guide.</param>
    public GuideProgress? ProgressOf(string guideId) => _progress.GetValueOrDefault(guideId);

    /// <summary>How far the user is in a guide. Progress in an older <see cref="Guide.Version"/> counts as not started.</summary>
    /// <param name="guide">The guide.</param>
    public GuideStatus StatusOf(Guide guide)
    {
        ArgumentNullException.ThrowIfNull(guide);
        return ProgressOf(guide.Id) is { } progress && progress.Version >= guide.Version ? progress.Status : GuideStatus.NotStarted;
    }

    /// <summary>Starts a guide of the catalog. The guide that runs, if any, is paused.</summary>
    /// <param name="guideId">The name of the guide.</param>
    /// <param name="resume">Continues at the step the user had reached, when the guide is in progress. By default it starts at the first step.</param>
    /// <returns><see langword="false"/> when the guide is not available to this user or has no step to show.</returns>
    /// <exception cref="ArgumentException">No guide has this name.</exception>
    public Task<bool> StartAsync(string guideId, bool resume = false)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        if (!_catalog.TryGet(guideId, out var guide))
        {
            throw new ArgumentException($"No guide is named '{guideId}'. Add it in AddKlyrooGuides(g => g.Add(...)).", nameof(guideId));
        }
        return StartAsync(guide, resume);
    }

    /// <summary>Starts a guide, in the catalog or not. The guide that runs, if any, is paused.</summary>
    /// <param name="guide">The guide.</param>
    /// <param name="resume">Continues at the step the user had reached, when the guide is in progress. By default it starts at the first step.</param>
    /// <returns><see langword="false"/> when the guide is not available to this user or has no step to show.</returns>
    /// <exception cref="ArgumentException">The guide is not valid, see <see cref="GuideCatalog.Add"/>.</exception>
    public async Task<bool> StartAsync(Guide guide, bool resume = false)
    {
        ArgumentNullException.ThrowIfNull(guide);
        guide.Validate();
        await LoadAsync();
        if (!guide.IsAvailable) return false;

        var resuming = resume && StatusOf(guide) == GuideStatus.InProgress;
        var from = resuming ? ReachedIndex(guide) : 0;
        var path = resuming ? PathTo(guide, from) : [];
        var index = from;
        if (Skips(guide.Steps[from]))
        {
            index = Next(guide, from);
            // The end of the guide left with SkipWhen since the last visit: show the last step there is rather than nothing.
            if (index < 0) index = TakeLast(guide, path);
            else if (resuming) path.Add(from);
        }
        if (index < 0) return false;

        var left = Clear();
        _visited.AddRange(path);
        _before = ProgressOf(guide.Id);
        _seen = false;
        _resumed = resuming;
        Current = guide;
        Raise(GuideEventKind.Started, guide, null);
        await MoveToAsync(index, backwards: false, cameFrom: -1, left);
        return true;
    }

    /// <summary>
    /// Opens the guide that belongs to a page, when no guide runs: the one the user left in progress on it, or else the first guide with
    /// <see cref="Guide.AutoStart"/> that starts on it and that the user has not seen. <c>KlyGuideProvider</c> calls it on each page.
    /// </summary>
    /// <param name="route">The address of the page, relative to the base address of the app. The query and the fragment do not count.</param>
    /// <returns>Whether a guide opened.</returns>
    public async Task<bool> OpenForPageAsync(string route)
    {
        ArgumentNullException.ThrowIfNull(route);
        await LoadAsync();
        if (Current is not null) return false;
        foreach (var guide in Guides)
        {
            if (StatusOf(guide) != GuideStatus.InProgress) continue;
            var reached = ReachedIndex(guide);
            if (IsOn(route, RouteOf(guide, reached, PathTo(guide, reached)))) return await StartAsync(guide, resume: true);
        }
        foreach (var guide in Guides)
        {
            if (!guide.AutoStart || StatusOf(guide) != GuideStatus.NotStarted) continue;
            var first = Skips(guide.Steps[0]) ? Next(guide, 0) : 0;
            if (first >= 0 && IsOn(route, RouteOf(guide, first, guide.PathTo(first)))) return await StartAsync(guide);
        }
        return false;
    }

    /// <summary>
    /// Goes to the next step, or completes the guide on the last one. On a step with <see cref="GuideStep.Choices"/> it goes where the step leads without a
    /// choice. Does nothing when no guide runs.
    /// </summary>
    public Task NextAsync() => Current is { } guide ? GoOnAsync(guide, Next(guide, _index)) : Task.CompletedTask;

    /// <summary>Goes where a choice of the current step leads, or completes the guide when it leads to <see cref="Guide.End"/>.</summary>
    /// <param name="choiceId">The name of the choice.</param>
    /// <returns><see langword="false"/> when no guide runs or the current step has no such choice.</returns>
    public async Task<bool> ChooseAsync(string choiceId)
    {
        ArgumentNullException.ThrowIfNull(choiceId);
        if (Current is not { } guide || Step is not { } step || step.Choices.FirstOrDefault(c => c.Id == choiceId) is not { } choice) return false;
        Occurred?.Invoke(new GuideEvent(GuideEventKind.ChoiceMade, guide, step) { Choice = choice });
        // The handler of the event can have ended the guide or moved it.
        if (ReferenceEquals(Step, step)) await GoOnAsync(guide, Next(guide, _index, choice));
        return true;
    }

    /// <summary>Goes back to the step the user saw before this one. Does nothing when there is none.</summary>
    public Task BackAsync()
    {
        if (Current is not { } guide || !CanGoBack) return Task.CompletedTask;
        _seen = true;
        return MoveToAsync(TakeLast(guide, _visited), backwards: true, cameFrom: _index);
    }

    /// <summary>
    /// Says that the user did what a step asked, and goes to the next one. Call it where the thing happens, whether a guide runs or not: it does
    /// nothing unless this step is the current one.
    /// </summary>
    /// <param name="guideId">The name of the guide.</param>
    /// <param name="stepId">The name of the step.</param>
    /// <returns>Whether the guide moved.</returns>
    public async Task<bool> CompleteStepAsync(string guideId, string stepId)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        ArgumentNullException.ThrowIfNull(stepId);
        if (Current?.Id != guideId || Step?.Id != stepId) return false;
        await NextAsync();
        return true;
    }

    /// <summary>Closes the guide because the user does not want it: it does not start or resume by itself again. Does nothing when no guide runs.</summary>
    public Task DismissAsync() => Current is { } guide ? EndAsync(guide, GuideStatus.Dismissed) : Task.CompletedTask;

    /// <summary>
    /// Hides the guide and keeps it in progress: <see cref="OpenForPageAsync"/> or a start with <c>resume</c> continues it. It does not wait for the
    /// <see cref="GuideStep.OnAfterLeaveAsync"/> of the step. Does nothing when no guide runs.
    /// </summary>
    public void Pause()
    {
        if (Current is null) return;
        var left = Clear();
        Changed?.Invoke();
        _ = LeaveAsync(left);
    }

    /// <summary>Forgets the progress of a guide, so that it counts as not started. A guide that runs is closed first.</summary>
    /// <param name="guideId">The name of the guide.</param>
    public async Task ResetAsync(string guideId)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        var left = Current?.Id == guideId ? LeaveAsync(Clear()) : Task.CompletedTask;
        await LoadAsync();
        _progress.Remove(guideId);
        Changed?.Invoke();
        await WhenDone(left, WriteAsync(() => _store.RemoveAsync(guideId)));
    }

    /// <summary>
    /// Says that the target of the current step is not on the page. The guide goes on in the direction it was moving. When there is nothing left
    /// to show it ends: as completed when the user saw at least one step, and otherwise as if it had never started. A guide that was just resumed
    /// is paused instead, since the user can be on another page than the step.
    /// </summary>
    /// <param name="stepId">The name of the step whose target is missing. Another step than the current one is ignored.</param>
    public Task ReportMissingTargetAsync(string stepId)
    {
        ArgumentNullException.ThrowIfNull(stepId);
        if (Current is not { } guide || Step is not { } step || step.Id != stepId || IsPreparing) return Task.CompletedTask;
        Raise(GuideEventKind.TargetMissing, guide, step);
        // The handler of the event can have ended the guide or moved it.
        if (!ReferenceEquals(Step, step)) return Task.CompletedTask;
        if (_resumed)
        {
            Pause();
            return Task.CompletedTask;
        }

        if (_backwards)
        {
            var previous = TakeLast(guide, _visited);
            // Nothing before: back to the step the user pressed Back on.
            return previous >= 0 ? MoveToAsync(previous, backwards: true, _cameFrom) : MoveToAsync(_cameFrom, backwards: false, cameFrom: -1);
        }
        var next = Next(guide, _index);
        if (next >= 0) return MoveToAsync(next, backwards: false, cameFrom: -1);
        return _seen ? EndAsync(guide, GuideStatus.Completed) : AbandonAsync(guide);
    }

    /// <summary>
    /// The beacons to show on a page: available to this user, not dismissed, and whose guide, if they have one, still has something to teach. Empty while a
    /// guide runs, and until the stored progress was read (<see cref="LoadAsync"/>). A target that is not on the page is for the UI to leave out.
    /// </summary>
    /// <param name="route">The address of the page, relative to the base address of the app. The query and the fragment do not count.</param>
    public IReadOnlyList<GuideBeacon> BeaconsFor(string route)
    {
        ArgumentNullException.ThrowIfNull(route);
        return !IsLoaded || Current is not null ? [] : [.. _catalog.Beacons.Where(b => IsOn(route, b.Route) && Shows(b))];
    }

    private bool Shows(GuideBeacon beacon)
    {
        if (!beacon.IsAvailable || ProgressOf(beacon.Key) is { Status: GuideStatus.Dismissed } dismissed && dismissed.Version >= beacon.Version) return false;
        if (beacon.GuideId is null) return true;
        // A guide this user does not have leaves the text, if there is one.
        return GuideOf(beacon) is { } guide ? StatusOf(guide) is GuideStatus.NotStarted or GuideStatus.InProgress : !beacon.Text.IsEmpty;
    }

    /// <summary>The guide a beacon starts, or <see langword="null"/> when it has none or this user cannot have it.</summary>
    /// <param name="beacon">The beacon.</param>
    public Guide? GuideOf(GuideBeacon beacon)
    {
        ArgumentNullException.ThrowIfNull(beacon);
        return beacon.GuideId is { } id && _catalog.TryGet(id, out var guide) && guide.IsAvailable ? guide : null;
    }

    /// <summary>Takes a beacon away for good: it does not come back unless its <see cref="GuideBeacon.Version"/> is raised.</summary>
    /// <param name="beaconId">The name of the beacon.</param>
    /// <exception cref="ArgumentException">No beacon has this name.</exception>
    public async Task DismissBeaconAsync(string beaconId)
    {
        ArgumentNullException.ThrowIfNull(beaconId);
        var beacon = _catalog.Beacons.FirstOrDefault(b => b.Id == beaconId)
            ?? throw new ArgumentException($"No beacon is named '{beaconId}'. Add it in AddKlyrooGuides(g => g.AddBeacon(...)).", nameof(beaconId));
        var stored = StoreAsync(new GuideProgress(beacon.Key, beacon.Version, GuideStatus.Dismissed, null, _time.GetUtcNow()));
        Changed?.Invoke();
        await stored;
    }

    /// <summary>Forgets that the user dismissed a beacon, so that it shows again.</summary>
    /// <param name="beaconId">The name of the beacon.</param>
    public Task ResetBeaconAsync(string beaconId)
    {
        ArgumentNullException.ThrowIfNull(beaconId);
        return ResetAsync(GuideBeacon.KeyOf(beaconId));
    }

    private bool _served;

    /// <summary>A UI that shows the steps is there.</summary>
    internal void AttachProvider() => _served = true;

    /// <summary>A guide runs, and nothing has ever been there to show it.</summary>
    internal bool IsUnseen => Current is not null && !_served && Changed is null;

    /// <summary>Ends when everything the service had to store so far is stored, whether it worked or not.</summary>
    internal async Task WhenStoredAsync() =>
        await _writes.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

    private Task GoOnAsync(Guide guide, int next)
    {
        _seen = true;
        if (next < 0) return EndAsync(guide, GuideStatus.Completed);
        // A step the app ended before it was ready was never on the screen: Back does not return to it.
        if (!IsPreparing) _visited.Add(_index);
        return MoveToAsync(next, backwards: false, cameFrom: -1);
    }

    private Task MoveToAsync(int index, bool backwards, int cameFrom, Turn? left = null)
    {
        var guide = Current!;
        var first = _index < 0;
        left ??= _turn;
        _index = index;
        _backwards = backwards;
        _cameFrom = cameFrom;
        if (!first) _resumed = false;
        var step = guide.Steps[index];
        var stored = StoreAsync(new GuideProgress(guide.Id, guide.Version, GuideStatus.InProgress, step.Id, _time.GetUtcNow())
        {
            Visited = guide.IsBranching ? [.. _visited.Select(i => guide.Steps[i].Id)] : null,
        });

        var turn = _turn = new Turn(guide, step);
        IsPreparing = true;
        _ = LeaveAsync(left);
        var shown = ShowAsync(turn);
        // Nothing to wait for: the step is there already, and ShowAsync said so.
        if (IsPreparing && ReferenceEquals(_turn, turn)) Changed?.Invoke();
        return WhenDone(shown, stored);
    }

    private Task EndAsync(Guide guide, GuideStatus status)
    {
        var step = Step;
        var left = Clear();
        var stored = StoreAsync(new GuideProgress(guide.Id, guide.Version, status, status == GuideStatus.Completed ? null : step?.Id, _time.GetUtcNow()));
        Raise(status == GuideStatus.Completed ? GuideEventKind.Completed : GuideEventKind.Dismissed, guide, step);
        Changed?.Invoke();
        return WhenDone(LeaveAsync(left), stored);
    }

    // No step could be shown: the user saw nothing, so the progress goes back to what it was.
    private Task AbandonAsync(Guide guide)
    {
        var before = _before;
        var left = Clear();
        if (before is null) _progress.Remove(guide.Id);
        else _progress[guide.Id] = before;
        Changed?.Invoke();
        return WhenDone(LeaveAsync(left), WriteAsync(() => before is null ? _store.RemoveAsync(guide.Id) : _store.SaveAsync(before)));
    }

    /// <summary>The time a step is the current one, from the moment the guide goes to it.</summary>
    private sealed class Turn(Guide guide, GuideStep step)
    {
        public Guide Guide => guide;
        public GuideStep Step => step;

        /// <summary>Canceled when the guide leaves the step.</summary>
        public CancellationTokenSource Left { get; } = new();

        /// <summary>The first hook had its chance to run, so the second one has to.</summary>
        public bool Entered { get; set; }
    }

    // Shows the step once its page is ready, unless the guide left it in the meantime.
    private async Task ShowAsync(Turn turn)
    {
        await AfterHooksAsync(() => PrepareAsync(turn));
        if (turn.Left.IsCancellationRequested) return;
        IsPreparing = false;
        Raise(GuideEventKind.StepShown, turn.Guide, turn.Step);
        Changed?.Invoke();
    }

    private async Task PrepareAsync(Turn turn)
    {
        var (step, left) = (turn.Step, turn.Left.Token);
        if (left.IsCancellationRequested) return;
        if (step.Route is { } route && Navigator is { } goTo) await RunAsync(turn, () => goTo(route, left), left);
        if (left.IsCancellationRequested) return;
        turn.Entered = true;
        if (step.OnBeforeShowAsync is { } prepare) await RunAsync(turn, () => prepare(ContextOf(turn), left), left);
    }

    // Called once the state of the service says what comes next, since the hook of the app can read it, or move the guide.
    private Task LeaveAsync(Turn? turn)
    {
        if (turn is null) return Task.CompletedTask;
        turn.Left.Cancel();
        if (turn.Step.OnAfterLeaveAsync is not { } restore) return Task.CompletedTask;
        return AfterHooksAsync(() => turn.Entered ? RunAsync(turn, () => restore(ContextOf(turn)), CancellationToken.None) : Task.CompletedTask);
    }

    private GuideStepContext ContextOf(Turn turn) => new(this, turn.Guide, turn.Step, _services);

    // The code of the app. What it throws is said and goes no further: the call that moved the guide can be in the middle of saving a form.
    private async Task RunAsync(Turn turn, Func<Task> run, CancellationToken cancellation)
    {
        _inHook.Value = true;
        try
        {
            await run();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The hook stopped because the guide left the step.
        }
        catch (Exception e)
        {
            Occurred?.Invoke(new GuideEvent(GuideEventKind.Failed, turn.Guide, turn.Step) { Exception = e });
        }
    }

    // One at a time, in order: a drawer that still opens must not be closed first.
    private async Task AfterHooksAsync(Func<Task> work)
    {
        var previous = _hooks;
        var done = new TaskCompletionSource();
        _hooks = done.Task;
        await previous;
        try
        {
            await work();
        }
        finally
        {
            done.SetResult();
        }
    }

    // A hook that moves the guide would wait for itself: it gets the storage only.
    private async Task WhenDone(Task hooks, Task stored)
    {
        if (!_inHook.Value) await hooks;
        await stored;
    }

    // Returns the step that was left, for LeaveAsync.
    private Turn? Clear()
    {
        var left = _turn;
        _turn = null;
        IsPreparing = false;
        _visited.Clear();
        Current = null;
        _index = -1;
        _cameFrom = -1;
        _resumed = false;
        _before = null;
        return left;
    }

    private Task StoreAsync(GuideProgress progress)
    {
        _progress[progress.GuideId] = progress;
        return WriteAsync(() => _store.SaveAsync(progress));
    }

    // One write at a time, in order: two quick clicks must not leave the older step in the store.
    private Task WriteAsync(Func<Task> write)
    {
        return _writes = After(_writes);

        async Task After(Task previous)
        {
            // Its failure was already given to the caller that made it.
            await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await write();
        }
    }

    private void Raise(GuideEventKind kind, Guide guide, GuideStep? step) => Occurred?.Invoke(new GuideEvent(kind, guide, step));

    private static bool Skips(GuideStep step) => step.SkipWhen?.Invoke() ?? false;

    // The step after a step, or after a choice, without the ones left out for this user. -1 at the end.
    private static int Next(Guide guide, int index, GuideChoice? choice = null)
    {
        var next = guide.IndexAfter(index, choice);
        while (next >= 0 && Skips(guide.Steps[next])) next = guide.IndexAfter(next);
        return next;
    }

    // Takes the last step this user can see off a path. -1 when there is none.
    private static int TakeLast(Guide guide, List<int> path)
    {
        while (path.Count > 0)
        {
            var last = path[^1];
            path.RemoveAt(path.Count - 1);
            if (!Skips(guide.Steps[last])) return last;
        }
        return -1;
    }

    // The step the user had reached; the first one when the guide no longer has it.
    private int ReachedIndex(Guide guide) => Math.Max(0, guide.IndexOf(ProgressOf(guide.Id)?.StepId));

    // The steps before the one the user had reached. A store can have lost them, and a new version of the guide can have dropped some.
    private List<int> PathTo(Guide guide, int reached) =>
        ProgressOf(guide.Id)?.Visited is { } visited ? [.. visited.Select(guide.IndexOf).Where(i => i >= 0)] : guide.PathTo(reached);

    // A step without a route is on the page of the step before it.
    private static string? RouteOf(Guide guide, int index, List<int> path)
    {
        if (guide.Steps[index].Route is { } own) return own;
        for (var i = path.Count - 1; i >= 0; i--)
        {
            if (guide.Steps[path[i]].Route is { } route) return route;
        }
        return null;
    }

    private static bool IsOn(string page, string? route) => route is null || GuideRoute.IsSamePage(page, route);
}
