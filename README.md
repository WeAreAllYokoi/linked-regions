# Linked Regions

Joins Hoenn's and Kanto's stories in one game of Pokémon Emerald Expansion, on ADMG-101. A new game begins in either
region, the same team plays both, and trainers rise with the badges a player has won so far, wherever they won them.

## What it shows

This is a working example for romhackers: a game with more than one region, or with Gyms in any order. It's built on the
SDK's [Several regions](https://github.com/WeAreAllYokoi/eesdk/blob/main/wiki/Several-regions.md) guide.

- **Begin a new game somewhere else.** `LinkedRegionsMod.cs` begins it in the right region, asks a question before
  Professor Birch speaks when there is a choice, and takes the lines about Littleroot Town out of his speech for a
  Kanto start. `StartingRegions.cs` finds out which regions the game server runs.
- **Raise trainers by total badges.** `BadgeLevels.cs` has the rules, and gives Gym Leaders stronger teams, written as
  text in `kanto-teams.party`.
- **Tell players what's next.** `StoryPage.cs` adds a page to the Start menu. Its steps are in `texts.json`, each with
  the flag or variable that ends it, so changing them needs no code. Choose one that the game never takes back:
  Emerald clears the flag for its Space Center scene once your rival has phoned about it.
- **Keep a story in order.** `LinkedRegionsMod.cs` closes Viridian City's Mart until Professor Oak has given the
  player a Pokémon. Its clerk hands over Oak's Parcel to anyone who walks in, and that would skip the choice.
- **Hear from another mod.** `ChallengePlayers.cs` lets a challenge mod say which players it covers, without either
  mod needing the other.

## How it plays

**The start.** On a cluster with a server for each region, the server a player joins decides: a new character on the
Kanto server begins in Kanto. A server that runs both regions asks after NEW GAME, and so does a game without a server.
Hoenn begins in the moving truck, and Kanto in the player's room in Pallet Town.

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

**The STORY page** in the Start menu lists each region with the player's badges there, and says what to do next.

## Settings

They're in `settings/linked-regions.ini` in the game server's folder, once the server has started with the mod.

| Option (`id`) | Default | What it does |
|---|---|---|
| `starting-regions` | `Hoenn, Kanto` | The regions a new game can begin in. The server's own, from `Servers and their worlds` in `global.ini`, comes first |
| `trainers-rise-with-badges` | `yes` | `no` leaves every trainer as written |
| `gym-levels` | `15, 20, 24, 29, …` | The least level for the next Gym Leader's best Pokémon, by total badges, from none up |
| `levels-for-each-league` | `6` | Added for each League won in another region |

If several servers share a save store, use the same settings on all of them.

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
that every line fits its box, every Gym Leader's team in both orders, and obedience. It sets each step's flag itself, so
it can't tell whether the game sets that flag at the right moment. Check a new step in the game's scripts. Package it
with its own `mod.json` and `texts.json`, load a save you can lose, and look for `CHECK PASS` in the log.

## Credits

The Kanto Gym Leaders' teams in `kanto-teams.party` are from **Pokémon Heart & Soul**
([pokehns-expansion](https://github.com/PokemonHnS-Development/pokehns-expansion)), which is built on **RHH**'s
[pokeemerald-expansion](https://github.com/rh-hideout/pokeemerald-expansion).

## License

MIT. See [LICENSE](LICENSE). Pokémon is a trademark of Nintendo, and this project isn't affiliated with Nintendo, Game
Freak or The Pokémon Company.
