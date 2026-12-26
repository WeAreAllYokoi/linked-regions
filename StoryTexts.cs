using System.Text.Json;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>The regions, as settings and texts.json name them, in the order players see them.</summary>
public static class StoryRegion
{
    public const string Hoenn = "hoenn";
    public const string Kanto = "kanto";
    public const string Johto = "johto";

    public static IReadOnlyList<string> All { get; } = [Hoenn, Kanto, Johto];

    /// <summary>The ones the STORY page covers.</summary>
    public static IReadOnlyList<string> OnThePage { get; } = [Hoenn, Kanto];
}

public sealed record StartText(string Name, string Text);

/// <summary>One thing to do in a region's story, and what the game remembers once it's done.</summary>
public sealed record StoryStep(string Text, string Until);

/// <summary>
/// What players read about a region. <paramref name="Captain"/> is the town where the Air Boat Captain stands, and
/// <paramref name="StopsWait"/> is why a train can't take them to its other towns before its opening is over.
/// </summary>
public sealed record RegionTexts(string Name, string Town, string Captain, IReadOnlyList<string> StopsWait, IReadOnlyList<StoryStep> Steps);

/// <summary>Every line players see, from texts.json.</summary>
public sealed record StoryTexts(
    string Question,
    IReadOnlyDictionary<string, StartText> Start,
    string BirchYou,
    string BirchReady,
    string MartClosed,
    string Menu,
    string NotStarted,
    string OneBadge,
    string Badges,
    string Champion,
    string ToBegin,
    string ChallengeFirst,
    string ChallengeLater,
    string Complete,
    IReadOnlyDictionary<string, RegionTexts> Regions)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <exception cref="JsonException">A text is missing.</exception>
    public static StoryTexts Load(byte[] json) =>
        JsonSerializer.Deserialize<StoryTexts>(json, Options) ?? throw new JsonException("texts.json is empty.");
}
