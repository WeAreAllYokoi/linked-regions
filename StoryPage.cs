using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Content;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>The STORY page in the Start menu.</summary>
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

    /// <summary>The page as it is for the player now, with the cursor on the region they're in.</summary>
    internal DetailMenu Menu(GuestContext context)
    {
        var current = game.Regions.Current(context);
        var here = _regions.FirstOrDefault(region => region.Region == current) ?? _regions[0];
        var stage = challenge.StageOf(context);
        return new DetailMenu
        {
            Rows = [.. _regions.Select(region => Row(Read(context, region, region == here), stage, here.Name))],
            Initial = _regions.ToList().IndexOf(here),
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
