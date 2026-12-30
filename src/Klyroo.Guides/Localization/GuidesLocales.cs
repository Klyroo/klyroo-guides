namespace Klyroo.Guides;

/// <summary>
/// The built-in texts of Klyroo.Guides, one set per locale of <see cref="KlyLocales.All"/> and keyed by the same codes. A component picks the
/// set of its current <see cref="KlyLocale.Code"/> with <see cref="KlyLocales.ResolveCode"/>, so "pt-PT" gets "pt" and an unknown language gets
/// English. Change a set with <see cref="KlyrooGuidesOptions.Texts"/>.
/// </summary>
public static partial class GuidesLocales
{
    private static IReadOnlyDictionary<string, GuidesTexts>? _tables;

    /// <summary>Every set by locale code: the codes of <see cref="KlyLocales.All"/>.</summary>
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

    /// <summary>English.</summary>
    public static GuidesTexts En { get; } = new();
}
