using System.Text.Json;
using EmeraldExpansion.Mods.LinkedRegions;

namespace LinkedRegionsTests;

public sealed class LinkedRegionsTests
{
    private static readonly StoryTexts Texts = StoryTexts.Load(File.ReadAllBytes("texts.json"));

    private static StoryProgress Progress(string region, int done = 0, int badges = 0, bool champion = false, bool there = false) =>
        new(region, badges, champion, [.. Texts.Regions[region].Steps.Select((_, i) => i < done)], there);

    [Theory]
    [InlineData("Hoenn, Kanto", new[] { "hoenn", "kanto" })]
    [InlineData(" kanto,HOENN ", new[] { "hoenn", "kanto" })]
    [InlineData("Kanto", new[] { "kanto" })]
    [InlineData("Johto, Hoenn", new[] { "hoenn", "johto" })]
    public void StartingRegionsAreReadInTheQuestionsOrder(string text, string[] expected) => Assert.Equal(expected, LinkedRegionsSettings.ReadRegions(text));

    [Theory]
    [InlineData("")]
    [InlineData(" , ")]
    [InlineData("Hoenn, Sinnoh")]
    public void StartingRegionsThatCannotBeAreRefused(string text) => Assert.Throws<FormatException>(() => LinkedRegionsSettings.ReadRegions(text));

    [Theory]
    [InlineData("hoenn,kanto", "hoenn,kanto", "hoenn,kanto")] // one server for both, or no server
    [InlineData("hoenn,kanto", "kanto", "kanto")]
    [InlineData("hoenn,kanto", "hoenn", "hoenn")]
    [InlineData("hoenn,kanto", "", "hoenn,kanto")] // a server for neither
    [InlineData("kanto", "hoenn", "kanto")]
    [InlineData("kanto", "hoenn,kanto", "kanto")]
    public void NewGamesBeginInTheServersRegion(string allowed, string here, string expected) =>
        Assert.Equal(expected.Split(','), StartingRegions.Pick(allowed.Split(','), region => here.Split(',').Contains(region)));

    [Theory]
    [InlineData("hoenn,kanto,johto", "hoenn,kanto,johto", false, "hoenn,kanto")] // no server, or another server has Johto
    [InlineData("hoenn,kanto,johto", "hoenn,kanto,johto", true, "hoenn,kanto,johto")]
    [InlineData("hoenn,kanto,johto", "hoenn,kanto", true, "hoenn,kanto")] // a build without Johto
    [InlineData("johto", "hoenn,kanto,johto", false, "johto")]
    [InlineData("johto", "hoenn,kanto", true, "hoenn")]
    public void JohtoIsOfferedByAServerThatRunsItOrWhenItIsTheOnlyOne(string allowed, string inGame, bool runsJohto, string expected) =>
        Assert.Equal(expected.Split(','), StartingRegions.Offer(allowed.Split(','), region => inGame.Split(',').Contains(region), runsJohto));

    [Fact]
    public void ANewGameInHoennBeginsWhereTheGameBeginsIt()
    {
        var homes = new Dictionary<string, int> { [StoryRegion.Kanto] = 6 };
        Assert.Equal(6, StartingRegions.SpotIn(homes, StoryRegion.Kanto));
        Assert.Null(StartingRegions.SpotIn(homes, StoryRegion.Hoenn));
    }

    [Fact]
    public void SomeoneInJohtoHasStartedNeitherRegionOnThePage()
    {
        Assert.Equal("NOT STARTED", Progress(StoryRegion.Hoenn).Value(Texts));
        Assert.Equal("Take the SUBWAY from any town to\\nLITTLEROOT TOWN to begin.", Progress(StoryRegion.Hoenn).Detail(Texts, ChallengeStage.None, StoryRegion.Johto));
        Assert.Equal("Become the CHAMPION of JOHTO before\\nyou start another region.", Progress(StoryRegion.Kanto).Detail(Texts, ChallengeStage.FirstRegion, StoryRegion.Johto));
    }

    [Fact]
    public void EveryRegionHasItsText()
    {
        Assert.Equal(StoryRegion.All, Texts.Start.Keys);
        Assert.Equal(StoryRegion.OnThePage, Texts.Regions.Keys);
    }

    [Fact]
    public void GymLevelsAreRead() => Assert.Equal([15, 20, 100], LinkedRegionsSettings.ReadLevels("15, 20,100"));

