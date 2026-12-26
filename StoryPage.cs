using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Content;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>Lists the player's badges in Hoenn and Kanto, with what to do next in each, from the Start menu.</summary>
internal sealed class StoryPage(ExpansionGame game, StoryTexts texts, ChallengePlayers challenge)
{
    private readonly IReadOnlyList<RegionFacts> _regions =
    [
        Facts(game, texts, StoryRegion.Hoenn, ScaledRegion.Hoenn),
        Facts(game, texts, StoryRegion.Kanto, ScaledRegion.Kanto),
    ];

    private sealed record RegionFacts(
        string Name,
        Region Region,
        IReadOnlyList<Func<GuestContext, bool>> Badges,
        Func<GuestContext, bool> Champion,
        IReadOnlyList<Func<GuestContext, bool>> Steps);

    public void SetUp()
    {
        game.DetailMenus.Prepare();
        game.StartMenu.Add(texts.Menu, context => game.DetailMenus.Show(context, Menu(context)));
    }

    /// <summary>The page as it is for the player now, with the cursor on the region they're in, or on the first one if it isn't here.</summary>
    internal DetailMenu Menu(GuestContext context)
    {
        var current = game.Regions.Current(context);
        int row = _regions.ToList().FindIndex(region => region.Region == current);
        string here = row >= 0 ? _regions[row].Name : current == Region.Johto ? StoryRegion.Johto : _regions[0].Name;
        var stage = challenge.StageOf(context);
        return new DetailMenu
        {
            Rows = [.. _regions.Select(region => Row(Read(context, region, region.Region == current), stage, here))],
            Initial = Math.Max(row, 0),
        };
    }

    private DetailRow Row(StoryProgress progress, ChallengeStage stage, string here) =>
        new(texts.Regions[progress.Region].Name, progress.Detail(texts, stage, here), progress.Value(texts));

    private static StoryProgress Read(GuestContext context, RegionFacts region, bool isThere) => new(
        region.Name,
        region.Badges.Count(badge => badge(context)),
        region.Champion(context),
        [.. region.Steps.Select(step => step(context))],
        isThere);

    private static RegionFacts Facts(ExpansionGame game, StoryTexts texts, string name, ScaledRegion region)
    {
        Func<GuestContext, bool> Condition(string text) => StoryCondition.Parse(text).Resolve(game);
        return new RegionFacts(
            name,
            region.Region,
            [.. region.BadgeFlags.Select(Condition)],
            Condition(region.ChampionFlag),
            [.. texts.Regions[name].Steps.Select(step => Condition(step.Until))]);
    }
}
