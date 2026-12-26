using ADMG101.ModApi.Servers;

namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>
/// Where new games begin: in the region of the server the player joined. When it runs several, or there's no server, they choose.
/// </summary>
internal sealed class StartingRegions(IReadOnlyList<string> allowed) : IServerTravelUser
{
    private IServerTravel? _server;

    /// <inheritdoc/>
    public void Attach(IServerTravel travel) => _server = travel;

    /// <summary>The regions a new game can begin in here, one or more. Call it on the game's thread.</summary>
    public IReadOnlyList<string> Here() => Pick(allowed, region => _server?.HostOf(region) is null);

    /// <summary>
    /// The allowed regions this server runs. A server that runs none of them, such as one for a place between regions, offers them
    /// all, and the player is moved to the server of the one they choose.
    /// </summary>
    public static IReadOnlyList<string> Pick(IReadOnlyList<string> allowed, Func<string, bool> isHere) =>
        allowed.Where(isHere).ToArray() is { Length: > 0 } here ? here : allowed;
}
