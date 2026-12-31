namespace Klyroo.Guides;

/// <summary>One answer of a <see cref="GuideStep"/> that lets the user decide what comes next. The card shows a button for each choice, in place of the Next button.</summary>
/// <example>
/// <code>
/// new GuideStep("start")
/// {
///     Title = "Where are your customers today?",
///     Choices =
///     [
///         new("file") { Label = "In a file", NextStepId = "import" },
///         new("nowhere") { Label = "I start from nothing", NextStepId = "create" },
///         new("later") { Label = "Later", NextStepId = Guide.End },
///     ],
/// }
/// </code>
/// </example>
public sealed record GuideChoice
{
    /// <summary>Creates a choice.</summary>
    /// <param name="id">The name of the choice, unique in its step.</param>
    public GuideChoice(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    /// <summary>The name of the choice, unique in its step.</summary>
    public string Id { get; }

    /// <summary>The text of the button.</summary>
    public required GuideText Label { get; init; }

    /// <summary>
    /// The step the choice leads to, which can be an earlier one, or <see cref="Guide.End"/> to complete the guide. <see langword="null"/> goes where
    /// the step goes without a choice: to its own <see cref="GuideStep.NextStepId"/>, or to the step below it.
    /// </summary>
    public string? NextStepId { get; init; }
}
