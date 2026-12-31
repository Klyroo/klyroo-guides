using System.Collections.Concurrent;
using System.Globalization;

namespace Klyroo.Guides;

/// <summary>
/// The built-in texts of Klyroo.Guides, one set per locale of Klyroo.UI (<c>KlyLocales.All</c>) and keyed by the same codes. A Blazor
/// component picks the set of its current <c>KlyLocale.Code</c>, so "pt-PT" gets "pt" and an unknown language gets English. Change a set with
/// <c>KlyrooGuidesOptions.Texts</c>.
/// </summary>
public static partial class GuidesLocales
{
    private static IReadOnlyDictionary<string, GuidesTexts>? _tables;

    /// <summary>Every set by locale code: the codes of <c>KlyLocales.All</c>.</summary>
    public static IReadOnlyDictionary<string, GuidesTexts> Tables => _tables ??= new Dictionary<string, GuidesTexts>(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = En,
        ["fr"] = Fr,
        ["de"] = De,
        ["es"] = Es,
        ["it"] = It,
        ["pt"] = Pt,
        ["pt-BR"] = PtBr,
        ["nl"] = Nl,
        ["ja"] = Ja,
        ["zh-Hans"] = ZhCn,
        ["ar"] = Ar,
        ["ru"] = Ru,
    };

    /// <summary>The codes whose texts were reviewed by a native speaker. The other sets are drafts waiting for review.</summary>
    public static IReadOnlyList<string> ReviewedCodes { get; } = ["en"];

    private static readonly ConcurrentDictionary<string, GuidesTexts> Resolved = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The set of a culture: its own, the one of the closest parent culture that has one ("fr-CA" gets "fr"), or English. For a UI that follows the culture of the app and not a locale of Klyroo.UI.</summary>
    /// <param name="culture">The culture; <see cref="CultureInfo.CurrentUICulture"/> when <see langword="null"/>.</param>
    public static GuidesTexts Resolve(CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentUICulture;
        return Resolved.GetOrAdd(culture.Name, static (_, asked) =>
        {
            for (var current = asked; current.Name.Length > 0; current = current.Parent)
            {
                if (Tables.TryGetValue(current.Name, out var texts)) return texts;
            }
            return En;
        }, culture);
    }

    /// <summary>English.</summary>
    public static GuidesTexts En { get; } = new();
}
