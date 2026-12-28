using ScoreTracker.Randomizer.Domain;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Application;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Application.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RandomizerSagaTests
{
    private static (Mock<ICurrentUserAccessor>, Guid) UserAccessor(bool isLoggedIn = true)
    {
        var userId = Guid.NewGuid();
        var user = new UserBuilder().WithId(userId).Build();
        var accessor = new Mock<ICurrentUserAccessor>();
        accessor.SetupGet(a => a.User).Returns(user);
        accessor.SetupGet(a => a.IsLoggedIn).Returns(isLoggedIn);
        return (accessor, userId);
    }

    private static Mock<IChartScoringLevelRepository> EmptyScoringLevels()
    {
        return ScoringLevelsReturning();
    }

    private static Mock<IChartScoringLevelRepository> ScoringLevelsReturning(
        params (Guid ChartId, double Level)[] levels)
    {
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(levels.ToDictionary(l => l.ChartId, l => l.Level));
        return scoringLevels;
    }

    private static Mock<IChartRepository> ChartsReturning(IEnumerable<Chart> result)
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(r => r.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return charts;
    }

    private static Mock<IScoreReader> ScoresReturning(Guid userId, IEnumerable<RecordedPhoenixScore> result)
    {
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return scores;
    }

    private static RandomSettings SinglesAtLevelTwenty(int count = 3)
    {
        var settings = new RandomSettings { Count = count };
        settings.LevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        return settings;
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    public async Task SaveUserRandomSettingsDelegatesToRepositoryWithCurrentUser()
    {
        var (accessor, userId) = UserAccessor();
        var repo = new Mock<IRandomizerRepository>();
        var saga = new RandomizerSaga(new Mock<IChartRepository>().Object, repo.Object, accessor.Object,
            new Mock<IScoreReader>().Object, new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var settings = new RandomSettings();
        await saga.Handle(new SaveUserRandomSettingsCommand(Name.From("favorites"), settings, MixEnum.Phoenix2),
            CancellationToken.None);

        repo.Verify(r => r.SaveSettings(userId, It.Is<Name>(n => (string)n == "favorites"), settings,
                MixEnum.Phoenix2, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PRESET-005")]
    public async Task DeleteRandomSettingsDelegatesToRepositoryWithCurrentUser()
    {
        var (accessor, userId) = UserAccessor();
        var repo = new Mock<IRandomizerRepository>();
        var saga = new RandomizerSaga(new Mock<IChartRepository>().Object, repo.Object, accessor.Object,
            new Mock<IScoreReader>().Object, new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        await saga.Handle(new DeleteRandomSettingsCommand(Name.From("favorites"), MixEnum.Rise), CancellationToken.None);

        repo.Verify(r => r.DeleteSettings(userId, It.Is<Name>(n => (string)n == "favorites"), MixEnum.Rise,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-006")]
    [Trait("Verifies", "DRAWSET-009")]
    public async Task GetIncludedRandomChartsReturnsChartsWithNonZeroLevelWeight()
    {
        var (accessor, userId) = UserAccessor();
        var match = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var miss = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { match, miss });
        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(SinglesAtLevelTwenty()),
            CancellationToken.None);

        Assert.Equal(new[] { match.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-011")]
    public async Task GetIncludedRandomChartsExcludesChartsWithoutScoringLevelWhenUseScoringLevelsIsTrue()
    {
        var (accessor, userId) = UserAccessor();
        var withScoringLevel = new ChartBuilder().WithLevel(20).WithType(ChartType.Single)
            .Build();
        var withoutScoringLevel = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { withScoringLevel, withoutScoringLevel });
        var settings = SinglesAtLevelTwenty();
        settings.UseScoringLevels = true;

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object,
            ScoringLevelsReturning((withScoringLevel.Id, 20.5)).Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { withScoringLevel.Id }, result.Select(c => c.Id).ToArray());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "DRAWSET-009")]
    [Trait("Verifies", "DRAWSET-011")]
    public async Task AKeptScoringLevelWithNoFolderLeavesItsChartOutAndTheDrawGoesOn(MixEnum mix)
    {
        var (accessor, userId) = UserAccessor();
        var inReach = new ChartBuilder().WithMix(mix).WithLevel(19).WithType(ChartType.Single).Build();
        var atZero = new ChartBuilder().WithMix(mix).WithLevel(17).WithType(ChartType.Single).Build();
        var belowOne = new ChartBuilder().WithMix(mix).WithLevel(2).WithType(ChartType.Single).Build();
        var pastTheLast = new ChartBuilder().WithMix(mix).WithLevel(27).WithType(ChartType.Double).Build();
        var stored = new Mock<IChartRepository>();
        stored.Setup(r => r.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atZero, belowOne, inReach, pastTheLast });
        var saga = new RandomizerSaga(stored.Object, new Mock<IRandomizerRepository>().Object, accessor.Object,
            ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object, PicksTheFirst().Object,
            ScoringLevelsReturning((inReach.Id, 20.5), (atZero.Id, 0), (belowOne.Id, 0.6), (pastTheLast.Id, 30.2))
                .Object);
        var settings = SinglesAtLevelTwenty(count: 1);
        settings.UseScoringLevels = true;

        var counted = await saga.Handle(new GetIncludedRandomChartsQuery(settings, mix), CancellationToken.None);
        var drawn = await saga.Handle(new DrawRandomChartsQuery(settings, mix), CancellationToken.None);

        Assert.Equal(new[] { inReach.Id }, counted.Select(c => c.Id));
        Assert.Equal(new[] { inReach.Id }, drawn.Select(c => c.Id));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-012")]
    public async Task GetIncludedRandomChartsAppliesLetterGradeFilterAgainstUserScores()
    {
        var (accessor, userId) = UserAccessor();
        var pgChart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var aChart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var unscored = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { pgChart, aChart, unscored });

        var settings = SinglesAtLevelTwenty();
        settings.LetterGrades.Add(PhoenixLetterGrade.SSSPlus);

        var scores = ScoresReturning(userId, new[]
        {
            new RecordedPhoenixScore(pgChart.Id, 999000, PhoenixPlate.PerfectGame, false, DateTimeOffset.UtcNow),
            new RecordedPhoenixScore(aChart.Id, 850000, PhoenixPlate.FairGame, false, DateTimeOffset.UtcNow)
        });

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, scores.Object, new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { pgChart.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-012")]
    public async Task GetIncludedRandomChartsClearStatusTrueRequiresClearedScore()
    {
        var (accessor, userId) = UserAccessor();
        var clearedChart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var brokenChart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var unscoredChart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { clearedChart, brokenChart, unscoredChart });

        var settings = SinglesAtLevelTwenty();
        settings.ClearStatus = true;

        var scores = ScoresReturning(userId, new[]
        {
            new RecordedPhoenixScore(clearedChart.Id, 950000, PhoenixPlate.PerfectGame, false, DateTimeOffset.UtcNow),
            new RecordedPhoenixScore(brokenChart.Id, 950000, PhoenixPlate.PerfectGame, true, DateTimeOffset.UtcNow)
        });

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, scores.Object, new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { clearedChart.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-012")]
    public async Task ALetterPickedOnRiseIsReadOnRisesOwnLadder()
    {
        var (accessor, userId) = UserAccessor();
        var charts = Enumerable.Range(0, 4)
            .Select(_ => new ChartBuilder().WithMix(MixEnum.Rise).WithType(ChartType.HalfDouble).WithLevel(20).Build())
            .ToArray();
        var (passedAtS, brokenAtS, passedAtSs) = (charts[0], charts[1], charts[2]);
        var stored = new Mock<IChartRepository>();
        stored.Setup(r => r.GetCharts(MixEnum.Rise, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetBestScores(MixEnum.Rise, userId, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new RecordedPhoenixScore(passedAtS.Id, 955000, null, false, DateTimeOffset.UtcNow),
            new RecordedPhoenixScore(brokenAtS.Id, 955000, null, true, DateTimeOffset.UtcNow),
            new RecordedPhoenixScore(passedAtSs.Id, 972000, null, false, DateTimeOffset.UtcNow)
        });
        var saga = new RandomizerSaga(stored.Object, new Mock<IRandomizerRepository>().Object, accessor.Object,
            scores.Object, new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);
        var settings = new RandomSettings { ClearStatus = true };
        settings.DoubleLevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        settings.LetterGrades.Add(PhoenixLetterGrade.S);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings, MixEnum.Rise), CancellationToken.None);

        Assert.Equal(new[] { passedAtS.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-013")]
    public async Task GetRandomChartsReturnsRequestedCountUsingWeightedRandomGenerator()
    {
        var (accessor, userId) = UserAccessor();
        var chartA = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var chartB = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var chartC = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { chartA, chartB, chartC });

        var random = new Mock<IRandomNumberGenerator>();
        random.SetupSequence(r => r.Next(It.IsAny<int>()))
            .Returns(0).Returns(0).Returns(0);
        random.Setup(r => r.NextDouble()).Returns(0.5);

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            random.Object, EmptyScoringLevels().Object);

        var settings = SinglesAtLevelTwenty(count: 3);
        var result = (await saga.Handle(new GetRandomChartsQuery(settings), CancellationToken.None)).ToArray();

        Assert.Equal(3, result.Length);
        Assert.Equal(3, result.Select(c => c.Id).Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-013")]
    public async Task GetRandomChartsReturnsAllIncludedWhenCountExceedsAvailableAndRepeatsDisallowed()
    {
        var (accessor, userId) = UserAccessor();
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { chart });
        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var settings = SinglesAtLevelTwenty(count: 5);
        settings.AllowRepeats = false;

        var result = (await saga.Handle(new GetRandomChartsQuery(settings), CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(chart.Id, result[0].Id);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-017")]
    public async Task GetRandomChartsOrdersByDecreasingLevelWhenRequested()
    {
        var (accessor, userId) = UserAccessor();
        var low = new ChartBuilder().WithLevel(18).WithType(ChartType.Single).Build();
        var mid = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var high = new ChartBuilder().WithLevel(22).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { low, mid, high });

        var random = new Mock<IRandomNumberGenerator>();
        random.SetupSequence(r => r.Next(It.IsAny<int>())).Returns(0).Returns(0).Returns(0);

        var settings = new RandomSettings
        {
            Count = 3,
            Ordering = RandomSettings.ResultsOrdering.DecreasingLevel
        };
        settings.LevelWeights[18] = 1;
        settings.LevelWeights[20] = 1;
        settings.LevelWeights[22] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            random.Object, EmptyScoringLevels().Object);

        var result = (await saga.Handle(new GetRandomChartsQuery(settings), CancellationToken.None)).ToArray();

        Assert.Equal(3, result.Length);
        Assert.Equal(new[] { high.Id, mid.Id, low.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "VERSION-005")]
    public async Task GetIncludedRandomChartsKeepsOnlyThePickedPatchesAndDropsChartsWithNoKnownPatch()
    {
        var (accessor, userId) = UserAccessor();
        var picked = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithAddedIn("2.09.0", sortOrder: 190).Build();
        var other = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithAddedIn("2.10.0", sortOrder: 200).Build();
        var unknown = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { picked, other, unknown });
        var settings = SinglesAtLevelTwenty();
        settings.Versions.Add("2.09.0");

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { picked.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "VERSION-005")]
    [Trait("Verifies", "DRAWSET-009")]
    public async Task GetIncludedRandomChartsWithDebutTrueKeepsOnlyChartsThatFirstAppearedInTheMix()
    {
        var (accessor, userId) = UserAccessor();
        var native = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithAddedIn("2.09.0", sortOrder: 190).Build();
        var carried = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithOriginalMix(MixEnum.XX)
            .WithAddedIn("1.00.0", sortOrder: 10).Build();
        var charts = ChartsReturning(new[] { native, carried });
        var settings = SinglesAtLevelTwenty();
        settings.Debut = true;

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { native.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    public async Task GetIncludedRandomChartsWithNoPatchPickedDrawsFromEveryPatchIncludingUnknown()
    {
        var (accessor, userId) = UserAccessor();
        var released = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithAddedIn("2.09.0", sortOrder: 190).Build();
        var unknown = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { released, unknown });

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(SinglesAtLevelTwenty()), CancellationToken.None);

        Assert.Equal(new[] { released.Id, unknown.Id }.OrderBy(id => id), result.Select(c => c.Id).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-014")]
    public async Task GetIncludedRandomChartsKeepsOnlyThePickedChannelsAndDropsSongsWithNoChannel()
    {
        var (accessor, userId) = UserAccessor();
        var kpop = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithChannel(Channel.KPop).Build();
        var original = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithChannel(Channel.Original).Build();
        var unknown = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { kpop, original, unknown });
        var settings = SinglesAtLevelTwenty();
        settings.Channels.Add(Channel.KPop);

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { kpop.Id }, result.Select(c => c.Id).ToArray());
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-014")]
    public async Task GetIncludedRandomChartsWithNoChannelPickedDrawsFromEveryChannelIncludingUnknown()
    {
        var (accessor, userId) = UserAccessor();
        var xross = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).WithChannel(Channel.Xross).Build();
        var unknown = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var charts = ChartsReturning(new[] { xross, unknown });

        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object, EmptyScoringLevels().Object);

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(SinglesAtLevelTwenty()), CancellationToken.None);

        Assert.Equal(new[] { xross.Id, unknown.Id }.OrderBy(id => id), result.Select(c => c.Id).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-006")]
    public async Task HalfDoublesAreWeightedOutOfTheDoublesBucket()
    {
        var (accessor, userId) = UserAccessor();
        var halfDouble = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var miss = new ChartBuilder().WithLevel(15).WithType(ChartType.HalfDouble).Build();
        var charts = ChartsReturning(new[] { halfDouble, miss });
        var saga = new RandomizerSaga(charts.Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            new Mock<IRandomNumberGenerator>().Object,
            EmptyScoringLevels().Object);

        var settings = new RandomSettings { Count = 3 };
        settings.DoubleLevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;

        var result = await saga.Handle(new GetIncludedRandomChartsQuery(settings), CancellationToken.None);

        Assert.Equal(new[] { halfDouble.Id }, result.Select(c => c.Id).ToArray());
    }

    private static Mock<IRandomNumberGenerator> PicksTheFirst()
    {
        var random = new Mock<IRandomNumberGenerator>();
        random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
        random.Setup(r => r.NextDouble()).Returns(0.5);
        return random;
    }

    private RandomizerSaga SagaOver(Mock<ICurrentUserAccessor> accessor, Guid userId, params Chart[] charts)
    {
        return new RandomizerSaga(ChartsReturning(charts).Object, new Mock<IRandomizerRepository>().Object,
            accessor.Object, ScoresReturning(userId, Array.Empty<RecordedPhoenixScore>()).Object,
            PicksTheFirst().Object, EmptyScoringLevels().Object);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-015")]
    public async Task AMinimumPerChartTypeDrawsFromEachFoldersOwnWeights()
    {
        var (accessor, userId) = UserAccessor();
        var single = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var halfDouble = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var saga = SagaOver(accessor, userId, single, halfDouble);

        var settings = new RandomSettings { Count = 2 };
        settings.LevelWeights[20] = 1;
        settings.DoubleLevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        settings.ChartTypeMinimums[ChartType.Single] = 1;
        settings.ChartTypeMinimums[ChartType.Double] = 1;
        settings.ChartTypeMinimums[ChartType.CoOp] = 1;

        var result = await saga.Handle(new GetRandomChartsQuery(settings, MixEnum.Phoenix), CancellationToken.None);

        Assert.Contains(single.Id, result.Select(c => c.Id));
        Assert.Contains(halfDouble.Id, result.Select(c => c.Id));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-015")]
    public async Task AMinimumPerFolderAndLevelReadsHalfDoublesAsDoubles()
    {
        var (accessor, userId) = UserAccessor();
        var halfDouble = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var elsewhere = new ChartBuilder().WithLevel(15).WithType(ChartType.HalfDouble).Build();
        var saga = SagaOver(accessor, userId, halfDouble, elsewhere);

        var settings = new RandomSettings { Count = 1 };
        settings.DoubleLevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        settings.ChartTypeLevelMinimums["HD20"] = 1;
        settings.ChartTypeLevelMinimums["S20"] = 1;
        settings.ChartTypeLevelMinimums["CoOp2"] = 1;

        var result = await saga.Handle(new GetRandomChartsQuery(settings, MixEnum.Phoenix), CancellationToken.None);

        Assert.Contains(halfDouble.Id, result.Select(c => c.Id));
        Assert.DoesNotContain(elsewhere.Id, result.Select(c => c.Id));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-015")]
    public async Task ABucketMinimumFillsEveryFolderTheBucketNames()
    {
        var (accessor, userId) = UserAccessor();
        var single = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var halfDouble = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).Build();
        var saga = SagaOver(accessor, userId, single, halfDouble);

        var settings = new RandomSettings { Count = 1 };
        settings.LevelWeights[20] = 1;
        settings.DoubleLevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        settings.CustomMinimums["sdc20"] = 1;

        var result = await saga.Handle(new GetRandomChartsQuery(settings, MixEnum.Phoenix), CancellationToken.None);

        Assert.NotEmpty(result);
        Assert.All(result, c => Assert.Contains(c.Id, new[] { single.Id, halfDouble.Id }));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-013")]
    public async Task ADrawThatReachesNoChartComesBackEmptyRatherThanThrowing()
    {
        var (accessor, userId) = UserAccessor();
        var elsewhere = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var saga = SagaOver(accessor, userId, elsewhere);

        var settings = new RandomSettings { Count = 3, AllowRepeats = true };
        settings.LevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;

        var result = await saga.Handle(new GetRandomChartsQuery(settings, MixEnum.Phoenix), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-016")]
    public async Task AMinimumWhoseOwnLegReachesNothingDoesNotSinkTheDraw()
    {
        var (accessor, userId) = UserAccessor();
        var single = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var saga = SagaOver(accessor, userId, single);

        var settings = new RandomSettings { Count = 1, AllowRepeats = true };
        settings.LevelWeights[20] = 1;
        settings.SongTypeWeights[SongType.Arcade] = 1;
        settings.ChartTypeMinimums[ChartType.CoOp] = 1;

        var result = await saga.Handle(new GetRandomChartsQuery(settings, MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(new[] { single.Id }, result.Select(c => c.Id).ToArray());
    }
}
