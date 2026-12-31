using Klyroo.Guides.Internal;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Klyroo.Guides;

/// <summary>
/// Shows the beacons of the app: a dot on each element of the page that a <see cref="GuideBeacon"/> names, which opens a short text or starts a guide.
/// Place it once in your layout, next to <see cref="KlyGuideProvider"/>, with the same render mode.
/// </summary>
/// <remarks>
/// The page stays usable: nothing is dimmed, and the focus moves only when the user opens a beacon. The text is a dialog that is not modal. Escape and a
/// click elsewhere close it, and the button dismisses the beacon for good. A dot follows its target and hides when the target is hidden, scrolled away or
/// covered. There is no dot while a guide runs.
/// </remarks>
/// <example>
/// <code>
/// &lt;KlyGuideProvider @rendermode="InteractiveServer" /&gt;
/// &lt;KlyGuideBeacons @rendermode="InteractiveServer" /&gt;
/// </code>
/// </example>
public partial class KlyGuideBeacons
{
    private readonly string _id = NewId("guide-beacon");
    private SlotSet _slots = default!;
    private ElementReference _root;
    private GuideBeaconScript? _script;
    private IReadOnlyList<GuideBeacon> _shown = [];
    private GuideBeacon? _open;

    // What the script was last told, so that a render that changes nothing does not call it.
    private (IReadOnlyList<GuideBeacon> Shown, GuideBeacon? Open) _told = ([], null);
    private bool _disposed;

    /// <summary>Per-instance class overrides of the slots of the beacons, see <see cref="GuideBeaconUi"/>. They are merged after the theme, and <c>Class</c> wins on the root slot.</summary>
    [Parameter] public GuideBeaconUi? Ui { get; set; }

    private GuideService Guides => field ??= GuidesServices.Require(Services);

    private KlyrooGuidesOptions GuidesOptions => Options.Extension<KlyrooGuidesOptions>();

    private GuidesTexts Texts => GuidesOptions.ResolveTexts(CurrentLocale.Code);

    private string TitleId => $"{_id}-title";
    private string TextId => $"{_id}-text";

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Guides.Changed += OnChanged;
        Navigation.LocationChanged += OnLocationChanged;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _slots = ResolveSlots(GuidesOptions.Beacon, new Dictionary<string, string?>(), Ui, "root");
        Refresh();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await ActAsync(() => Guides.LoadAsync());
        await TellAsync();
    }

    private void OnChanged() => _ = InvokeAsync(() =>
    {
        if (_disposed) return;
        Refresh();
        StateHasChanged();
    });

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => OnChanged();

    private void Refresh()
    {
        var shown = Guides.BeaconsFor(Navigation.ToBaseRelativePath(Navigation.Uri));
        if (!shown.SequenceEqual(_shown)) _shown = shown;
        if (_open is not null && !_shown.Contains(_open)) _open = null;
    }

    private async Task TellAsync()
    {
        if (_disposed || (ReferenceEquals(_told.Shown, _shown) && ReferenceEquals(_told.Open, _open))) return;
        _told = (_shown, _open);
        await RunScriptAsync(s => _shown.Count == 0 ? s.HideAsync() : s.ShowAsync(_root, _shown, _open));
    }

    private Task ToggleAsync(GuideBeacon beacon)
    {
        if (beacon.Text.IsEmpty && Guides.GuideOf(beacon) is { } guide) return StartAsync(beacon, guide);
        _open = beacon == _open ? null : beacon;
        return Task.CompletedTask;
    }

    private async Task DismissAsync(GuideBeacon beacon)
    {
        await LeaveAsync(beacon);
        await ActAsync(() => Guides.DismissBeaconAsync(beacon.Id));
    }

    private async Task StartAsync(GuideBeacon beacon, Guide guide)
    {
        await LeaveAsync(beacon);
        await ActAsync(() => Guides.StartAsync(guide, resume: true));
    }

    // The dot goes away with the focus on it: the element it was on is the closest place, and a guide gives the focus back there at its end.
    private async Task LeaveAsync(GuideBeacon beacon)
    {
        _open = null;
        await RunScriptAsync(s => s.FocusTargetAsync(beacon));
    }

    private async Task RunScriptAsync(Func<GuideBeaconScript, Task> run)
    {
        try
        {
            await run(_script ??= new GuideBeaconScript(JS, this));
        }
        catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException)
        {
            // The user left: there is no page to show the beacons on.
        }
        catch (JSException e)
        {
            Log?.LogError(e, "The beacons cannot be shown: the script of Klyroo.Guides failed. Check that the app maps its static assets and that its content security policy allows scripts of its own origin.");
        }
    }

    private async Task ActAsync(Func<Task> act)
    {
        try
        {
            await act();
        }
        catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException)
        {
            // The user left while the progress was read or stored.
        }
        catch (Exception e)
        {
            Log?.LogError(e, "The progress of the guides could not be read or stored.");
        }
    }

    private ILogger? Log => (Services.GetService(typeof(ILoggerFactory)) as ILoggerFactory)?.CreateLogger("Klyroo.Guides");

    Task IGuideBeaconHost.OnCloseAsync(string beaconId) => InvokeAsync(() =>
    {
        if (_open?.Id != beaconId) return;
        _open = null;
        StateHasChanged();
    });

    /// <summary>Hides the beacons and stops following the service.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Guides.Changed -= OnChanged;
        Navigation.LocationChanged -= OnLocationChanged;
        if (_script is not null) await _script.DisposeAsync();
    }
}
