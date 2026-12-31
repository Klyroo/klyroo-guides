namespace Klyroo.Guides;

/// <summary>A guide: a list of steps that shows the user how to do one thing in the app. The steps follow each other in order, unless one names the step after it (<see cref="GuideStep.NextStepId"/>) or lets the user choose (<see cref="GuideStep.Choices"/>).</summary>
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
    /// <summary>The end of the guide, for a <see cref="GuideStep.NextStepId"/> or a <see cref="GuideChoice.NextStepId"/> that completes the guide where other steps follow in the list.</summary>
    public const string End = "";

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
            ValidateChoices(step);
        }
        foreach (var step in Steps)
        {
            CheckNext(step, step.NextStepId);
            foreach (var choice in step.Choices) CheckNext(step, choice.NextStepId);
        }
        CheckEnds();
    }

    private void ValidateChoices(GuideStep step)
    {
        if (step.Choices is null) throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' has null Choices. Leave them out for a step without choices.");
        if (step.Choices.Count > 0 && step.Advance != GuideAdvance.Button)
        {
            throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' has Choices and advances with {step.Advance}. A step with choices waits for one of its buttons: leave Advance out.");
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var choice in step.Choices)
        {
            if (choice is null) throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' has a null choice.");
            if (!ids.Add(choice.Id)) throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' has two choices named '{choice.Id}'.");
        }
    }

    private void CheckNext(GuideStep step, string? next)
    {
        if (next is null or End || IndexOf(next) >= 0) return;
        throw new ArgumentException($"The step '{step.Id}' of the guide '{Id}' leads to '{next}', which is not a step of the guide.");
    }

    // Without a choice of the user, every step has to lead to the end: a guide that goes round by itself has none, and no number of steps.
    private void CheckEnds()
    {
        for (var start = 0; start < Steps.Count; start++)
        {
            var index = start;
            for (var moves = 0; index >= 0; moves++)
            {
                if (moves > Steps.Count)
                {
                    throw new ArgumentException($"The steps of the guide '{Id}' go round from '{Steps[index].Id}' and never end. To let the user see a step again, lead back to it with a GuideChoice.");
                }
                index = IndexAfter(index);
            }
        }
    }

    /// <summary>Whether a step leads somewhere else than to the one below it: the path of a user then says more than the last step.</summary>
    internal bool IsBranching => Steps.Any(s => s.NextStepId is not null || s.Choices.Count > 0);

    /// <summary>The step after a step when the user chooses nothing, or -1 at the end.</summary>
    internal int IndexAfter(int index) => IndexAfter(index, null);

    /// <summary>The step a choice leads to, or -1 at the end.</summary>
    internal int IndexAfter(int index, GuideChoice? choice) => (choice?.NextStepId ?? Steps[index].NextStepId) switch
    {
        null => index + 1 < Steps.Count ? index + 1 : -1,
        End => -1,
        var next => IndexOf(next),
    };

    /// <summary>The shortest way from the first step to another one, without this one. Empty when nothing leads to it.</summary>
    internal List<int> PathTo(int target)
    {
        var from = new int[Steps.Count];
        Array.Fill(from, -1);
        var toVisit = new Queue<int>([0]);
        while (toVisit.TryDequeue(out var index) && index != target)
        {
            Visit(index, IndexAfter(index));
            foreach (var choice in Steps[index].Choices) Visit(index, IndexAfter(index, choice));
        }

        var path = new List<int>();
        for (var index = target; index != 0 && from[index] >= 0; index = from[index]) path.Insert(0, from[index]);
        return path;

        void Visit(int index, int next)
        {
            if (next <= 0 || from[next] >= 0) return;
            from[next] = index;
            toVisit.Enqueue(next);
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
