using Klyroo.Guides.Internal;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Klyroo.Guides;

/// <summary>
/// Shows the guide that <see cref="GuideService"/> runs: the page goes dark except for the target of the step, and a card beside it holds the text
/// and the buttons. Place one provider in your layout, once, with an interactive render mode.
/// </summary>
/// <remarks>
/// <para>
/// The provider also starts the guides with <see cref="Guide.AutoStart"/>, goes to the <see cref="GuideStep.Route"/> of a step, pauses a guide when
/// the user leaves its page, and continues it when the user comes back or reloads.
/// </para>
/// <para>
/// The card is a dialog: each step moves the focus into it, Tab stays in the card (and in the target, when the step lets the user use it), Escape
/// closes the guide, and the focus goes back to where it was at the end. A step whose target is in an open modal dialog shows above that dialog. The
/// other steps hide while a modal dialog is open, because the browser makes everything outside such a dialog unavailable.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;KlyGuideProvider @rendermode="InteractiveServer" /&gt;
/// &lt;KlyButton data-guide="new-invoice"&gt;New invoice&lt;/KlyButton&gt;
/// </code>
/// </example>
public partial class KlyGuideProvider
{
    private readonly string _id = NewId("guide");
    private SlotSet _slots = default!;
    private ElementReference _root;
    private GuideScript? _script;
    private (Guide Guide, GuideStep Step)? _shown;

    // Whether the script was told to show the current step, or to wait for it.
    private bool _drawn;
    private bool _waiting;

    // The page the current step is on, and whether the next change of page belongs to the step: the click or the action that ended the previous step led there.
    private string _page = "";
    private bool _follow;
    private GuideStep? _wentTo;
    private bool _disposed;

    /// <summary>Content added to the card of a step, under its text: a picture, a video, a list. It receives the step, so a <c>switch</c> on its <see cref="GuideStep.Id"/> picks the content.</summary>
    [Parameter] public RenderFragment<GuideStep>? StepContent { get; set; }

    /// <summary>Shows the close button and lets Escape close the guide. Turn it off only for a guide the user has to finish.</summary>
    [Parameter] public bool Dismissible { get; set; } = true;

    /// <summary>Per-instance class overrides of the slots of the guide, see <see cref="GuideUi"/>. They are merged after the theme, and <c>Class</c> wins on the root slot.</summary>
    [Parameter] public GuideUi? Ui { get; set; }

    // Read from the provider, so that a missing AddKlyrooGuides() is an error that says so.
    private GuideService Guides => field ??= GuidesServices.Require(Services);

    private KlyrooGuidesOptions GuidesOptions => Options.Extension<KlyrooGuidesOptions>();

    private GuidesTexts Texts => GuidesOptions.ResolveTexts(CurrentLocale.Code);

    private RenderFragment CloseIcon => RenderIcon(Options.Icons.Close, "size-full");

