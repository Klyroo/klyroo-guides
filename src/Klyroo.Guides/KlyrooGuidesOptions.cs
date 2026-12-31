using System.Collections.Concurrent;
using Klyroo.Guides.Theming;
using Klyroo.UI.Theming;

namespace Klyroo.Guides;

/// <summary>
/// Configuration of Klyroo.Guides: the guides of the app, their look and the built-in texts of each locale. It is an extension of
/// <see cref="KlyrooOptions"/> (<see cref="KlyrooOptions.Extension{T}"/>). Configure it with <c>services.AddKlyrooGuides(g =&gt; ...)</c>, in code
/// shared by the server and the WebAssembly client.
/// </summary>
public sealed class KlyrooGuidesOptions : Klyroo.UI.Theming.IKlyThemeExtension
{
    IEnumerable<Klyroo.UI.Theming.ComponentTheme> Klyroo.UI.Theming.IKlyThemeExtension.AllThemes => [Guide, Checklist, Beacon];

    /// <summary>Creates the options with no guide and the built-in texts of <see cref="GuidesLocales"/>.</summary>
    public KlyrooGuidesOptions() { }

    /// <summary>The guides of the app. Add one with <see cref="Add"/>.</summary>
    public GuideCatalog Catalog { get; } = new();

    /// <summary>The look of <see cref="KlyGuideProvider"/>: its slots (<c>mask</c>, <c>highlight</c>, <c>card</c>, <c>title</c>...) with their default classes. Add classes in <c>AddKlyrooGuides</c>.</summary>
    public ComponentTheme Guide { get; } = GuidesThemes.Guide();

    /// <summary>The look of <see cref="KlyGuideChecklist"/>. Add classes in <c>AddKlyrooGuides</c>.</summary>
    public ComponentTheme Checklist { get; } = GuidesThemes.Checklist();

    /// <summary>The look of <see cref="KlyGuideBeacons"/>. Add classes in <c>AddKlyrooGuides</c>.</summary>
    public ComponentTheme Beacon { get; } = GuidesThemes.Beacon();

    /// <summary>How long a step waits for its target to come on the page (data that loads, a page that renders) before the guide goes on without it. 5 seconds by default.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public TimeSpan TargetTimeout
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);
            field = value;
        }
    } = TimeSpan.FromSeconds(5);

    /// <summary>The key of the progress in the local storage of the browser. Change it when two apps share one origin.</summary>
    public string StorageKey { get; set; } = "klyroo-guides";

    /// <summary>Adds a guide.</summary>
    /// <param name="guide">The guide.</param>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="ArgumentException">The guide is not valid or its name is taken, see <see cref="GuideCatalog.Add"/>.</exception>
    public KlyrooGuidesOptions Add(Guide guide)
    {
        Catalog.Add(guide);
        return this;
    }

    /// <summary>Adds a beacon: a dot on an element of the page, shown by <see cref="KlyGuideBeacons"/>.</summary>
    /// <param name="beacon">The beacon.</param>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="ArgumentException">The beacon is not valid or its name is taken, see <see cref="GuideCatalog.AddBeacon"/>.</exception>
    public KlyrooGuidesOptions AddBeacon(GuideBeacon beacon)
    {
        Catalog.AddBeacon(beacon);
        return this;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, List<Func<GuidesTexts, GuidesTexts>>> _changes = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, GuidesTexts> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool _frozen;

    /// <summary>
    /// Changes the texts of a locale, like <see cref="KlyLocales.Extend"/> does for Klyroo.UI: <paramref name="change"/> receives the set the
    /// locale resolves to and returns the one to use, usually <c>t =&gt; t with { ... }</c>. <paramref name="localeCode"/> is a code of
    /// <see cref="KlyLocales.All"/> ("fr"), or the code of a locale you added ("en-AU", "tlh"): a locale without a set of its own starts from
    /// the set <see cref="KlyLocales.ResolveCode"/> picks for it, then its changes apply. The texts become read-only the first time a
    /// component resolves one.
    /// </summary>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A component has already resolved a text.</exception>
    public KlyrooGuidesOptions Texts(string localeCode, Func<GuidesTexts, GuidesTexts> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localeCode);
        ArgumentNullException.ThrowIfNull(change);
        lock (_gate)
        {
            if (_frozen)
            {
                throw new InvalidOperationException($"{nameof(KlyrooGuidesOptions)}.{nameof(Texts)} cannot change once a component has resolved a text: the result of each locale is cached. Set it in AddKlyrooGuides, before the app starts rendering.");
            }
            if (!_changes.TryGetValue(localeCode, out var list))
            {
                _changes[localeCode] = list = [];
            }
            list.Add(change);
        }
        return this;
    }

    /// <summary>The texts for a locale code (<see cref="KlyLocale.Code"/>), cached per code. The first call makes <see cref="Texts"/> read-only.</summary>
    internal GuidesTexts ResolveTexts(string localeCode)
    {
        // Read on every render: take the lock only the first time.
        if (!_frozen)
        {
            lock (_gate) _frozen = true;
        }
        return _resolved.GetOrAdd(localeCode, static (code, self) => self.Compute(code), this);
    }

    private GuidesTexts Compute(string localeCode)
    {
        var tables = GuidesLocales.Tables;
        var tableCode = KlyLocales.ResolveCode(localeCode, tables.Keys);
        var texts = tables[tableCode];
        foreach (var key in new[] { tableCode, localeCode }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (_changes.TryGetValue(key, out var changes))
            {
                foreach (var change in changes) texts = change(texts) ?? throw new InvalidOperationException($"A change of the texts of '{key}' returned null.");
            }
        }
        return texts;
    }
}
