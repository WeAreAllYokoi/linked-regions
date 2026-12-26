namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>Where a player stands in a challenge that starts each region over.</summary>
public enum ChallengeStage
{
    /// <summary>They aren't on one.</summary>
    None,

    /// <summary>They have to win the region they began in before they can start another.</summary>
    FirstRegion,

    /// <summary>They have won a region, and can start another.</summary>
    LaterRegion,
}

/// <summary>
/// Players on a challenge another mod runs. That mod says who they are by providing a <c>Func&lt;GuestContext, int&gt;</c>, a
/// <see cref="ChallengeStage"/> as a number, for the key <c>linked-regions:challenge</c>. Without one, nobody is.
/// </summary>
internal sealed class ChallengePlayers(Mod mod)
{
    private static readonly ModKey Key = ModKey.Of("linked-regions", "challenge");

    public ChallengeStage StageOf(GuestContext context) =>
        mod.Providers.TryGetKeyed<Func<GuestContext, int>>(Key, out var stage, out _) ? (ChallengeStage)stage(context) : ChallengeStage.None;
}