    private string TitleId => $"{_id}-title";
    private string TextId => $"{_id}-text";

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Guides.AttachProvider();
        Guides.Navigator = GoToAsync;
        Guides.Changed += OnGuidesChanged;
        Navigation.LocationChanged += OnLocationChanged;
    }

    /// <inheritdoc />
    protected override void OnParametersSet() =>
        _slots = ResolveSlots(GuidesOptions.Guide, new Dictionary<string, string?>(), Ui, "root");

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await OpenForPageAsync();
        await ShowCurrentAsync();
    }

    private void OnGuidesChanged() => _ = InvokeAsync(() =>
    {
        // At once, and not after the render: a click on the target can change the page before the browser has said that the step is there.
        FollowStep();
        StateHasChanged();
    });

    private static bool HasNext(GuideStep step) => step.Advance == GuideAdvance.Button && step.Choices.Count == 0;

    private string CurrentPage => Navigation.ToBaseRelativePath(Navigation.Uri);

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = InvokeAsync(async () =>
    {
        _arrival?.TrySetResult();
        if (Guides.Step is { } step)
        {
            if (_follow || GuideRoute.IsSamePage(_page, CurrentPage))
            {
                _follow = false;
                _page = CurrentPage;
                return;
            }
            // A step the user ends with a click or an action can lead to another page before the page or the app says so: wait for it.
            if (step.Advance != GuideAdvance.Button) return;
            Guides.Pause();
        }
        await OpenForPageAsync();
    });

    private Task OpenForPageAsync() => ActAsync(() => Guides.OpenForPageAsync(CurrentPage));

    private TaskCompletionSource? _arrival;

    // Goes to the page of a step. The page of a hook has to be there: it waits for the change of page, and for the page to render once.
    private Task GoToAsync(string route, CancellationToken cancellationToken) => InvokeAsync(async () =>
    {
        if (_disposed || Guides.Step is not { } step || GuideRoute.IsSamePage(route, CurrentPage)) return;
        _wentTo = step;
        _follow = false;
        _page = route;
        // The page can load again and take this component with it: the step has to be stored first, so that the guide continues there.
        await Guides.WhenStoredAsync();
        if (_disposed || cancellationToken.IsCancellationRequested) return;
        var arrival = _arrival = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Navigation.NavigateTo(route.TrimStart('/'));
        // Without a hook, the script waits for the target and there is nothing else to wait for. A page that refuses to be left never changes.
        if (step.OnBeforeShowAsync is null) return;
        await Task.WhenAny(arrival.Task, Task.Delay(GuidesOptions.TargetTimeout, cancellationToken));
    });

    // What a change of page means depends on the step, see OnLocationChanged.
    private void FollowStep()
    {
        if (Guides.Current is not { } guide || Guides.Step is not { } step)
        {
            _wentTo = null;
            return;
        }
        if (_shown is { } shown && ReferenceEquals(shown.Guide, guide) && ReferenceEquals(shown.Step, step)) return;

        _page = CurrentPage;
        _follow = _shown is { } left && ReferenceEquals(left.Guide, guide) && left.Step.Advance != GuideAdvance.Button;
        if (ReferenceEquals(_wentTo, step) || (step.Route is { } route && !GuideRoute.IsSamePage(route, _page)))
        {
            _follow = false;
            _page = step.Route ?? _page;
        }
        _wentTo = null;
        _shown = (guide, step);
        _drawn = _waiting = false;
    }

    private async Task ShowCurrentAsync()
    {
        if (_disposed) return;
        if (Guides.Current is null || Guides.Step is not { } step)
        {
            if (_shown is null) return;
            _shown = null;
            await RunScriptAsync(s => s.HideAsync());
            return;
        }
        FollowStep();
        if (Guides.IsPreparing)
        {
            _drawn = false;
            if (_waiting) return;
            _waiting = true;
            await RunScriptAsync(s => s.WaitAsync(_root));
            return;
        }
        if (_drawn) return;
        _drawn = true;
        _waiting = false;
        await RunScriptAsync(s => s.ShowAsync(_root, step, GuidesOptions.TargetTimeout, Dismissible));
    }

    private async Task RunScriptAsync(Func<GuideScript, Task> run)
    {
        try
        {
            await run(_script ??= new GuideScript(JS, this));
        }
        catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException)
        {
            // The user left: there is no page to show the guide on.
        }
        catch (JSException e)
        {
            Log?.LogError(e, "The guide cannot be shown: the script of Klyroo.Guides failed. Check that the app maps its static assets and that its content security policy allows scripts of its own origin.");
            Guides.Pause();
        }
    }

    // The step changes at once and the store answers later. A store that fails must not take the page down with it: the guide goes on, and the log says it.
    private async Task ActAsync(Func<Task> act)
    {
        try
        {
            await act();
        }
        catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException)
        {
            // The user left while the progress was stored.
        }
        catch (Exception e)
        {
            Log?.LogError(e, "The progress of the guides could not be read or stored.");
        }
    }

    private ILogger? Log => (Services.GetService(typeof(ILoggerFactory)) as ILoggerFactory)?.CreateLogger("Klyroo.Guides");

    Task IGuideScriptHost.OnTargetMissingAsync(string stepId) => InvokeAsync(() => ActAsync(() => Guides.ReportMissingTargetAsync(stepId)));

    // The target was there and left: the user is somewhere else in the app.
    Task IGuideScriptHost.OnTargetLostAsync(string stepId) => InvokeAsync(() =>
    {
        if (Guides.Step?.Id == stepId) Guides.Pause();
    });

    Task IGuideScriptHost.OnTargetClickedAsync(string stepId) => InvokeAsync(() => ActAsync(() =>
        Guides.Step is { Advance: GuideAdvance.TargetClick } step && step.Id == stepId ? Guides.NextAsync() : Task.CompletedTask));

    Task IGuideScriptHost.OnEscapeAsync(string stepId) => InvokeAsync(() => ActAsync(() =>
        Dismissible && Guides.Step?.Id == stepId ? Guides.DismissAsync() : Task.CompletedTask));

    /// <summary>Hides the guide and stops following the service.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Guides.Changed -= OnGuidesChanged;
        if (Guides.Navigator == GoToAsync) Guides.Navigator = null;
        Navigation.LocationChanged -= OnLocationChanged;
        if (_script is not null) await _script.DisposeAsync();
    }
}
