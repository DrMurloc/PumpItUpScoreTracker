using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartListOverMixesTests : FilterHandlerTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();

    public ChartListOverMixesTests()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Name, Name>());
        Scores.Setup(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Scores.Setup(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-020")]
    [InlineData("All", "Adios Infinity S12, Bee Phoenix S19, Crazy Prex3 S9, Pick XX S17, Slam Phoenix2 S21")]
    [InlineData("Prime2, XX", "Bee XX S18, Pick XX S17, Slam XX S17")]
    [InlineData("Infinity, Prime2", "Adios Infinity S12, Pick Prime2 S16")]
    [InlineData("Infinity, Prex3", "Adios Infinity S12, Crazy Prex3 S9, Slam Prex3 S7")]
    public async Task EachChartStandsOnceAsItIsOnTheNewestMixLookedAt(string mixes, string charts)
    {
        SeedFiveLives();

        var list = await List(Named(mixes), sort: ChartSearchSort.Name);

        Assert.Equal(charts, string.Join(", ", list.Charts.Select(on => $"{on.Chart.Song.Name} {on.Chart.Mix} S{on.Chart.Level}")));
        Assert.Equal(list.Count, list.Ids.Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    public async Task WhatACardSaysIsOfTheMixItsReadOn()
    {
        var slam = ALife("Slam", (MixEnum.XX, 17), (MixEnum.Phoenix2, 21));
        slam[0] = slam[0] with { NoteCount = 700, AddedIn = new VersionStamp(MixEnum.XX, "2.08.0", null, 10) };
        slam[1] = slam[1] with { NoteCount = 900, AddedIn = new VersionStamp(MixEnum.Phoenix2, "1.03.0", null, 10) };
        Seed(slam);
        Ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartDifficultyRatingRecord(slam[0].Id, 17.4, 9, .2)]);
        ScoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [slam[0].Id] = 21.6 });
        SeedTiers(MixEnum.Phoenix2, "Pass Count", (slam[1], TierListCategory.Hard));
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartScoreAggregate(slam[0].Id, 41)]);

        var now = (await List(EveryMix, sort: ChartSearchSort.Popularity)).Charts.Single();
        var then = (await List([MixEnum.XX, MixEnum.Prime], sort: ChartSearchSort.Popularity)).Charts.Single();

        Assert.Equal((900, "1.03.0", TierListCategory.Hard, 21.6, null, 41),
            (now.Chart.NoteCount, now.Chart.AddedIn!.Version, now.PassDifficulty, now.ScoringLevel, now.CommunityVoteRating, now.ScoreCount));
        Assert.Equal((700, "2.08.0", null, null, 17.4, 0),
            (then.Chart.NoteCount, then.Chart.AddedIn!.Version, then.PassDifficulty, then.ScoringLevel, then.CommunityVoteRating, then.ScoreCount));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-006")]
    [InlineData("All", "Crazy 9, Slam 5, Pick 3, Adios 0, Bee 0")]
    [InlineData("XX", "Slam 4, Pick 3, Bee 0")]
    public async Task ByPopularityALetterCountsOnAMixThatHasThemAndInNoFile(string mixes, string players)
    {
        SeedFiveLives();
        var ids = (await List(EveryMix)).Charts.ToDictionary(chart => chart.Chart.Song.Name.ToString(), chart => chart.Chart.Id);
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(Counts(("Slam", 5)));
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Counts(("Slam", 5)));
        Scores.Setup(s => s.GetLegacyPlayerCounts(MixEnum.Prex3, It.IsAny<CancellationToken>())).ReturnsAsync(Counts(("Crazy", 9), ("Slam", 1)));
        Scores.Setup(s => s.GetLegacyPlayerCounts(MixEnum.XX, It.IsAny<CancellationToken>())).ReturnsAsync(Counts(("Pick", 3), ("Slam", 4)));

        var list = await List(Named(mixes), sort: ChartSearchSort.Popularity);
        var file = await List(Named(mixes), sort: ChartSearchSort.Popularity, how: query => query with { Page = null, IncludeScoreCounts = true });

        Assert.Equal(players, string.Join(", ", list.Charts.Select(chart => $"{chart.Chart.Song.Name} {chart.ScoreCount}")));
        Assert.All(file.Charts.Where(chart => chart.Chart.Mix.UsesLegacyScoring()), chart => Assert.Equal(0, chart.ScoreCount));
        Scores.Verify(s => s.GetLegacyPlayerCounts(MixEnum.XX, It.IsAny<CancellationToken>()), Times.Once);

        ChartScoreAggregate[] Counts(params (string Song, int Players)[] counts) => counts.Select(count => new ChartScoreAggregate(ids[count.Song], count.Players)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    public async Task ACardHasEveryMixItsChartWasOnWithThePlayersBestOnEach()
    {
        SeedFiveLives();

        var slam = (await List([MixEnum.Prime2, MixEnum.XX], filter: "song = 'Slam'", userId: PlayerOne)).Charts.Single();

        Assert.Equal([(MixEnum.Prex3, 7, LegacySlot.Hard, "F, broken"), (MixEnum.XX, 17, null, "S"), (MixEnum.Phoenix, 19, null, "960000"), (MixEnum.Phoenix2, 21, null, "none")],
            slam.Life.Select(on => (on.Mix, on.Level, on.Slot, Said(on.My))));
        Assert.Empty((await List([MixEnum.XX], filter: "song = 'Slam'", userId: PlayerOne)).Charts.Single().Life);
        Assert.All((await List(EveryMix)).Charts.SelectMany(chart => chart.Life), on => Assert.Null(on.My));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-021")]
    [InlineData("All", "Slam", "none", "Phoenix 960000")]
    [InlineData("All", "Bee", "900000, broken", "")]
    [InlineData("All", "Pick", "none", "Prime2 A")]
    [InlineData("All", "Crazy", "none", "")]
    [InlineData("Prex3, XX", "Slam", "S", "")]
    [InlineData("Infinity, Prime2", "Pick", "A", "")]
    [InlineData("Phoenix2", "Slam", "none", "")]
    public async Task TheScoreIsTheOneOnThatMixAndWithNoneThereTheNewestFromElsewhereStandsBeside(string mixes, string song, string here, string elsewhere)
    {
        SeedFiveLives();

        var chart = (await List(Named(mixes), filter: $"song = '{song}'", userId: PlayerOne)).Charts.Single();

        Assert.Equal((here, elsewhere), (Said(chart.My), chart.Elsewhere is { } other ? $"{other.Mix} {Said(other.My)}" : ""));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-021")]
    public async Task ABorderKnowsAPassOnTheMixItsReadOnFromOneElsewhere()
    {
        SeedFiveLives();

        var theirs = await new GetPlayersChartsHandler(Facts()).Handle(new GetPlayersChartsQuery(EveryMix, PlayerOne), CancellationToken.None);
        var names = (await List(EveryMix)).Charts.ToDictionary(on => on.Chart.Id, on => on.Chart.Song.Name.ToString());

        Assert.Empty(theirs.Passed);
        Assert.Equal(["Bee"], theirs.Played.Select(chart => names[chart]));
        Assert.Equal(["Pick", "Slam"], theirs.PassedOnSomeMix.Select(chart => names[chart]).Order());
    }

    [Theory]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("All", "version = '1.03.0' and onMix = 'Phoenix 2'", "change = 'Uprated' and onMix = 'Phoenix 2' and onMix = 'Phoenix'", "change = 'Downrated' and onMix = 'Phoenix 2'", "passedOn = none", "passedOn <> none")]
    [InlineData("Phoenix2, XX, Rise", "version = '1.03.0' and onMix = 'Phoenix 2'", "change = 'Uprated' and onMix = 'Phoenix 2' and onMix = 'Phoenix'", "change = 'Downrated' and onMix = 'Phoenix 2'", "passedOn notin ('XX', 'Phoenix 2', 'Rise')", "passedOn in ('XX', 'Phoenix 2', 'Rise')")]
    [InlineData("Pro2, Rise, Infinity", "change = 'Uprated' and onMix = 'Rise'", "change = 'Downrated' and onMix = 'Rise'", "passedOn notin ('Rise', 'Infinity')", "passedOn in ('Rise', 'Infinity')")]
    [InlineData("Phoenix2", "version = '1.03.0'", "change = 'Uprated' and onMix = 'Phoenix'", "change = 'Downrated'", "passed = false", "passed = true")]
    [InlineData("Pro2, Pro")]
    [InlineData("Pro2")]
    [InlineData("Pro")]
    public async Task TheQuickFiltersAskAboutTheNewestOfTheMainLineAndAboutAPassOnAnyOfThem(string mixes, params string[] written)
    {
        SeedQuickFilters();

        var quick = (await List(Named(mixes), userId: PlayerOne)).QuickFilters;

        Assert.Equal(written, quick.Select(each => each.Filter));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("", 1, 1, 1, 3, 3)]
    [InlineData("passedOn = none", 1, 0, 1, 3, 3)]
    public async Task AQuickFiltersNumberIsWhatItsPressListsOverTheMixesLookedAt(string filter, params int[] numbers)
    {
        SeedQuickFilters();

        var list = await List(EveryMix, filter: filter, userId: PlayerOne);

        Assert.Equal(numbers, list.QuickFilters.Select(each => each.Count));
        foreach (var quick in list.QuickFilters.Where(each => !each.IsOn))
            Assert.Equal(quick.Count, (await List(EveryMix, filter: quick.Filter, userId: PlayerOne)).Count);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("All", "passedOn = none", "NotPassed")]
    [InlineData("All", "onMix = 'Phoenix 2' and level > 5 and change = 'Downrated'", "Downrated")]
    [InlineData("All", "change = 'Downrated'", "")]
    [InlineData("All", "passed = false", "")]
    [InlineData("Phoenix2, XX", "passedOn in ('Phoenix 2', 'XX')", "Passed")]
    [InlineData("Phoenix2, XX", "passedOn in ('Phoenix 2', 'XX', 'Phoenix')", "")]
    [InlineData("All", "version = '1.03.0' and onMix = 'Phoenix 2' and change = 'Uprated' and onMix = 'Phoenix'", "Uprated")]
    public async Task AQuickFilterIsLitWhenAllItWouldWriteIsInTheFilter(string mixes, string filter, string lit)
    {
        SeedQuickFilters();

        var quick = (await List(Named(mixes), filter: filter, userId: PlayerOne)).QuickFilters;

        Assert.Equal(lit, string.Join(", ", quick.Where(each => each.IsOn).Select(each => each.Kind)));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("Phoenix2", "passed = false", "All", "passedOn = none")]
    [InlineData("All", "passedOn = none and level > 5", "Phoenix2", "level > 5 and passed = false")]
    [InlineData("Phoenix2", "not passed and version = '1.01'", "Prime2, XX", "version = '1.01' and passedOn notin ('Prime 2', 'XX')")]
    [InlineData("Prime2, XX", "passedOn in ('Prime 2', 'XX')", "All", "passedOn <> none")]
    [InlineData("All", "change = 'Uprated' and onMix = 'Phoenix 2' and onMix = 'Phoenix' and passedOn <> none", "XX", "change = 'Uprated' and passed = true")]
    [InlineData("All", "level > 5 and version = '1.03.0' and onMix = 'Phoenix 2'", "FirstDanceFloor", "level > 5")]
    [InlineData("Phoenix2", "level = S20 or passed = false", "All", "level = S20 or passed = false")]
    [InlineData("Phoenix2", "passed = false and level = S20 or level = S21", "All", "passed = false and level = S20 or level = S21")]
    [InlineData("All", "passed = false and song = bee", "Phoenix2", "passed = false and song = bee")]
    [InlineData("XX", "passed = true and song = bee", "Phoenix2", "passed = true and song = bee")]
    [InlineData("XX", "", "All", "")]
    public async Task AQuickFilterThatsOnGoesAlongToOtherMixesAndTheRestStaysAsTyped(string from, string filter, string to, string there)
    {
        SeedQuickFilters();

        var list = await List(Named(to), filter: filter, userId: PlayerOne, how: query => query with { FilterIsFrom = Named(from) });

        Assert.Equal(there, list.Filter);
        Assert.Equal((await List(Named(to), filter: there, userId: PlayerOne)).Ids, list.Ids);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("All", "passedOn = none and level > 5", "Phoenix2", false)]
    [InlineData("All", "change = 'Uprated' and onMix = 'Phoenix 2' and onMix = 'Phoenix' and passedOn <> none", "XX", false)]
    [InlineData("All", "version = '1.03.0' and onMix = 'Phoenix 2'", "FirstDanceFloor", true)]
    [InlineData("All", "version = '1.03.0'", "Phoenix2", true)]
    [InlineData("All", "level > 5", "FirstDanceFloor", false)]
    public async Task TheAnswerSaysWhetherOtherQuickFiltersAreOnSinceOnlyThenTheNumbersOfTheMixesChange(string from, string filter, string to, bool hasOthersOn)
    {
        SeedQuickFilters();

        var list = await List(Named(to), filter: filter, userId: PlayerOne, how: query => query with { FilterIsFrom = Named(from) });

        var songs = await SongListHandler().Handle(new GetSongListQuery(Named(to), PlayerOne, MixEnum.Phoenix2) { Filter = filter, FilterIsFrom = Named(from) }, CancellationToken.None);

        Assert.Equal((hasOthersOn, hasOthersOn, list.Filter), (list.HasOtherQuickFiltersOn, songs.HasOtherQuickFiltersOn, songs.Filter));
        if (!hasOthersOn) Assert.Equal(Said((await Numbers(Named(from), null, filter, PlayerOne)).Charts), Said((await Numbers(Named(to), null, list.Filter, PlayerOne)).Charts));
        else Assert.NotEqual(Said((await Numbers(Named(from), null, filter, PlayerOne)).Charts), Said((await Numbers(Named(to), null, list.Filter, PlayerOne)).Charts));
        Assert.False((await List(Named(to), filter: list.Filter, userId: PlayerOne)).HasOtherQuickFiltersOn);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-022")]
    public async Task AFilterAboutAPlayerWhoIsntThereStaysAsItWasSent()
    {
        SeedQuickFilters();

        var list = await List(EveryMix, filter: "passed = false", how: query => query with { FilterIsFrom = [MixEnum.Phoenix2] });

        Assert.Equal(("passed = false", 6, "passed"), (list.Filter, list.Count, list.LeftOut.Single().Field));
        Assert.DoesNotContain(list.QuickFilters, quick => quick.Kind is QuickFilterKind.Passed or QuickFilterKind.NotPassed);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-024")]
    [InlineData(ChartSearchSort.MixesItStoodOn, "Slam S21, Bee S19, Pick S17, Adios S12, Crazy S9", "Adios S12, Crazy S9, Bee S19, Pick S17, Slam S21")]
    [InlineData(ChartSearchSort.LevelChanges, "Slam S21, Bee S19, Pick S17, Adios S12, Crazy S9", "Bee S19, Pick S17, Slam S21, Adios S12, Crazy S9")]
    [InlineData(ChartSearchSort.Level, "Slam S21, Bee S19, Pick S17, Adios S12, Crazy S9", "Adios S12, Pick S17, Bee S19, Slam S21, Crazy S9")]
    [InlineData(ChartSearchSort.MyGrade, "Slam S21, Bee S19, Pick S17, Adios S12, Crazy S9", "Pick S17, Bee S19, Slam S21, Adios S12, Crazy S9")]
    [InlineData(ChartSearchSort.YoursFirst, "Slam S21, Bee S19, Pick S17, Adios S12, Crazy S9", "Pick S17, Bee S19, Slam S21, Adios S12, Crazy S9")]
    public async Task OverAllMixesEachSortRunsItsOwnWayFirstAndWhatHasntTheFactComesLast(ChartSearchSort sort, string first, string turned)
    {
        SeedFiveLives();

        Assert.Equal(first, Said(await List(EveryMix, sort: sort, userId: PlayerOne)));
        Assert.Equal(turned, Said(await List(EveryMix, sort: sort, userId: PlayerOne, how: query => query with { IsTurnedRound = true })));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-024")]
    [InlineData(ChartSearchSort.MixesItStoodOn)]
    [InlineData(ChartSearchSort.LevelChanges)]
    public async Task ASortThatNeedsSeveralMixesIsTheUsualOneOnOne(ChartSearchSort sort)
    {
        Seed(AChart("Ash", 20), AChart("Birch", 22));

        Assert.Equal("Birch S22, Ash S20", Said(await List([MixEnum.Phoenix2], sort: sort)));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-024")]
    [InlineData("All", ChartSearchSort.Level, 1)]
    [InlineData("All", ChartSearchSort.MixesItStoodOn, 0)]
    [InlineData("Premiere3, Prex3", ChartSearchSort.Level, 0)]
    [InlineData("Prex3", ChartSearchSort.Level, 0)]
    [InlineData("XX, Phoenix2", ChartSearchSort.Level, 0)]
    public async Task SortedByLevelTheChartsFromBeforeExceedStandInAPartOfTheirOwn(string mixes, ChartSearchSort sort, int apart)
    {
        SeedFiveLives();

        Assert.Equal(apart, (await List(Named(mixes), sort: sort)).CountBeforeExceed);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-024")]
    public async Task OnOneMixFromBeforeExceedTheLevelsNumberSorts()
    {
        SeedFiveLives();

        Assert.Equal("Crazy S9, Slam S7", Said(await List([MixEnum.Prex3])));
        Assert.Equal("Crazy S9, Slam S7", Said(await List([MixEnum.Premiere3, MixEnum.Prex3])));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-023")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData("All", "", "", "Prex3 2, Prime2 1, XX 3, Phoenix 2, Phoenix2 1, Infinity 1", "Prex3 0, Prime2 1, XX 1, Phoenix 1")]
    [InlineData("All", "s", "level >= S17", "Prex3 0, Prime2 0, XX 1, Phoenix 1, Phoenix2 1, Infinity 0", "XX 1, Phoenix 1")]
    [InlineData("XX", "s7", "", "Prex3 1, Prime2 0, XX 0, Phoenix 0, Phoenix2 0, Infinity 0", "Prex3 0")]
    [InlineData("All", "", "passedOn = none", "Prex3 2, Prime2 0, XX 2, Phoenix 1, Phoenix2 1, Infinity 1", "Prex3 0, Phoenix 0")]
    [InlineData("All", "", "level = S17 and pas", "Prex3 0, Prime2 0, XX 2, Phoenix 0, Phoenix2 0, Infinity 0", "XX 1")]
    [InlineData("All", "", "mkae = 5", "Prex3 0, Prime2 0, XX 0, Phoenix 0, Phoenix2 0, Infinity 0", "")]
    public async Task EachMixsNumberIsWhatAPressOnItListsAndHowManyOfThemThePlayerPassedThere(string looked, string text, string filter,
        string numbers, string passed)
    {
        SeedFiveLives();

        var answer = await Numbers(Named(looked), text, filter, PlayerOne);

        Assert.Equal(numbers, Said(answer.Charts));
        Assert.Equal(passed, Said(answer.Passed!));
        foreach (var (mix, number) in answer.Charts)
            Assert.Equal(number, (await List([mix], text: text, filter: filter, userId: PlayerOne, how: query => query with { FilterIsFrom = Named(looked) })).Count);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-023")]
    public async Task ForNobodyAMixHasItsNumberAlone()
    {
        SeedFiveLives();

        var answer = await Numbers(EveryMix, null, "passed = true", userId: null);

        Assert.Equal(("Prex3 2, Prime2 1, XX 3, Phoenix 2, Phoenix2 1, Infinity 1", null), (Said(answer.Charts), answer.Passed));
        Assert.Empty((await Numbers(EveryMix, null, null, PlayerTwo)).Passed!);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    public async Task OnOneMixNobodyWaitsForTheOthersNorAsksWhatAPlayerDidThere()
    {
        SeedFiveLives();

        var list = await List([MixEnum.Phoenix2], filter: "passed = false", sort: ChartSearchSort.MyGrade, userId: PlayerOne);

        Assert.Equal((1, 0), (list.Count, TimesEveryMixWasLaidOut));
        Scores.Verify(s => s.GetLegacyBests(It.IsAny<IReadOnlyCollection<MixEnum>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        Scores.Verify(s => s.GetBestScores(It.Is<MixEnum>(mix => mix != MixEnum.Phoenix2), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        TierLists.Verify(t => t.GetAllEntries(It.Is<MixEnum>(mix => mix != MixEnum.Phoenix2), It.IsAny<Name>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void SeedFiveLives()
    {
        var slam = ALife("Slam", (MixEnum.Prex3, 7), (MixEnum.XX, 17), (MixEnum.Phoenix, 19), (MixEnum.Phoenix2, 21));
        slam[0] = slam[0] with { Slot = LegacySlot.Hard };
        var pick = ALife("Pick", (MixEnum.Prime2, 16), (MixEnum.XX, 17));
        var bee = ALife("Bee", (MixEnum.XX, 18), (MixEnum.Phoenix, 19));
        var crazy = AChart("Crazy", 9, MixEnum.Prex3, chart => chart.WithSlot(LegacySlot.Crazy));
        Seed([..slam, ..pick, ..bee, AChart("Adios", 12, MixEnum.Infinity), crazy, AChart("Ghost", 20, more: chart => chart.AsGhost())]);
        SeedLetters(MixEnum.Prex3, (slam[0], ALetter(XXLetterGrade.F, isBroken: true)));
        SeedLetters(MixEnum.Prime2, (pick[0], ALetter(XXLetterGrade.A)));
        SeedLetters(MixEnum.XX, (slam[1], ALetter(XXLetterGrade.S)));
        SeedBests(MixEnum.Phoenix, PlayerOne, ABest(slam[2], 960_000), ABest(bee[1], 900_000, isBroken: true));
    }

    private void SeedQuickFilters()
    {
        var up = ALife("Up", (MixEnum.Phoenix, 20), (MixEnum.Phoenix2, 21));
        var upSinceXx = ALife("Up since XX", (MixEnum.XX, 20), (MixEnum.Phoenix2, 21));
        var down = ALife("Down", (MixEnum.Phoenix, 20), (MixEnum.Phoenix2, 19));
        var still = ALife("Still", (MixEnum.Phoenix, 18), (MixEnum.Phoenix2, 18), (MixEnum.Rise, 18));
        var old = ALife("Old", (MixEnum.Infinity, 15), (MixEnum.Prime2, 15), (MixEnum.XX, 16));
        var bamboo = AChart("Bamboo", 19, more: chart => chart.WithAddedIn("1.03.0", new DateOnly(2026, 11, 24), 40));
        up[1] = up[1] with { AddedIn = new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10) };
        Seed([..up, ..upSinceXx, ..down, ..still, ..old, bamboo]);
        SeedBests(MixEnum.Phoenix2, PlayerOne, ABest(still[1], 990_000), ABest(down[1], 900_000, isBroken: true));
        SeedBests(MixEnum.Phoenix, PlayerOne, ABest(up[0], 990_000));
        SeedLetters(MixEnum.Prime2, (old[1], ALetter(XXLetterGrade.S)));
    }

    private Task<ChartListPage> List(IReadOnlyCollection<MixEnum> mixes, string? text = null, string? filter = null,
        ChartSearchSort? sort = null, Guid? userId = null, Func<GetChartListQuery, GetChartListQuery>? how = null)
    {
        var query = new GetChartListQuery(mixes, userId) { Text = text, Filter = filter, Sort = sort };
        return ListHandler().Handle(how?.Invoke(query) ?? query, CancellationToken.None);
    }

    private Task<MixNumbers> Numbers(IReadOnlyCollection<MixEnum> mixes, string? text, string? filter, Guid? userId)
    {
        return NumbersHandler().Handle(new GetMixNumbersQuery(mixes, userId) { Text = text, Filter = filter }, CancellationToken.None);
    }

    private static MixEnum[] Named(string mixes)
    {
        return mixes == "All" ? EveryMix : mixes.Split(", ").Select(Enum.Parse<MixEnum>).ToArray();
    }

    private static string Said(ChartListPage list)
    {
        return string.Join(", ", list.Charts.Select(chart => $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}"));
    }

    private static string Said(IReadOnlyDictionary<MixEnum, int> numbers)
    {
        return string.Join(", ", numbers.OrderBy(mix => mix.Key.IsBesideTheMainLine()).ThenBy(mix => mix.Key.DisplayOrder())
            .Select(mix => $"{mix.Key} {mix.Value}"));
    }

    private static string Said(ChartSearchMyState? best)
    {
        return best == null ? "none" : $"{best.LegacyGrade?.ToString() ?? $"{best.PhoenixScore}"}{(best.IsBroken ? ", broken" : "")}";
    }

    private static Chart[] ALife(string song, params (MixEnum Mix, int Level)[] on)
    {
        var chart = AChart(song, on[0].Level, on[0].Mix);
        return on.Select(each => chart with { Mix = each.Mix, Level = each.Level }).ToArray();
    }

    private static RecordedPhoenixScore ABest(Chart chart, int score, bool isBroken = false)
    {
        return new RecordedPhoenixScore(chart.Id, score, null, isBroken, Morning);
    }

    private static XXChartAttempt ALetter(XXLetterGrade letter, bool isBroken = false)
    {
        return new XXChartAttempt(letter, isBroken, null, Morning);
    }
}
