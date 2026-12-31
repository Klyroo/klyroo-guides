using Klyroo.UI.Theming;

namespace Klyroo.Guides;

/// <summary>Per-instance class overrides of <see cref="KlyGuideBeacons"/> slots.</summary>
public sealed record GuideBeaconUi : IKlySlotOverrides
{
    /// <summary>Classes merged into the <c>root</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Root { get; init; }
    /// <summary>Classes merged into the <c>beacon</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Beacon { get; init; }
    /// <summary>Classes merged into the <c>pulse</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Pulse { get; init; }
    /// <summary>Classes merged into the <c>dot</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Dot { get; init; }
    /// <summary>Classes merged into the <c>card</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Card { get; init; }
    /// <summary>Classes merged into the <c>title</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Title { get; init; }
    /// <summary>Classes merged into the <c>text</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Text { get; init; }
    /// <summary>Classes merged into the <c>footer</c> slot of <see cref="KlyGuideBeacons"/>, after the theme and the app configuration.</summary>
    public string? Footer { get; init; }

    string? IKlySlotOverrides.For(string slot) => slot switch
    {
        "root" => Root,
        "beacon" => Beacon,
        "pulse" => Pulse,
        "dot" => Dot,
        "card" => Card,
        "title" => Title,
        "text" => Text,
        "footer" => Footer,
        _ => null,
    };
}
