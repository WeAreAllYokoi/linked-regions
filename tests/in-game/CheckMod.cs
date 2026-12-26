using ADMG101.ModApi.Content;
using EmeraldExpansion.Sdk;
using EmeraldExpansion.Sdk.Content;
using EmeraldExpansion.Sdk.Maps;
using EmeraldExpansion.Sdk.Travel;

namespace EmeraldExpansion.Mods.LinkedRegions.Check;

/// <summary>
/// Runs beside the mod, on the first map the player stands on, and logs <c>CHECK PASS</c> or <c>CHECK FAIL</c>. It walks both stories by
/// setting what each step waits for, so use a save you can lose.
/// </summary>
public sealed class CheckMod : IMod
{
    private const uint NormalFont = 1;
    private const int LineWidth = 216, ValueWidth = 100, NameWidth = 48;

    private static ChallengeStage s_stage;
    private static Func<GuestContext, int>? s_count;
    private static int s_seen;
    private readonly List<string> _failures = [];
    private int _checks;

    /// <inheritdoc/>
    public void Load(Mod mod)
    {
        mod.Provide<Func<GuestContext, int>>(ModKey.Of("linked-regions", "challenge"), _ => (int)s_stage);
        var game = ExpansionSdk.Attach(mod);
        var texts = StoryTexts.Load(mod.ReadFile("texts.json"));
        var page = new StoryPage(game, texts, new ChallengePlayers(mod));
        // The game asks this before it looks at any badge, so what's set here is what obedience goes by. A yes ends it there
        game.Functions.Wrap("BattlerHasAi", (context, next) =>
        {
            if (s_count is null)
            {
                next();
                return;
            }

            s_seen = s_count(context);
            context.Registers[0] = 1;
        });
        game.Events.ContinueGame += _ => game.RunAtFieldBoundary(first =>
        {
            CheckWidths(game, first, texts);
            CheckStops(game, first, texts);
            Expect(new[] { "MAP_UNION_ROOM", "MAP_UNION_ROOM_FRLG" }.All(room => game.IsNowhere(game.Ids.Maps[room])) && !game.IsNowhere(game.Ids.Maps["MAP_LITTLEROOT_TOWN"]), "a link room is in no region");
            CheckRegion(mod, game, first, texts, page);

            // The same again in the other region
            game.Functions.Call(first, "SetLastHealLocationWarp", game.Named(game.Regions.Current(first) == Region.Kanto ? "HEAL_LOCATION_VIRIDIAN_CITY" : "HEAL_LOCATION_OLDALE_TOWN"));
            var (home, homeX, homeY, wokeAt) = (game.Location.Map, game.Location.X, game.Location.Y, WakesExactlyAt(game, first));
            var (map, x, y) = game.Regions.Current(first) == Region.Kanto ? ("MAP_OLDALE_TOWN", 10, 12) : ("MAP_PALLET_TOWN", 12, 14);
            game.Maps.TeleportAtFieldBoundary(game.Ids.Maps[map], new MapArrival.Coordinates(x, y));
            game.RunAtFieldBoundary(_ => game.RunAtFieldBoundary(second =>
            {
                Expect(game.Location.Map == game.Ids.Maps[map], $"the player reached {map}");
                Expect(game.Flags.Get(second, game.Flags.IdOf("FLAG_SYS_CLOCK_SET")), "the clock runs");
                Expect(game.Regions.Current(second) == Region.Kanto ? game.Regions.IsInitialized(second, Region.Kanto)
                    : game.Vars.Get(second, game.Vars.IdOf("VAR_LITTLEROOT_INTRO_STATE")) != 0
                        && game.Flags.Get(second, game.Flags.IdOf("FLAG_SYS_TV_HOME")), "the region was set up on arrival");
                Expect(game.Regions.RegionOf(second, WakesAt(game)) == game.Regions.Current(second), "whiting out keeps the player in the region");
                CheckRegion(mod, game, second, texts, page);
                CheckObedience(game, second);
                game.Maps.TeleportAtFieldBoundary(home, new MapArrival.Coordinates(homeX, homeY));
                game.RunAtFieldBoundary(_ => game.RunAtFieldBoundary(third =>
                {
                    Expect(game.Location.Map == home && WakesExactlyAt(game, third) == wokeAt, "going home brings back the place to wake there");
                    Report(mod);
                }));
            }));
        });
    }

