using Klyroo.UI.Theming;

namespace Klyroo.Guides;

/// <summary>Per-instance class overrides of <see cref="KlyGuideProvider"/> slots.</summary>
public sealed record GuideUi : IKlySlotOverrides
{
    /// <summary>Classes merged into the <c>root</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Root { get; init; }
    /// <summary>Classes merged into the <c>mask</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Mask { get; init; }
    /// <summary>Classes merged into the <c>highlight</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Highlight { get; init; }
    /// <summary>Classes merged into the <c>card</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Card { get; init; }
    /// <summary>Classes merged into the <c>header</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Header { get; init; }
    /// <summary>Classes merged into the <c>progress</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Progress { get; init; }
    /// <summary>Classes merged into the <c>close</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Close { get; init; }
    /// <summary>Classes merged into the <c>title</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Title { get; init; }
    /// <summary>Classes merged into the <c>text</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Text { get; init; }
    /// <summary>Classes merged into the <c>body</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Body { get; init; }
    /// <summary>Classes merged into the <c>choices</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Choices { get; init; }
    /// <summary>Classes merged into the <c>footer</c> slot of <see cref="KlyGuideProvider"/>, after the theme and the app configuration.</summary>
    public string? Footer { get; init; }

    string? IKlySlotOverrides.For(string slot) => slot switch
    {
        "root" => Root,
        "mask" => Mask,
        "highlight" => Highlight,
        "card" => Card,
        "header" => Header,
        "progress" => Progress,
        "close" => Close,
        "title" => Title,
        "text" => Text,
        "body" => Body,
        "choices" => Choices,
        "footer" => Footer,
        _ => null,
    };
}
