using System.Text;
using ADMG101.ModApi.Content;
using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Content;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>Trainers that rise with the badges of every region, and the teams their Gym Leaders use then.</summary>
internal static class BadgeLevels
{
    // Kanto's trainers have no names in the build's descriptor. include/constants/admg_trainer_ids.h
    private const uint RivalOaksLab = 0x4E2, KantoSecondLeague = 0x668;
    private const int RivalTeams = 3, SecondLeagueTrainers = 7;

    private static readonly IReadOnlyDictionary<string, uint> KantoLeaders = new Dictionary<string, uint>(StringComparer.Ordinal)
    {
        ["GIOVANNI"] = 0x4FA,
        ["BROCK"] = 0x53A,
        ["MISTY"] = 0x53B,
        ["LT_SURGE"] = 0x53C,
        ["ERIKA"] = 0x53D,
        ["KOGA"] = 0x53E,
        ["BLAINE"] = 0x53F,
        ["SABRINA"] = 0x540,
    };

    // Each has rematches 2 to 5 in Emerald, which are the leader's stronger teams
    private static readonly IReadOnlyList<string> HoennLeaders = ["ROXANNE", "BRAWLY", "WATTSON", "FLANNERY", "NORMAN", "WINONA", "TATE_AND_LIZA", "JUAN"];

    public static void SetUp(Mod mod, ExpansionGame game, LinkedRegionsSettings settings, ChallengePlayers challenge)
    {
        if (!settings.TrainersRise)
        {
            return;
        }

        game.BadgeScaling.Use(new BadgeScalingRules
        {
            Regions = [ScaledRegion.Hoenn, ScaledRegion.Kanto],
            Targets = settings.GymLevels,
            PerLeagueWon = settings.LevelsPerLeague,
            Teams = Teams(mod, game),
            Unchanged = [.. FirstRivalBattles(), .. Numbered(RivalOaksLab, RivalTeams), .. Numbered(KantoSecondLeague, SecondLeagueTrainers)],

            // A challenge that starts each region over brings a new team, so its players meet every region as it was written
            AppliesTo = context => challenge.StageOf(context) == ChallengeStage.None,
        });
    }

    private static Dictionary<ContentRef, IReadOnlyList<ContentRef>> Teams(Mod mod, ExpansionGame game)
    {
        var teams = HoennLeaders.ToDictionary(
            leader => ContentRef.Base($"TRAINER_{leader}_1"),
            leader => (IReadOnlyList<ContentRef>)[.. Enumerable.Range(2, 4).Select(i => ContentRef.Base($"TRAINER_{leader}_{i}"))]);
        foreach (var leader in GymTeam.Read(Encoding.UTF8.GetString(mod.ReadFile("kanto-teams.party"))).GroupBy(team => team.Leader))
        {
            teams[ContentRef.Of(KantoLeaders[leader.Key])] = [.. leader.Select(team => ContentRef.Added(game.Content.Add(
                ExpansionContent.Trainers, team.Name, trainer => trainer.SetList("party", TrainerTeams.FromShowdown(team.Pokemon)))))];
        }

        return teams;
    }

    // Both sides have one Pokémon there, so it stays a fair fight for someone who has just been given theirs
    private static IEnumerable<ContentRef> FirstRivalBattles() =>
        from rival in new[] { "BRENDAN", "MAY" }
        from starter in new[] { "TREECKO", "TORCHIC", "MUDKIP" }
        select ContentRef.Base($"TRAINER_{rival}_ROUTE_103_{starter}");

    private static IEnumerable<ContentRef> Numbered(uint first, int count) => Enumerable.Range(0, count).Select(i => ContentRef.Of(first + (uint)i));
}