    private void Report(Mod mod)
    {
        foreach (string failure in _failures)
        {
            mod.Log.Error($"CHECK: {failure}");
        }

        mod.Log.Info(_failures.Count == 0 ? $"CHECK PASS: {_checks} checks" : $"CHECK FAIL: {_failures.Count} of {_checks}");
    }

    private static uint LastRested(ExpansionGame game) => game.Layout.Access("SaveBlock1", "lastHealLocation").AddressIn(game.SaveBlocks.SaveBlock1);

    private static MapId WakesAt(ExpansionGame game) => new(game.Layout.Access("WarpData", "mapId").ReadUInt(LastRested(game)));

    private static string WakesExactlyAt(ExpansionGame game, GuestContext context)
    {
        byte[] place = new byte[game.Layout.Struct("WarpData").Size];
        context.ReadBytes(LastRested(game), place);
        return Convert.ToHexString(place);
    }

    private void CheckRegion(Mod mod, ExpansionGame game, GuestContext context, StoryTexts texts, StoryPage page)
    {
        CheckStories(game, context, texts, page);
        CheckTeams(mod, game, context);
    }

    private void Expect(bool holds, string what)
    {
        _checks++;
        if (!holds)
        {
            _failures.Add(what);
        }
    }

    private void CheckWidths(ExpansionGame game, GuestContext context, StoryTexts texts)
    {
        int Width(string line)
        {
            int width = 0;
            context.RunNested(inner =>
            {
                byte[] bytes = game.Scripts.Encoding.EncodeText(line);
                uint at = inner.Reserve(bytes.Length);
                inner.WriteBytes(at, bytes);
                width = (int)game.Functions.Call(inner, "GetStringWidth", NormalFont, at, 0).Value;
            });
            return width;
        }

        var names = texts.Regions.Values;
        IEnumerable<string> Filled(string text) =>
            names.Select(r => text.Replace("{REGION}", r.Name).Replace("{TOWN}", r.Town).Replace("{CITY}", r.Captain)).Distinct();
        var boxes = names.SelectMany(r => r.Steps.Select(s => s.Text).Concat(r.StopsWait)).Concat(texts.Start.Values.Select(start => start.Text)).Append(texts.Question)
            .Concat(new[] { texts.ToBegin, texts.ChallengeFirst, texts.ChallengeLater, texts.Complete, texts.MartClosed }.SelectMany(Filled));
        foreach (string box in boxes)
        {
            _ = game.Scripts.Encoding.EncodeText(box); // throws for what the game can't write
            string[] lines = box.Split("\\n");
            Expect(lines.Length <= 2 && lines.All(line => Width(line) <= LineWidth), $"too long ({string.Join("/", lines.Select(Width))}): {box}");
        }

        foreach (string line in new[] { texts.BirchYou, texts.BirchReady }.SelectMany(speech => speech.Split(["\\n", "\\l", "\\p"], StringSplitOptions.None)))
        {
            Expect(Width(line) <= LineWidth, $"too long: {line}");
        }

        foreach (string name in names.Select(r => r.Name).Concat(texts.Start.Values.Select(start => start.Name)).Append(texts.Menu))
        {
            Expect(Width(name) <= NameWidth, $"too long: {name}");
        }

        foreach (string value in new[] { texts.NotStarted, texts.OneBadge, texts.Badges.Replace("{COUNT}", "8"), texts.Champion })
        {
            Expect(Width(value) <= ValueWidth, $"too long: {value}");
        }
    }

    private void CheckStops(ExpansionGame game, GuestContext context, StoryTexts texts)
    {
        string? Ask(string map) => game.TravelRules.Check(context, game.Ids.Maps[map], TravelWay.Other);
        foreach (var (region, pokedex, firstTown, laterTown) in new[]
        {
            (StoryRegion.Hoenn, "FLAG_SYS_POKEDEX_GET", "MAP_LITTLEROOT_TOWN", "MAP_RUSTBORO_CITY"),
            (StoryRegion.Kanto, "ADMG_KANTO_FLAG_SYS_POKEDEX_GET", "MAP_PALLET_TOWN", "MAP_VERMILION_CITY"),
        })
        {
            Set(game, context, pokedex, false);
            Expect(Ask(firstTown) is null, $"a train goes to {firstTown} at once");
            Expect(Ask(laterTown) == string.Join("\\p", texts.Regions[region].StopsWait), $"a train to {laterTown} waits for the Pokédex");
            s_stage = ChallengeStage.LaterRegion;
            Expect(Ask(laterTown) is null, $"a challenge's own mod decides about {laterTown}");
            s_stage = ChallengeStage.None;
            Set(game, context, pokedex, true);
            Expect(Ask(laterTown) is null, $"a train goes to {laterTown} after the Pokédex");
        }
    }

