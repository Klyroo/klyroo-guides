namespace Klyroo.Guides;

/// <summary>
/// The built-in texts of <see cref="KlyGuideProvider"/>, <see cref="KlyGuideChecklist"/> and <see cref="KlyGuideBeacons"/>: buttons, counters and accessible names. There is one
/// set per locale of Klyroo.UI (<see cref="GuidesLocales"/>), and a component shows the set of its current locale. Change a set with
/// <see cref="KlyrooGuidesOptions.Texts"/>.
/// </summary>
/// <remarks>The titles and texts of your guides are yours: they are never translated. Give them a function to translate them, see <see cref="GuideText"/>.</remarks>
/// <example>
/// <code>
/// builder.Services.AddKlyrooGuides(g =&gt; g.Texts("en", t =&gt; t with { Done = "Got it" }));
/// </code>
/// </example>
public sealed record GuidesTexts
{
    /// <summary>Creates the texts with their English defaults.</summary>
    public GuidesTexts()
    {
    }

    /// <summary>The position in a guide, given the position of the step and the number of steps (<c>"Step 2 of 5"</c>).</summary>
    public Func<int, int, string> StepOf { get; init; } = (position, count) => $"Step {position} of {count}";

    /// <summary>The button that goes to the next step (<c>"Next"</c>).</summary>
    public string Next { get; init; } = "Next";

    /// <summary>The button that goes to the previous step (<c>"Back"</c>).</summary>
    public string Back { get; init; } = "Back";

    /// <summary>The button of the last step (<c>"Done"</c>).</summary>
    public string Done { get; init; } = "Done";

    /// <summary>The accessible name of the button that closes a guide (<c>"Close the guide"</c>).</summary>
    public string Close { get; init; } = "Close the guide";

    /// <summary>The title of a checklist without a title (<c>"Getting started"</c>).</summary>
    public string Checklist { get; init; } = "Getting started";

    /// <summary>The progress of a checklist, given the number of completed guides and the number of guides (<c>"2 of 4 completed"</c>).</summary>
    public Func<int, int, string> CompletedOf { get; init; } = (completed, count) => $"{completed} of {count} completed";

    /// <summary>The button of a guide that was not started, or that was closed at the start (<c>"Start"</c>).</summary>
    public string Start { get; init; } = "Start";

    /// <summary>The button of a guide in progress (<c>"Continue"</c>).</summary>
    public string Continue { get; init; } = "Continue";

    /// <summary>The button of a completed guide (<c>"Show again"</c>).</summary>
    public string Replay { get; init; } = "Show again";

    /// <summary>What a screen reader says for the check mark of a completed guide (<c>"Completed"</c>).</summary>
    public string Completed { get; init; } = "Completed";

    /// <summary>The accessible name of the dot of a beacon, given its title (<c>"Tip: Export to Excel"</c>).</summary>
    public Func<string, string> Tip { get; init; } = title => $"Tip: {title}";

    /// <summary>The button that dismisses a beacon (<c>"Got it"</c>).</summary>
    public string GotIt { get; init; } = "Got it";

    /// <summary>The button of a beacon that starts a guide (<c>"Show me how"</c>).</summary>
    public string ShowMe { get; init; } = "Show me how";
}
