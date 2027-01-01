using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetMostPlayedChartHandlerTests : FilterHandlerTestBase
{
    [Fact]
    [Trait("Verifies", "SONGPAGE-010")]
    public async Task OnlyTheseChartsAreCountedOnTheMixInViewAndOnceADay()
    {
        var (easy, hard) = (AChart("Good Night", 9), AChart("Good Night", 20));
        Seed(easy, hard, AChart("Another", 20));
        Count(Phoenix2, (easy, 41), (hard, 312));

        var most = await Ask(Phoenix2, easy, hard);
        var again = await Ask(Phoenix2, easy, hard);

        Assert.Equal(new MostPlayedChart(hard, 312), most);
        Assert.Equal(most, again);
        Scores.Verify(s => s.GetChartScoreAggregates(Phoenix2, It.Is<IReadOnlyCollection<Guid>>(charts => charts.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
        Scores.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-010")]
    public async Task WhatTheMixInViewDoesNotCountIsCountedOnPhoenix()
    {
        var phoenix = AChart("Good Night", 19, Phoenix);
        var xx = phoenix with { Mix = XX };
        var gone = AChart("Trashy Innocence", 24, XX);
        Seed(phoenix, xx, gone);
        Count(Phoenix, (phoenix, 88));

        Assert.Equal(new MostPlayedChart(phoenix, 88), await Ask(XX, xx));
        Assert.Null(await Ask(XX, gone));
    }

    private Task<MostPlayedChart?> Ask(MixEnum mix, params Chart[] charts)
    {
        return MostPlayedHandler().Handle(new GetMostPlayedChartQuery(charts.Select(chart => chart.Id).ToArray(), mix), CancellationToken.None);
    }

    private void Count(MixEnum mix, params (Chart Chart, int Players)[] counts)
    {
        Scores.Setup(s => s.GetChartScoreAggregates(mix, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(counts.Select(count => new ChartScoreAggregate(count.Chart.Id, count.Players)).ToArray());
    }
}
