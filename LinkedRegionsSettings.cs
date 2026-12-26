using System.Globalization;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>What the server's owner chose.</summary>
public sealed record LinkedRegionsSettings(
    IReadOnlyList<string> StartingRegions, bool TrainersRise, IReadOnlyList<int> GymLevels, int LevelsPerLeague, bool StopsWait, bool StoryPage)
{
    private const int MaxLevel = 100;

    public static LinkedRegionsSettings Read(IModSettings settings) => new(
        ReadRegions(settings.GetString("starting-regions")),
        settings.GetEnum("trainers-rise-with-badges") == 0,
        ReadLevels(settings.GetString("gym-levels")),
        (int)settings.GetNumber("levels-for-each-league"),
        settings.GetEnum("stops-wait-for-the-opening") == 0,
        settings.GetEnum("story-page") == 0);

    /// <summary>Reads a list of regions, in the order the question shows them.</summary>
    /// <exception cref="FormatException">The list is empty or names a region this mod doesn't have.</exception>
    public static IReadOnlyList<string> ReadRegions(string text)
    {
        string[] named = Split(text);
        if (named.Length == 0)
        {
            throw new FormatException("Starting regions is empty. Write one or more of Hoenn, Kanto and Johto.");
        }

        if (named.FirstOrDefault(name => !StoryRegion.All.Contains(name, StringComparer.OrdinalIgnoreCase)) is { } unknown)
        {
            throw new FormatException($"Starting regions has \"{unknown}\". Write one or more of Hoenn, Kanto and Johto, with commas between them.");
        }

        return [.. StoryRegion.All.Where(region => named.Contains(region, StringComparer.OrdinalIgnoreCase))];
    }

    /// <summary>Reads a list of levels.</summary>
    /// <exception cref="FormatException">The list is empty, or something in it isn't a level.</exception>
    public static IReadOnlyList<int> ReadLevels(string text)
    {
        string[] numbers = Split(text);
        if (numbers.Length == 0)
        {
            throw new FormatException("Gym levels is empty. Write one level or more, with commas between them.");
        }

        return [.. numbers.Select(number => int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int level) && level is >= 1 and <= MaxLevel
            ? level
            : throw new FormatException($"Gym levels has \"{number}\". Each one is a level from 1 to {MaxLevel}."))];
    }

    private static string[] Split(string text) => text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