    [Theory]
    [InlineData("")]
    [InlineData("15, x")]
    [InlineData("0")]
    [InlineData("101")]
    [InlineData("-5")]
    public void GymLevelsThatCannotBeAreRefused(string text) => Assert.Throws<FormatException>(() => LinkedRegionsSettings.ReadLevels(text));

    [Fact]
    public void ARegionShowsWhatIsDoneThere()
    {
        Assert.Equal("NOT STARTED", Progress(StoryRegion.Kanto).Value(Texts));
        Assert.Equal("0 BADGES", Progress(StoryRegion.Kanto, there: true).Value(Texts));
        Assert.Equal("0 BADGES", Progress(StoryRegion.Kanto, done: 1).Value(Texts));
        Assert.Equal("1 BADGE", Progress(StoryRegion.Kanto, badges: 1).Value(Texts));
        Assert.Equal("8 BADGES", Progress(StoryRegion.Kanto, badges: 8).Value(Texts));
        Assert.Equal("CHAMPION", Progress(StoryRegion.Kanto, badges: 8, champion: true).Value(Texts));
    }

    [Theory]
    [InlineData(StoryRegion.Hoenn)]
    [InlineData(StoryRegion.Kanto)]
    public void EachStepShowsUntilItIsDone(string region)
    {
        var steps = Texts.Regions[region].Steps;
        for (int done = 0; done < steps.Count; done++)
        {
            Assert.Equal(steps[done].Text, Progress(region, done, there: true).Detail(Texts, ChallengeStage.None, region));
        }
    }

    [Fact]
    public void AStepDoneEarlyLeavesTheFirstOneMissing()
    {
        bool[] done = new bool[Texts.Regions[StoryRegion.Kanto].Steps.Count];
        (done[0], done[2]) = (true, true);
        var progress = new StoryProgress(StoryRegion.Kanto, 0, false, done, true);
        Assert.Equal(Texts.Regions[StoryRegion.Kanto].Steps[1].Text, progress.Detail(Texts, ChallengeStage.None, StoryRegion.Kanto));
    }

    [Theory]
    [InlineData(ChallengeStage.None, "Take the SUBWAY from any town to\\nPALLET TOWN to begin.")]
    [InlineData(ChallengeStage.FirstRegion, "Become the CHAMPION of HOENN before\\nyou start another region.")]
    [InlineData(ChallengeStage.LaterRegion, "The AIR BOAT CAPTAIN in LILYCOVE CITY\\ncan fly you there.")]
    public void ARegionNotStartedSaysHowToGetThere(ChallengeStage stage, string expected) =>
        Assert.Equal(expected, Progress(StoryRegion.Kanto).Detail(Texts, stage, StoryRegion.Hoenn));

    [Fact]
    public void AChampionIsTold() =>
        Assert.Equal("HOENN's story is complete.\\nYou're its CHAMPION!", Progress(StoryRegion.Hoenn, champion: true).Detail(Texts, ChallengeStage.None, StoryRegion.Kanto));

    [Theory]
    [InlineData(StoryRegion.Hoenn, "PROF. BIRCH")]
    [InlineData(StoryRegion.Kanto, "PROF. OAK")]
    public void AStopThatWaitsNamesTheProfessorAndTheTown(string region, string professor)
    {
        var texts = Texts.Regions[region];
        string line = string.Join(' ', texts.StopsWait).Replace("\\n", " ", StringComparison.Ordinal);
        Assert.Contains(professor, line, StringComparison.Ordinal);
        Assert.Contains(texts.Town, line, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingTextIsRefused() => Assert.Throws<JsonException>(() => StoryTexts.Load("{\"question\": \"?\"}"u8.ToArray()));

    [Fact]
    public void EveryKantoGymLeaderHasATeam()
    {
        var teams = GymTeam.Read(File.ReadAllText("kanto-teams.party"));
        Assert.Equal(["BLAINE", "BROCK", "ERIKA", "GIOVANNI", "KOGA", "LT_SURGE", "MISTY", "SABRINA"], teams.Select(t => t.Leader).Distinct().Order());
        Assert.Equal(teams.Count, teams.Select(t => t.Name).Distinct().Count());
        Assert.All(teams, team => Assert.InRange(team.Pokemon.Split('\n').Count(line => line.StartsWith("Level:", StringComparison.Ordinal)), 5, 6));
        Assert.Throws<FormatException>(() => GymTeam.Read("=== BROCK ===\n"));
    }
}
