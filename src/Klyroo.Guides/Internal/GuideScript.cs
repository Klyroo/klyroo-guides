// KlyGuideProvider catches the failures of the browser: it pauses the guide and says why, which this class cannot do.
#pragma warning disable BL0016

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Klyroo.Guides.Internal;

/// <summary>What the provider hears from the page while a step is shown. <c>stepId</c> is the step the page knew, which can be older than the current one.</summary>
internal interface IGuideScriptHost
{
    Task OnTargetMissingAsync(string stepId);
    Task OnTargetLostAsync(string stepId);
    Task OnTargetClickedAsync(string stepId);
    Task OnEscapeAsync(string stepId);
}

/// <summary>Drives <c>klyroo-guides.js</c>, which finds the target of a step and places the card beside it.</summary>
internal sealed class GuideScript(IJSRuntime js, IGuideScriptHost host) : IAsyncDisposable
{
    internal const string ModulePath = "./_content/Klyroo.Guides/klyroo-guides.js";

    private IJSObjectReference? _module;
    private DotNetObjectReference<GuideScript>? _reference;
    private bool _disposed;

    /// <summary>Shows a step. Throws <see cref="JSException"/> when the page cannot load the module.</summary>
    public async Task ShowAsync(ElementReference root, GuideStep step, TimeSpan timeout, bool dismissible)
    {
        if (await ModuleAsync() is not { } module) return;
        _reference ??= DotNetObjectReference.Create(this);
        // Plain values only, so the call needs no reflection-based serialization of a custom type.
        await module.InvokeVoidAsync("show", root, _reference, new Dictionary<string, object?>
        {
            ["id"] = step.Id,
            ["target"] = step.Target,
            ["placement"] = NameOf(step.Placement),
            ["usable"] = step.IsTargetUsable,
            ["advanceOnClick"] = step.Advance == GuideAdvance.TargetClick,
            ["dismissible"] = dismissible,
            ["timeout"] = timeout.TotalMilliseconds,
        });
    }

    internal static string NameOf(GuidePlacement placement) => placement switch
    {
        GuidePlacement.Top => "top",
        GuidePlacement.Start => "start",
        GuidePlacement.End => "end",
        _ => "bottom",
    };

    /// <summary>Hides the step that was left while the next one is prepared. <see cref="ShowAsync"/> follows.</summary>
    public async Task WaitAsync(ElementReference root)
    {
        if (await ModuleAsync() is { } module) await module.InvokeVoidAsync("wait", root);
    }

    private async Task<IJSObjectReference?> ModuleAsync()
    {
        var module = _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
        return _disposed ? null : module;
    }

    public async Task HideAsync()
    {
        if (_module is not null) await _module.InvokeVoidAsync("hide");
    }

    [JSInvokable("TargetMissing")]
    public Task TargetMissing(string stepId) => host.OnTargetMissingAsync(stepId);

    [JSInvokable("TargetLost")]
    public Task TargetLost(string stepId) => host.OnTargetLostAsync(stepId);

    [JSInvokable("TargetClicked")]
    public Task TargetClicked(string stepId) => host.OnTargetClickedAsync(stepId);

    [JSInvokable("Escape")]
    public Task Escape(string stepId) => host.OnEscapeAsync(stepId);

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is { } module)
        {
            _module = null;
            try
            {
                await module.InvokeVoidAsync("hide");
                await module.DisposeAsync();
            }
            catch (Exception e) when (e is JSException or JSDisconnectedException or OperationCanceledException or ObjectDisposedException)
            {
                // The page or the circuit is gone, and the guide with it. An exception here would end the circuit of a page that stays.
            }
        }
        _reference?.Dispose();
        _reference = null;
    }
}
