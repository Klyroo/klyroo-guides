namespace Klyroo.Guides;

/// <summary>
/// Runs the guides of the current user: starts them, moves from step to step, and keeps the progress in the <see cref="IGuideProgressStore"/>.
/// Inject it to start a guide from a button or a menu; <c>KlyGuideProvider</c> draws the current step.
/// </summary>
/// <remarks>
/// The service does not depend on Blazor, so another UI can draw the steps and a test can run a guide without a renderer. One guide runs at a
/// time. It is not thread safe: call it from the thread that owns the UI. A method that changes the step raises <see cref="Changed"/> at once and
/// returns a task that ends when the progress is stored, or fails with the exception of the store.
/// </remarks>
public sealed class GuideService
{
    private readonly GuideCatalog _catalog;
    private readonly IGuideProgressStore _store;
    private readonly TimeProvider _time;
    private readonly Dictionary<string, GuideProgress> _progress = new(StringComparer.Ordinal);
    private Task? _loading;
    private Task _writes = Task.CompletedTask;
    private int _index = -1;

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
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(store);
        _catalog = catalog;
        _store = store;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Raised when the current step or the progress of a guide changes.</summary>
    public event Action? Changed;

    /// <summary>Raised for each thing that happens in a guide: send it to your analytics, or prepare the page when a step comes (open the menu that holds its target).</summary>
    public event Action<GuideEvent>? Occurred;

    /// <summary>The guides of the app that are available to this user, in the order they were added.</summary>
    public IReadOnlyList<Guide> Guides => [.. _catalog.All.Where(g => g.IsAvailable)];

    /// <summary>The guide that runs, or <see langword="null"/>.</summary>
    public Guide? Current { get; private set; }

    /// <summary>The step to show, or <see langword="null"/> when no guide runs.</summary>
    public GuideStep? Step => _index < 0 ? null : Current?.Steps[_index];

    /// <summary>The position of the current step, from 1, among the steps this user sees. 0 when no guide runs.</summary>
    public int Position => Current is null ? 0 : 1 + Current.Steps.Take(_index).Count(s => !Skips(s));

    /// <summary>The number of steps this user sees in the current guide. 0 when no guide runs.</summary>
    public int Count => Current is null ? 0 : Current.Steps.Where((s, i) => i == _index || !Skips(s)).Count();

    /// <summary>Whether there is a step before the current one.</summary>
    public bool CanGoBack => Current is { } guide && Find(guide, _index - 1, backwards: true) >= 0;

    /// <summary>Whether the current step is the last one this user sees.</summary>
    public bool IsLastStep => Current is { } guide && Find(guide, _index + 1, backwards: false) < 0;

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
        var index = Find(guide, from, backwards: false);
        // The end of the guide left with SkipWhen since the last visit: show the last step there is rather than nothing.
        if (index < 0) index = Find(guide, from, backwards: true);
        if (index < 0) return false;

