# Linked Regions

Joins Hoenn's and Kanto's stories in one game of Pokémon Emerald Expansion, on ADMG-101. A new game begins in either
region, or in Johto. The same team plays both stories, and trainers rise with the badges a player has won so far,
wherever they won them.

## What it shows

This is a working example for romhackers: a game with more than one region, or with Gyms in any order. It's built on the
SDK's [Several regions](https://github.com/WeAreAllYokoi/eesdk/blob/main/wiki/Several-regions.md) guide.

- **Begin a new game somewhere else.** `LinkedRegionsMod.cs` begins it in the right region, asks a question before
  Professor Birch speaks when there is a choice, and takes the lines about Littleroot Town out of his speech for a start
  in Kanto or Johto. `StartingRegions.cs` finds out which regions the game server runs.
- **Raise trainers by total badges.** `BadgeLevels.cs` has the rules, and gives Gym Leaders stronger teams, written as
  text in `kanto-teams.party`.
- **Tell players what's next.** `StoryPage.cs` adds a page to the Start menu. Its steps are in `texts.json`, each with
  the flag or variable that ends it, so changing them needs no code. Choose one that the game never takes back:
  Emerald clears the flag for its Space Center scene once your rival has phoned about it.
- **Keep a story in order.** `LinkedRegionsMod.cs` closes Viridian City's Mart until Professor Oak has given the
  player a Pokémon. Its clerk hands over Oak's Parcel to anyone who walks in, and that would skip the choice.
- **Bring a player into a story that began without them.** `Openings.cs` ends early trips in the region's first town.
  `FirstArrival.cs` sets a region up when its first map loads after a warp: Hoenn's new game does it in the moving
  truck, which a visitor never sees. `StarterNames.cs` has a professor's scene name the Pokémon he gives, not the first
  one in the party. `WakingPlaces.cs` keeps a place to wake for each region.
- **Hear from another mod.** `ChallengePlayers.cs` lets a challenge mod say which players it covers, without either
  mod needing the other.

## How it plays

**The start.** On a cluster with a server for each region, the server a player joins decides: a new character on the
Kanto server begins in Kanto. A server that runs both regions asks after NEW GAME, and so does a game without a server.
Hoenn begins in the moving truck, Kanto in the player's room in Pallet Town, and Johto in their room in New Bark Town.
Johto needs a build that has it. Its story isn't complete, so the question offers it only on a server that runs Johto.
If none of your servers runs Johto, take it out of `starting-regions`: a server can't tell that no other has it, and
would offer it. The STORY page, the trainers' levels and obedience leave Johto out.

**Going to the other region.** Until Professor Birch or Oak has given the player a Pokédex, a Captain's trip there ends
in Littleroot Town or Pallet Town, so its story begins where it should. A mod's own train or bus that asks stops only
there, and the conductor says so. In Littleroot Town the player has moved in already and goes next door to meet their
rival. The professors give a starter as always, which goes to the PC when the party is full. A player who whites out
wakes in the region they're in: where they last rested there, or in its first town.

**Trainers.** A region played on its own is exactly as it was written. Badges from the other region raise its trainers,
so the next Gym Leader's best Pokémon is at least at the level for the player's total:

| Badges in all | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 12 | 16 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Level | 15 | 20 | 24 | 29 | 34 | 38 | 44 | 48 | 51 | 53 | 55 |

Every trainer there goes up by as much as the next Gym Leader does, and nobody goes below the level they were written
with. Winning the other region's League adds 6. Someone who wins Hoenn first meets Kanto's Gyms at 57 to 61 and its
Champion at 68. Pokémon that evolve by level do, and know the moves for their new level. Gym Leaders use the team
written for them that is nearest the level: Hoenn's from Emerald's rematches, Kanto's from Pokémon Heart & Soul.

Rematches, Kanto's second League and the first battle with each region's rival stay as they were written. Wild Pokémon
do too.

**Obedience** counts the badges of both regions. The game itself counts only Hoenn's.

**The STORY page** in the Start menu lists Hoenn and Kanto with the player's badges there, and says what to do next. It
sends players to the subway, so a server without one turns the page off with `story-page`.

## Settings

They're in `settings/linked-regions.ini` in the game server's folder, once the server has started with the mod.

| Option (`id`) | Default | What it does |
|---|---|---|
| `starting-regions` | `Hoenn, Kanto, Johto` | The regions a new game can begin in. The server's own, from `Servers and their worlds` in `global.ini`, comes first |
| `trainers-rise-with-badges` | `yes` | `no` leaves every trainer as written |
| `gym-levels` | `15, 20, 24, 29, …` | The least level for the next Gym Leader's best Pokémon, by total badges, from none up |
| `levels-for-each-league` | `6` | Added for each League won in another region |
| `stops-wait-for-the-opening` | `yes` | `no` lets trips end anywhere in a region before its Pokédex |
| `story-page` | `yes` | `no` leaves the STORY page out of the Start menu |

If several servers share a save store, use the same settings on all of them.

## For a mod with its own way to travel

A train, a bus or anything else with stops of its own asks before it leaves. The answer is null when the player may go,
or what to tell them:

```csharp
string? refusal = game.TravelRules.Check(context, map, TravelWay.Other);
```

This mod's rule and a challenge mod's both answer there, so the train needs to know about neither.

## For a challenge mod

A challenge that starts each region over, with a new team, needs its regions as they were written. Provide this, and the
mod leaves those players' trainers alone and changes what the STORY page says about getting to another region:

```csharp
mod.Provide<Func<GuestContext, int>>(ModKey.Of("linked-regions", "challenge"), context => StageOf(context));
```

Return 0 for a player who isn't on the challenge, 1 for one who has to win their first region before another, and 2 once
they've won one.

## Build and test

You need the .NET 10 SDK and access to the package feed that provides `EmeraldExpansion.Sdk` and `ADMG101.ModApi`.

```powershell
dotnet build linked-regions.csproj -c Release
dotnet test tests/LinkedRegionsTests.csproj
```

To package the mod, put `mod.json`, `texts.json`, `kanto-teams.party` and `bin\Release\net10.0\linked-regions.dll` at
the root of a zip, and put the zip in the game server's `mods` folder.

`tests/in-game` is a second mod that checks this one in the running game: that each step of a story leads to the next,
that every line fits its box, that a train's stops wait, every Gym Leader's team in both orders, and obedience. It sets
each step's flag itself, so it can't tell whether the game sets that flag at the right moment. Check a new step in the
game's scripts. Package it with its own `mod.json` and `texts.json`, load a save you can lose, and look for `CHECK PASS`
in the log.

## Credits

The Kanto Gym Leaders' teams in `kanto-teams.party` are from **Pokémon Heart & Soul**
([pokehns-expansion](https://github.com/PokemonHnS-Development/pokehns-expansion)), which is built on **RHH**'s
[pokeemerald-expansion](https://github.com/rh-hideout/pokeemerald-expansion).

## License

MIT. See [LICENSE](LICENSE). Pokémon is a trademark of Nintendo, and this project isn't affiliated with Nintendo, Game
Freak or The Pokémon Company.
