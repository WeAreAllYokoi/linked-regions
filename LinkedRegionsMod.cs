using System.Runtime.CompilerServices;
using ADMG101.ModApi.Content;
using ADMG101.ModApi.Servers;
using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Travel;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Joins the stories of several regions in one game: a new game begins in Hoenn, Kanto or Johto, trainers in Hoenn and Kanto rise
/// with the badges of both, and a STORY page says what to do next in those two.
/// </summary>
public sealed class LinkedRegionsMod : IMod
{
    // The region each player's new game begins in, by the game they're playing: a game server runs many in one process
    private readonly ConditionalWeakTable<object, StrongBox<string>> _begins = [];

    /// <inheritdoc/>
    public void Load(Mod mod)
    {
        var settings = LinkedRegionsSettings.Read(mod.Settings);
        var texts = StoryTexts.Load(mod.ReadFile("texts.json"));
        var game = ExpansionSdk.Attach(mod);
        var challenge = new ChallengePlayers(mod);

        var homes = Homes(game);
        var starts = new StartingRegions(settings.StartingRegions, region => region == StoryRegion.Hoenn || homes.ContainsKey(region));
        mod.Provide<IServerTravelUser>(starts);
        SetUpStart(game, starts, homes, texts);
        BadgeLevels.SetUp(mod, game, settings, challenge);
        Obedience.SetUp(game);
        if (settings.StoryPage)
        {
            new StoryPage(game, texts, challenge).SetUp();
        }

        KeepKantosOpeningInOrder(game, texts.MartClosed);
        new Openings(game, texts, challenge).SetUp(settings.StopsWait);
        FirstArrival.SetUp(game);
        StarterNames.SetUp(game);
        new WakingPlaces(game).SetUp();
    }

    // The player's own room in each region that this build has. Hoenn isn't here, because its new game begins in the moving truck
    private static Dictionary<string, TravelSpot> Homes(ExpansionGame game) => new (string Region, string Map, int X, int Y)[]
    {
        (StoryRegion.Kanto, "MAP_PALLET_TOWN_PLAYERS_HOUSE_2F", 6, 6),
        (StoryRegion.Johto, "MAP_NEW_BARK_TOWN_PLAYERS_HOUSE_2F_HNS", 4, 4),
    }.Where(home => game.Ids.Maps.TryGetValue(home.Map, out _)).ToDictionary(home => home.Region, home => new TravelSpot(ContentRef.Base(home.Map), home.X, home.Y));

    private void SetUpStart(ExpansionGame game, StartingRegions starts, Dictionary<string, TravelSpot> homes, StoryTexts texts)
    {
        StrongBox<string> Begins() => _begins.GetValue(Guest.Machine.Current, _ => new StrongBox<string>(StoryRegion.Hoenn));
        TravelSpot? Home() => Begins().Value is { } region ? StartingRegions.SpotIn(homes, region) : null;

        game.NewGameStart.Ask(_ =>
        {
            var regions = starts.Here();
            Begins().Value = regions[0];
            return regions.Count == 1 ? null : new NewGameChoice(
                texts.Question,
                [.. regions.Select(region => new DetailRow(texts.Start[region].Name, texts.Start[region].Text))],
                (_, row) => Begins().Value = regions[row]);
        });

        game.NewGameStart.BeginAt(_ => Home());

        // Professor Birch greets every new player, so what he says about Littleroot Town goes
        game.Lines.Change("gText_Birch_YourePlayer", _ => Home() is null ? null : texts.BirchYou);
        game.Lines.Change("gText_Birch_AreYouReady", _ => Home() is null ? null : texts.BirchReady);
    }

    // Viridian City's Mart hands over Oak's Parcel to anyone who walks in. A player who comes from another region before Professor
    // Oak has given them a Pokémon would skip that scene, and never get to choose one
    private static void KeepKantosOpeningInOrder(ExpansionGame game, string refusal)
    {
        var mart = game.Ids.Maps["MAP_VIRIDIAN_CITY_MART"];
        var chosePokemon = StoryCondition.Parse("ADMG_KANTO_VAR_MAP_SCENE_PALLET_TOWN_PROFESSOR_OAKS_LAB >= 4").Resolve(game);
        game.TravelRules.Refuse((context, attempt) => attempt.To == mart && !chosePokemon(context) ? refusal : null);
    }
}
