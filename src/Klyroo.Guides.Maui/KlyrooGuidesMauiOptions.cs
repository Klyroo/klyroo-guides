using Klyroo.Guides.Maui.Internal;

namespace Klyroo.Guides.Maui;

/// <summary>Configuration of Klyroo.Guides in a native app: the guides, the beacons, the built-in texts and how the app changes page. Set it with <c>builder.UseKlyrooGuides(g =&gt; ...)</c>.</summary>
public sealed class KlyrooGuidesMauiOptions
{
    private readonly Dictionary<string, List<Func<GuidesTexts, GuidesTexts>>> _changes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, GuidesTexts> _resolved = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates the options with no guide and the built-in texts of <see cref="GuidesLocales"/>.</summary>
    public KlyrooGuidesMauiOptions()
    {
    }

    /// <summary>The guides and the beacons of the app. Add one with <see cref="Add"/> or <see cref="AddBeacon"/>.</summary>
    public GuideCatalog Catalog { get; } = new();

    /// <summary>How long a step waits for its target to come on the page before the guide goes on without it. 5 seconds by default.</summary>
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

    /// <summary>The key of the progress in the preferences of the app.</summary>
    public string StorageKey { get; set; } = "klyroo-guides";

    /// <summary>
    /// Goes to the page of a step, given its <see cref="GuideStep.Route"/>, and returns when the page is there. By default it is <c>Shell.Current.GoToAsync</c>, or a
    /// step back when the page is open under the current one. Set it, with <see cref="CurrentRoute"/>, in an app without Shell.
    /// </summary>
    public Func<string, CancellationToken, Task> Navigate { get; set; } = GuideRoutes.GoWithShellAsync;

    /// <summary>The route of the page the user is on, or <see langword="null"/> when it is not known. By default it is the location of Shell. A page can also say its own route, see <see cref="KlyGuidePageView.Route"/>.</summary>
    public Func<string?> CurrentRoute { get; set; } = GuideRoutes.CurrentOfShell;

    /// <summary>Adds a guide.</summary>
    /// <param name="guide">The guide.</param>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="ArgumentException">The guide is not valid or its name is taken, see <see cref="GuideCatalog.Add"/>.</exception>
    public KlyrooGuidesMauiOptions Add(Guide guide)
    {
        Catalog.Add(guide);
        return this;
    }

    /// <summary>Adds a beacon, shown by <see cref="KlyGuideBeacons"/>.</summary>
    /// <param name="beacon">The beacon.</param>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="ArgumentException">The beacon is not valid or its name is taken, see <see cref="GuideCatalog.AddBeacon"/>.</exception>
    public KlyrooGuidesMauiOptions AddBeacon(GuideBeacon beacon)
    {
        Catalog.AddBeacon(beacon);
        return this;
    }

    /// <summary>
    /// Changes the texts of a language: <paramref name="change"/> receives the set and returns the one to use, usually <c>t =&gt; t with { ... }</c>. The views
    /// use the set of <see cref="KlyMauiTheme.CurrentLocale"/>, which is the UI culture of the app until you pin a locale.
    /// </summary>
    /// <param name="localeCode">A code of <see cref="GuidesLocales.Tables"/> ("fr"), or the code of a culture without a set of its own ("fr-CA"), which starts from the closest one.</param>
    /// <param name="change">The change.</param>
    /// <returns>The same options, for chaining.</returns>
    public KlyrooGuidesMauiOptions Texts(string localeCode, Func<GuidesTexts, GuidesTexts> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localeCode);
        ArgumentNullException.ThrowIfNull(change);
        if (!_changes.TryGetValue(localeCode, out var list)) _changes[localeCode] = list = [];
        list.Add(change);
        _resolved.Clear();
        return this;
    }

    internal GuidesTexts CurrentTexts
    {
        get
        {
            var code = KlyMauiTheme.CurrentLocale.Code;
            if (_resolved.TryGetValue(code, out var texts)) return texts;
            var table = KlyLocales.ResolveCode(code, GuidesLocales.Tables.Keys);
            texts = GuidesLocales.Tables[table];
            foreach (var key in new[] { table, code }.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                foreach (var change in _changes.GetValueOrDefault(key) ?? [])
                {
                    texts = change(texts) ?? throw new InvalidOperationException($"A change of the texts of '{key}' returned null.");
                }
            }
            return _resolved[code] = texts;
        }
    }
}