    private static void Set(ExpansionGame game, GuestContext context, string condition, bool done)
    {
        var parsed = StoryCondition.Parse(condition);
        game.Layout.Descriptor.TryGetNamedValue(parsed.Name, out long id);
        if (parsed.AtLeast is { } least)
        {
            game.Vars.Set(context, (uint)id, (ushort)(done ? least : 0));
        }
        else
        {
            game.Functions.Call(context, done ? "FlagSet" : "FlagClear", (uint)id);
        }
    }

    private static IEnumerable<string> Badges(string prefix) => Enumerable.Range(1, 8).Select(i => $"{prefix}FLAG_BADGE0{i}_GET");

    private void CheckStories(ExpansionGame game, GuestContext context, StoryTexts texts, StoryPage page)
    {
        var all = texts.Regions.Values.SelectMany(r => r.Steps).Select(s => s.Until).ToArray();
        void Clear()
        {
            foreach (string until in all)
            {
                Set(game, context, until, false);
            }
        }

        bool inKanto = game.Regions.Current(context) == Region.Kanto;
        Clear();
        for (int region = 0; region < StoryRegion.OnThePage.Count; region++)
        {
            var steps = texts.Regions[StoryRegion.OnThePage[region]].Steps;
            Clear();
            Expect(page.Menu(context).Rows[region].Value == (region == (inKanto ? 1 : 0) ? "0 BADGES" : texts.NotStarted), $"{StoryRegion.OnThePage[region]} at the start");
            Expect(page.Menu(context).Initial == (inKanto ? 1 : 0), "the cursor's row");
            for (int step = 0; step < steps.Count; step++)
            {
                // Before its first step, a region the player isn't in says how to get there instead
                string expected = step > 0 || region == (inKanto ? 1 : 0) ? steps[step].Text
                    : texts.ToBegin.Replace("{TOWN}", texts.Regions[StoryRegion.OnThePage[region]].Town);
                string shown = page.Menu(context).Rows[region].Detail;
                Expect(shown == expected, $"{StoryRegion.OnThePage[region]} step {step + 1} shows \"{shown}\"");

                Set(game, context, steps[step].Until, true);
            }

            Expect(page.Menu(context).Rows[region].Value == texts.Champion, $"{StoryRegion.OnThePage[region]} won");
        }

        Clear();
        s_stage = ChallengeStage.FirstRegion;
        Expect(page.Menu(context).Rows[inKanto ? 0 : 1].Detail.StartsWith("Become the CHAMPION", StringComparison.Ordinal), "another mod's challenge reaches the page");
        s_stage = ChallengeStage.None;
    }

