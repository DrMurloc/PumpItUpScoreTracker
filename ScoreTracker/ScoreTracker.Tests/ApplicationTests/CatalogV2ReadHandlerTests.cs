using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Domain.SecondaryPorts;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class CatalogV2ReadHandlerTests
{
    private static Chart ChartFor(Song song, ChartType type = ChartType.Single, int level = 17)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix, song, type, DifficultyLevel.From(level),
            MixEnum.Phoenix, null, 500);
    }

    private static Song SongFor(string name, decimal? bpm = null)
    {
        return new Song(Name.From(name), SongType.Arcade, new Uri("https://example.com/a.png"),
            TimeSpan.FromSeconds(100), Name.From("BanYa"), Bpm.From(bpm, bpm));
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public async Task EveryMixIsReturnedOldestFirst()
    {
        var mixes = await new GetMixesHandler().Handle(new GetMixesQuery(), CancellationToken.None);

        Assert.Equal(Enum.GetValues<MixEnum>().Length, mixes.Count);
        Assert.Equal(mixes.OrderBy(m => m.SortOrder).Select(m => m.Mix), mixes.Select(m => m.Mix));
    }

    [Fact]
    [Trait("Verifies", "CATALOG-002")]
    public async Task OnlyPhoenixScoredMixesReportModernScoring()
    {
        var mixes = await new GetMixesHandler().Handle(new GetMixesQuery(), CancellationToken.None);

        Assert.All(mixes.Where(m => m.Mix is MixEnum.Phoenix or MixEnum.Phoenix2 or MixEnum.Rise or MixEnum.RiseArcade),
            m => Assert.False(m.UsesLegacyScoring));
        Assert.All(mixes.Where(m => m.Mix is not (MixEnum.Phoenix or MixEnum.Phoenix2 or MixEnum.Rise or MixEnum.RiseArcade)),
            m => Assert.True(m.UsesLegacyScoring));
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public async Task MixNameIsTheEnumNameAndDisplayNameIsTheHumanOne()
    {
        var mixes = await new GetMixesHandler().Handle(new GetMixesQuery(), CancellationToken.None);
        var phoenix2 = mixes.Single(m => m.Mix == MixEnum.Phoenix2);

        Assert.Equal("Phoenix2", phoenix2.Name);
        Assert.Equal("Phoenix 2", phoenix2.DisplayName);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-004")]
    [Trait("Verifies", "CATALOG-016")]
    public async Task SongsAreDedupedAcrossTheirChartsAndCarryFullMetadata()
    {
        var bee = SongFor("Bee", 140m);
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetChartsWithGhosts(MixEnum.Phoenix, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                ChartFor(bee), ChartFor(bee, ChartType.Double, 21), ChartFor(SongFor("Alfa"))
            });

        var songs = await new GetSongsHandler(charts.Object)
            .Handle(new GetSongsQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(new[] { "Alfa", "Bee" }, songs.Select(s => s.Name.ToString()));
        var song = songs.Single(s => s.Name == Name.From("Bee"));
        Assert.Equal("BanYa", song.Artist.ToString());
        Assert.Equal(TimeSpan.FromSeconds(100), song.Duration);
        Assert.Equal(140m, song.MinBpm);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-016")]
    [Trait("Verifies", "GHOST-005")]
    public async Task AGhostsSongIsListedAndYieldsItsRowToASongOfTheSameName()
    {
        var song = SongFor("Galactic Terminus", 160m);
        var mix = SongFor("Galactic Terminus") with { Artist = Name.From("Various Artists"), Type = SongType.Remix };
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetChartsWithGhosts(MixEnum.Rise, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                ChartFor(mix) with { IsGhost = true }, ChartFor(song),
                ChartFor(SongFor("Midnight Sonata")) with { IsGhost = true }
            });

        var songs = await new GetSongsHandler(charts.Object)
            .Handle(new GetSongsQuery(MixEnum.Rise), CancellationToken.None);

        Assert.Equal(new[] { "Galactic Terminus", "Midnight Sonata" }, songs.Select(s => s.Name.ToString()));
        Assert.Equal("BanYa", songs[0].Artist.ToString());
    }

    [Fact]
    [Trait("Verifies", "CATALOG-016")]
    public async Task SongWithoutBpmReportsNullRatherThanZero()
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetChartsWithGhosts(MixEnum.Phoenix, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ChartFor(SongFor("Alfa")) });

        var songs = await new GetSongsHandler(charts.Object)
            .Handle(new GetSongsQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Null(songs.Single().MinBpm);
        Assert.Null(songs.Single().MaxBpm);
    }

    private static Mock<IChartSkillMetricRepository> MetricsFor(Guid chartId,
        params (string Name, decimal Value)[] metrics)
    {
        var repo = new Mock<IChartSkillMetricRepository>();
        repo.Setup(r => r.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [chartId] = metrics.Select(m => new ChartSkillMetric(chartId, m.Name, m.Value, null)).ToArray()
            });
        return repo;
    }

    [Fact]
    [Trait("Verifies", "PIUC-021")]
    public async Task ScalarMetricsAreLiftedOutOfTheBag()
    {
        var chartId = Guid.NewGuid();
        var repo = MetricsFor(chartId,
            (PiuCenterMetrics.Nps, 8.4m),
            (PiuCenterMetrics.DifficultyPrediction, 18.4m),
            (PiuCenterMetrics.SustainTime, 122m),
            (PiuCenterMetrics.TimeUnderTension, 140m),
            (PiuCenterMetrics.DataVersion, 50726m),
            (PiuCenterMetrics.LastSegmentIsPeak, 1m));

        var profile = (await new GetChartSkillProfilesHandler(repo.Object)
            .Handle(new GetChartSkillProfilesQuery(), CancellationToken.None)).Single();

        Assert.Equal(8.4, profile.Nps);
        Assert.Equal(18.4, profile.DifficultyPrediction);
        Assert.Equal(122, profile.SustainTimeSeconds);
        Assert.Equal(140, profile.TimeUnderTensionSeconds);
        Assert.Equal(50726, profile.DataVersion);
        Assert.True(profile.LastSegmentIsPeak);
    }

    [Fact]
    [Trait("Verifies", "PIUC-021")]
    public async Task PerSkillFamiliesJoinOnTheSkillName()
    {
        var chartId = Guid.NewGuid();
        var repo = MetricsFor(chartId,
            (PiuCenterMetrics.BadgeFractionPrefix + "twist_over90", 0.625m),
            (PiuCenterMetrics.Top3Prefix + "twist_over90", 1m),
            (PiuCenterMetrics.PracticeRankPrefix + "twist_over90", 4m),
            (PiuCenterMetrics.LastSegmentPrefix + "twist_over90", 1m));

        var profile = (await new GetChartSkillProfilesHandler(repo.Object)
            .Handle(new GetChartSkillProfilesQuery(), CancellationToken.None)).Single();

        var skill = Assert.Single(profile.Skills);
        Assert.Equal("twist_over90", skill.Name);
        Assert.Equal(0.625, skill.Fraction);
        Assert.Equal(1, skill.Top3Rank);
        Assert.Equal(4, skill.PracticeRank);
        Assert.True(skill.InLastSegment);
    }

    [Fact]
    [Trait("Verifies", "PIUC-021")]
    public async Task SkillAppearsWhenOnlyOneFamilyMentionsIt()
    {
        var chartId = Guid.NewGuid();
        var repo = MetricsFor(chartId, (PiuCenterMetrics.Top3Prefix + "split", 3m));

        var profile = (await new GetChartSkillProfilesHandler(repo.Object)
            .Handle(new GetChartSkillProfilesQuery(), CancellationToken.None)).Single();

        var skill = Assert.Single(profile.Skills);
        Assert.Equal("split", skill.Name);
        Assert.Null(skill.Fraction);
        Assert.Equal(3, skill.Top3Rank);
        Assert.False(skill.InLastSegment);
    }

    [Fact]
    [Trait("Verifies", "PIUC-021")]
    public async Task RarePatternsAreNotTreatedAsSkills()
    {
        var chartId = Guid.NewGuid();
        var repo = MetricsFor(chartId, (PiuCenterMetrics.RarePrefix + "bracket-5", 3m));

        var profile = (await new GetChartSkillProfilesHandler(repo.Object)
            .Handle(new GetChartSkillProfilesQuery(), CancellationToken.None)).Single();

        Assert.Empty(profile.Skills);
        var rare = Assert.Single(profile.RarePatterns);
        Assert.Equal("bracket-5", rare.Name);
        Assert.Equal(3, rare.Count);
    }

    [Fact]
    [Trait("Verifies", "PIUC-021")]
    public async Task ChartWithoutAnalysisReportsNullsRatherThanZeros()
    {
        var chartId = Guid.NewGuid();
        var repo = MetricsFor(chartId, (PiuCenterMetrics.BadgeFractionPrefix + "jump", 0.5m));

        var profile = (await new GetChartSkillProfilesHandler(repo.Object)
            .Handle(new GetChartSkillProfilesQuery(), CancellationToken.None)).Single();

        Assert.Null(profile.Nps);
        Assert.Null(profile.DifficultyPrediction);
        Assert.Null(profile.LastSegmentIsPeak);
    }
}
