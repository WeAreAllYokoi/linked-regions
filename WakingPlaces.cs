using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Keeps a place to wake for each region. The game remembers one, where the player last rested, so whoever whited out in a region before
/// resting there would go back to the other one. A region without a place yet gives the one its new game begins with.
/// </summary>
internal sealed class WakingPlaces(ExpansionGame game)
{
    private readonly IReadOnlyDictionary<Region, (uint Boy, uint Girl)> _firstPlaces = new (Region Region, string Boy, string Girl)[]
    {
        (Region.Hoenn, "HEAL_LOCATION_LITTLEROOT_TOWN_BRENDANS_HOUSE_2F", "HEAL_LOCATION_LITTLEROOT_TOWN_MAYS_HOUSE_2F"),
        (Region.Kanto, "HEAL_LOCATION_PALLET_TOWN", "HEAL_LOCATION_PALLET_TOWN"),
        (Region.Johto, "HEAL_LOCATION_NEW_BARK_TOWN_HNS", "HEAL_LOCATION_NEW_BARK_TOWN_HNS"),
    }.Where(place => game.Has(place.Boy)).ToDictionary(place => place.Region, place => (game.Named(place.Boy), game.Named(place.Girl)));

    public void SetUp()
    {
        game.Functions.Hook("LoadMapFromWarp", OnLoading);
        // A new game started over an old save keeps what mods stored in it
        game.Events.NewGame += _ =>
        {
            foreach (var region in _firstPlaces.Keys)
            {
                game.SaveData.Remove(KeyOf(region));
            }
        };
    }

    private void OnLoading(GuestContext context)
    {
        var map = game.Location.Map;
        var here = game.Regions.RegionOf(context, map);
        if (game.IsNowhere(map) || !_firstPlaces.TryGetValue(here, out var first))
        {
            return;
        }

        uint lastRested = game.Layout.Access("SaveBlock1", "lastHealLocation").AddressIn(game.SaveBlocks.SaveBlock1);
        var there = game.Regions.RegionOf(context, new MapId(game.Layout.Access("WarpData", "mapId").ReadUInt(lastRested)));
        if (there == here)
        {
            return;
        }

        byte[] left = new byte[game.Layout.Struct("WarpData").Size];
        context.ReadBytes(lastRested, left);
        // A new game has no place yet, only zeros, which the game reads as Petalburg City
        if (left.Any(b => b != 0))
        {
            game.SaveData.Set(KeyOf(there), left);
        }

        if (game.SaveData.Get(KeyOf(here)) is { } place)
        {
            context.WriteBytes(lastRested, place);
        }
        else
        {
            bool isGirl = game.Layout.Access("SaveBlock2", "playerGender").ReadUInt(game.SaveBlocks.SaveBlock2) != 0;
            game.Functions.Call(context, "SetLastHealLocationWarp", isGirl ? first.Girl : first.Boy);
        }
    }

    private static string KeyOf(Region region) => $"wakes-in-{region}";
}
