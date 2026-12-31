using Klyroo.UI.Theming;

namespace Klyroo.Guides;

/// <summary>Per-instance class overrides of <see cref="KlyGuideChecklist"/> slots.</summary>
public sealed record GuideChecklistUi : IKlySlotOverrides
{
    /// <summary>Classes merged into the <c>root</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Root { get; init; }
    /// <summary>Classes merged into the <c>header</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Header { get; init; }
    /// <summary>Classes merged into the <c>title</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Title { get; init; }
    /// <summary>Classes merged into the <c>progress</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Progress { get; init; }
    /// <summary>Classes merged into the <c>meter</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Meter { get; init; }
    /// <summary>Classes merged into the <c>list</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? List { get; init; }
    /// <summary>Classes merged into the <c>item</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Item { get; init; }
    /// <summary>Classes merged into the <c>status</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Status { get; init; }
    /// <summary>Classes merged into the <c>statusIcon</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? StatusIcon { get; init; }
    /// <summary>Classes merged into the <c>body</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Body { get; init; }
    /// <summary>Classes merged into the <c>name</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Name { get; init; }
    /// <summary>Classes merged into the <c>description</c> slot of <see cref="KlyGuideChecklist"/>, after the theme and the app configuration.</summary>
    public string? Description { get; init; }

    string? IKlySlotOverrides.For(string slot) => slot switch
    {
        "root" => Root,
        "header" => Header,
        "title" => Title,
        "progress" => Progress,
        "meter" => Meter,
        "list" => List,
        "item" => Item,
        "status" => Status,
        "statusIcon" => StatusIcon,
        "body" => Body,
        "name" => Name,
        "description" => Description,
        _ => null,
    };
}
