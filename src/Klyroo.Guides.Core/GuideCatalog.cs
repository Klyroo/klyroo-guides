using System.Diagnostics.CodeAnalysis;

namespace Klyroo.Guides;

/// <summary>The guides of the app, in the order they were added. Register one per app; it does not change once the app runs.</summary>
public sealed class GuideCatalog
{
    private readonly List<Guide> _guides = [];

    /// <summary>Creates an empty catalog.</summary>
    public GuideCatalog()
    {
    }

    /// <summary>Every guide, in the order they were added.</summary>
    public IReadOnlyList<Guide> All => _guides;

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

    /// <summary>Finds a guide by its name.</summary>
    /// <param name="id">The name of the guide.</param>
    /// <param name="guide">The guide, when there is one.</param>
    /// <returns>Whether there is a guide with this name.</returns>
    public bool TryGet(string id, [NotNullWhen(true)] out Guide? guide)
    {
        guide = _guides.Find(g => string.Equals(g.Id, id, StringComparison.Ordinal));
        return guide is not null;
    }
}
