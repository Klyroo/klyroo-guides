namespace Klyroo.Guides;

/// <summary>
/// Keeps the progress of the current user. Implement it over your database to make guides follow a user from one device to another; the
/// Blazor package registers one that uses the local storage of the browser.
/// </summary>
public interface IGuideProgressStore
{
    /// <summary>Reads the progress of the current user, one entry per guide the user has seen.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the progress of a guide, or replaces the entry this guide already has.</summary>
    /// <param name="progress">The progress to keep.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default);

    /// <summary>Forgets the progress of a guide. Does nothing when there is none.</summary>
    /// <param name="guideId">The name of the guide.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task RemoveAsync(string guideId, CancellationToken cancellationToken = default);
}

/// <summary>Keeps progress in memory: for tests, and for an app where guides start again with each session.</summary>
public sealed class InMemoryGuideProgressStore : IGuideProgressStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, GuideProgress> _progress = new(StringComparer.Ordinal);

    /// <summary>Creates a store with no progress, or with the given one.</summary>
    /// <param name="progress">The progress the store starts with.</param>
    public InMemoryGuideProgressStore(params IEnumerable<GuideProgress> progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        foreach (var entry in progress) _progress[entry.GuideId] = entry;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<GuideProgress>>([.. _progress.Values]);
    }

    /// <inheritdoc />
    public Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        lock (_gate) _progress[progress.GuideId] = progress;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync(string guideId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        lock (_gate) _progress.Remove(guideId);
        return Task.CompletedTask;
    }
}
