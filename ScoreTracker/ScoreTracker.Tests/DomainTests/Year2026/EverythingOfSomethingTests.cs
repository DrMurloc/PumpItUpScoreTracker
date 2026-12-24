using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class EverythingOfSomethingTests
{
    private static readonly Name[] Titles = Phoenix2TitleList.BuildList().Select(title => title.Name).ToArray();

    private static Chart[] SongsBy(string artist, int songs, string named = "Song")
    {
        return Enumerable.Range(1, songs)
            .Select(i => new ChartBuilder().WithSongName($"{named} {i} by {artist}").WithArtist(artist).Build()).ToArray();
    }

    private static RecapPlayerBuilder Playing(IReadOnlyList<Chart> charts, int plays = 50)
    {
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => charts[i % charts.Count])
            .Select(play => play.Failed()).InSessionsOf(20));
    }

    private static Deed? DoneIn(Achievement2026 achievement, IEnumerable<Chart> charts, RecapPlayer player)
    {
        return achievement.DoneBy(player, new EverybodyBuilder().WithCharts(charts.ToArray()));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(4, 4, 50, true)]
    [InlineData(4, 3, 50, false)]
    [InlineData(3, 3, 50, false)]
    [InlineData(4, 4, 49, false)]
    public void FullDiscographyIsEverySongOfAnArtistWithFourPlayedPassedOrNot(int songs, int played, int plays, bool isHeld)
    {
        var charts = SongsBy("Quree", songs);

        var done = DoneIn(Achievement2026.FullDiscography, charts, Playing(charts.Take(played).ToArray(), plays));

        Assert.Equal(isHeld ? new Deed { Artist = "Quree", Number = songs } : null, done);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void ACutIsTheSameSongASharedSongCountsForEachAndSpellingsAreOneArtist()
    {
        var charts = SongsBy("sakuzyo", 2).Append(new ChartBuilder().WithSongName("Hyperion").WithArtist("Sakuzyo & HyuN"))
            .Append(new ChartBuilder().WithSongName("Hyperion - SHORT CUT -").WithArtist("sakuzyo"))
            .Append(new ChartBuilder().WithSongName("Destr0yer").WithArtist("Unknown"))
            .Select(chart => (Chart)chart).ToArray();

        var done = DoneIn(Achievement2026.FullDiscography, charts,
            Playing(charts.Where(chart => chart.Song.Name != "Hyperion").ToArray()))!;

        Assert.Equal(new Deed { Artist = "sakuzyo", Number = 4 }, done);
        Assert.Null(DoneIn(Achievement2026.FullDiscography, charts,
            Playing(charts.Where(chart => chart.Song.Name != "Destr0yer").ToArray())));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void SongsOfNobodyAreNoDiscography()
    {
        var charts = SongsBy("Unknown", 5);

        Assert.Null(DoneIn(Achievement2026.FullDiscography, charts, Playing(charts)));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void PlaysWithoutADateCountOnlyForSomebodyWithoutAnyThatHaveOne()
    {
        var charts = SongsBy("Quree", 4);
        var typed = AMadeUpYear.Plays(60, i => charts[i % 4]).Select(play => play.WithoutADate()).InSessionsOf(20);

        Assert.NotNull(DoneIn(Achievement2026.FullDiscography, charts, new RecapPlayerBuilder().Played(typed)));
        Assert.Null(DoneIn(Achievement2026.FullDiscography, charts, Playing(charts.Take(3).ToArray()).Played(typed)));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void TheArtistWithTheMostSongsIsToldAndThenTheFirstByName()
    {
        var charts = SongsBy("Aoi", 4).Concat(SongsBy("WyvernP", 5)).Concat(SongsBy("Quree", 5)).ToArray();

        Assert.Equal("Quree", DoneIn(Achievement2026.FullDiscography, charts, Playing(charts))!.Artist!.Value.ToString());
    }

    private static Chart[] ASong(string name, int charts)
    {
        return Enumerable.Range(1, charts).Select(i => new ChartBuilder().WithSongName(name).WithLevel(i + 1)
            .WithType(i == 1 ? ChartType.CoOp : i % 2 == 0 ? ChartType.Single : ChartType.Double).Build()).ToArray();
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(6, 6, true)]
    [InlineData(6, 5, false)]
    [InlineData(5, 5, false)]
    public void TheWholeSongAndDanceIsEveryChartOfASongWithSixCoOpsToo(int charts, int passed, bool isHeld)
    {
        var song = ASong("Morrighan", charts);

        var done = DoneIn(Achievement2026.TheWholeSongAndDance, song, new RecapPlayerBuilder().Passed(song.TakeLast(passed)));

        Assert.Equal(isHeld ? new Achieved(song[^1].Id, charts, null, null) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void ACutIsASongOfItsOwnThereTheMostChartsAreToldAndThenTheFirstByName()
    {
        var charts = ASong("Morrighan", 7).Concat(ASong("Morrighan - SHORT CUT -", 1)).Concat(ASong("Antique Serenade", 7))
            .Concat(ASong("Aoi", 6)).ToArray();
        var player = new RecapPlayerBuilder().Passed(charts.Where(chart => chart.Song.Name != "Morrighan - SHORT CUT -"));

        var done = DoneIn(Achievement2026.TheWholeSongAndDance, charts, player)!;

        Assert.Equal(("Antique Serenade", 7), (done.Chart!.Song.Name.ToString(), done.Number));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(10, 9, true, false)]
    [InlineData(10, 8, false, false)]
    [InlineData(19, 17, false, false)]
    [InlineData(5, 5, true, true)]
    [InlineData(5, 4, false, false)]
    [InlineData(4, 4, false, false)]
    public void CompletionistIsNineTenthsOfAFolderOfFiveAndDoingLampsAllOfIt(int charts, int passed, bool isNearlyDone,
        bool isDone)
    {
        var folder = AMadeUpYear.Charts(charts, 14, ChartType.Double);
        var player = new RecapPlayerBuilder().Passed(folder.Take(passed)).Build();

        var nearlyDone = DoneIn(Achievement2026.Completionist, folder, player);
        var done = DoneIn(Achievement2026.YouKnowPumpItUpDoesntDoLampsRight, folder, player);

        var told = new Deed { Folder = new Folder(ChartType.Double, 14), Number = passed, Of = charts };
        Assert.Equal((isNearlyDone ? told : null, isDone ? told : null), (nearlyDone, done));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void TheFullestFolderIsToldThenTheBiggerOneThenTheHigherLevelAndNoFolderOfCoOps()
    {
        var folders = new[]
        {
            AMadeUpYear.Charts(60, 2, ChartType.CoOp), AMadeUpYear.Charts(40, 9), AMadeUpYear.Charts(20, 10),
            AMadeUpYear.Charts(20, 11), AMadeUpYear.Charts(9, 12)
        };
        var player = new RecapPlayerBuilder().Passed(folders.SelectMany((folder, i) => i == 1 ? folder.Skip(1) : folder))
            .Build();

        Assert.Equal(new Folder(ChartType.Single, 11),
            DoneIn(Achievement2026.Completionist, folders.SelectMany(folder => folder), player)!.Folder);
        Assert.Equal(new Folder(ChartType.Single, 11), DoneIn(Achievement2026.YouKnowPumpItUpDoesntDoLampsRight,
            folders.SelectMany(folder => folder), player)!.Folder);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(20, 2, false, false)]
    [InlineData(20, 3, true, false)]
    [InlineData(20, 10, true, false)]
    [InlineData(20, 11, true, true)]
    public void FriendsAreMoreThanATenthOfTheCoOpsForTwoAndMagicMoreThanHalf(int coOps, int passed, bool isFriends,
        bool isMagic)
    {
        var forTwo = AMadeUpYear.Charts(coOps, 2, ChartType.CoOp);
        var forThree = AMadeUpYear.Charts(coOps, 3, ChartType.CoOp);
        var player = new RecapPlayerBuilder().Passed(forTwo.Take(passed)).Passed(forThree).Build();

        var friends = DoneIn(Achievement2026.ClearlyHasFriends, forTwo, player);
        var magic = DoneIn(Achievement2026.FriendshipIsMagic, forTwo, player);

        var told = new Deed { Number = passed, Of = coOps };
        Assert.Equal((isFriends ? told : null, isMagic ? told : null), (friends, magic));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-001")]
    [InlineData("2027-01-01", true)]
    [InlineData("2026-12-31", false)]
    public void ChartsThatComeAfterTheYearTakeNothingAway(string addedOn, bool isHeld)
    {
        ChartBuilder New(int level, ChartType type = ChartType.Single)
        {
            return new ChartBuilder().WithLevel(level).WithType(type).WithAddedIn("1.04.0", DateOnly.Parse(addedOn));
        }

        var song = ASong("Morrighan", 6);
        var songs = SongsBy("Quree", 4);
        var folder = AMadeUpYear.Charts(5, 14, ChartType.Double);
        var hardSingles = AMadeUpYear.Charts(7, 24);
        var added = new Chart[]
        {
            New(20).WithSongName("Morrighan"), New(20).WithSongName("Dement").WithArtist("Quree"),
            New(14, ChartType.Double), New(24), New(2, ChartType.CoOp)
        };
        var player = Playing(songs).Passed(song).Passed(folder).Passed(hardSingles.Take(2), 910_000).Build();

        var done = AMadeUpYear.AchievementsOf(player, new EverybodyBuilder().WithCharts(song.Concat(songs).Concat(folder)
            .Concat(hardSingles).Concat(added).ToArray()));

        Assert.All(new[]
        {
            Achievement2026.TheWholeSongAndDance, Achievement2026.FullDiscography, Achievement2026.Completionist,
            Achievement2026.YouKnowPumpItUpDoesntDoLampsRight, Achievement2026.FriendshipIsMagic,
            Achievement2026.GrandMashter
        }, achievement => Assert.Equal(isHeld, done.ContainsKey(achievement)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(67, false, false)]
    [InlineData(68, true, false)]
    [InlineData(136, true, false)]
    [InlineData(137, true, true)]
    public void ATitleHunterHoldsAQuarterOfThe272TitlesAndLeavingSomeTakesMoreThanHalf(int titles, bool isAHunter,
        bool hasMoreThanHalf)
    {
        var player = new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(1, 9)).Holding(Titles.Take(titles)).Build();

        var hunter = Achievement2026.TitleHunter.DoneBy(player);
        var more = Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs.DoneBy(player);

        var told = new Deed { Number = titles, Of = 272 };
        Assert.Equal((isAHunter ? told : null, hasMoreThanHalf ? told : null), (hunter, more));
    }

    private static RecapPlayer Titled(params Name[] titles)
    {
        return new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(1, 9)).Holding(titles);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-007")]
    [InlineData(100, 1, true)]
    [InlineData(99, 1, false)]
    [InlineData(200, 2, true)]
    [InlineData(199, 2, false)]
    public void ASpecialSnowflakeHoldsATitleFewerThanOneInAHundredDo(int others, int holders, bool isHeld)
    {
        var titled = Enumerable.Range(0, others).Select(i => i < holders - 1 ? Titled("DRILL", "BEGINNER") : Titled("BEGINNER"))
            .Append(new RecapPlayerBuilder().Passed(AMadeUpYear.Charts(1, 9)))
            .Append(new RecapPlayerBuilder().Holding(new Name[] { "DRILL" }).Passed(AMadeUpYear.Charts(1, 9)[0], mix: MixEnum.Phoenix))
            .ToArray();

        var done = Achievement2026.SpecialSnowflake.DoneBy(Titled("BEGINNER", "DRILL"), titled);

        Assert.Equal(isHeld ? new Deed { Title = "DRILL", Number = holders, Of = others + 1 } : null, done);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    public void TheRarestTitleIsToldAndThenTheFirstByName()
    {
        var others = Enumerable.Range(0, 500).Select(i => i < 2 ? Titled("A RARE ONE") : Titled("BEGINNER")).ToArray();

        Assert.Equal("RARER", Achievement2026.SpecialSnowflake
            .DoneBy(Titled("A RARE ONE", "THE RAREST", "RARER"), others)!.Title!.Value.ToString());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    [Trait("Verifies", "DECK-010")]
    public void ASecondAccountIsNoOtherHolderOfATitle()
    {
        var first = Titled("DRILL");
        var others = Enumerable.Range(0, 100).Select(_ => Titled("BEGINNER")).ToArray();
        RecapPlayer second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id).Passed(AMadeUpYear.Charts(1, 9))
            .Holding(new Name[] { "DRILL" });

        var told = new Deed { Title = "DRILL", Number = 1, Of = 101 };
        Assert.Equal(told, Achievement2026.SpecialSnowflake.DoneBy(first, others.Append(second).ToArray()));
        Assert.Equal(told, Achievement2026.SpecialSnowflake.DoneBy(second, others.Append(first).ToArray()));
    }
}
