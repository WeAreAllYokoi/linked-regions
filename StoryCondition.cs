using System.Globalization;
using EmeraldExpansion.Sdk;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// What the game remembers once a step is done, as texts.json writes it: a flag's name, or a variable's with the least value it has
/// by then, such as <c>VAR_SOOTOPOLIS_CITY_STATE >= 3</c>.
/// </summary>
public sealed record StoryCondition(string Name, uint? AtLeast)
{
    private const string Comparison = ">=";

    /// <exception cref="FormatException">The text is neither.</exception>
    public static StoryCondition Parse(string text)
    {
        string[] parts = text.Split(Comparison, StringSplitOptions.TrimEntries);
        return parts switch
        {
            [{ Length: > 0 } name] when !name.Contains(' ', StringComparison.Ordinal) => new StoryCondition(name, null),
            [{ Length: > 0 } name, var value] when uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out uint least) => new StoryCondition(name, least),
            _ => throw new FormatException($"\"{text}\" isn't a flag, or a variable and its value, such as VAR_SOOTOPOLIS_CITY_STATE >= 3."),
        };
    }

    /// <summary>The question to ask the running game.</summary>
    /// <exception cref="KeyNotFoundException">The game has no flag or variable of that name.</exception>
    public Func<GuestContext, bool> Resolve(ExpansionGame game)
    {
        uint id = game.Layout.Descriptor.TryGetNamedValue(Name, out long value)
            ? checked((uint)value)
            : throw new KeyNotFoundException($"This game has no flag or variable named {Name}.");
        return AtLeast is { } least ? context => game.Vars.Get(context, id) >= least : context => game.Flags.Get(context, id);
    }
}
