namespace Klyroo.Guides;

/// <summary>Where the card of a step goes, relative to its target. It moves to another side by itself when the preferred one has no room.</summary>
public enum GuidePlacement
{
    /// <summary>Below the target.</summary>
    Bottom,
    /// <summary>Above the target.</summary>
    Top,
    /// <summary>Before the target in the reading direction: on its left, or on its right in a right-to-left page.</summary>
    Start,
    /// <summary>After the target in the reading direction: on its right, or on its left in a right-to-left page.</summary>
    End,
}

/// <summary>What moves a guide from a step to the next one.</summary>
public enum GuideAdvance
{
    /// <summary>The Next button of the card.</summary>
    Button,
    /// <summary>A click on the target. The card has no Next button, and the target can be used while the step is shown.</summary>
    TargetClick,
    /// <summary>A call to <see cref="GuideService.CompleteStepAsync"/> from the app, once the user has done what the step asks (a saved form, a created record). The card has no Next button, and the target can be used while the step is shown.</summary>
    App,
}

/// <summary>One step of a <see cref="Guide"/>: a text, and usually the element of the page it is about.</summary>
public sealed record GuideStep
{
    /// <summary>Creates a step.</summary>
    /// <param name="id">The name of the step, unique in its guide. It is stored with the progress of the user, so keep it when you reword or move the step.</param>
    public GuideStep(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    /// <summary>The name of the step, unique in its guide.</summary>
    public string Id { get; }

    /// <summary>The title of the card. It also names the card for screen readers.</summary>
    public required GuideText Title { get; init; }

    /// <summary>The text of the card, under the title.</summary>
    public GuideText Text { get; init; }

    /// <summary>
    /// The element the step points at: the value of its <c>data-guide</c> attribute (<c>&lt;KlyButton data-guide="new-invoice"&gt;</c>).
    /// <see langword="null"/> shows the card in the middle of the page, for a welcome or a closing message.
    /// </summary>
    public string? Target { get; init; }

    /// <summary>The side of the target the card prefers.</summary>
    public GuidePlacement Placement { get; init; } = GuidePlacement.Bottom;

    /// <summary>
    /// The page the step is on, relative to the base address of the app (<c>"invoices"</c>, <c>""</c> for the home page). The guide goes to it
    /// before it shows the step. <see langword="null"/> stays on the current page.
    /// </summary>
    public string? Route { get; init; }

    /// <summary>What moves the guide to the next step.</summary>
    public GuideAdvance Advance { get; init; } = GuideAdvance.Button;

    /// <summary>Lets the user click and type in the target while the step is shown. A step that does not advance with the Next button always does.</summary>
    public bool Interactive { get; init; }

    /// <summary>Leaves the step out when it returns <see langword="true"/>: a feature the user has no access to, something already done. It is called each time the guide looks for a step to show, in both directions.</summary>
    public Func<bool>? SkipWhen { get; init; }

    /// <summary>
    /// The step that follows this one, when it is not the one below it in the list: the name of a step, or <see cref="Guide.End"/> to complete the guide
    /// here. A step that <see cref="SkipWhen"/> leaves out is passed over, and the guide goes where that step leads.
    /// </summary>
    public string? NextStepId { get; init; }

    /// <summary>
    /// Asks the user what comes next: the card shows these buttons in place of the Next button. Each one leads to a step of its own
    /// (<see cref="GuideChoice.NextStepId"/>), and Back returns here. Empty by default.
    /// </summary>
    public IReadOnlyList<GuideChoice> Choices { get; init; } = [];

    /// <summary>
    /// Prepares the page before the step shows: opens the drawer or the tab that holds its target, loads something. It runs once the guide is on the
    /// <see cref="Route"/> of the step, each time the step comes, in both directions. The guide shows nothing until the task ends.
    /// </summary>
    /// <remarks>
    /// The token is canceled when the guide leaves the step before the task ended: the user closed the guide, or went on. What comes next waits for the task
    /// to end, so give the token to what takes time. An exception does not stop the guide: it raises <see cref="GuideEventKind.Failed"/>, and the step
    /// shows, or is left out when its target is not there.
    /// </remarks>
    public Func<GuideStepContext, CancellationToken, Task>? OnBeforeShowAsync { get; init; }

    /// <summary>
    /// Puts the page back after the guide left the step, in any way: next, back, closed, paused, completed, or left out because its target was missing. The
    /// next step waits for the task to end. It runs for each step whose turn came, also when <see cref="OnBeforeShowAsync"/> failed or was canceled, so
    /// what one opened the other can close.
    /// </summary>
    /// <remarks>It is not canceled. An exception does not stop the guide: it raises <see cref="GuideEventKind.Failed"/>.</remarks>
    public Func<GuideStepContext, Task>? OnAfterLeaveAsync { get; init; }

    /// <summary>Whether the user can use the target while the step is shown.</summary>
    public bool IsTargetUsable => Target is not null && (Interactive || Advance != GuideAdvance.Button);
}
