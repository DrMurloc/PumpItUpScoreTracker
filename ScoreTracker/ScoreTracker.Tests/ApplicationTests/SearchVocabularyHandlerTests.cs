using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SearchVocabularyHandlerTests
{
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();
    private readonly Mock<IChartScoringLevelRepository> _scoringLevels = new();

    public SearchVocabularyHandlerTests()
    {
        _charts.Setup(c => c.GetChartMixLevels(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid, MixEnum, int, int?, VersionStamp?)>());
        _metrics.Setup(m => m.GetMetricsByChart(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        _scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
    }

    private SearchVocabularyHandler BuildHandler()
    {
        return new SearchVocabularyHandler(_charts.Object, _metrics.Object, _scoringLevels.Object);
    }

    private static Chart MakeChart(string song, string artist, string? stepArtist, MixEnum mix)
    {
        return new Chart(Guid.NewGuid(), mix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/a.png"), TimeSpan.FromMinutes(2),
                artist, Bpm.From(150, 150)),
            ChartType.Double, 19, mix, stepArtist == null ? (Name?)null : Name.From(stepArtist), null);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-009")]
    public async Task TheBadgeCloudIsTheDistinctTopThreeVocabularyDisplayNamed()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        _metrics.Setup(m => m.GetMetricsByChart("PiuCenter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [a] = new[]
                {
                    new ChartSkillMetric(a, "top3:drill", 1m, null),
                    new ChartSkillMetric(a, "badge_fraction:jump", 0.9m, null),
                    new ChartSkillMetric(a, "nps", 11m, null)
                },
                [b] = new[]
                {
                    new ChartSkillMetric(b, "top3:drill", 1m, null),
                    new ChartSkillMetric(b, "top3:twist_over90", 1m, null)
                }
            });

        var badges = await BuildHandler().Handle(new GetSearchBadgesQuery(), CancellationToken.None);

        Assert.Equal(2, badges.Count);
        Assert.Contains(badges, x => x is { Key: "drill", DisplayName: "Drills" });
        Assert.Contains(badges, x => x is { Key: "twist_over90", DisplayName: "Over-90 Twists" });
        Assert.DoesNotContain(badges, x => x.Key == "jump" || x.Key == "nps");
    }

    [Fact]
    [Trait("Verifies", "CHARTS-009")]
    public async Task ArtistDictionariesAreDistinctAcrossTheScope()
    {
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                MakeChart("A", "BanYa", "EXC", MixEnum.Phoenix),
                MakeChart("B", "banya", null, MixEnum.Phoenix),
                MakeChart("C", "Doin", "SPHAM", MixEnum.Phoenix)
            });

        var artists = await BuildHandler().Handle(new GetSearchArtistsQuery(MixEnum.Phoenix),
            CancellationToken.None);
        var stepArtists = await BuildHandler().Handle(new GetSearchStepArtistsQuery(MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Equal(2, artists.Count);
        Assert.Equal(new[] { "EXC", "SPHAM" }, stepArtists.Select(s => s.Value).OrderBy(s => s));
        Assert.All(stepArtists, s => Assert.True(s.ChartCount > 0));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-012")]
    public async Task TheScoringLevelTrackRunsOverTheLevelsChartsHaveWhateverOthersLack()
    {
        var easiest = MakeChart("A", "BanYa", null, MixEnum.Phoenix);
        var hardest = MakeChart("B", "BanYa", null, MixEnum.Phoenix);
        var unmeasured = MakeChart("C", "BanYa", null, MixEnum.Phoenix);
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { easiest, hardest, unmeasured });
        _scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [easiest.Id] = 4.3, [hardest.Id] = 22.6 });

        var ranges = await BuildHandler().Handle(new GetSearchRangesQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(4, ranges.ScoringLevelMin);
        Assert.Equal(23, ranges.ScoringLevelMax);
    }
}
