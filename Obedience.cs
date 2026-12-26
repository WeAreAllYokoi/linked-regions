using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Makes Pokémon obey by the badges of every region. The game asks for Hoenn's only, so someone who began in Kanto would have
/// Pokémon above level 10 ignore them whatever they'd won.
/// </summary>
internal static class Obedience
{
    private const int BadgesInAll = 8; // with this many, every Pokémon obeys

    public static void SetUp(ExpansionGame game)
    {
        StoryCondition Badge(string prefix, int number) => StoryCondition.Parse($"{prefix}FLAG_BADGE0{number}_GET");
        var kanto = Enumerable.Range(1, BadgesInAll).Select(i => Badge("ADMG_KANTO_", i).Resolve(game)).ToArray();
        var hoenn = Enumerable.Range(1, BadgesInAll).Select(i => game.Flags.IdOf($"FLAG_BADGE0{i}_GET")).ToArray();

        game.Functions.Wrap("GetAttackerObedienceForAction", (context, next) =>
        {
            int fromKanto = kanto.Count(held => held(context));
            if (fromKanto == 0)
            {
                next();
                return;
            }

            // The game looks at Hoenn's flags one by one, so they stand in for the total while it does. They're written where they're
            // kept and not set as flags, because no badge is earned here
            int total = Math.Min(BadgesInAll, fromKanto + hoenn.Count(flag => game.Flags.Get(context, flag)));
            var before = hoenn.Take(total).Select(flag =>
            {
                uint address = game.Functions.Call(context, "GetFlagPointer", flag).Value;
                byte kept = Guest.Memory.Read8(address);
                context.Write8(address, (byte)(kept | 1 << (int)(flag % 8)));
                return (address, kept);
            }).ToArray();
            try
            {
                next();
            }
            finally
            {
                // Backwards, because badges share a byte and the first one read has it as it was
                foreach (var (address, kept) in before.Reverse())
                {
                    context.Write8(address, kept);
                }
            }
        });
    }
}
