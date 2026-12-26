using System.Runtime.CompilerServices;
using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Has both professors talk about the starter they give. Their scenes go by the first Pokémon in the party, which is someone else for a
/// player who brought a team from another region: Birch would name it, and a nickname would be its.
/// </summary>
internal sealed class StarterNames
{
    private const uint GivenToParty = 0, GivenToPc = 1; // MON_GIVEN_TO_PARTY and MON_GIVEN_TO_PC

    private readonly ExpansionGame _game;
    private readonly IReadOnlySet<MapId> _labs;

    // Where the last Pokémon a player was given went, by the game they're playing. Birch's is given before the battle that rescues him, and
    // the player can catch another in it
    private readonly ConditionalWeakTable<object, Given> _lastGiven = [];

    private sealed class Given
    {
        public ushort InParty; // the place in the party, or PC_MON_CHOSEN
        public uint Box, Position; // where in the PC
    }

    private StarterNames(ExpansionGame game) => (_game, _labs) = (game, new HashSet<MapId>
    {
        game.Ids.Maps["MAP_LITTLEROOT_TOWN_PROFESSOR_BIRCHS_LAB"],
        game.Ids.Maps["MAP_PALLET_TOWN_PROFESSOR_OAKS_LAB"],
    });

    public static void SetUp(ExpansionGame game)
    {
        var names = new StarterNames(game);
        game.Functions.HookReturn("GiveScriptedMonToPlayer", names.OnGiven);
        game.Functions.Wrap("ChangePokemonNickname", names.OnNaming);
        game.Functions.HookReturn("ScrCmd_bufferleadmonspeciesname", names.OnSpeciesNamed);
    }

    private void OnGiven(GuestContext context)
    {
        uint result = context.Result;
        if (result is GivenToParty or GivenToPc)
        {
            _lastGiven.AddOrUpdate(Guest.Machine.Current, new Given
            {
                InParty = (ushort)(result == GivenToParty ? _game.Party.Count - 1 : _game.Layout.Constant("PC_MON_CHOSEN")),
                Box = context.Read16(_game.Symbols.Address("gSpecialVar_MonBoxId")),
                Position = context.Read16(_game.Symbols.Address("gSpecialVar_MonBoxPos")),
            });
        }
    }

    private bool IsStarterSomeoneElse() => _labs.Contains(_game.Location.Map) && _game.Party.Count > 1;

    // Birch's scene puts the species in {STR_VAR_1}
    private void OnSpeciesNamed(GuestContext context)
    {
        if (!IsStarterSomeoneElse())
        {
            return;
        }

        uint species = _game.Functions.Call(context, "GetStarterPokemon", _game.Vars.Get(context, _game.Vars.IdOf("VAR_STARTER_MON"))).Value;
        uint name = _game.Functions.Call(context, "GetSpeciesName", species).Value;
        _game.Functions.Call(context, "StringCopy", _game.Symbols.Address("gStringVar1"), name);
    }

    private void OnNaming(GuestContext context, Action next)
    {
        if (IsStarterSomeoneElse() && _lastGiven.TryGetValue(Guest.Machine.Current, out var given))
        {
            context.Write16(_game.Symbols.Address("gSpecialVar_0x8004"), given.InParty);
            context.Write16(_game.Symbols.Address("gSpecialVar_MonBoxId"), (ushort)given.Box);
            context.Write16(_game.Symbols.Address("gSpecialVar_MonBoxPos"), (ushort)given.Position);
        }

        next();
    }
}
