using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetScoreWorthsHandlerTests
{
    private static readonly Guid Player = Guid.NewGuid();
    private static readonly ScoringConfiguration Prices = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    private readonly List<Chart> _charts = new();
    private readonly List<RecordedPhoenixScore> _bests = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Chart _chart;

    public GetScoreWorthsHandlerTests()
    {
        _chart = AChart(20);
        _scores.Setup(s => s.GetBestScores(MixEnum.Phoenix2, Player, It.IsAny<CancellationToken>())).ReturnsAsync(() => _bests.ToArray());
        _mediator.Setup(m => m.Send(new GetTop50ForPlayerQuery(Player, null, 51, MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _bests.Where(best => !best.IsBroken).OrderByDescending(Worth).Take(51).ToArray());
    }

    private Chart AChart(int level, ChartType type = ChartType.Single)
    {
        _charts.Add(new ChartBuilder().WithMix(MixEnum.Phoenix2).WithLevel(level).WithType(type).Build());
        return _charts[^1];
    }

    private double Worth(RecordedPhoenixScore best)
    {
        return Price(_charts.Single(chart => chart.Id == best.ChartId), best.Score!.Value, best.Plate ?? PhoenixPlate.RoughGame);
    }

    private static double Price(Chart chart, int score, PhoenixPlate plate) => Prices.GetScore(chart, score, plate, false);

    private void Best(Chart chart, int score, PhoenixPlate? plate = PhoenixPlate.FairGame, bool isBroken = false)
    {
        _bests.Add(new RecordedPhoenixScore(chart.Id, score, plate, isBroken, DateTimeOffset.UnixEpoch));
    }

    private void Fifty(int level, int count = 50)
    {
        for (var i = 0; i < count; i++) Best(AChart(level), 970_000);
    }

    private async Task<ScoreWorths> Ask(params int[] scores)
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(_charts);
        return await new GetScoreWorthsHandler(_mediator.Object, charts.Object, _scores.Object).Handle(
            new GetScoreWorthsQuery(Player, _chart.Id, MixEnum.Phoenix2, scores.Select(PhoenixScore.From).ToArray()), CancellationToken.None);
    }

    [Fact]
    public async Task ABestIsWorthWhatItsPlateMakesItAndABetterScoreAddsTheDifference()
    {
        Fifty(20, 30);
        Best(_chart, 984_156, PhoenixPlate.SuperbGame);
        Best(AChart(24), 990_000);
        Fifty(18, 30);

        var worths = (await Ask(984_156, 985_000, 1_000_000)).ByScore;

        var now = Price(_chart, 984_156, PhoenixPlate.SuperbGame);
        Assert.Equal(new ScoreWorth(now, 0, 2), worths[984_156]);
        Assert.Equal(new ScoreWorth(Price(_chart, 985_000, PhoenixPlate.SuperbGame), Price(_chart, 985_000, PhoenixPlate.SuperbGame) - now, 2), worths[985_000]);
        Assert.Equal(Price(_chart, 1_000_000, PhoenixPlate.PerfectGame), worths[1_000_000].Pumbility);
    }

    [Fact]
    public async Task ANewChartTakesTheFiftiethsPlaceAndAddsWhatItsWorthMore()
    {
        Fifty(20, 49);
        Best(AChart(19), 960_000);

        var worths = (await Ask(700_000, 960_000, 970_000)).ByScore;

        var fiftieth = Worth(_bests[^1]);
        Assert.Equal((0d, (int?)null), (worths[700_000].Gain, worths[700_000].PlaceInTop50));
        Assert.Equal(50, worths[960_000].PlaceInTop50);
        Assert.Equal(new ScoreWorth(Price(_chart, 970_000, PhoenixPlate.TalentedGame), Price(_chart, 970_000, PhoenixPlate.TalentedGame) - fiftieth, 1), worths[970_000]);
    }

    [Fact]
    public async Task ABestOutsideTheTopFiftyAddsOnlyWhatPassesTheFiftieth()
    {
        Fifty(21);
        Best(_chart, 960_000);

        var worths = (await Ask(960_000, 1_000_000)).ByScore;

        Assert.Null(worths[960_000].PlaceInTop50);
        Assert.Equal(Price(_chart, 1_000_000, PhoenixPlate.PerfectGame) - Worth(_bests[0]), worths[1_000_000].Gain, 6);
    }

    [Fact]
    public async Task WhileTheTopFiftyHasRoomAScoreAddsAllOfItsWorth()
    {
        Fifty(24, 49);
        Best(_chart, 960_000, isBroken: true);

        var worth = (await Ask(970_000)).ByScore[970_000];

        Assert.Equal(new ScoreWorth(worth.Pumbility, worth.Pumbility, 50), worth);
    }

    [Fact]
    public async Task OfTwoWorthTheSameTheOneAlreadyThereStandsFirst()
    {
        Best(AChart(20), 984_156, PhoenixPlate.MarvelousGame);
        Best(_chart, 984_000, PhoenixPlate.MarvelousGame);
        Best(AChart(20), 984_500, PhoenixPlate.MarvelousGame);

        Assert.Equal(2, (await Ask(984_000)).ByScore[984_000].PlaceInTop50);
    }

    [Fact]
    public async Task WhatIsUsualInAFolderIsTheMiddleOfItsOtherPasses()
    {
        foreach (var score in new[] { 990_000, 941_000, 930_000 }) Best(AChart(20), score);
        Best(AChart(20), 999_000, isBroken: true);
        Best(AChart(21), 999_000);
        Best(AChart(20, ChartType.Double), 999_000);
        Best(_chart, 1_000_000);

        Assert.Equal(new MiddleScore(941_000, 3), (await Ask()).UsualInFolder);
    }

    [Fact]
    public async Task AChartThatCountsForNothingIsWorthNothing()
    {
        Fifty(20, 3);
        _charts.Remove(_chart);
        _charts.Add(new ChartBuilder().WithId(_chart.Id).WithMix(MixEnum.Phoenix2).WithType(ChartType.CoOp).WithLevel(2).Build());

        Assert.Equal(new ScoreWorth(0, 0, null), (await Ask(990_000)).ByScore[990_000]);

        _charts.RemoveAt(_charts.Count - 1);
        Assert.Equal(ScoreWorths.None, await Ask(990_000));
    }

    [Theory]
    [InlineData(984_156, 991_204, false)]
    [InlineData(984_156, 912_000, false)]
    [InlineData(930_000, 991_204, false)]
    [InlineData(984_156, 991_204, true)]
    public async Task WhatASaveAddedIsWhatAPerfectGameWouldAddBeforeItLessWhatItWouldAddAfter(int before, int after, bool isBroken)
    {
        Fifty(20);
        Best(_chart, before, PhoenixPlate.MarvelousGame);
        var (left, total) = ((await Ask(PhoenixScore.Max)).ByScore[PhoenixScore.Max].Gain, Total());

        _bests.RemoveAt(_bests.Count - 1);
        Best(_chart, after, isBroken ? null : PhoenixPlate.SuperbGame, isBroken);

        Assert.Equal(Total() - total, left - (await Ask(PhoenixScore.Max)).ByScore[PhoenixScore.Max].Gain, 6);

        double Total() => _bests.Where(best => !best.IsBroken).Select(Worth).OrderDescending().Take(50).Sum();
    }

    [Fact]
    public async Task AMixWithoutPumbilityIsNeverPriced()
    {
        Assert.Equal(ScoreWorths.None, await new GetScoreWorthsHandler(_mediator.Object, Mock.Of<IChartRepository>(), _scores.Object)
            .Handle(new GetScoreWorthsQuery(Player, _chart.Id, MixEnum.XX, [900_000]), CancellationToken.None));
        _scores.VerifyNoOtherCalls();
    }
}
