using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class TierListSagaPumbilityTests
{
    private static readonly DateTimeOffset Recorded = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "PMBTL-003")]
    public async Task ChartsInMorePoolsBandBetterThanChartsInFewer()
    {
        var everyone = Enumerable.Range(0, 8).Select(_ => Guid.NewGuid()).ToArray();
        var popular = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var niche = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var filler = Enumerable.Range(0, 6)
            .Select(_ => new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build()).ToArray();

        var scores = new List<(Guid, RecordedPhoenixScore)>();
        foreach (var user in everyone)
        {
            scores.Add((user, Score(popular, 995_000)));
            foreach (var chart in filler) scores.Add((user, Score(chart, 970_000)));
        }

        scores.Add((everyone[0], Score(niche, 960_000)));

        var charts = filler.Concat(new[] { popular, niche }).ToList();
        GiveFullPools(charts, scores, everyone);
        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand()));

        var community = saved.Single(f => f.Level == 20 && f.ChartType == ChartType.Single)
            .ByPeerKey[PumbilityPeers.Community].Entries;
        var popularEntry = community.Single(e => e.ChartId == popular.Id);
        var nicheEntry = community.Single(e => e.ChartId == niche.Id);

        Assert.Equal(8, popularEntry.Appearances);
        Assert.Equal(1, nicheEntry.Appearances);
        Assert.True(popularEntry.Category < nicheEntry.Category,
            $"{popularEntry.Appearances} pools came out {popularEntry.Category}, " +
            $"{nicheEntry.Appearances} came out {nicheEntry.Category}");
    }

    [Fact]
    [Trait("Verifies", "PMBTL-006")]
    public async Task APeerGroupCountsOnlyItsOwnMembers()
    {
        var titled = Guid.NewGuid();
        var untitled = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var scores = new List<(Guid, RecordedPhoenixScore)>
        {
            (titled, Score(chart, 990_000)), (untitled, Score(chart, 990_000))
        };

        var charts = new List<Chart> { chart };
        GiveFullPools(charts, scores, titled, untitled);
        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved,
            titleLevels: new Dictionary<int, Guid[]> { [17] = new[] { titled } });

        await saga.Consume(Context(new ProcessPumbilityTierListCommand()));

        var folder = saved.Single(f => f.Level == 20 && f.ChartType == ChartType.Single);
        Assert.Equal(2, folder.ByPeerKey[PumbilityPeers.Community].Entries.Single().Appearances);
        var peers = folder.ByPeerKey[PumbilityPeers.ForDifficultyTitleLevel(17)];
        Assert.Equal(1, peers.Entries.Single().Appearances);
        Assert.Equal(1, peers.PeerCount);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-006")]
    public async Task APeerGroupWhosePoolsReachNothingHereIsNotWritten()
    {
        var lowPlayer = Guid.NewGuid();
        var lowChart = new ChartBuilder().WithLevel(15).WithType(ChartType.Single).Build();
        var highChart = new ChartBuilder().WithLevel(24).WithType(ChartType.Single).Build();
        var scores = new List<(Guid, RecordedPhoenixScore)> { (lowPlayer, Score(lowChart, 980_000)) };
        var charts = new List<Chart> { lowChart, highChart };
        GiveFullPools(charts, scores, lowPlayer);

        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved,
            titleLevels: new Dictionary<int, Guid[]> { [15] = new[] { lowPlayer } });

        await saga.Consume(Context(new ProcessPumbilityTierListCommand()));

        var peers = PumbilityPeers.ForDifficultyTitleLevel(15);
        Assert.Contains(peers, saved.Single(f => f.Level == 15).ByPeerKey.Keys);
        Assert.Empty(saved.Single(f => f.Level == 24).ByPeerKey);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-002")]
    public async Task APartialPoolIsNotCountedAtAll()
    {
        var full = Guid.NewGuid();
        var partial = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var scores = new List<(Guid, RecordedPhoenixScore)>
        {
            (full, Score(chart, 990_000)), (partial, Score(chart, 990_000))
        };
        var charts = new List<Chart> { chart };
        GiveFullPools(charts, scores, full);

        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand()));

        var community = saved.Single(f => f.Level == 20).ByPeerKey[PumbilityPeers.Community];
        Assert.Equal(1, community.Entries.Single().Appearances);
        Assert.Equal(1, community.PeerCount);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-002")]
    public async Task OnlyTheTopFiftyChartsCount()
    {
        var user = Guid.NewGuid();
        var charts = Enumerable.Range(0, 60)
            .Select(_ => new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build()).ToArray();
        var scores = charts.Select((c, i) => (user, Score(c, 999_000 - i * 1000))).ToList();

        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand()));

        var community = saved.Single(f => f.Level == 20).ByPeerKey[PumbilityPeers.Community].Entries;
        Assert.Equal(50, community.Count(e => e.Appearances == 1));
        Assert.Equal(10, community.Count(e => e.Appearances == 0));
        Assert.All(community.Where(e => e.Appearances == 0),
            e => Assert.Equal(TierListCategory.Unrecorded, e.Category));
    }

    [Fact]
    [Trait("Verifies", "PMBTL-002")]
    public async Task TheCommandsMixReachesEveryReadAndTheWrite()
    {
        var user = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var scores = new List<(Guid, RecordedPhoenixScore)> { (user, Score(chart, 990_000)) };
        var charts = new List<Chart> { chart };
        GiveFullPools(charts, scores, user);

        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved, mix: MixEnum.Phoenix2);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand(MixEnum.Phoenix2)));

        var folder = saved.Single(f => f.Level == 20 && f.ChartType == ChartType.Single);
        Assert.Equal(MixEnum.Phoenix2, folder.Mix);
        Assert.Equal(1, folder.ByPeerKey[PumbilityPeers.Community].Entries.Single().Appearances);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-006")]
    public async Task PhoenixTwoWritesTheCommunityListAloneAndConsultsNoLadder()
    {
        var user = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build();
        var scores = new List<(Guid, RecordedPhoenixScore)> { (user, Score(chart, 990_000)) };
        var charts = new List<Chart> { chart };
        GiveFullPools(charts, scores, user);

        var saved = new List<SavedFolder>();
        var titles = new Mock<ITitleRepository>();
        var saga = BuildSaga(charts, scores, saved, mix: MixEnum.Phoenix2, titles: titles);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand(MixEnum.Phoenix2)));

        titles.Verify(t => t.GetUserIdsOnHighestLevel(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Never);
        var folder = saved.Single(f => f.Level == 20 && f.ChartType == ChartType.Single);
        Assert.Equal(new[] { PumbilityPeers.Community }, folder.ByPeerKey.Keys);
        Assert.Equal(1, folder.ByPeerKey[PumbilityPeers.Community].PeerCount);
    }

    [Fact]
    public async Task TheCompositionIsBuiltFromMergedPoolsAndOnlyFullOnes()
    {
        var user = Guid.NewGuid();
        var singles = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithLevel(20).WithType(ChartType.Single).Build()).ToArray();
        var doubles = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithLevel(20).WithType(ChartType.Double).Build()).ToArray();
        var scores = singles.Concat(doubles).Select(c => (user, Score(c, 990_000))).ToList();
        var saved = new List<SavedFolder>();
        var compositions = new List<PumbilityPoolCompositionRecord>();
        var saga = BuildSaga(singles.Concat(doubles), scores, saved, mix: MixEnum.Phoenix2,
            compositions: compositions);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand(MixEnum.Phoenix2)));

        Assert.All(saved, f => Assert.Empty(f.ByPeerKey));
        var composition = Assert.Single(compositions);
        Assert.Equal(MixEnum.Phoenix2, composition.Mix);
        Assert.Equal(Recorded, composition.ComputedAt);
        Assert.Equal(1, composition.PoolsCounted);
        var band = Assert.Single(composition.Bands.Where(b => b.Players > 0));
        Assert.Equal(50, band.ChartsPooled);
        Assert.True(band.Floor <= band.Total && (band.Ceiling == null || band.Total < band.Ceiling),
            $"{band.Total} filed under {band.Key} [{band.Floor}, {band.Ceiling})");
        Assert.Equal(50, band.GradeCounts[PhoenixLetterGrade.SSS]);
        Assert.Equal(20, band.AverageLevel);
    }

    [Fact]
    public async Task TheCompositionSumsAreExactlyTheDecomposePartsOfTheTopFifty()
    {
        var user = Guid.NewGuid();
        var charts = Enumerable.Range(0, 60)
            .Select(_ => new ChartBuilder().WithLevel(22).WithType(ChartType.Double).Build()).ToArray();
        var scores = charts.Select((c, i) => (user, Score(c, 999_000 - i * 1000))).ToList();
        var compositions = new List<PumbilityPoolCompositionRecord>();
        var saga = BuildSaga(charts, scores, new List<SavedFolder>(), mix: MixEnum.Phoenix2,
            compositions: compositions);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand(MixEnum.Phoenix2)));

        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var expected = scores.OrderByDescending(s => (int)s.Item2.Score!.Value)
            .Take(50)
            .Select(s => scoring.Decompose(charts.Single(c => c.Id == s.Item2.ChartId), s.Item2.Score!.Value,
                PhoenixPlate.MarvelousGame, false))
            .ToArray();
        var band = Assert.Single(Assert.Single(compositions).Bands.Where(b => b.Players > 0));
        Assert.Equal(expected.Sum(p => p.Base), band.LevelPart, 6);
        Assert.Equal(expected.Sum(p => p.FromGrade), band.ScorePart, 6);
        Assert.Equal(expected.Sum(p => p.FromPlate), band.PlatePart, 6);
        Assert.True(band.PlatePart > 0);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-002")]
    public async Task RiseCountsItsHalfDoublesAsItsDoublesAndWritesTheCommunityListAlone()
    {
        var user = Guid.NewGuid();
        var halfDouble = new ChartBuilder().WithLevel(20).WithType(ChartType.HalfDouble).WithMix(MixEnum.Rise).Build();
        var ballast = Enumerable.Range(0, 50)
            .Select(_ => new ChartBuilder().WithLevel(12).WithType(ChartType.HalfDouble).WithMix(MixEnum.Rise).Build())
            .ToArray();
        var charts = new List<Chart> { halfDouble };
        charts.AddRange(ballast);
        var scores = new List<(Guid, RecordedPhoenixScore)> { (user, Score(halfDouble, 990_000)) };
        scores.AddRange(ballast.Select(c => (user, Score(c, 900_000))));
        var titles = new Mock<ITitleRepository>();
        var saved = new List<SavedFolder>();
        var saga = BuildSaga(charts, scores, saved, mix: MixEnum.Rise, titles: titles);

        await saga.Consume(Context(new ProcessPumbilityTierListCommand(MixEnum.Rise)));

        var folder = saved.Single(f => f.Level == 20 && f.ChartType == ChartType.HalfDouble);
        Assert.Equal(MixEnum.Rise, folder.Mix);
        Assert.Equal(new[] { PumbilityPeers.Community }, folder.ByPeerKey.Keys);
        Assert.Equal(1, folder.ByPeerKey[PumbilityPeers.Community].Entries.Single().Appearances);
        Assert.DoesNotContain(saved, f => f.ChartType == ChartType.Double);
        titles.Verify(t => t.GetUserIdsOnHighestLevel(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static void GiveFullPools(List<Chart> charts, List<(Guid, RecordedPhoenixScore)> scores,
        params Guid[] users)
    {
        var ballast = Enumerable.Range(0, 50)
            .Select(_ => new ChartBuilder().WithLevel(12).WithType(ChartType.Single).Build()).ToArray();
        charts.AddRange(ballast);
        foreach (var user in users)
        foreach (var chart in ballast)
            scores.Add((user, Score(chart, 900_000)));
    }

    private static RecordedPhoenixScore Score(Chart chart, int score)
    {
        return new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.MarvelousGame, false, Recorded);
    }

    private static ConsumeContext<T> Context<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    private sealed record SavedFolder(MixEnum Mix, ChartType ChartType, int Level,
        IReadOnlyDictionary<string, PumbilityTierListFolder> ByPeerKey);

    private static TierListSaga BuildSaga(IEnumerable<Chart> charts,
        IReadOnlyCollection<(Guid UserId, RecordedPhoenixScore Record)> scores, List<SavedFolder> saved,
        IReadOnlyDictionary<int, Guid[]>? titleLevels = null, MixEnum mix = MixEnum.Phoenix,
        Mock<ITitleRepository>? titles = null, List<PumbilityPoolCompositionRecord>? compositions = null)
    {
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) => ids
                .Select(id => new PlayerStatsRecord(id, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1))
                .ToArray().AsEnumerable());

        var all = charts.ToArray();
        var chartRepo = new Mock<IChartRepository>();
        chartRepo.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum m, DifficultyLevel? level, ChartType? type, IEnumerable<Guid>? _,
                    CancellationToken _) =>
                m != mix
                    ? Array.Empty<Chart>()
                    : all.Where(c => level == null || c.Level == level)
                        .Where(c => type == null || c.Type == type));

        var byId = all.ToDictionary(c => c.Id);
        var scoreReader = new Mock<IScoreReader>();
        scoreReader.Setup(s => s.GetScores(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum m, ChartType type, DifficultyLevel level, CancellationToken _) =>
                m != mix
                    ? Array.Empty<(Guid, RecordedPhoenixScore)>()
                    : scores.Where(s =>
                        byId[s.Record.ChartId].Type == type && byId[s.Record.ChartId].Level == level));

        titles ??= new Mock<ITitleRepository>();
        titles.Setup(t => t.GetUserIdsOnHighestLevel(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel level, CancellationToken _) =>
                titleLevels != null && titleLevels.TryGetValue((int)level, out var users)
                    ? users
                    : Array.Empty<Guid>());

        var tierLists = new Mock<ITierListRepository>();
        tierLists.Setup(c => c.SavePumbilityTierLists(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                It.IsAny<DifficultyLevel>(),
                It.IsAny<IReadOnlyDictionary<string, PumbilityTierListFolder>>(),
                It.IsAny<CancellationToken>()))
            .Callback((MixEnum m, ChartType type, DifficultyLevel level,
                    IReadOnlyDictionary<string, PumbilityTierListFolder> byPeerKey,
                    CancellationToken _) =>
                saved.Add(new SavedFolder(m, type, level, byPeerKey)))
            .Returns(Task.CompletedTask);

        var composition = new Mock<IPumbilityPoolCompositionRepository>();
        composition.Setup(c => c.Save(It.IsAny<PumbilityPoolCompositionRecord>(), It.IsAny<CancellationToken>()))
            .Callback((PumbilityPoolCompositionRecord record, CancellationToken _) => compositions?.Add(record))
            .Returns(Task.CompletedTask);

        return new TierListSaga(new Mock<IChartDifficultyRatingRepository>().Object, chartRepo.Object,
            tierLists.Object, scoreReader.Object, new Mock<ICurrentUserAccessor>().Object,
            playerStats.Object, new Mock<IChartScoringLevelRepository>().Object,
            new Mock<IChartScoreStatsRepository>().Object, new Mock<IFolderCohortStatsRepository>().Object,
            titles.Object, composition.Object, FakeDateTime.At(Recorded).Object,
            new Mock<IMediator>().Object);
    }
}
