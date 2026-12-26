namespace EmeraldExpansion.Mods.LinkedRegions;

/// <summary>How far a player is in one region.</summary>
/// <param name="Region">The region (<see cref="StoryRegion"/>).</param>
/// <param name="Badges">How many of its badges they hold.</param>
/// <param name="IsChampion">Whether they won its League.</param>
/// <param name="StepsDone">For each step of its story, whether it's done.</param>
/// <param name="IsThere">Whether they're in the region now.</param>
public sealed record StoryProgress(string Region, int Badges, bool IsChampion, IReadOnlyList<bool> StepsDone, bool IsThere)
{
    public bool HasStarted => IsThere || IsChampion || Badges > 0 || StepsDone.Any(done => done);

    /// <summary>What the page shows beside the region's name.</summary>
    public string Value(StoryTexts texts) => this switch
    {
        { IsChampion: true } => texts.Champion,
        { HasStarted: false } => texts.NotStarted,
        { Badges: 1 } => texts.OneBadge,
        _ => texts.Badges.Replace("{COUNT}", $"{Badges}", StringComparison.Ordinal),
    };

    /// <summary>What the page says about the region. <paramref name="here"/> is the region the player is in.</summary>
    public string Detail(StoryTexts texts, ChallengeStage challenge, string here)
    {
        var own = texts.Regions[Region];
        if (IsChampion)
        {
            return texts.Complete.Replace("{REGION}", own.Name, StringComparison.Ordinal);
        }

        if (!HasStarted)
        {
            return challenge switch
            {
                ChallengeStage.FirstRegion => texts.ChallengeFirst.Replace("{REGION}", texts.Start[here].Name, StringComparison.Ordinal),
                ChallengeStage.LaterRegion => texts.ChallengeLater.Replace("{CITY}", (texts.Regions.GetValueOrDefault(here) ?? own).Captain, StringComparison.Ordinal),
                _ => texts.ToBegin.Replace("{TOWN}", own.Town, StringComparison.Ordinal),
            };
        }

        // The last step is the League, so there's always one left until the player is Champion
        int next = StepsDone.TakeWhile(done => done).Count();
        return own.Steps[Math.Min(next, own.Steps.Count - 1)].Text;
    }
}
