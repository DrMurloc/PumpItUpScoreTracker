using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.TestHelpers;

public abstract class FilterHandlerTestBase
{
    private protected static readonly Guid PlayerOne = Guid.NewGuid();
    private protected static readonly Guid PlayerTwo = Guid.NewGuid();
    private protected static readonly DateTimeOffset Morning = new(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly PqlFactKeeper _everyMix;
    private readonly Dictionary<MixEnum, Dictionary<Guid, XXChartAttempt>> _letters = new();
    private readonly List<Chart> _seeded = new();

    private protected readonly Mock<IChartRepository> Charts = new();
    private protected readonly Mock<IDateTimeOffsetAccessor> Clock = FakeDateTime.At(Morning);
    private protected readonly Mock<IChartListRepository> Lists = new();
    private protected readonly Mock<IChartSkillMetricRepository> Metrics = new();
    private protected readonly Mock<IPumbilityPoolReader> Pools = new();
    private protected readonly Mock<IChartDifficultyRatingRepository> Ratings = new();
    private protected readonly Mock<IScoreReader> Scores = new();
    private protected readonly Mock<IChartScoringLevelRepository> ScoringLevels = new();
    private protected readonly Mock<ITierListRepository> TierLists = new();

    protected FilterHandlerTestBase()
    {
        _everyMix = new PqlFactKeeper(catalog =>
        {
            TimesEveryMixWasLaidOut++;
            return Facts().LayOut(catalog, Enum.GetValues<MixEnum>(), CancellationToken.None);
        }, _cache, Clock.Object, NullLogger<PqlFactKeeper>.Instance);
        Seed();
        Metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        TierLists.Setup(t => t.GetAllEntries(It.IsAny<MixEnum>(), It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        ScoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        Ratings.Setup(r => r.GetAllChartRatedDifficulties(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        Scores.Setup(s => s.GetLegacyBests(It.IsAny<IReadOnlyCollection<MixEnum>>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlyCollection<MixEnum> mixes, Guid userId, CancellationToken _) =>
            mixes.ToDictionary(mix => mix, mix => (IReadOnlyDictionary<Guid, XXChartAttempt>)
                (userId == PlayerOne ? _letters.GetValueOrDefault(mix) ?? [] : [])));
        Lists.Setup(l => l.GetSavedChartsByUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Pools.Setup(p => p.GetChartsInPool(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
    }

    private protected int TimesEveryMixWasLaidOut { get; private set; }

    private protected PqlFactReader Facts(IMemoryCache? cache = null)
    {
        var kept = cache ?? _cache;
        return new PqlFactReader(Charts.Object, ChartFacts(kept), Lists.Object, Pools.Object, _everyMix, kept, Clock.Object);
    }

    private ChartFactReader ChartFacts(IMemoryCache cache)
    {
        return new ChartFactReader(Metrics.Object, TierLists.Object, ScoringLevels.Object, Ratings.Object, Scores.Object,
            cache, Clock.Object);
    }

    private protected GetChartListHandler ListHandler()
    {
        return new GetChartListHandler(new ListFinder(Facts(), Names()), ChartFacts(_cache),
            new ChartListSorter(Charts.Object, ChartFacts(_cache), Names()));
    }

    private protected GetSongListHandler SongListHandler()
    {
        return new GetSongListHandler(new ListFinder(Facts(), Names()), Songs(), Names());
    }

    private protected GetPqlHelpHandler HelpHandler()
    {
        return new GetPqlHelpHandler(Facts(), Names());
    }

    private protected GetFilterOptionsHandler OptionsHandler()
    {
        return new GetFilterOptionsHandler(Facts(), Names());
    }

    private ChartNameReader Names()
    {
        return new ChartNameReader(Charts.Object, Songs(), Memory());
    }

    private protected GetMixNumbersHandler NumbersHandler()
    {
        return new GetMixNumbersHandler(Facts(), Names());
    }

    private protected GetSongsAtAddressHandler SongHandler()
    {
        return new GetSongsAtAddressHandler(Songs(), ChartFacts(_cache));
    }

    private protected GetMostPlayedChartHandler MostPlayedHandler()
    {
        return new GetMostPlayedChartHandler(Charts.Object, ChartFacts(_cache), _cache);
    }

    private protected SongReader Songs()
    {
        return new SongReader(Charts.Object, Memory());
    }

    private protected GetPeopleListHandler PeopleHandler()
    {
        return new GetPeopleListHandler(new ListFinder(Facts(), Names()), Songs());
    }

    private protected GetSongArtistHandler SongArtistHandler()
    {
        return new GetSongArtistHandler(Artists(), Songs(), Names());
    }

    private protected GetStepArtistHandler StepArtistHandler()
    {
        return new GetStepArtistHandler(Artists(), Charts.Object, ChartFacts(_cache), Names(), Memory(), _cache);
    }

    private protected GetMixListHandler MixListHandler()
    {
        return new GetMixListHandler(Mixes(), Memory());
    }

    private protected GetMixPageHandler MixPageHandler()
    {
        return new GetMixPageHandler(Mixes(), ChartFacts(_cache));
    }

    private protected GetUpdatePageHandler UpdatePageHandler()
    {
        return new GetUpdatePageHandler(Mixes());
    }

    private protected GetMixAddressesHandler MixAddressesHandler()
    {
        return new GetMixAddressesHandler(Mixes());
    }

    private MixReader Mixes()
    {
        return new MixReader(Songs(), Names());
    }

    private ArtistReader Artists()
    {
        return new ArtistReader(Songs(), new ListFinder(Facts(), Names()), Facts());
    }

    private CatalogMemory Memory()
    {
        return new CatalogMemory(ChartFacts(_cache), _cache);
    }

    private protected FindChartsHandler Handler(IMemoryCache? cache = null)
    {
        return new FindChartsHandler(Facts(cache));
    }

    private protected Task<FoundCharts> Ask(string filter, Guid? userId = null, MixEnum mix = MixEnum.Phoenix2,
        bool allowMistakes = false)
    {
        return Ask(filter, [mix], userId, allowMistakes);
    }

    private protected async Task<FoundCharts> Ask(string filter, IReadOnlyCollection<MixEnum> mixes, Guid? userId = null,
        bool allowMistakes = false)
    {
        var found = await Handler().Handle(new FindChartsQuery(mixes, filter, userId), CancellationToken.None);
        if (!allowMistakes) Assert.Null(found.Mistake);
        return found;
    }

    private protected void Seed(params Chart[] charts)
    {
        _seeded.AddRange(charts);
        SeedCatalog(Catalogs.Of(_seeded.ToArray()));
    }

    private protected void SeedCatalog(ChartCatalog catalog)
    {
        Charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
    }

    private protected void SeedTiers(MixEnum mix, string list, params (Chart Chart, TierListCategory Tier)[] tiers)
    {
        TierLists.Setup(t => t.GetAllEntries(mix, It.Is<Name>(name => name == list), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiers.Select((tier, i) => new SongTierListEntry(list, tier.Chart.Id, tier.Tier, i)).ToArray());
    }

    private protected void SeedBests(MixEnum mix, Guid userId, params RecordedPhoenixScore[] bests)
    {
        Scores.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(bests);
    }

    private protected void SeedLetters(MixEnum mix, params (Chart Chart, XXChartAttempt Best)[] bests)
    {
        _letters[mix] = bests.ToDictionary(best => best.Chart.Id, best => best.Best);
    }

    private protected static Chart AChart(string song, int level, MixEnum mix = MixEnum.Phoenix2,
        Func<ChartBuilder, ChartBuilder>? more = null)
    {
        var chart = new ChartBuilder().WithMix(mix).WithOriginalMix(mix).WithSongName(song).WithLevel(level);
        return (more?.Invoke(chart) ?? chart).Build();
    }
}
