using System.Text.Json;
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

    private (string[] Bars, string[] Colors) PlatesDrawn(MixEnum mix, params (PhoenixPlate? Plate, int Passes)[] bests)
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
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyDictionary<ParagonLevel, double>>());
        Mediator.Setup(m => m.Send(new GetPhoenixScoresForChartQuery(chart.Id, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(bests.SelectMany(b => Enumerable.Range(0, b.Passes).Select(_ =>
                new UserPhoenixScore(Guid.NewGuid(), chart.Id, "Player", 970_000, b.Plate, false))).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        var graphs = JSInterop.SetupModule(i => i.Identifier == "import").SetupModule("get_apexcharts", _ => true);
        this.RenderInteractive();

        var cut = RenderComponent<ChartEvidenceSection>(p => p
            .Add(c => c.ChartId, chart.Id)
            .Add(c => c.Mix, mix));

        cut.WaitForAssertion(() => Assert.Single(graphs.Invocations["blazor_apexchart.renderChart"]));
        using var drawn = JsonDocument.Parse(
            (string)graphs.Invocations["blazor_apexchart.renderChart"].Single().Arguments[2]!);
        return (drawn.RootElement.GetProperty("series")[0].GetProperty("data").EnumerateArray()
                .Select(b => $"{b.GetProperty("x").GetString()} {b.GetProperty("y").GetDecimal():0}").ToArray(),
            drawn.RootElement.GetProperty("colors").EnumerateArray().Select(c => c.GetString()!).ToArray());
    }
}
