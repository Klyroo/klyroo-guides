using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klyroo.Guides;

/// <summary>How far a user is in a guide.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GuideStatus>))]
public enum GuideStatus
{
    /// <summary>The user has not seen the guide, or only an older version of it.</summary>
    NotStarted,
    /// <summary>The guide was started and has not ended.</summary>
    InProgress,
    /// <summary>The user reached the end.</summary>
    Completed,
    /// <summary>The user closed the guide before the end.</summary>
    Dismissed,
}

/// <summary>The progress of one user in one guide, as a store keeps it.</summary>
/// <param name="GuideId">The name of the guide.</param>
/// <param name="Version">The version of the guide the user saw.</param>
/// <param name="Status">How far the user is.</param>
/// <param name="StepId">The last step shown, or <see langword="null"/> when the guide was completed.</param>
/// <param name="UpdatedAt">When the progress last changed.</param>
public sealed record GuideProgress(string GuideId, int Version, GuideStatus Status, string? StepId, DateTimeOffset UpdatedAt)
{
    /// <summary>Writes progress as JSON, for a store that keeps text (a column, a cookie, the storage of the browser).</summary>
    /// <param name="progress">The progress of one user, one entry per guide.</param>
    /// <returns>A JSON array.</returns>
    public static string Serialize(IReadOnlyCollection<GuideProgress> progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return JsonSerializer.Serialize([.. progress], GuideJsonContext.Default.GuideProgressArray);
    }

    /// <summary>Reads what <see cref="Serialize"/> wrote. Text that is not valid progress reads as no progress: a user can edit the storage of a browser, and a guide shown twice is better than a page that fails.</summary>
    /// <param name="json">The JSON, or <see langword="null"/>.</param>
    /// <returns>The progress, one entry per guide.</returns>
    public static IReadOnlyList<GuideProgress> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            var read = JsonSerializer.Deserialize(json, GuideJsonContext.Default.GuideProgressArray) ?? [];
            return [.. read.Where(p => p is { GuideId.Length: > 0 })];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GuideProgress[]))]
internal sealed partial class GuideJsonContext : JsonSerializerContext;
