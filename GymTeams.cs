namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>A team for a Gym Leader, as kanto-teams.party writes it.</summary>
public sealed record GymTeam(string Leader, string Name, string Pokemon)
{
    private const string Marker = "===";

    /// <summary>Reads the file: a line such as <c>=== KOGA koga-1 ===</c> before each team.</summary>
    /// <exception cref="FormatException">A heading doesn't name a leader and a team.</exception>
    public static IReadOnlyList<GymTeam> Read(string text)
    {
        var teams = new List<GymTeam>();
        foreach (string line in text.Split('\n').SkipWhile(line => !line.StartsWith(Marker, StringComparison.Ordinal)).Select(line => line.TrimEnd()))
        {
            if (!line.StartsWith(Marker, StringComparison.Ordinal))
            {
                teams[^1] = teams[^1] with { Pokemon = teams[^1].Pokemon + line + "\n" };
                continue;
            }

            teams.Add(line.Trim('=', ' ').Split(' ') is [var leader, var name]
                ? new GymTeam(leader, name, "")
                : throw new FormatException($"\"{line}\" doesn't name a Gym Leader and a team."));
        }

        return teams;
    }
}
