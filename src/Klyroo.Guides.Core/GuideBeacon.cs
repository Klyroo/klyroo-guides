namespace Klyroo.Guides;

/// <summary>
/// A beacon: a dot on an element of the page, for something the user can discover without being interrupted. The user opens it to read a short text, to
/// start a guide, or both. It does not dim the page, and once the user dismisses it, it does not come back.
/// </summary>
/// <remarks>
/// A beacon with a <see cref="GuideId"/> goes away when the user completes or closes that guide. The dismissal is kept in the
/// <see cref="IGuideProgressStore"/> like the progress of a guide, under the name <c>beacon:</c> followed by the name of the beacon.
/// </remarks>
/// <example>
/// <code>
/// new GuideBeacon("export")
/// {
///     Target = "export-button",
///     Title = "New: export to Excel",
///     Text = "The file keeps your filters and the order of the columns.",
///     Route = "invoices",
/// }
/// </code>
/// </example>
public sealed record GuideBeacon
{
    /// <summary>Creates a beacon.</summary>
    /// <param name="id">The name of the beacon, unique among the beacons of the app. Its dismissal is stored under it, so keep it when you reword the beacon.</param>
    public GuideBeacon(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    /// <summary>The name of the beacon, unique among the beacons of the app.</summary>
    public string Id { get; }

    /// <summary>The name of the element that gets the dot, as for <see cref="GuideStep.Target"/>: the value of its <c>data-guide</c> attribute in a Blazor app.</summary>
    public required string Target { get; init; }

    /// <summary>What the beacon is about, in a few words. It is the title of the text, and what a screen reader says for the dot.</summary>
    public required GuideText Title { get; init; }

    /// <summary>The text that opens. Without it, <see cref="GuideId"/> starts as soon as the user opens the beacon.</summary>
    public GuideText Text { get; init; }

    /// <summary>The name of a guide of the catalog that the beacon starts, or <see langword="null"/>.</summary>
    public string? GuideId { get; init; }

    /// <summary>The page of the beacon, relative to the base address of the app; <c>""</c> is the home page. By default it shows on every page that has its target.</summary>
    public string? Route { get; init; }

    /// <summary>The side of the target the text goes to when there is room.</summary>
    public GuidePlacement Placement { get; init; }

    /// <summary>The version of the content. Raise it to show the beacon again to the people who dismissed an older version.</summary>
    public int Version { get; init; } = 1;

    /// <summary>Whether the beacon exists for this user. <see langword="null"/> is always available.</summary>
    public Func<bool>? AvailableWhen { get; init; }

    /// <summary>Whether <see cref="AvailableWhen"/> lets this user have the beacon.</summary>
    public bool IsAvailable => AvailableWhen?.Invoke() ?? true;

    /// <summary>The name of the beacon in the store, among the names of the guides.</summary>
    internal string Key => KeyOf(Id);

    internal static string KeyOf(string id) => $"beacon:{id}";

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Target)) throw new ArgumentException($"The beacon '{Id}' has an empty Target.");
        if (Text.IsEmpty && GuideId is null) throw new ArgumentException($"The beacon '{Id}' has nothing to open. Give it a Text, a GuideId, or both.");
    }
}
