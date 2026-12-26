using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>What the mod asks the game by name, beyond what the SDK has lists for.</summary>
internal static class GameNames
{
    /// <summary>The number of a constant in the game's source, such as <c>HEAL_LOCATION_PALLET_TOWN</c>.</summary>
    /// <exception cref="InvalidOperationException">The build doesn't have it.</exception>
    public static uint Named(this ExpansionGame game, string name) => game.Layout.Descriptor.TryGetNamedValue(name, out long value)
        ? (uint)value
        : throw new InvalidOperationException($"This build has no {name}.");

    /// <summary>Whether the build has that constant.</summary>
    public static bool Has(this ExpansionGame game, string name) => game.Layout.Descriptor.TryGetNamedValue(name, out _);

    /// <summary>Whether a map is no place in particular, such as a link room or a ship. The game counts those as Hoenn's.</summary>
    public static bool IsNowhere(this ExpansionGame game, MapId map)
    {
        if (!game.Maps.TryGet(map, out var info))
        {
            return true;
        }

        uint section = info.RegionMapSection;
        return new[] { "MAPSEC_DYNAMIC", "MAPSEC_NONE", "MAPSEC_SPECIAL_AREA" }.Any(name => section == game.Named(name));
    }
}