        Clear();
        _before = ProgressOf(guide.Id);
        _seen = false;
        _resumed = resuming;
        Current = guide;
        Raise(GuideEventKind.Started, guide, null);
        await MoveToAsync(index, backwards: false, cameFrom: -1);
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
            if (StatusOf(guide) == GuideStatus.InProgress && IsOn(route, RouteOf(guide, ReachedIndex(guide))))
            {
                return await StartAsync(guide, resume: true);
            }
        }
        foreach (var guide in Guides)
        {
            if (!guide.AutoStart || StatusOf(guide) != GuideStatus.NotStarted) continue;
            var first = Find(guide, 0, backwards: false);
            if (first >= 0 && IsOn(route, RouteOf(guide, first))) return await StartAsync(guide);
        }
        return false;
    }

    /// <summary>Goes to the next step, or completes the guide on the last one. Does nothing when no guide runs.</summary>
    public Task NextAsync()
    {
        if (Current is not { } guide) return Task.CompletedTask;
        _seen = true;
        var next = Find(guide, _index + 1, backwards: false);
        return next < 0 ? EndAsync(guide, GuideStatus.Completed) : MoveToAsync(next, backwards: false, cameFrom: _index);
    }

    /// <summary>Goes back to the previous step. Does nothing on the first one.</summary>
    public Task BackAsync()
    {
        if (Current is not { } guide) return Task.CompletedTask;
        var previous = Find(guide, _index - 1, backwards: true);
        if (previous < 0) return Task.CompletedTask;
        _seen = true;
        return MoveToAsync(previous, backwards: true, cameFrom: _index);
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

    /// <summary>Hides the guide and keeps it in progress: <see cref="OpenForPageAsync"/> or a start with <c>resume</c> continues it. Does nothing when no guide runs.</summary>
    public void Pause()
    {
        if (Current is null) return;
        Clear();
        Changed?.Invoke();
    }

    /// <summary>Forgets the progress of a guide, so that it counts as not started. A guide that runs is closed first.</summary>
    /// <param name="guideId">The name of the guide.</param>
    public async Task ResetAsync(string guideId)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        if (Current?.Id == guideId) Clear();
        await LoadAsync();
        _progress.Remove(guideId);
        Changed?.Invoke();
        await WriteAsync(() => _store.RemoveAsync(guideId));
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
        if (Current is not { } guide || Step is not { } step || step.Id != stepId) return Task.CompletedTask;
        Raise(GuideEventKind.TargetMissing, guide, step);
        // The handler of the event can have ended the guide or moved it.
        if (!ReferenceEquals(Step, step)) return Task.CompletedTask;
        if (_resumed)
        {
            Pause();
            return Task.CompletedTask;
        }

        var next = Find(guide, _backwards ? _index - 1 : _index + 1, _backwards);
        if (next >= 0) return MoveToAsync(next, _backwards, _cameFrom);
        // Nothing before: back to the step the user pressed Back on.
        if (_backwards && _cameFrom >= 0) return MoveToAsync(_cameFrom, backwards: false, cameFrom: -1);
        return _seen ? EndAsync(guide, GuideStatus.Completed) : AbandonAsync(guide);
    }

    private bool _served;

    /// <summary>A UI that shows the steps is there.</summary>
    internal void AttachProvider() => _served = true;

    /// <summary>A guide runs, and nothing has ever been there to show it.</summary>
    internal bool IsUnseen => Current is not null && !_served && Changed is null;

    /// <summary>Ends when everything the service had to store so far is stored, whether it worked or not.</summary>
    internal async Task WhenStoredAsync() =>
        await _writes.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

    private Task MoveToAsync(int index, bool backwards, int cameFrom)
    {
        var guide = Current!;
        var first = _index < 0;
        _index = index;
        _backwards = backwards;
        _cameFrom = cameFrom;
        if (!first) _resumed = false;
        var step = guide.Steps[index];
        var stored = StoreAsync(new GuideProgress(guide.Id, guide.Version, GuideStatus.InProgress, step.Id, _time.GetUtcNow()));
        Raise(GuideEventKind.StepShown, guide, step);
        Changed?.Invoke();
        return stored;
    }

    private Task EndAsync(Guide guide, GuideStatus status)
    {
        var step = Step;
        Clear();
        var stored = StoreAsync(new GuideProgress(guide.Id, guide.Version, status, status == GuideStatus.Completed ? null : step?.Id, _time.GetUtcNow()));
        Raise(status == GuideStatus.Completed ? GuideEventKind.Completed : GuideEventKind.Dismissed, guide, step);
        Changed?.Invoke();
        return stored;
    }

    // No step could be shown: the user saw nothing, so the progress goes back to what it was.
    private Task AbandonAsync(Guide guide)
    {
        var before = _before;
        Clear();
        if (before is null) _progress.Remove(guide.Id);
        else _progress[guide.Id] = before;
        Changed?.Invoke();
        return WriteAsync(() => before is null ? _store.RemoveAsync(guide.Id) : _store.SaveAsync(before));
    }

    private void Clear()
    {
        Current = null;
        _index = -1;
        _cameFrom = -1;
        _resumed = false;
        _before = null;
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

    private static int Find(Guide guide, int from, bool backwards)
    {
        for (var i = from; i >= 0 && i < guide.Steps.Count; i += backwards ? -1 : 1)
        {
            if (!Skips(guide.Steps[i])) return i;
        }
        return -1;
    }

    // The step the user had reached; the first one when the guide no longer has it.
    private int ReachedIndex(Guide guide) => Math.Max(0, guide.IndexOf(ProgressOf(guide.Id)?.StepId));

    // A step without a route is on the page of the step before it.
    private static string? RouteOf(Guide guide, int index)
    {
        for (var i = index; i >= 0; i--)
        {
            if (guide.Steps[i].Route is { } route) return route;
        }
        return null;
    }

    private static bool IsOn(string page, string? route) => route is null || GuideRoute.IsSamePage(page, route);
}
