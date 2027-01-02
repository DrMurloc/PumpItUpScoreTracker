using Bunit;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartEvidenceSectionTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "CSTATS-007")]
    public void ARiseChartsPlatesAreItsThreeMarksInTheColorsOfThePlatesTheyAreKeptAs()
    {
        var (bars, colors) = PlatesDrawn(MixEnum.Rise,
            (PhoenixPlate.PerfectGame, 6), (PhoenixPlate.UltimateGame, 2), (null, 4));

        Assert.Equal(new[] { "NM 0", "FC 2", "PG 6" }, bars);
        Assert.Equal(new[] { "SG", "UG", "PG" }.Select(MixThemes.PlateHex), colors);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "CSTATS-007")]
    public void TheOtherMixesKeepAllEightPlates(MixEnum mix)
    {
        var (bars, colors) = PlatesDrawn(mix, (PhoenixPlate.TalentedGame, 40), (PhoenixPlate.MarvelousGame, 12));

        Assert.Equal(new[] { "RG 0", "FG 0", "TG 40", "MG 12", "SG 0", "EG 0", "UG 0", "PG 0" }, bars);
        Assert.Equal(new[] { "RG", "FG", "TG", "MG", "SG", "EG", "UG", "PG" }.Select(MixThemes.PlateHex), colors);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, "AAA 20", "S 45", "SS 85")]
    [InlineData(MixEnum.Phoenix2, "AAA 60", "S 65", "SS 70")]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "CSTATS-003")]
    [Trait("Verifies", "CSTATS-006")]
    public void TheLetterGradesDrawnAreThoseOfTheMixTheChartIsShownOn(MixEnum mix, params string[] drawn)
    {
        var cut = Shown(mix, letters: new()
        {
            [MixEnum.Phoenix] = new() { [ParagonLevel.SS] = 85, [ParagonLevel.AAA] = 20, [ParagonLevel.S] = 45 },
            [MixEnum.Phoenix2] = new() { [ParagonLevel.SS] = 70, [ParagonLevel.AAA] = 60, [ParagonLevel.S] = 65 }
        });

        Assert.Equal(drawn, cut.FindComponents<ApexCharts.ApexPointSeries<ChartEvidenceSection.LetterPoint>>()
            .SelectMany(graph => graph.Instance.Items).Select(point => $"{point.Label} {point.Percentile}"));
    }

    private (string[] Bars, string[] Colors) PlatesDrawn(MixEnum mix, params (PhoenixPlate? Plate, int Passes)[] bests)
    {
        var cut = Shown(mix, bests);

        var bars = cut.FindComponent<ApexCharts.ApexPointSeries<ChartEvidenceSection.PlatePoint>>().Instance;
        var graph = cut.FindComponent<ApexCharts.ApexChart<ChartEvidenceSection.PlatePoint>>().Instance;
        return (bars.Items.Select(p => $"{p.Label} {p.Count}").ToArray(), graph.Options.Colors.ToArray());
    }

    private IRenderedComponent<ChartEvidenceSection> Shown(MixEnum mix, (PhoenixPlate? Plate, int Passes)[]? bests = null,
        Dictionary<MixEnum, Dictionary<ParagonLevel, double>>? letters = null)
    {
        var chart = new Chart(Guid.NewGuid(), mix,
            new Song("Bee", SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), "BanYa",
                Bpm.From(160, 160)),
            ChartType.Single, 18, mix, null, 700);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartVerdictFacet>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartLetterDifficultiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetChartLetterDifficultiesQuery asked, CancellationToken _) =>
                letters?.GetValueOrDefault(asked.Mix) is { } kept
                    ? new Dictionary<Guid, IReadOnlyDictionary<ParagonLevel, double>> { [chart.Id] = kept }
                    : new Dictionary<Guid, IReadOnlyDictionary<ParagonLevel, double>>());
        Mediator.Setup(m => m.Send(new GetPhoenixScoresForChartQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync((bests ?? []).SelectMany(b => Enumerable.Range(0, b.Passes).Select(_ =>
                new UserPhoenixScore(Guid.NewGuid(), chart.Id, "Player", 970_000, b.Plate, false))).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        this.RenderInteractive();

        return RenderComponent<ChartEvidenceSection>(p => p
            .Add(c => c.ChartId, chart.Id)
            .Add(c => c.Mix, mix));
    }
}
