namespace Klyroo.Guides.Maui;

/// <summary>Keeps the progress in the preferences of the app, on the device: the default store of a native app. The progress is lost when the user uninstalls the app or clears its data.</summary>
/// <param name="preferences">The preferences, usually <c>Preferences.Default</c>.</param>
/// <param name="key">The key of the progress in the preferences.</param>
public sealed class PreferencesGuideProgressStore(IPreferences preferences, string key = "klyroo-guides") : IGuideProgressStore
{
    private readonly Lock _gate = new();

    /// <inheritdoc />
    public Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate) return Task.FromResult(Read());
    }

    /// <inheritdoc />
    public Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        lock (_gate) Write([.. Read().Where(p => p.GuideId != progress.GuideId), progress]);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync(string guideId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        lock (_gate) Write([.. Read().Where(p => p.GuideId != guideId)]);
        return Task.CompletedTask;
    }

    private IReadOnlyList<GuideProgress> Read() => GuideProgress.Deserialize(preferences.Get<string?>(key, null));

    private void Write(List<GuideProgress> progress) => preferences.Set(key, GuideProgress.Serialize(progress));
}
