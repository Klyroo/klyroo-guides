using System.Diagnostics.CodeAnalysis;

namespace Klyroo.Guides;

/// <summary>The guides and the beacons of the app, in the order they were added. Register one per app; it does not change once the app runs.</summary>
public sealed class GuideCatalog
{
    private readonly List<Guide> _guides = [];
    private readonly List<GuideBeacon> _beacons = [];

    /// <summary>Creates an empty catalog.</summary>
    public GuideCatalog()
    {
    }

    /// <summary>Every guide, in the order they were added.</summary>
    public IReadOnlyList<Guide> All => _guides;

    /// <summary>Every beacon, in the order they were added.</summary>
    public IReadOnlyList<GuideBeacon> Beacons => _beacons;

    /// <summary>Adds a guide.</summary>
    /// <param name="guide">The guide.</param>
    /// <returns>The same catalog, for chaining.</returns>
    /// <exception cref="ArgumentException">The guide has no steps, two steps have the same name, a step waits for a click on a target it does not have, or a guide with this name was already added.</exception>
    public GuideCatalog Add(Guide guide)
    {
        ArgumentNullException.ThrowIfNull(guide);
        guide.Validate();
        if (TryGet(guide.Id, out _)) throw new ArgumentException($"A guide named '{guide.Id}' was already added.", nameof(guide));
        _guides.Add(guide);
        return this;
    }

    /// <summary>Adds a beacon.</summary>
    /// <param name="beacon">The beacon. The guide it starts can be added after it.</param>
    /// <returns>The same catalog, for chaining.</returns>
    /// <exception cref="ArgumentException">The beacon has no target, has neither a text nor a guide, or a beacon with this name was already added.</exception>
    public GuideCatalog AddBeacon(GuideBeacon beacon)
    {
        ArgumentNullException.ThrowIfNull(beacon);
        beacon.Validate();
        if (_beacons.Exists(b => string.Equals(b.Id, beacon.Id, StringComparison.Ordinal))) throw new ArgumentException($"A beacon named '{beacon.Id}' was already added.", nameof(beacon));
        _beacons.Add(beacon);
        return this;
    }

    /// <summary>Finds a guide by its name.</summary>
    /// <param name="id">The name of the guide.</param>
    /// <param name="guide">The guide, when there is one.</param>
    /// <returns>Whether there is a guide with this name.</returns>
    public bool TryGet(string id, [NotNullWhen(true)] out Guide? guide)
    {
        guide = _guides.Find(g => string.Equals(g.Id, id, StringComparison.Ordinal));
        return guide is not null;
    }

    /// <summary>Checks that the guides of the beacons exist, once every guide had the time to be added.</summary>
    internal void ValidateBeacons()
    {
        foreach (var beacon in _beacons)
        {
            if (beacon.GuideId is { } id && !TryGet(id, out _)) throw new ArgumentException($"The beacon '{beacon.Id}' starts the guide '{id}', and no guide has this name.");
        }
    }
}
