using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Sets a region up when the first of its maps loads after a warp: a door, a train, Fly or a Captain's trip.
/// <para>
/// Kanto's and Johto's people and items wait for their new game's flags, which the balloon sets and a door or a train doesn't. In Hoenn the player
/// has to move into their house in Littleroot Town. A game that begins there does it in the moving truck and the scenes after it.
/// Without them both trucks would still stand outside, and both families would be in both houses.
/// </para>
/// </summary>
internal sealed class FirstArrival
{
    // VAR_LITTLEROOT_INTRO_STATE and VAR_LITTLEROOT_HOUSES_STATE_*, as data/maps/LittlerootTown/scripts.inc lists them
    private const ushort NotMovedIn = 0, ToldToMeetTheRival = 7, LivesHere = 1;

    private static readonly IReadOnlyList<string> SetForEveryone =
    [
        "FLAG_HIDE_LITTLEROOT_TOWN_BRENDANS_HOUSE_TRUCK", "FLAG_HIDE_LITTLEROOT_TOWN_MAYS_HOUSE_TRUCK", "FLAG_HIDE_LITTLEROOT_TOWN_MOM_OUTSIDE",
        "FLAG_SET_WALL_CLOCK", "FLAG_SYS_TV_HOME", "FLAG_HIDE_LITTLEROOT_TOWN_PLAYERS_HOUSE_VIGOROTH_1", "FLAG_HIDE_LITTLEROOT_TOWN_PLAYERS_HOUSE_VIGOROTH_2",
    ];

    private readonly ExpansionGame _game;
    private readonly MapId _truck;
    private readonly uint _introState;

    private FirstArrival(ExpansionGame game) =>
        (_game, _truck, _introState) = (game, game.Ids.Maps["MAP_INSIDE_OF_TRUCK"], game.Vars.IdOf("VAR_LITTLEROOT_INTRO_STATE"));

    public static void SetUp(ExpansionGame game)
    {
        var arrival = new FirstArrival(game);

        // The first thing a map does when it loads after a warp, before its people and scripts look at the flags. Not WarpIntoMap: the
        // warp's own task is still going there, and the game stops with an error if a script ends during it, as Kanto's set-up does
        game.Functions.Hook("LoadMapFromWarp", arrival.OnLoading);
    }

    private void OnLoading(GuestContext context)
    {
        var map = _game.Location.Map;
        var region = _game.Regions.RegionOf(context, map);
        if (region is Region.Kanto or Region.Johto)
        {
            _ = _game.Regions.Initialize(context, region); // does nothing the second time
            StartClock(context);
        }
        else if (region == Region.Hoenn && map != _truck && !_game.IsNowhere(map) && _game.Vars.Get(context, _introState) == NotMovedIn)
        {
            MoveIn(context);
        }
    }

    // The bedroom clock in Littleroot Town is what starts the game's own: berries, the tide in Shoal Cave and all that changes daily.
    // Whoever comes to Hoenn later, or never, doesn't set it
    private void StartClock(GuestContext context)
    {
        if (!_game.Flags.Get(context, _game.Flags.IdOf("FLAG_SYS_CLOCK_SET")))
        {
            _game.Functions.Call(context, "InitTimeBasedEvents");
        }
    }

    private void MoveIn(GuestContext context)
    {
        StartClock(context);
        bool isGirl = _game.Layout.Access("SaveBlock2", "playerGender").ReadUInt(_game.SaveBlocks.SaveBlock2) != 0;
        (string own, string rivals) = isGirl ? ("MAYS", "BRENDANS") : ("BRENDANS", "MAYS");
        string[] forTheirHouse =
        [
            $"FLAG_HIDE_LITTLEROOT_TOWN_{rivals}_HOUSE_MOM", $"FLAG_HIDE_LITTLEROOT_TOWN_{own}_HOUSE_RIVAL_MOM",
            $"FLAG_HIDE_LITTLEROOT_TOWN_{own}_HOUSE_RIVAL_SIBLING", $"FLAG_HIDE_LITTLEROOT_TOWN_{own}_HOUSE_2F_POKE_BALL",
        ];
        foreach (string flag in SetForEveryone.Concat(forTheirHouse))
        {
            _game.Flags.Set(context, _game.Flags.IdOf(flag));
        }

        _game.Flags.Clear(context, _game.Flags.IdOf("FLAG_HIDE_LITTLEROOT_TOWN_FAT_MAN"));
        _game.Vars.Set(context, _game.Vars.IdOf(isGirl ? "VAR_LITTLEROOT_HOUSES_STATE_MAY" : "VAR_LITTLEROOT_HOUSES_STATE_BRENDAN"), LivesHere);
        _game.Vars.Set(context, _introState, ToldToMeetTheRival);
    }
}
