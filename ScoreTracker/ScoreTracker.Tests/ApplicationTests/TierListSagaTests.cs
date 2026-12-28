using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Commands;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Application.Queries;
using ScoreTracker.Application.Handlers;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class TierListSagaTests
{
    [Fact]
    public async Task ChartDifficultyUpdatedSavesNothingWhenNoChartsExist()
    {
        var tierLists = new Mock<ITierListRepository>();
        var saga = BuildSaga(tierLists: tierLists);

        await saga.Consume(BuildContext(new ChartDifficultyUpdatedEvent(ChartType.Single, 15)));

        tierLists.Verify(t => t.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<SongTierListEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ChartDifficultyUpdatedSkipsChartsThatHaveNoRating()
    {
        var ratedChart = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var unratedChart = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var charts = ChartsMockReturning(level: 15, type: ChartType.Single, new[] { ratedChart, unratedChart });
        var ratings = RatingsMockReturning(new[] { Rating(ratedChart.Id, difficulty: 15.5) });
        var tierLists = new Mock<ITierListRepository>();
        var saga = BuildSaga(charts: charts, chartRatings: ratings, tierLists: tierLists);

        await saga.Consume(BuildContext(new ChartDifficultyUpdatedEvent(ChartType.Single, 15)));

        tierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix,
            It.Is<SongTierListEntry>(e => e.ChartId == ratedChart.Id), It.IsAny<CancellationToken>()),
            Times.Once);
        tierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix,
            It.Is<SongTierListEntry>(e => e.ChartId == unratedChart.Id), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(14.0, TierListCategory.Overrated)]
    [InlineData(15.0, TierListCategory.VeryEasy)]
    [InlineData(15.25, TierListCategory.Easy)]
    [InlineData(15.5, TierListCategory.Medium)]
    [InlineData(15.75, TierListCategory.Hard)]
    [InlineData(16.0, TierListCategory.VeryHard)]
    [InlineData(16.5, TierListCategory.Underrated)]
    public async Task ChartDifficultyUpdatedAssignsCategoryFromDifficultyDelta(
        double ratingDifficulty, TierListCategory expected)
    {
        var chart = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var charts = ChartsMockReturning(level: 15, type: ChartType.Single, new[] { chart });
        var ratings = RatingsMockReturning(new[] { Rating(chart.Id, difficulty: ratingDifficulty) });
        var tierLists = new Mock<ITierListRepository>();
        var saga = BuildSaga(charts: charts, chartRatings: ratings, tierLists: tierLists);

        await saga.Consume(BuildContext(new ChartDifficultyUpdatedEvent(ChartType.Single, 15)));

        tierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix,
            It.Is<SongTierListEntry>(e => e.ChartId == chart.Id && e.Category == expected),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChartDifficultyUpdatedAssignsContiguousAscendingOrderStartingAtZero()
    {
        var c1 = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var c2 = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var c3 = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var charts = ChartsMockReturning(level: 15, type: ChartType.Single, new[] { c1, c2, c3 });
        var ratings = RatingsMockReturning(new[]
        {
            Rating(c1.Id, difficulty: 15.5),
            Rating(c2.Id, difficulty: 15.5),
            Rating(c3.Id, difficulty: 15.5)
        });
        var saved = new List<SongTierListEntry>();
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<SongTierListEntry>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, SongTierListEntry, CancellationToken>((_, e, _) => saved.Add(e));
        var saga = BuildSaga(charts: charts, chartRatings: ratings, tierLists: tierLists);

        await saga.Consume(BuildContext(new ChartDifficultyUpdatedEvent(ChartType.Single, 15)));

        Assert.Equal(new[] { 0, 1, 2 }, saved.Select(e => e.Order).ToArray());
    }

    [Fact]
    public async Task ChartDifficultyUpdatedSavesEntriesUnderDifficultyTierList()
    {
        var chart = new ChartBuilder().WithLevel(15).Build();
        var charts = ChartsMockReturning(level: 15, type: ChartType.Single, new[] { chart });
        var ratings = RatingsMockReturning(new[] { Rating(chart.Id, difficulty: 15.5) });
        var tierLists = new Mock<ITierListRepository>();
        var saga = BuildSaga(charts: charts, chartRatings: ratings, tierLists: tierLists);

        await saga.Consume(BuildContext(new ChartDifficultyUpdatedEvent(ChartType.Single, 15)));

        tierLists.Verify(t => t.SaveEntry(MixEnum.Phoenix,
            It.Is<SongTierListEntry>(e => (string)e.TierListName == "Difficulty"),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task RelativeTierListReturnsEmptyWhenUserHasNoMatchingScores()
    {
        var charts = ChartsMockReturning(level: 15, type: ChartType.Single,
            new[] { new ChartBuilder().WithLevel(15).Build() });
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = await saga.Handle(
            new GetMyRelativeTierListQuery(ChartType.Single, DifficultyLevel.From(15), Guid.NewGuid()),
            CancellationToken.None);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(15, "Scores")]
    [InlineData(23, "Scores")]
    [InlineData(24, "Official Scores")]
    [InlineData(28, "Official Scores")]
    public async Task RelativeTierListChoosesTierListNameByLevel(int level, string expectedListName)
    {
        var chart = new ChartBuilder().WithLevel(level).Build();
        var charts = ChartsMockReturning(level: level, type: ChartType.Single, new[] { chart });
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(chart.Id, 950000, PhoenixPlate.SuperbGame, false,
                    new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))
            });
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.GetAllEntries(MixEnum.Phoenix, It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SongTierListEntry>());
        var saga = BuildSaga(charts: charts, scores: scores, tierLists: tierLists);

        await saga.Handle(
            new GetMyRelativeTierListQuery(ChartType.Single, DifficultyLevel.From(level), Guid.NewGuid()),
            CancellationToken.None);

        tierLists.Verify(t => t.GetAllEntries(MixEnum.Phoenix,
            It.Is<Name>(n => (string)n == expectedListName), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, 25, "Official Scores")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, 23, "Scores")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, 25, "Scores")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, 28, "Scores")]
    [InlineData(MixEnum.RiseArcade, ChartType.Double, 25, "Scores")]
    [Trait("Verifies", "SUGGEST-011")]
    public async Task RelativeTierListReadsTheOfficialListOnlyWhereTheMixHasOfficialBoards(MixEnum mix,
        ChartType type, int level, string listItReads)
    {
        var weak = new ChartBuilder().WithMix(mix).WithType(type).WithLevel(level).Build();
        var strong = Enumerable.Range(0, 5)
            .Select(_ => new ChartBuilder().WithMix(mix).WithType(type).WithLevel(level).Build()).ToArray();
        var folder = strong.Append(weak).ToArray();
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(mix, DifficultyLevel.From(level), type, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(folder);
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestScores(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(folder.Select(c => new RecordedPhoenixScore(c.Id, c == weak ? 850_000 : 970_000,
                PhoenixPlate.SuperbGame, false, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).ToArray());
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.GetAllEntries(mix, It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Name list, CancellationToken _) => (string)list == listItReads
                ? folder.Select(c => new SongTierListEntry(list, c.Id, TierListCategory.Medium, 0)).ToArray()
                : Array.Empty<SongTierListEntry>());
        var saga = BuildSaga(charts: charts, scores: scores, tierLists: tierLists);

        var result = await saga.Handle(
            new GetMyRelativeTierListQuery(type, DifficultyLevel.From(level), Guid.NewGuid(), mix),
            CancellationToken.None);

        Assert.Equal(TierListCategory.Underrated, result.Single(e => e.ChartId == weak.Id).Category);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(27, true)]
    [InlineData(28, true)]
    [InlineData(29, true)]
    [InlineData(9, false)]
    [Trait("Verifies", "CTIER-012")]
    public async Task ProcessPassTierListIteratesLevelsTenThroughTwentyNineInclusive(int level, bool expected)
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPgUsers(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid UserId, Guid ChartId)>());
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<ChartType>(),
                It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        scores.Setup(s => s.GetActiveUserIds(MixEnum.Phoenix, It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.GetUsersOnLevel(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        var saga = BuildSaga(charts: charts, scores: scores, tierLists: tierLists);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand()));

        var times = expected ? Times.AtLeastOnce() : Times.Never();
        charts.Verify(c => c.GetCharts(MixEnum.Phoenix, DifficultyLevel.From(level), ChartType.Single,
            It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), times);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListGroupsPhoenixPassersByDifficultyTitleNotCompetitiveLevel()
    {
        var passedTwiceFromThreeBelow = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedTwoBelow = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedOneBelow = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedOnTheFolder = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedThreeAbove = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedTwoAbove = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedOneAbove = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedOnlyOffTheTitles = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var titleSeventeen = Guid.NewGuid();
        var alsoTitleSeventeen = Guid.NewGuid();
        var titleEighteen = Guid.NewGuid();
        var titleNineteen = Guid.NewGuid();
        var titleTwenty = Guid.NewGuid();
        var titleTwentyThree = Guid.NewGuid();
        var titleTwentyTwo = Guid.NewGuid();
        var titleTwentyOne = Guid.NewGuid();
        var inNoTitleGroup = Guid.NewGuid();
        var notActive = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
        var charts = EmptyChartsMock();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix, DifficultyLevel.From(20), ChartType.Single,
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                passedTwiceFromThreeBelow, passedTwoBelow, passedOneBelow, passedOnTheFolder, passedThreeAbove,
                passedTwoAbove, passedOneAbove, passedOnlyOffTheTitles
            });
        var saved = new List<SongTierListEntry>();
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.SaveEntries(MixEnum.Phoenix, It.IsAny<IEnumerable<SongTierListEntry>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<SongTierListEntry>, CancellationToken>((_, entries, _) =>
                saved.AddRange(entries.Where(e => (string)e.TierListName == "Pass Count")))
            .Returns(Task.CompletedTask);
        void TitleGroup(int titleLevel, params Guid[] players) =>
            tierLists.Setup(t => t.GetUsersOnLevel(MixEnum.Phoenix, DifficultyLevel.From(titleLevel),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(players);
        TitleGroup(17, titleSeventeen, alsoTitleSeventeen, notActive[0]);
        TitleGroup(18, titleEighteen, notActive[1]);
        TitleGroup(19, titleNineteen, notActive[2]);
        TitleGroup(20, titleTwenty, notActive[3]);
        TitleGroup(21, titleTwentyOne);
        TitleGroup(22, titleTwentyTwo);
        TitleGroup(23, titleTwentyThree);
        var passes = new Dictionary<Guid, RecordedPhoenixScore[]>
        {
            [titleSeventeen] = new[] { Score(passedTwiceFromThreeBelow.Id, 900000) },
            [alsoTitleSeventeen] = new[] { Score(passedTwiceFromThreeBelow.Id, 910000) },
            [titleEighteen] = new[] { Score(passedTwoBelow.Id, 900000) },
            [titleNineteen] = new[] { Score(passedOneBelow.Id, 900000) },
            [titleTwenty] = new[] { Score(passedOnTheFolder.Id, 900000) },
            [titleTwentyThree] = new[] { Score(passedThreeAbove.Id, 900000) },
            [titleTwentyTwo] = new[] { Score(passedTwoAbove.Id, 900000) },
            [titleTwentyOne] = new[]
            {
                Score(passedOneAbove.Id, 900000),
                new RecordedPhoenixScore(passedOnlyOffTheTitles.Id, PhoenixScore.From(700000), null, true,
                    DateTimeOffset.MinValue)
            },
            [inNoTitleGroup] = new[] { Score(passedOnlyOffTheTitles.Id, 900000) }
        };
        foreach (var player in notActive) passes[player] = new[] { Score(passedOnlyOffTheTitles.Id, 900000) };
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), ChartType.Single,
                DifficultyLevel.From(20), DifficultyLevel.From(20), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, ChartType _, DifficultyLevel _, DifficultyLevel _,
                CancellationToken _) => ids.Where(passes.ContainsKey).SelectMany(id => passes[id]).ToArray());
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, ChartType.Single, DifficultyLevel.From(20),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(passes.SelectMany(kv => kv.Value.Select(record => (kv.Key, record))).ToArray());
        scores.Setup(s => s.GetActiveUserIds(MixEnum.Phoenix, It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>
                { titleSeventeen, alsoTitleSeventeen, titleEighteen, titleNineteen, titleTwenty, inNoTitleGroup });
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(passes.Keys
                .Select(id => LevelStats(id, singles: id == inNoTitleGroup ? 20.5 : 5.0, doubles: 5.0)).ToArray());
        var saga = BuildSaga(charts: charts, scores: scores, tierLists: tierLists, playerStats: playerStats);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand(MixEnum.Phoenix)));

        var sums = new Dictionary<Guid, int>
        {
            [passedTwiceFromThreeBelow.Id] = 14, [passedTwoBelow.Id] = 6, [passedOneBelow.Id] = 5,
            [passedOnTheFolder.Id] = 4, [passedThreeAbove.Id] = 3, [passedTwoAbove.Id] = 2,
            [passedOneAbove.Id] = 1, [passedOnlyOffTheTitles.Id] = 0
        };
        Assert.Equal(
            TierListProcessor.ProcessIntoTierList("Pass Count", sums).Select(e => (e.ChartId, e.Category, e.Order)),
            saved.Select(e => (e.ChartId, e.Category, e.Order)));
        Assert.Equal(
            new[]
            {
                passedOnlyOffTheTitles.Id, passedOneAbove.Id, passedTwoAbove.Id, passedThreeAbove.Id,
                passedOnTheFolder.Id, passedOneBelow.Id, passedTwoBelow.Id, passedTwiceFromThreeBelow.Id
            },
            saved.OrderBy(e => e.Order).Select(e => e.ChartId).ToArray());
        Assert.Equal(TierListCategory.Unrecorded,
            saved.Single(e => e.ChartId == passedOnlyOffTheTitles.Id).Category);
        tierLists.Verify(t => t.GetUsersOnLevel(MixEnum.Phoenix, It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        scores.Verify(s => s.GetScores(MixEnum.Phoenix, It.Is<ChartType>(t => t != ChartType.CoOp),
            It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListNeverReadsDifficultyTitlesOnAMixWithoutThem(MixEnum mix)
    {
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetActiveUserIds(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var tierLists = new Mock<ITierListRepository>();
        var saga = BuildSaga(scores: scores, tierLists: tierLists);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand(mix)));

        tierLists.Verify(t => t.GetUsersOnLevel(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Never);
        scores.Verify(s => s.GetScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<ChartType>(),
            It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()), Times.Never);
        scores.Verify(s => s.GetActiveUserIds(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListRanksAPhoenix2FolderFromItsPlayersCompetitiveLevels()
    {
        var mostPassed = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var oncePassed = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var neverPassed = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var threeBelow = Guid.NewGuid();
        var oneBelow = Guid.NewGuid();
        var onTheFolder = Guid.NewGuid();
        var threeAbove = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Phoenix2, ChartType.Single, 20,
            new[] { mostPassed, oncePassed, neverPassed },
            new[]
            {
                (threeBelow, Score(mostPassed.Id, 900000)),
                (oneBelow, Score(mostPassed.Id, 900000)),
                (onTheFolder, Score(mostPassed.Id, 900000)),
                (threeAbove, Score(mostPassed.Id, 900000)),
                (onTheFolder, Score(oncePassed.Id, 850000))
            },
            new[]
            {
                LevelStats(threeBelow, singles: 17.4, doubles: 0),
                LevelStats(oneBelow, singles: 19.2, doubles: 0),
                LevelStats(onTheFolder, singles: 20.8, doubles: 0),
                LevelStats(threeAbove, singles: 23.0, doubles: 0)
            },
            activePlayers: new[] { threeBelow, oneBelow, onTheFolder, threeAbove });

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.Equal(3, byChart.Count);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[mostPassed.Id].Category);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[oncePassed.Id].Category);
        Assert.Equal(TierListCategory.Unrecorded, byChart[neverPassed.Id].Category);
        Assert.True(byChart[mostPassed.Id].Category < byChart[oncePassed.Id].Category);
        Assert.True(byChart[mostPassed.Id].Order > byChart[oncePassed.Id].Order);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListIgnoresBrokenAttempts()
    {
        var passed = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var broken = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var player = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Phoenix2, ChartType.Single, 20, new[] { passed, broken },
            new[]
            {
                (player, Score(passed.Id, 900000)),
                (player, new RecordedPhoenixScore(broken.Id, PhoenixScore.From(700000), null, true,
                    DateTimeOffset.MinValue))
            },
            new[] { LevelStats(player, singles: 20.5, doubles: 0) },
            activePlayers: new[] { player });

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[passed.Id].Category);
        Assert.Equal(TierListCategory.Unrecorded, byChart[broken.Id].Category);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListReadsTheDoublesLevelForAHalfDoubleFolder()
    {
        var doublesPlayersChart = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var singlesPlayersChart = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var doublesPlayer = Guid.NewGuid();
        var singlesPlayer = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Rise, ChartType.HalfDouble, 20,
            new[] { doublesPlayersChart, singlesPlayersChart },
            new[]
            {
                (doublesPlayer, Score(doublesPlayersChart.Id, 900000)),
                (singlesPlayer, Score(singlesPlayersChart.Id, 900000))
            },
            new[]
            {
                LevelStats(doublesPlayer, singles: 12.0, doubles: 20.5),
                LevelStats(singlesPlayer, singles: 20.5, doubles: 12.0)
            },
            activePlayers: new[] { doublesPlayer, singlesPlayer });

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[doublesPlayersChart.Id].Category);
        Assert.Equal(TierListCategory.Unrecorded, byChart[singlesPlayersChart.Id].Category);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListCountsInactivePlayersOnlyAboveTheFolder()
    {
        var passedBelow = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedAbove = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var inactiveBelow = Guid.NewGuid();
        var inactiveAbove = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Phoenix2, ChartType.Single, 20,
            new[] { passedBelow, passedAbove },
            new[]
            {
                (inactiveBelow, Score(passedBelow.Id, 900000)),
                (inactiveAbove, Score(passedAbove.Id, 900000))
            },
            new[]
            {
                LevelStats(inactiveBelow, singles: 19.5, doubles: 0),
                LevelStats(inactiveAbove, singles: 22.5, doubles: 0)
            },
            activePlayers: Array.Empty<Guid>());

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.Equal(TierListCategory.Unrecorded, byChart[passedBelow.Id].Category);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[passedAbove.Id].Category);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListSkipsAPasserWithNoStatsRow()
    {
        var passedWithoutStats = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var passedWithStats = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var noStats = Guid.NewGuid();
        var withStats = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Rise, ChartType.Single, 20,
            new[] { passedWithoutStats, passedWithStats },
            new[]
            {
                (noStats, Score(passedWithoutStats.Id, 900000)),
                (withStats, Score(passedWithStats.Id, 900000))
            },
            new[] { LevelStats(withStats, singles: 20.5, doubles: 0) },
            activePlayers: new[] { noStats, withStats });

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.Equal(TierListCategory.Unrecorded, byChart[passedWithoutStats.Id].Category);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[passedWithStats.Id].Category);
    }

    [Fact]
    [Trait("Verifies", "CTIER-016")]
    public async Task APgHolderWithNoStatsRowDoesNotStopThePassList()
    {
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var noStats = Guid.NewGuid();
        var withStats = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Rise, ChartType.Single, 20,
            new[] { chart },
            new[] { (withStats, Score(chart.Id, 900000)) },
            new[] { LevelStats(withStats, singles: 20.5, doubles: 0) },
            activePlayers: new[] { withStats },
            pgHolders: new[] { (noStats, chart.Id) });

        Assert.NotEqual(TierListCategory.Unrecorded, Assert.Single(saved).Category);
    }

    [Fact]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListLeavesAChartPassedOnlyByPlayersFourLevelsAboveUnrated()
    {
        var passedFromFarAbove = new ChartBuilder().WithLevel(10).WithType(ChartType.Single).Build();
        var passedOnTheFolder = new ChartBuilder().WithLevel(10).WithType(ChartType.Single).Build();
        var farAbove = Guid.NewGuid();
        var onTheFolder = Guid.NewGuid();

        var saved = await RunPassTierList(MixEnum.Phoenix2, ChartType.Single, 10,
            new[] { passedFromFarAbove, passedOnTheFolder },
            new[]
            {
                (farAbove, Score(passedFromFarAbove.Id, 990000)),
                (onTheFolder, Score(passedOnTheFolder.Id, 900000))
            },
            new[]
            {
                LevelStats(farAbove, singles: 14.5, doubles: 0),
                LevelStats(onTheFolder, singles: 10.5, doubles: 0)
            },
            activePlayers: new[] { farAbove, onTheFolder });

        var byChart = saved.ToDictionary(e => e.ChartId);
        Assert.Equal(TierListCategory.Unrecorded, byChart[passedFromFarAbove.Id].Category);
        Assert.NotEqual(TierListCategory.Unrecorded, byChart[passedOnTheFolder.Id].Category);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "CTIER-014")]
    public async Task PassTierListReadsActivityOnceAcrossTheLast120DaysOfTheClock(MixEnum mix)
    {
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetActiveUserIds(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        var saga = BuildSaga(scores: scores);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand(mix)));

        scores.Verify(s => s.GetActiveUserIds(mix,
            new DateTimeOffset(2026, 4, 18, 0, 0, 0, TimeSpan.Zero), It.IsAny<CancellationToken>()), Times.Once);
        scores.Verify(s => s.GetActiveUserIds(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static async Task<IReadOnlyList<SongTierListEntry>> RunPassTierList(MixEnum mix, ChartType chartType,
        int level, IEnumerable<Chart> folderCharts,
        IEnumerable<(Guid UserId, RecordedPhoenixScore Record)> folderScores,
        IEnumerable<PlayerStatsRecord> stats, IEnumerable<Guid> activePlayers,
        IEnumerable<(Guid UserId, Guid ChartId)>? pgHolders = null)
    {
        var charts = EmptyChartsMock();
        charts.Setup(c => c.GetCharts(mix, DifficultyLevel.From(level), chartType,
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(folderCharts.ToArray());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetActiveUserIds(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(activePlayers.ToHashSet());
        scores.Setup(s => s.GetPgUsers(mix, chartType, DifficultyLevel.From(level), It.IsAny<CancellationToken>()))
            .ReturnsAsync((pgHolders ?? Array.Empty<(Guid UserId, Guid ChartId)>()).ToArray());
        scores.Setup(s => s.GetScores(mix, chartType, DifficultyLevel.From(level), It.IsAny<CancellationToken>()))
            .ReturnsAsync(folderScores.ToArray());
        var statsByUser = stats.ToDictionary(s => s.UserId);
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(mix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Where(statsByUser.ContainsKey).Select(id => statsByUser[id]).ToArray());
        var saved = new List<SongTierListEntry>();
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.SaveEntries(mix, It.IsAny<IEnumerable<SongTierListEntry>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<SongTierListEntry>, CancellationToken>((_, entries, _) =>
                saved.AddRange(entries.Where(e => (string)e.TierListName == "Pass Count")))
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(charts: charts, scores: scores, tierLists: tierLists, playerStats: playerStats);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand(mix)));

        tierLists.Verify(t => t.SaveEntries(It.Is<MixEnum>(m => m != mix),
            It.IsAny<IEnumerable<SongTierListEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
        return saved;
    }

    private sealed record CoOpRun(IReadOnlyDictionary<Guid, double?> SavedLevels, IReadOnlyList<Guid> PassList);

    private static async Task<CoOpRun> RunCoOpPassTierLists(MixEnum mix, IEnumerable<PlayerStatsRecord> ratings,
        params (int Players, Guid ChartId, Guid UserId)[] passes)
    {
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetActiveUserIds(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
        scores.Setup(s => s.GetScores(mix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                passes.Where(p => type == ChartType.CoOp && p.Players == level)
                    .Select(p => (p.UserId, Score(p.ChartId, 950000))).ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(mix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) =>
                ratings.Where(r => ids.Contains(r.UserId)).ToArray());
        var passList = new List<Guid>();
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.SaveEntries(mix, It.IsAny<IEnumerable<SongTierListEntry>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<SongTierListEntry>, CancellationToken>((_, entries, _) =>
                passList.AddRange(entries.Where(e => (string)e.TierListName == "Pass Count").Select(e => e.ChartId)))
            .Returns(Task.CompletedTask);
        var saved = new Dictionary<Guid, double?>();
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.SaveScoringLevel(mix, It.IsAny<Guid>(), It.IsAny<double?>(),
                It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, Guid chartId, double? level, CancellationToken _) => saved[chartId] = level)
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(scores: scores, tierLists: tierLists, playerStats: playerStats,
            scoringLevels: scoringLevels);

        await saga.Consume(BuildContext(new ProcessPassTierListCommand(mix)));

        return new CoOpRun(saved, passList);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-007")]
    public async Task ACoOpChartTakesItsLowestPassersLevelLeavingOutOneWhoHasPassedNoDouble()
    {
        var chart = Guid.NewGuid();
        var lowest = LevelStats(Guid.NewGuid(), singles: 15.1, doubles: 14.2);
        var stronger = LevelStats(Guid.NewGuid(), singles: 17.9, doubles: 16.8);
        var singlesOnly = LevelStats(Guid.NewGuid(), singles: 19.3, doubles: 0);

        var run = await RunCoOpPassTierLists(MixEnum.Phoenix2, new[] { lowest, stronger, singlesOnly },
            (3, chart, stronger.UserId), (3, chart, singlesOnly.UserId), (3, chart, lowest.UserId));

        Assert.Equal(14.2, run.SavedLevels[chart]);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-007")]
    public async Task ACoOpChartOnlyAPlayerWithNoDoublePassedHasItsScoringLevelCleared()
    {
        var chart = Guid.NewGuid();
        var singlesOnly = LevelStats(Guid.NewGuid(), singles: 19.3, doubles: 0);

        var run = await RunCoOpPassTierLists(MixEnum.Phoenix2, new[] { singlesOnly },
            (2, chart, singlesOnly.UserId));

        Assert.Null(run.SavedLevels[chart]);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-007")]
    [Trait("Verifies", "CTIER-012")]
    [Trait("Verifies", "CTIER-013")]
    public async Task ACoOpPasserWithNoRatingsAddsNothingAndDoesNotStopTheFoldersAfterTheirs()
    {
        var passedByBoth = Guid.NewGuid();
        var onlyTheirs = Guid.NewGuid();
        var inTheLastFolder = Guid.NewGuid();
        var rated = LevelStats(Guid.NewGuid(), singles: 17.9, doubles: 16.8);
        var noRatings = Guid.NewGuid();

        var run = await RunCoOpPassTierLists(MixEnum.Phoenix2, new[] { rated },
            (2, passedByBoth, noRatings), (2, passedByBoth, rated.UserId), (2, onlyTheirs, noRatings),
            (6, inTheLastFolder, rated.UserId));

        Assert.Equal(16.8, run.SavedLevels[passedByBoth]);
        Assert.Null(run.SavedLevels[onlyTheirs]);
        Assert.Equal(16.8, run.SavedLevels[inTheLastFolder]);
        Assert.Equal(new[] { passedByBoth, inTheLastFolder }, run.PassList);
    }

    private static TierListSaga BuildSaga(
        Mock<IChartDifficultyRatingRepository>? chartRatings = null,
        Mock<IChartRepository>? charts = null,
        Mock<ITierListRepository>? tierLists = null,
        Mock<IScoreReader>? scores = null,
        Mock<ICurrentUserAccessor>? currentUser = null,
        Mock<IPlayerStatsReader>? playerStats = null,
        Mock<IChartScoreStatsRepository>? chartStats = null,
        Mock<IFolderCohortStatsRepository>? cohortStats = null,
        Mock<ITitleRepository>? titles = null,
        Mock<IMediator>? mediator = null,
        Mock<IChartScoringLevelRepository>? scoringLevels = null)
    {
        chartRatings ??= EmptyRatingsMock();
        charts ??= EmptyChartsMock();
        tierLists ??= new Mock<ITierListRepository>();
        scores ??= new Mock<IScoreReader>();
        currentUser ??= new Mock<ICurrentUserAccessor>();
        playerStats ??= new Mock<IPlayerStatsReader>();
        chartStats ??= new Mock<IChartScoreStatsRepository>();
        cohortStats ??= new Mock<IFolderCohortStatsRepository>();
        titles ??= new Mock<ITitleRepository>();
        scoringLevels ??= new Mock<IChartScoringLevelRepository>();
        return new TierListSaga(chartRatings.Object, charts.Object, tierLists.Object, scores.Object,
            currentUser.Object, playerStats.Object, scoringLevels.Object,
            chartStats.Object, cohortStats.Object, titles.Object,
            new Mock<IPumbilityPoolCompositionRepository>().Object, FakeDateTime.At(2026, 8, 16).Object,
            mediator?.Object ?? new Mock<IMediator>().Object);
    }

    private static Mock<IChartRepository> EmptyChartsMock()
    {
        var m = new Mock<IChartRepository>();
        m.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        return m;
    }

    private static Mock<IChartDifficultyRatingRepository> EmptyRatingsMock()
    {
        var m = new Mock<IChartDifficultyRatingRepository>();
        m.Setup(c => c.GetAllChartRatedDifficulties(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartDifficultyRatingRecord>());
        return m;
    }

    private static Mock<IChartRepository> ChartsMockReturning(int level, ChartType type, IEnumerable<Chart> result)
    {
        var m = EmptyChartsMock();
        m.Setup(c => c.GetCharts(MixEnum.Phoenix, DifficultyLevel.From(level), type,
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return m;
    }

    private static Mock<IChartDifficultyRatingRepository> RatingsMockReturning(
        IEnumerable<ChartDifficultyRatingRecord> ratings)
    {
        var m = new Mock<IChartDifficultyRatingRepository>();
        m.Setup(c => c.GetAllChartRatedDifficulties(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ratings);
        return m;
    }

    private static ChartDifficultyRatingRecord Rating(Guid chartId, double difficulty) =>
        new(chartId, difficulty, RatingCount: 1, StandardDeviation: 0);

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    [Fact]
    [Trait("Verifies", "CTIER-008")]
    [Trait("Verifies", "CTIER-010")]
    public async Task ProcessScoresTierListWeighsPlayersByStatsAndSavesUnderScoresTierList()
    {
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var userId = Guid.NewGuid();
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid userId, RecordedPhoenixScore record)>());
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, ChartType.Single, DifficultyLevel.From(20),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (userId, new RecordedPhoenixScore(chart.Id, PhoenixScore.From(950000), PhoenixPlate.FairGame,
                    false, DateTimeOffset.MinValue))
            });
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Select(id => Stats(id, singlesCompetitive: 20.5)).ToArray());
        var tierLists = new Mock<ITierListRepository>();
        var saved = new List<SongTierListEntry>();
        tierLists.Setup(t => t.SaveEntries(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<SongTierListEntry>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<SongTierListEntry>, CancellationToken>((_, e, _) => saved.AddRange(e))
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(scores: scores, tierLists: tierLists, playerStats: playerStats);

        await saga.Consume(BuildContext(new ProcessScoresTiersListCommand()));

        var entry = Assert.Single(saved);
        Assert.Equal(chart.Id, entry.ChartId);
        Assert.Equal("Scores", (string)entry.TierListName);
        playerStats.Verify(p => p.GetStats(MixEnum.Phoenix,
            It.Is<IEnumerable<Guid>>(ids => ids.Contains(userId)), It.IsAny<CancellationToken>()), Times.Once);
        tierLists.Verify(t => t.SaveEntries(MixEnum.Phoenix, It.IsAny<IEnumerable<SongTierListEntry>>(),
            It.IsAny<CancellationToken>()), Times.Exactly(58));
    }

    [Fact]
    public async Task ProcessScoresTierListPersistsVarianceOverComparablePlayersOnly()
    {
        var measured = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var singleScore = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var comparableA = Guid.NewGuid();
        var comparableB = Guid.NewGuid();
        var outOfBand = Guid.NewGuid();
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid userId, RecordedPhoenixScore record)>());
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, ChartType.Single, DifficultyLevel.From(20),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (comparableA, Score(measured.Id, 950000)),
                (comparableA, Score(singleScore.Id, 900000)),
                (comparableB, Score(measured.Id, 960000)),
                (outOfBand, Score(measured.Id, 999000))
            });
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id =>
                id == comparableA ? Stats(comparableA, singlesCompetitive: 20.5) :
                id == comparableB ? Stats(comparableB, singlesCompetitive: 19.0) :
                Stats(outOfBand, singlesCompetitive: 24.0)).ToArray());
        var chartStats = new Mock<IChartScoreStatsRepository>();
        var savedStats = new List<ChartScoreStatsRecord>();
        chartStats.Setup(c => c.SaveStats(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<ChartScoreStatsRecord>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<ChartScoreStatsRecord>, CancellationToken>((_, s, _) =>
                savedStats.AddRange(s))
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(scores: scores, playerStats: playerStats, chartStats: chartStats);

        await saga.Consume(BuildContext(new ProcessScoresTiersListCommand()));

        var stat = Assert.Single(savedStats);
        Assert.Equal(measured.Id, stat.ChartId);
        Assert.Equal(2, stat.ScoreCount);
        Assert.Equal(7071.068, stat.ScoreStandardDeviation, precision: 3);
    }

    [Fact]
    [Trait("Verifies", "CTIER-008")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task ProcessScoresTierListPersistsFolderPassHistogramsByCompetitiveBucket()
    {
        var chart1 = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var chart2 = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var playerA = Guid.NewGuid();
        var playerB = Guid.NewGuid();
        var playerC = Guid.NewGuid();
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid userId, RecordedPhoenixScore record)>());
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, ChartType.Single, DifficultyLevel.From(20),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (playerA, Score(chart1.Id, 950000)),
                (playerA, Score(chart2.Id, 940000)),
                (playerB, Score(chart1.Id, 930000)),
                (playerB, new RecordedPhoenixScore(chart2.Id, PhoenixScore.From(700000), null, true,
                    DateTimeOffset.MinValue)),
                (playerC, Score(chart1.Id, 920000))
            });
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id =>
                Stats(id, singlesCompetitive: id == playerC ? 19.0 : 20.5)).ToArray());
        var cohortStats = new Mock<IFolderCohortStatsRepository>();
        var savedBuckets = new List<FolderCohortBucketRecord>();
        cohortStats.Setup(c => c.SaveFolder(MixEnum.Phoenix, ChartType.Single, 20,
                It.IsAny<IEnumerable<FolderCohortBucketRecord>>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, ChartType, int, IEnumerable<FolderCohortBucketRecord>, CancellationToken>(
                (_, _, _, b, _) => savedBuckets.AddRange(b))
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(scores: scores, playerStats: playerStats, cohortStats: cohortStats);

        await saga.Consume(BuildContext(new ProcessScoresTiersListCommand()));

        Assert.Equal(2, savedBuckets.Count);
        var midBucket = Assert.Single(savedBuckets, b => b.Bucket == 41);
        Assert.Equal(1, midBucket.PassHistogram[2]);
        Assert.Equal(1, midBucket.PassHistogram[1]);
        var lowBucket = Assert.Single(savedBuckets, b => b.Bucket == 38);
        Assert.Equal(1, lowBucket.PassHistogram[1]);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "CTIER-008")]
    [Trait("Verifies", "CTIER-010")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task ScoresTierListLeavesOutAPlayerWithNoRatingsAndRebuildsEveryFolderAfterTheirs(MixEnum mix)
    {
        var doubles = ChartTypeCategory.Double.TypeOn(mix);
        var rated = LevelStats(Guid.NewGuid(), singles: 4.1, doubles: 20.6);
        var alsoRated = LevelStats(Guid.NewGuid(), singles: 3.2, doubles: 19.4);
        var noRatings = Guid.NewGuid();
        var singlesThree = NewChartIds();
        var doublesTwenty = NewChartIds();
        var onlyTheirs = Guid.NewGuid();
        var ratedRecords = new Dictionary<(ChartType Type, int Level), (Guid UserId, RecordedPhoenixScore Record)[]>
        {
            [(ChartType.Single, 3)] = HardestFirst(rated.UserId, 970000, singlesThree)
                .Concat(HardestFirst(alsoRated.UserId, 950000, singlesThree)).ToArray(),
            [(doubles, 20)] = HardestFirst(rated.UserId, 950000, doublesTwenty)
                .Concat(HardestFirst(alsoRated.UserId, 930000, doublesTwenty)).ToArray()
        };
        var everyRecord = new Dictionary<(ChartType Type, int Level), (Guid UserId, RecordedPhoenixScore Record)[]>
        {
            [(ChartType.Single, 3)] = ratedRecords[(ChartType.Single, 3)]
                .Append((noRatings, Score(onlyTheirs, 1000000))).ToArray(),
            [(doubles, 20)] = ratedRecords[(doubles, 20)]
                .Concat(HardestFirst(noRatings, 960000, doublesTwenty.Reverse())).ToArray()
        };

        var run = await RunScoresTierList(mix, everyRecord, rated, alsoRated);

        var withoutThem = await RunScoresTierList(mix, ratedRecords, rated, alsoRated);
        Assert.Equal(singlesThree.Concat(doublesTwenty).ToHashSet(), run.Places.Select(p => p.ChartId).ToHashSet());
        Assert.Equal(withoutThem.Places, run.Places);
        Assert.Equal(new[] { (ChartType.Single, 3), (doubles, 20) }, run.PassCounts.Keys);
        Assert.All(run.PassCounts.Values,
            buckets => Assert.Equal(2, buckets.Sum(b => b.PassHistogram.Values.Sum())));
    }

    [Fact]
    [Trait("Verifies", "CTIER-010")]
    public async Task ScoresTierListSpreadsARiseHalfDoubleFolderByItsPlayersDoublesLevels()
    {
        var charts = NewChartIds();
        var onTheFolder = LevelStats(Guid.NewGuid(), singles: 17.2, doubles: 20.6);
        var justBelow = LevelStats(Guid.NewGuid(), singles: 22.0, doubles: 19.4);
        var farAbove = LevelStats(Guid.NewGuid(), singles: 25.9, doubles: 27.5);
        var singlesPlayer = LevelStats(Guid.NewGuid(), singles: 20.5, doubles: 12.0);

        var run = await RunScoresTierList(MixEnum.Rise,
            new Dictionary<(ChartType Type, int Level), (Guid UserId, RecordedPhoenixScore Record)[]>
            {
                [(ChartType.HalfDouble, 20)] = HardestFirst(onTheFolder.UserId, 950000, charts)
                    .Concat(HardestFirst(justBelow.UserId, 930000, charts))
                    .Concat(charts.Select(id => (farAbove.UserId, Score(id, 1000000))))
                    .Concat(HardestFirst(singlesPlayer.UserId, 920000, charts.Reverse())).ToArray()
            }, onTheFolder, justBelow, farAbove, singlesPlayer);

        Assert.All(run.Places, p => Assert.Equal("Scores", (string)p.TierListName));
        Assert.Equal(new[]
            {
                TierListCategory.Underrated, TierListCategory.VeryHard, TierListCategory.Hard,
                TierListCategory.Medium, TierListCategory.Medium, TierListCategory.Medium, TierListCategory.Medium,
                TierListCategory.Medium, TierListCategory.Easy, TierListCategory.VeryEasy, TierListCategory.Overrated
            },
            charts.Select(id => run.Places.Single(p => p.ChartId == id).Category));
    }

    [Fact]
    [Trait("Verifies", "CTIER-008")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task TheRiseRunCountsWhatFolderStatsAsksForOnAHalfDoubleFolder()
    {
        var charts = NewChartIds();
        var player = LevelStats(Guid.NewGuid(), singles: 23.4, doubles: 24.6);
        var similar = LevelStats(Guid.NewGuid(), singles: 21.1, doubles: 24.7);
        var farAbove = LevelStats(Guid.NewGuid(), singles: 24.5, doubles: 27.5);
        var run = await RunScoresTierList(MixEnum.Rise,
            new Dictionary<(ChartType Type, int Level), (Guid UserId, RecordedPhoenixScore Record)[]>
            {
                [(ChartType.HalfDouble, 24)] = charts.Take(4).Select(id => (player.UserId, Score(id, 960000)))
                    .Concat(charts.Take(2).Select(id => (similar.UserId, Score(id, 970000))))
                    .Concat(charts.Select(id => (farAbove.UserId, Score(id, 1000000)))).ToArray()
            }, player, similar, farAbove);

        var summary = await run.Saga.Handle(
            new GetFolderCohortStatsQuery(MixEnum.Rise, ChartTypeCategory.Double.TypeOn(MixEnum.Rise), 24,
                CompetitiveLevel: 24.6, PassCount: 4), CancellationToken.None);

        Assert.NotNull(summary);
        Assert.Equal(2, summary!.PlayerCount);
        Assert.Equal(3.0, summary.AveragePasses);
        Assert.Equal(1.0, summary.PassPercentile);
    }

    private sealed record ScoresRun(TierListSaga Saga, IReadOnlyList<SongTierListEntry> Places,
        IReadOnlyDictionary<(ChartType Type, int Level), FolderCohortBucketRecord[]> PassCounts);

    private static async Task<ScoresRun> RunScoresTierList(MixEnum mix,
        IReadOnlyDictionary<(ChartType Type, int Level), (Guid UserId, RecordedPhoenixScore Record)[]> folders,
        params PlayerStatsRecord[] ratings)
    {
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(mix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                folders.TryGetValue((type, level), out var records)
                    ? records
                    : Array.Empty<(Guid UserId, RecordedPhoenixScore Record)>());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(mix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) =>
                ratings.Where(r => ids.Contains(r.UserId)).ToArray());
        var places = new List<SongTierListEntry>();
        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(t => t.SaveEntries(mix, It.IsAny<IEnumerable<SongTierListEntry>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<SongTierListEntry>, CancellationToken>((_, e, _) => places.AddRange(e))
            .Returns(Task.CompletedTask);
        var passCounts = new Dictionary<(ChartType Type, int Level), FolderCohortBucketRecord[]>();
        var cohortStats = new Mock<IFolderCohortStatsRepository>();
        cohortStats.Setup(c => c.SaveFolder(mix, It.IsAny<ChartType>(), It.IsAny<int>(),
                It.IsAny<IEnumerable<FolderCohortBucketRecord>>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, ChartType, int, IEnumerable<FolderCohortBucketRecord>, CancellationToken>(
                (_, type, level, buckets, _) => passCounts[(type, level)] = buckets.ToArray())
            .Returns(Task.CompletedTask);
        cohortStats.Setup(c => c.GetBuckets(mix, It.IsAny<ChartType>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, int level, CancellationToken _) =>
                passCounts.TryGetValue((type, level), out var buckets)
                    ? buckets
                    : Array.Empty<FolderCohortBucketRecord>());
        var saga = BuildSaga(scores: scores, tierLists: tierLists, playerStats: playerStats, cohortStats: cohortStats);

        await saga.Consume(BuildContext(new ProcessScoresTiersListCommand(mix)));

        return new ScoresRun(saga, places, passCounts);
    }

    private static readonly int[] OffTheMean =
        { -20000, -12500, -7500, 0, 0, 0, 0, 0, 7500, 12500, 20000 };

    private static Guid[] NewChartIds()
    {
        return OffTheMean.Select(_ => Guid.NewGuid()).ToArray();
    }

    private static IEnumerable<(Guid UserId, RecordedPhoenixScore Record)> HardestFirst(Guid userId, int mean,
        IEnumerable<Guid> chartIds)
    {
        return chartIds.Zip(OffTheMean, (chartId, offset) => (userId, Score(chartId, mean + offset)));
    }

    [Fact]
    [Trait("Verifies", "FSTATS-004")]
    public async Task FolderCohortQueryMergesBucketsInsideTheSimilarPlayersWindow()
    {
        var cohortStats = new Mock<IFolderCohortStatsRepository>();
        cohortStats.Setup(c => c.GetBuckets(MixEnum.Phoenix, ChartType.Double, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new FolderCohortBucketRecord(40, new Dictionary<int, int> { { 5, 2 } }),
                new FolderCohortBucketRecord(41, new Dictionary<int, int> { { 10, 1 }, { 20, 1 } }),
                new FolderCohortBucketRecord(44, new Dictionary<int, int> { { 57, 3 } })
            });
        var saga = BuildSaga(cohortStats: cohortStats);

        var result = await saga.Handle(
            new GetFolderCohortStatsQuery(MixEnum.Phoenix, ChartType.Double, 20, CompetitiveLevel: 20.3,
                PassCount: 10), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(4, result!.PlayerCount);
        Assert.Equal(10.0, result.AveragePasses);
        Assert.Equal(0.75, result.PassPercentile);
    }

    [Fact]
    [Trait("Verifies", "FSTATS-004")]
    public async Task FolderCohortQueryReturnsNullWhenNoBucketsFallInTheWindow()
    {
        var cohortStats = new Mock<IFolderCohortStatsRepository>();
        cohortStats.Setup(c => c.GetBuckets(MixEnum.Phoenix, ChartType.Double, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new FolderCohortBucketRecord(50, new Dictionary<int, int> { { 3, 4 } }) });
        var saga = BuildSaga(cohortStats: cohortStats);

        var result = await saga.Handle(
            new GetFolderCohortStatsQuery(MixEnum.Phoenix, ChartType.Double, 20, CompetitiveLevel: 20.0,
                PassCount: 3), CancellationToken.None);

        Assert.Null(result);
    }

    private static RecordedPhoenixScore Score(Guid chartId, int score)
    {
        return new RecordedPhoenixScore(chartId, PhoenixScore.From(score), null, false, DateTimeOffset.MinValue);
    }

    private static PlayerStatsRecord Stats(Guid userId, double singlesCompetitive)
    {
        return new PlayerStatsRecord(userId, TotalRating: 0, HighestLevel: 1, ClearCount: 0,
            CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0, SkillLevel: 0,
            SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0, DoublesRating: 0, DoublesScore: 0,
            DoublesLevel: 0, CompetitiveLevel: singlesCompetitive, SinglesCompetitiveLevel: singlesCompetitive,
            DoublesCompetitiveLevel: singlesCompetitive);
    }

    private static PlayerStatsRecord LevelStats(Guid userId, double singles, double doubles)
    {
        return Stats(userId, singles) with { SinglesCompetitiveLevel = singles, DoublesCompetitiveLevel = doubles };
    }
}
