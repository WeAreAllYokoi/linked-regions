using ADMG101.ModApi.Content;
using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Travel;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Keeps a region's opening in order. Until its professor has given the player a Pokédex, trips to the region end in its first town and
/// its other stops wait.
/// </summary>
internal sealed class Openings(ExpansionGame game, StoryTexts texts, ChallengePlayers challenge)
{
    private readonly IReadOnlyList<Opening> _openings =
    [
        Begins(game, Region.Hoenn, texts.Regions[StoryRegion.Hoenn], "MAP_LITTLEROOT_TOWN", 10, 10, "FLAG_SYS_POKEDEX_GET"),
        Begins(game, Region.Kanto, texts.Regions[StoryRegion.Kanto], "MAP_PALLET_TOWN", 12, 9, "ADMG_KANTO_FLAG_SYS_POKEDEX_GET"),
    ];

    private sealed record Opening(
        Region Region, RegionTexts Texts, MapId FirstTown, TravelSpot Landing, Func<GuestContext, bool> IsOver);

    private static Opening Begins(ExpansionGame game, Region region, RegionTexts texts, string firstTown, int x, int y, string overOnce) =>
        new(region, texts, game.Ids.Maps[firstTown], new TravelSpot(ContentRef.Base(firstTown), x, y), StoryCondition.Parse(overOnce).Resolve(game));

    public void SetUp(bool stopsWait)
    {
        if (stopsWait)
        {
            game.TravelRules.Refuse(RefuseStop);
            game.FastTravel.ChangeLanding(LandInFirstTown);
        }
    }

    // A way of travelling with stops of its own, such as a train, asks before it leaves. A challenge's players go where their mod says
    private string? RefuseStop(GuestContext context, TravelAttempt attempt) =>
        attempt.Way == TravelWay.Other && Waiting(context, attempt.To) is { } opening && opening.FirstTown != attempt.To
            ? string.Join("\\p", opening.Texts.StopsWait)
            : null;

    private TravelSpot? LandInFirstTown(GuestContext context, TravelTrip trip) =>
        trip.LandsOn is { } map && Waiting(context, map) is { } opening ? opening.Landing : null;

    private Opening? Waiting(GuestContext context, MapId map)
    {
        var region = game.Regions.RegionOf(context, map);
        return _openings.FirstOrDefault(opening => opening.Region == region) is { } found
            && !found.IsOver(context) && challenge.StageOf(context) == ChallengeStage.None ? found : null;
    }
}
