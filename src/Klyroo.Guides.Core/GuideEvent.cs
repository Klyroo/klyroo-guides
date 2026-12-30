namespace Klyroo.Guides;

/// <summary>What happened in a guide.</summary>
public enum GuideEventKind
{
    /// <summary>The guide started, or started again. The first step follows with <see cref="StepShown"/>.</summary>
    Started,
    /// <summary>A step became the current one.</summary>
    StepShown,
    /// <summary>A step was left out because its target was not on the page.</summary>
    TargetMissing,
    /// <summary>The user reached the end.</summary>
    Completed,
    /// <summary>The user closed the guide before the end.</summary>
    Dismissed,
}

/// <summary>Something that happened in a guide, for analytics or to prepare the page of a step.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Guide">The guide.</param>
/// <param name="Step">The step concerned: the one shown, the one left out, or the one the user was on when the guide ended.</param>
public sealed record GuideEvent(GuideEventKind Kind, Guide Guide, GuideStep? Step);
