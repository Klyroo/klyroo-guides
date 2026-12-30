namespace Klyroo.Guides;

/// <summary>
/// A text of a guide: a fixed string, or a function that is called each time the text is shown. A string converts to a text by itself.
/// Use the function for a translated app, so that a guide registered once speaks the language of the current user:
/// <c>Title = new(() =&gt; Strings.InvoicesTitle)</c>.
/// </summary>
public readonly struct GuideText : IEquatable<GuideText>
{
    private readonly string? _value;
    private readonly Func<string?>? _read;

    /// <summary>Creates a fixed text.</summary>
    /// <param name="value">The text.</param>
    public GuideText(string? value) => _value = value;

    /// <summary>Creates a text that is read each time it is shown.</summary>
    /// <param name="read">Returns the text in the language of the current user.</param>
    public GuideText(Func<string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        _read = read;
    }

    /// <summary>The text to show now, or an empty string when there is none.</summary>
    public string Value => (_read is null ? _value : _read()) ?? "";

    /// <summary>Whether there is nothing to show.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Value);

    /// <summary>A fixed text.</summary>
    /// <param name="value">The text.</param>
    public static implicit operator GuideText(string? value) => new(value);

    /// <inheritdoc />
    public bool Equals(GuideText other) => string.Equals(_value, other._value, StringComparison.Ordinal) && Equals(_read, other._read);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GuideText other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(_value, _read);

    /// <summary>Whether two texts are the same string or the same function.</summary>
    public static bool operator ==(GuideText left, GuideText right) => left.Equals(right);

    /// <summary>Whether two texts are different strings or different functions.</summary>
    public static bool operator !=(GuideText left, GuideText right) => !left.Equals(right);

    /// <summary>The text to show now.</summary>
    public override string ToString() => Value;
}
