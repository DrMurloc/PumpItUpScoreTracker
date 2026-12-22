using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.Domain.Models;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class BlendedTierListHandlerTests
{
    [Fact]
    [Trait("Verifies", "CTIER-002")]
    public async Task PopularityLensMapsCategoriesAndLeavesUnrankedChartsUnrecorded()
    {
        var ranked = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var unranked = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var charts = ChartsMock(new[] { ranked, unranked });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Popularity",
            new[] { new SongTierListEntry("Popularity", ranked.Id, TierListCategory.Easy, 0) });
        var handler = BuildHandler(charts: charts, mediator: mediator);

        var result = await handler.Handle(Query("Popularity"), CancellationToken.None);

        Assert.Equal(TierListCategory.Easy, result.Entries.Single(e => e.ChartId == ranked.Id).Category);
        Assert.Equal(TierListCategory.Unrecorded, result.Entries.Single(e => e.ChartId == unranked.Id).Category);
        Assert.False(result.IsProvisionalFallback);
    }

    [Fact]
    [Trait("Verifies", "CTIER-005")]
    public async Task ProvisionalFallbackFromAnySourcePropagates()
    {
        var chart = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var charts = ChartsMock(new[] { chart });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Popularity",
            new[] { new SongTierListEntry("Popularity", chart.Id, TierListCategory.Easy, 0) },
            isProvisional: true);
        var handler = BuildHandler(charts: charts, mediator: mediator);

        var result = await handler.Handle(Query("Popularity"), CancellationToken.None);

        Assert.True(result.IsProvisionalFallback);
    }

    [Fact]
    [Trait("Verifies", "CTIER-001")]
    public async Task CommunityPassLensReadsNoPersonalData()
    {
        var chart = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var charts = ChartsMock(new[] { chart });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Pass Count",
            new[] { new SongTierListEntry("Pass Count", chart.Id, TierListCategory.Hard, 0) });
        var scores = new Mock<IScoreReader>();
        var playerStats = new Mock<IPlayerStatsReader>();
        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores,
            playerStats: playerStats);

        var result = await handler.Handle(Query("Pass", personalized: false), CancellationToken.None);

        Assert.Equal(TierListCategory.Hard, result.Entries.Single(e => e.ChartId == chart.Id).Category);
        scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        playerStats.Verify(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        mediator.Verify(m => m.Send(It.IsAny<GetMyRelativeTierListQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(MixEnum.Rise, TierListCategory.Hard)]
    [InlineData(MixEnum.RiseArcade, TierListCategory.Unrecorded)]
    [Trait("Verifies", "CTIER-001")]
    public async Task ScoreDifficultyReadsRisesOwnScoresListAndLeavesRiseArcadeNotRated(MixEnum mix,
        TierListCategory expected)
    {
        var chart = new ChartBuilder().WithLevel(18).WithType(ChartType.Single).Build();
        var stored = new Mock<ITierListRepository>();
        stored.Setup(t => t.GetAllEntries(It.IsAny<MixEnum>(), It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SongTierListEntry>());
        foreach (var (builtFor, category) in new[]
                 {
                     (MixEnum.Phoenix, TierListCategory.VeryEasy), (MixEnum.Phoenix2, TierListCategory.VeryEasy),
                     (MixEnum.Rise, TierListCategory.Hard)
                 })
            stored.Setup(t => t.GetAllEntries(builtFor, "Scores", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new SongTierListEntry("Scores", chart.Id, category, 0) });
        var storedLists = new GetTierListHandler(stored.Object);
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<TierListResult> query, CancellationToken token) =>
                storedLists.Handle((GetTierListWithFallbackQuery)query, token));
        var handler = BuildHandler(charts: ChartsMock(new[] { chart }), mediator: mediator);

        var result = await handler.Handle(
            new GetBlendedTierListQuery(ChartType.Single, DifficultyLevel.From(18), "Score", false, Mix: mix),
            CancellationToken.None);

        Assert.Equal(expected, Assert.Single(result.Entries).Category);
        Assert.False(result.IsProvisionalFallback);
    }

    [Fact]
    public async Task UnknownLensThrows()
    {
        var handler = BuildHandler();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.Handle(Query("Wombo Combo"), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-003")]
    public async Task ScoreLensRanksTheFolderByWhatPeersAtYourLevelActuallyScore()
    {
        var comfortable = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var ordinary = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var punishing = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var userId = Guid.NewGuid();
        var peer = Guid.NewGuid();
        var otherPeer = Guid.NewGuid();

        var charts = ChartsMock(new[] { comfortable, ordinary, punishing });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Scores", Array.Empty<SongTierListEntry>());

        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatsFor(userId, doublesCompetitive: 17.5));
        playerStats.Setup(p => p.GetPlayersByCompetitiveRange(MixEnum.Phoenix, ChartType.Double, 17.5,
                TierListBlendBuilder.ProjectionCompetitiveWindow, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { peer, otherPeer });
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                StatsFor(peer, doublesCompetitive: 17.5), StatsFor(otherPeer, doublesCompetitive: 17.5)
            });

        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScoresInLevelRange(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                ChartType.Double, It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                PeerScoreOn(peer, comfortable, 985_000), PeerScoreOn(otherPeer, comfortable, 980_000),
                PeerScoreOn(peer, ordinary, 950_000), PeerScoreOn(otherPeer, ordinary, 945_000),
                PeerScoreOn(peer, punishing, 910_000), PeerScoreOn(otherPeer, punishing, 905_000)
            });

        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores,
            playerStats: playerStats);

        var result = await handler.Handle(Query("Score", personalized: true, userId: userId),
            CancellationToken.None);

        var comfortableEntry = result.Entries.Single(e => e.ChartId == comfortable.Id);
        var punishingEntry = result.Entries.Single(e => e.ChartId == punishing.Id);
        Assert.True(comfortableEntry.Category < punishingEntry.Category,
            $"the chart peers score 985k on ({comfortableEntry.Category}) should rank easier " +
            $"than the one they score 910k on ({punishingEntry.Category})");
    }

    [Fact]
    [Trait("Verifies", "PERSTL-003")]
    public async Task TooFewProjectedChartsToHaveASpreadStaySilent()
    {
        var reached = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var unreached = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var userId = Guid.NewGuid();
        var peer = Guid.NewGuid();

        var charts = ChartsMock(new[] { reached, unreached });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Scores", new[]
        {
            new SongTierListEntry("Scores", reached.Id, TierListCategory.Hard, 0),
            new SongTierListEntry("Scores", unreached.Id, TierListCategory.Hard, 1)
        });

        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatsFor(userId, doublesCompetitive: 17.5));
        playerStats.Setup(p => p.GetPlayersByCompetitiveRange(MixEnum.Phoenix, ChartType.Double, 17.5,
                TierListBlendBuilder.ProjectionCompetitiveWindow, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { peer });
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { StatsFor(peer, doublesCompetitive: 17.5) });

        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScoresInLevelRange(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                ChartType.Double, It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { PeerScoreOn(peer, reached, 985_000) });

        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores,
            playerStats: playerStats);

        var result = await handler.Handle(Query("Score", personalized: true, userId: userId),
            CancellationToken.None);

        Assert.All(result.Entries, e => Assert.Equal(TierListCategory.Unrecorded, e.Category));
    }

    [Fact]
    [Trait("Verifies", "PMBTL-011")]
    public async Task Phoenix2PumbilityLensCountsTheProjectorsPeersPools()
    {
        var userId = Guid.NewGuid();
        var holder = Guid.NewGuid();
        var other = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var pool = FullPool(ChartType.Double);
        var charts = ChartsMock(pool.Append(chart));
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Pass Count", Array.Empty<SongTierListEntry>());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScoresInLevelRange(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(),
                ChartType.Double, It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, ChartType _, DifficultyLevel _, DifficultyLevel _,
                    CancellationToken _) => ids.SelectMany(id => (id == holder ? pool.Take(49).Append(chart) : pool)
                    .Select(c => PeerScoreOn(id, c, 950_000))).ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatsWithPools(userId, singles: 0, doubles: 17_500));
        playerStats.Setup(p => p.GetPlayersByPoolOfType(MixEnum.Phoenix2, ChartType.Double, 17_000, 17_750,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { holder, other, userId });
        var tierLists = new Mock<ITierListRepository>();
        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores,
            playerStats: playerStats, tierLists: tierLists);

        var result = await handler.Handle(new GetBlendedTierListQuery(ChartType.Double, DifficultyLevel.From(17),
            "PUMBILITY", true, userId, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(2, result.PeerCount);
        Assert.Equal(1, result.Appearances![chart.Id]);
        tierLists.Verify(c => c.GetPumbilityTierList(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
            It.IsAny<DifficultyLevel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-010")]
    public async Task TheViewerIsNeverOneOfTheirOwnPeers()
    {
        var userId = Guid.NewGuid();
        var peer = Guid.NewGuid();
        var mine = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var theirs = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var pool = FullPool(ChartType.Double, 49);
        var charts = ChartsMock(pool.Append(mine).Append(theirs));
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Pass Count", Array.Empty<SongTierListEntry>());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScoresInLevelRange(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(),
                ChartType.Double, It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, ChartType _, DifficultyLevel _, DifficultyLevel _,
                    CancellationToken _) => ids.SelectMany(id => pool.Append(id == userId ? mine : theirs)
                    .Select(c => PeerScoreOn(id, c, 950_000))).ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatsWithPools(userId, singles: 0, doubles: 17_500));
        playerStats.Setup(p => p.GetPlayersByPoolOfType(MixEnum.Phoenix2, ChartType.Double, 17_000, 17_750,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { userId, peer });
        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores, playerStats: playerStats);

        var result = await handler.Handle(new GetBlendedTierListQuery(ChartType.Double, DifficultyLevel.From(17),
            "PUMBILITY", true, userId, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(1, result.PeerCount);
        Assert.Equal(0, result.Appearances![mine.Id]);
        Assert.Equal(1, result.Appearances[theirs.Id]);
    }

    private static Chart[] FullPool(ChartType type, int count = 50)
    {
        return Enumerable.Range(0, count)
            .Select(_ => new ChartBuilder().WithLevel(15).WithType(type).Build())
            .ToArray();
    }

    private static PlayerStatsRecord StatsWithPools(Guid userId, double singles, double doubles)
    {
        return new PlayerStatsRecord(userId, 0, 1, 0, 0, 0, singles + doubles, 0, 0, singles, 0, 0, doubles, 0, 0,
            1, 1, 1);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-011")]
    public async Task Phoenix2PumbilityLensIsSilentWithoutAFullPoolOfTheType()
    {
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithLevel(17).WithType(ChartType.Double).Build();
        var charts = ChartsMock(new[] { chart });
        var mediator = new Mock<IMediator>();
        SetupTierList(mediator, "Pass Count", Array.Empty<SongTierListEntry>());
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScoresInLevelRange(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(),
                ChartType.Double, It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 49).Select(_ => PeerScoreOn(userId,
                new ChartBuilder().WithLevel(15).WithType(ChartType.Double).Build(), 950_000)).ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(StatsWithPools(userId, singles: 0, doubles: 18_500));
        var tierLists = new Mock<ITierListRepository>();
        var handler = BuildHandler(charts: charts, mediator: mediator, scores: scores,
            playerStats: playerStats, tierLists: tierLists);

        var result = await handler.Handle(new GetBlendedTierListQuery(ChartType.Double, DifficultyLevel.From(17),
            "PUMBILITY", true, userId, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(0, result.PeerCount);
        Assert.All(result.Entries, e => Assert.Equal(TierListCategory.Unrecorded, e.Category));
        playerStats.Verify(p => p.GetPlayersByPoolOfType(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
            It.IsAny<double>(), It.IsAny<double>(), It.IsAny<CancellationToken>()), Times.Never);
        tierLists.Verify(c => c.GetPumbilityTierList(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
            It.IsAny<DifficultyLevel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static UserPhoenixScore PeerScoreOn(Guid userId, Chart chart, int score)
    {
        return new UserPhoenixScore(userId, chart.Id, "Peer", score, null, false, true,
            new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private static GetBlendedTierListQuery Query(string lens, bool personalized = false, Guid? userId = null)
    {
        return new GetBlendedTierListQuery(ChartType.Double, DifficultyLevel.From(17), lens, personalized, userId);
    }

    private static void SetupTierList(Mock<IMediator> mediator, string name,
        IEnumerable<SongTierListEntry> entries, bool isProvisional = false)
    {
        mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        mediator.Setup(m => m.Send(It.Is<GetTierListWithFallbackQuery>(q => (string)q.TierListName == name),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(entries.ToArray(), isProvisional));
    }

    private static Mock<IChartRepository> ChartsMock(IEnumerable<Chart> charts)
    {
        var all = charts.ToArray();
        var m = new Mock<IChartRepository>();
        m.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? level, ChartType? type, IEnumerable<Guid>? _,
                    CancellationToken _) =>
                all.Where(c => level == null || c.Level == level).Where(c => type == null || c.Type == type));
        return m;
    }

    private static PlayerStatsRecord StatsFor(Guid userId, double singlesCompetitive = 1,
        double doublesCompetitive = 1)
    {
        return new PlayerStatsRecord(userId,
            TotalRating: 0, HighestLevel: 1, ClearCount: 0, CoOpRating: 0, CoOpScore: 0,
            SkillRating: 0, SkillScore: 0, SkillLevel: 0,
            SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
            DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
            CompetitiveLevel: (singlesCompetitive + doublesCompetitive) / 2,
            SinglesCompetitiveLevel: singlesCompetitive,
            DoublesCompetitiveLevel: doublesCompetitive);
    }

    private static BlendedTierListHandler BuildHandler(
        Mock<IChartRepository>? charts = null,
        Mock<IMediator>? mediator = null,
        Mock<IScoreReader>? scores = null,
        Mock<IPlayerStatsReader>? playerStats = null,
        Mock<ITierListRepository>? tierLists = null)
    {
        charts ??= ChartsMock(Array.Empty<Chart>());
        mediator ??= new Mock<IMediator>();
        scores ??= new Mock<IScoreReader>();
        if (playerStats == null)
        {
            playerStats = new Mock<IPlayerStatsReader>();
            playerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum _, Guid id, CancellationToken _) => StatsFor(id));
        }
        if (tierLists == null)
        {
            tierLists = new Mock<ITierListRepository>();
            tierLists.Setup(c => c.GetPumbilityTierList(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                    It.IsAny<DifficultyLevel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PumbilityTierListFolder(Array.Empty<PumbilityTierListRecord>(), 0));
        }
        return new BlendedTierListHandler(mediator.Object, charts.Object,
            new Mock<ICurrentUserAccessor>().Object, new MemoryCache(new MemoryCacheOptions()),
            new ScoreProjector(scores.Object, playerStats.Object, new Mock<IPlayerHistoryRepository>().Object,
                NoBoard.Reader),
            tierLists.Object, new Mock<ITitleRepository>().Object, scores.Object);
    }
}
