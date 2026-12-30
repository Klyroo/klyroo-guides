// Each caller of ModuleAsync catches the failures of the browser: the store says once that nothing was kept.
#pragma warning disable BL0016

using Klyroo.Guides.Internal;
using Klyroo.UI.Theming;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Klyroo.Guides;

/// <summary>
/// Keeps progress in the local storage of the browser, under <see cref="KlyrooGuidesOptions.StorageKey"/>. It is the store <c>AddKlyrooGuides</c>
/// registers: it needs no server, and each browser of a user has its own progress.
/// </summary>
/// <remarks>
/// It needs an interactive page. When the browser refuses the storage (a private window, a policy) the guides work and are forgotten at the end of
/// the visit; the log says it once.
/// </remarks>
public sealed class BrowserGuideProgressStore : IGuideProgressStore
{
    private readonly IJSRuntime _js;
    private readonly string _key;
    private readonly ILogger<BrowserGuideProgressStore>? _logger;
    private IJSObjectReference? _module;
    private bool _warned;

    /// <summary>Creates the store. <c>AddKlyrooGuides</c> does it for each user.</summary>
    /// <param name="js">The script runtime of the page.</param>
    /// <param name="options">The options that hold the storage key.</param>
    /// <param name="logger">Where a refused storage is reported.</param>
    public BrowserGuideProgressStore(IJSRuntime js, KlyrooOptions options, ILogger<BrowserGuideProgressStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(js);
        ArgumentNullException.ThrowIfNull(options);
        _js = js;
        _key = options.Extension<KlyrooGuidesOptions>().StorageKey;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GuideProgress>> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await ModuleAsync(cancellationToken);
            return GuideProgress.Deserialize(await module.InvokeAsync<string?>("load", cancellationToken, _key));
        }
        catch (JSException e)
        {
            Warn(e);
            return [];
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(GuideProgress progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return WriteAsync("save", GuideProgress.Serialize([progress]), cancellationToken);
    }

    /// <inheritdoc />
    public Task RemoveAsync(string guideId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guideId);
        return WriteAsync("remove", guideId, cancellationToken);
    }

    private async Task WriteAsync(string function, string argument, CancellationToken cancellationToken)
    {
        try
        {
            var module = await ModuleAsync(cancellationToken);
            if (!await module.InvokeAsync<bool>(function, cancellationToken, _key, argument)) Warn(null);
        }
        catch (JSException e)
        {
            Warn(e);
        }
    }

    private async ValueTask<IJSObjectReference> ModuleAsync(CancellationToken cancellationToken) =>
        _module ??= await _js.InvokeAsync<IJSObjectReference>("import", cancellationToken, GuideScript.ModulePath);

    private void Warn(Exception? exception)
    {
        if (_warned) return;
        _warned = true;
        _logger?.LogWarning(exception, "The browser did not store the progress of the guides. They work, and start again with the next visit.");
    }
}
