using ADMG101.ModApi.Servers;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Where new games begin: in the region of the server the player joined. When it runs several, or there's no server, they choose.
/// </summary>
internal sealed class StartingRegions(IReadOnlyList<string> allowed, Func<string, bool> isInGame) : IServerTravelUser
{
    private IServerTravel? _server;

    /// <inheritdoc/>
    public void Attach(IServerTravel travel) => _server = travel;

    /// <summary>The regions a new game can begin in here, one or more. Call it on the game's thread.</summary>
    public IReadOnlyList<string> Here()
    {
        var offered = Offer(allowed, isInGame, runsJohto: _server is not null && _server.HostOf(StoryRegion.Johto) is null);
        return Pick(offered, region => _server?.HostOf(region) is null);
    }

    /// <summary>Where a new game begins in a region, or null for one that begins where the game itself does.</summary>
    public static T? SpotIn<T>(IReadOnlyDictionary<string, T> homes, string region)
        where T : struct => homes.TryGetValue(region, out var home) ? home : null;

    /// <summary>
    /// The allowed regions this build has. Johto's story isn't complete, so it's offered only by a server that runs it, or where it's
    /// the only region allowed.
    /// </summary>
    public static IReadOnlyList<string> Offer(IReadOnlyList<string> allowed, Func<string, bool> isInGame, bool runsJohto)
    {
        string[] inGame = [.. allowed.Where(isInGame)];
        return inGame.Where(region => region != StoryRegion.Johto || runsJohto).ToArray() is { Length: > 0 } offered ? offered
            : inGame.Length > 0 ? inGame
            : [StoryRegion.Hoenn];
    }

    /// <summary>
    /// The allowed regions this server runs. A server that runs none of them, such as one for a place between regions, offers them
    /// all, and the player is moved to the server of the one they choose.
    /// </summary>
    public static IReadOnlyList<string> Pick(IReadOnlyList<string> allowed, Func<string, bool> isHere) =>
        allowed.Where(isHere).ToArray() is { Length: > 0 } here ? here : allowed;
}