    private void CheckTeams(Mod mod, ExpansionGame game, GuestContext context)
    {
        uint battle = game.Symbols.Address("gTrainerBattleParameter");
        void Opponent(GuestContext inner, string field, uint value)
        {
            uint at = battle + (uint)game.Layout.Struct("_TrainerBattleParameter")[field].Offset;
            for (int i = 0; i < 4; i++)
            {
                inner.Write8(at + (uint)i, (byte)(value >> (8 * i)));
            }
        }

        string Team(uint trainer)
        {
            string team = "";
            context.RunNested(inner =>
            {
                uint found = inner.Reserve(4);
                game.Functions.Call(inner, "ADMG_TryGetTrainerStruct", trainer, found);
                inner.Write8(battle, 0);
                Opponent(inner, "opponentA", trainer);
                Opponent(inner, "opponentB", 0xFFFF);
                game.Functions.Call(inner, "CreateNPCTrainerPartyFromTrainer", game.EnemyParty.AddressOf(0), Guest.Memory.Read32(found));
                team = string.Join(", ", Enumerable.Range(0, 6).Select(game.EnemyParty.Read).Where(m => m.HasSpecies)
                    .Select(m => $"{m.SpeciesName?["SPECIES_".Length..]} {m.Level}"));
            });
            return team;
        }

        int Best(string team) => team.Split(", ").Max(m => int.Parse(m.Split(' ')[^1]));
        bool inKanto = game.Regions.Current(context) == Region.Kanto;
        (string here, string away) = inKanto ? ("ADMG_KANTO_", "") : ("", "ADMG_KANTO_");
        (string, uint)[] leaders = inKanto
            ? [("BROCK", 0x53A), ("MISTY", 0x53B), ("LT. SURGE", 0x53C), ("ERIKA", 0x53D), ("KOGA", 0x53E), ("SABRINA", 0x540), ("BLAINE", 0x53F), ("GIOVANNI", 0x4FA)]
            : [.. new[] { "ROXANNE", "BRAWLY", "WATTSON", "FLANNERY", "NORMAN", "WINONA", "TATE_AND_LIZA", "JUAN" }.Select(n => (n, (uint)game.Ids.Trainers[$"TRAINER_{n}_1"]))];
        int[] written = inKanto ? [14, 21, 24, 29, 43, 43, 47, 50] : [15, 19, 24, 29, 31, 33, 42, 46];
        int[] second = inKanto ? [57, 58, 58, 59, 59, 60, 60, 61] : [57, 58, 58, 59, 59, 60, 60, 61];

        foreach (bool wonElsewhere in new[] { false, true })
        {
            foreach (string flag in Badges(away).Append($"{away}FLAG_SYS_GAME_CLEAR"))
            {
                Set(game, context, flag, wonElsewhere);
            }

            for (int i = 0; i < leaders.Length; i++)
            {
                int held = 0;
                foreach (string flag in Badges(here))
                {
                    Set(game, context, flag, held++ < i);
                }

                string team = Team(leaders[i].Item2);
                mod.Log.Info($"TEAM {(wonElsewhere ? "second" : "first")} {leaders[i].Item1}: {team}");
                Expect(Best(team) == (wonElsewhere ? second : written)[i], $"{leaders[i].Item1}'s best is {Best(team)}, not {(wonElsewhere ? second : written)[i]}");
            }
        }

        // Three badges from each: the fourth Gym here is the seventh in all, whose level is 44
        const int fromEach = 3, seventhGym = 44;
        foreach (string prefix in new[] { here, away })
        {
            int held = 0;
            foreach (string flag in Badges(prefix)) Set(game, context, flag, held++ < fromEach);
        }

        Set(game, context, $"{away}FLAG_SYS_GAME_CLEAR", false);
        string side = Team(leaders[fromEach].Item2);
        mod.Log.Info($"TEAM side by side {leaders[fromEach].Item1}: {side}");
        Expect(Best(side) == seventhGym, $"side by side, {leaders[fromEach].Item1}'s best is {Best(side)}, not {seventhGym}");

        string rival = Team(inKanto ? 0x4E2 : (uint)game.Ids.Trainers["TRAINER_MAY_ROUTE_103_TREECKO"]);
        Expect(Best(rival) == 5, $"the first rival battle: {rival}");
        s_stage = ChallengeStage.LaterRegion;
        Expect(Best(Team(leaders[0].Item2)) == written[0], "a challenge's player meets the region as it was written");
        s_stage = ChallengeStage.None;
    }

    private void CheckObedience(ExpansionGame game, GuestContext context)
    {
        string[] hoenn = [.. Badges("")];
        int Held(GuestContext now) => hoenn.Count(flag => game.Flags.Get(now, game.Flags.IdOf(flag)));
        void Look(int hoennBadges, int kantoBadges, int expected)
        {
            int i = 0;
            foreach (string flag in hoenn) Set(game, context, flag, i++ < hoennBadges);
            i = 0;
            foreach (string flag in Badges("ADMG_KANTO_")) Set(game, context, flag, i++ < kantoBadges);
            s_seen = -1;
            game.Functions.Call(context, "GetAttackerObedienceForAction");
            Expect(s_seen == expected, $"{hoennBadges} and {kantoBadges} badges: the game saw {s_seen}, not {expected}");
            Expect(Held(context) == hoennBadges, $"{hoennBadges} and {kantoBadges} badges: {Held(context)} left afterwards");
        }

        s_count = Held;
        Look(0, 0, 0);
        Look(0, 3, 3);
        Look(2, 3, 5);
        Look(8, 0, 8);
        Look(5, 8, 8);
        s_count = null;
    }
}
