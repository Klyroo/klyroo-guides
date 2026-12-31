// KlyGuideBeacons catches the failures of the browser and says why, which this class cannot do.
#pragma warning disable BL0016

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Klyroo.Guides.Internal;

/// <summary>What the beacons hear from the page.</summary>
internal interface IGuideBeaconHost
{
    Task OnCloseAsync(string beaconId);
}

/// <summary>Drives the part of <c>klyroo-guides.js</c> that puts the dots on their targets and the open text beside its own.</summary>
internal sealed class GuideBeaconScript(IJSRuntime js, IGuideBeaconHost host) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private DotNetObjectReference<GuideBeaconScript>? _reference;
    private bool _disposed;

    /// <summary>Places the beacons that <paramref name="root"/> holds, and moves the focus into the open one or back to its dot.</summary>
    public async Task ShowAsync(ElementReference root, IReadOnlyList<GuideBeacon> beacons, GuideBeacon? open)
    {
        if (await ModuleAsync() is not { } module) return;
        _reference ??= DotNetObjectReference.Create(this);
        // Plain values only, so the call needs no reflection-based serialization of a custom type.
        await module.InvokeVoidAsync("showBeacons", root, _reference, beacons.Select(b => new Dictionary<string, object?>
        {
            ["id"] = b.Id,
            ["target"] = b.Target,
            ["placement"] = GuideScript.NameOf(b.Placement),
        }).ToArray(), open?.Id);
    }

    public async Task HideAsync()
    {
        if (_module is not null) await _module.InvokeVoidAsync("hideBeacons");
    }

    public async Task FocusTargetAsync(GuideBeacon beacon)
    {
        if (await ModuleAsync() is { } module) await module.InvokeVoidAsync("focusTarget", beacon.Target);
    }

    [JSInvokable("Close")]
    public Task Close(string beaconId) => host.OnCloseAsync(beaconId);

    private async Task<IJSObjectReference?> ModuleAsync()
    {
        var module = _module ??= await js.InvokeAsync<IJSObjectReference>("import", GuideScript.ModulePath);
        return _disposed ? null : module;
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is { } module)
        {
            _module = null;
            try
            {
                await module.InvokeVoidAsync("hideBeacons");
                await module.DisposeAsync();
            }
            catch (Exception e) when (e is JSException or JSDisconnectedException or OperationCanceledException or ObjectDisposedException)
            {
                // The page or the circuit is gone, and the beacons with it. An exception here would end the circuit of a page that stays.
            }
        }
        _reference?.Dispose();
        _reference = null;
    }
}
