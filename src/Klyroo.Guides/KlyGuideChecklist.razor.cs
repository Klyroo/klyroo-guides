using Klyroo.Guides.Internal;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Guides;

/// <summary>
/// A list of guides with what the user has done and a button to start, continue or see each one again: the "getting started" card of a home page
/// or a help menu. It shows nothing when no guide is available. A <see cref="KlyGuideProvider"/> has to be in the layout to show the guides it starts.
/// </summary>
/// <example>
/// <code>
/// &lt;KlyGuideChecklist Title="Set up your workspace" GuideIds="@(["first-invoice", "invite-team"])" /&gt;
/// </code>
/// </example>
public partial class KlyGuideChecklist
{
    private readonly string _titleId = NewId("guide-checklist");
    private SlotSet _slots = default!;

    /// <summary>The title of the list. "Getting started" in the language of the user when it is not set.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>The names of the guides to list, in this order. Every guide of the app when it is not set. A guide the user does not have is left out.</summary>
    [Parameter] public IReadOnlyList<string>? GuideIds { get; set; }

    /// <summary>Hides the list once every guide in it is completed.</summary>
    [Parameter] public bool HideWhenCompleted { get; set; }

    /// <summary>Per-instance class overrides of the slots of the list, see <see cref="GuideChecklistUi"/>. They are merged after the theme, and <c>Class</c> wins on the root slot.</summary>
    [Parameter] public GuideChecklistUi? Ui { get; set; }

    private GuideService Service => field ??= GuidesServices.Require(Services);

    private KlyrooGuidesOptions GuidesOptions => Options.Extension<KlyrooGuidesOptions>();

    private GuidesTexts Texts => GuidesOptions.ResolveTexts(CurrentLocale.Code);

    private IReadOnlyList<Guide> Shown
    {
        get
        {
            var available = Service.Guides;
            IReadOnlyList<Guide> guides = GuideIds is null ? available : [.. GuideIds.Select(id => available.FirstOrDefault(g => g.Id == id)).OfType<Guide>()];
            // Until the progress is read nobody knows whether the list is completed: showing it first would make it flash on every page.
            return HideWhenCompleted && (!Service.IsLoaded || guides.All(g => Service.StatusOf(g) == GuideStatus.Completed)) ? [] : guides;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized() => Service.Changed += OnGuidesChanged;

    /// <inheritdoc />
    protected override void OnParametersSet() =>
        _slots = ResolveSlots(GuidesOptions.Checklist, new Dictionary<string, string?>(), Ui, "root");

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The progress is in the browser by default, so it cannot be read before the page is interactive.
        if (firstRender) await Service.LoadAsync();
    }

    private void OnGuidesChanged() => _ = InvokeAsync(StateHasChanged);

    private string ActionOf(GuideStatus status) => status switch
    {
        GuideStatus.InProgress => Texts.Continue,
        GuideStatus.Completed => Texts.Replay,
        _ => Texts.Start,
    };

    private static string StatusName(GuideStatus status) => status switch
    {
        GuideStatus.InProgress => "in-progress",
        GuideStatus.Completed => "completed",
        GuideStatus.Dismissed => "dismissed",
        _ => "not-started",
    };

    /// <summary>Stops following the guides.</summary>
    public void Dispose() => Service.Changed -= OnGuidesChanged;
}
