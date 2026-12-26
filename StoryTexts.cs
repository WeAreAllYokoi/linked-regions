using System.Text.Json;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>The regions, as settings and texts.json name them, in the order players see them.</summary>
public static class StoryRegion
{
    public const string Hoenn = "hoenn";
    public const string Kanto = "kanto";

    public static IReadOnlyList<string> All { get; } = [Hoenn, Kanto];
}

/// <summary>One thing to do in a region's story, and what the game remembers once it's done.</summary>
public sealed record StoryStep(string Text, string Until);

/// <summary>What the page says about a region. <paramref name="Captain"/> is the town where the Air Boat Captain stands.</summary>
public sealed record RegionTexts(string Name, string Town, string Captain, IReadOnlyList<StoryStep> Steps);

/// <summary>Every line players see, from texts.json.</summary>
public sealed record StoryTexts(
    string Question,
    IReadOnlyDictionary<string, string> Start,
    string KantoBirchYou,
    string KantoBirchReady,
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
