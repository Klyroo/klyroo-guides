namespace Klyroo.Guides;

/// <summary>A guide: an ordered list of steps that shows the user how to do one thing in the app.</summary>
/// <example>
/// <code>
/// new Guide("first-invoice")
/// {
///     Title = "Send your first invoice",
///     Steps =
///     [
///         new("welcome") { Title = "Three steps, one minute" },
///         new("create") { Title = "Create it here", Target = "new-invoice", Route = "invoices", Advance = GuideAdvance.TargetClick },
///         new("send") { Title = "Then send it", Target = "send-invoice", Placement = GuidePlacement.Top },
///     ],
/// }
/// </code>
/// </example>
public sealed record Guide
{
    /// <summary>Creates a guide.</summary>
    /// <param name="id">The name of the guide, unique in the app. The progress of the user is stored under it, so keep it when you reword the guide.</param>
    public Guide(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    /// <summary>The name of the guide, unique in the app.</summary>
    public string Id { get; }

    /// <summary>What the guide teaches, shown by a checklist.</summary>
    public required GuideText Title { get; init; }

    /// <summary>One sentence under the title in a checklist.</summary>
    public GuideText Description { get; init; }

    /// <summary>The steps, in order.</summary>
    public required IReadOnlyList<GuideStep> Steps { get; init; }

    /// <summary>
    /// The version of the content. Raise it when the guide changed enough that people who finished it should see it again: progress stored for an
    /// older version counts as not started.
    /// </summary>
    public int Version { get; init; } = 1;

    /// <summary>
    /// Starts the guide by itself, once per user, when the user reaches the page of its first step (<see cref="GuideStep.Route"/>; any page when
    /// it has none). A guide the user finished or closed does not come back.
    /// </summary>
    public bool AutoStart { get; init; }

    /// <summary>Whether the guide exists for this user. A guide that is not available does not start and is left out of checklists. <see langword="null"/> is always available.</summary>
    public Func<bool>? AvailableWhen { get; init; }

    /// <summary>Whether <see cref="AvailableWhen"/> lets this user have the guide.</summary>
    public bool IsAvailable => AvailableWhen?.Invoke() ?? true;

    internal void Validate()
    {
        if (Steps is not { Count: > 0 }) throw new ArgumentException($"The guide '{Id}' has no steps.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var step in Steps)
        {
            if (step is null) throw new ArgumentException($"The guide '{Id}' has a null step.");
            if (!ids.Add(step.Id)) throw new ArgumentException($"The guide '{Id}' has two steps named '{step.Id}'.");
            if (step.Target is not null && string.IsNullOrWhiteSpace(step.Target))
            {
                throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' has an empty Target. Leave it null to show the card in the middle of the page.");
            }
            if (step.Advance == GuideAdvance.TargetClick && step.Target is null)
            {
                throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' advances on a click on its target, and has no Target.");
            }
        }
    }

    internal int IndexOf(string? stepId)
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            if (string.Equals(Steps[i].Id, stepId, StringComparison.Ordinal)) return i;
        }
        return -1;
    }
}
