using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetPlayersChartsHandlerTests : FilterHandlerTestBase
{
    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public async Task EachChartOfTheMixIsWhereThePlayerStandsOnIt()
    {
        var (toDo, top, broken, elsewhere, untouched) = (AChart("To Do", 20), AChart("Top", 24), AChart("Broken", 22), AChart("Elsewhere", 21, MixEnum.Phoenix), AChart("Untouched", 20));
        Seed(toDo, top, broken, elsewhere, elsewhere with { Mix = MixEnum.Phoenix2 }, untouched);
        SeedBests(MixEnum.Phoenix2, PlayerOne, ABest(toDo, 950_000), ABest(top, 980_000), ABest(broken, 900_000, isBroken: true));
        SeedBests(MixEnum.Phoenix, PlayerOne, ABest(elsewhere, 960_000));
        Lists.Setup(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new SavedChartRecord(ChartListType.ToDo, toDo.Id), new SavedChartRecord(ChartListType.Favorite, untouched.Id)]);
        Pools.Setup(p => p.GetChartsInPool(MixEnum.Phoenix2, PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid> { top.Id });

        var charts = await new GetPlayersChartsHandler(Facts()).Handle(new GetPlayersChartsQuery(MixEnum.Phoenix2, PlayerOne), CancellationToken.None);

        Assert.Equal([toDo.Id], charts.ToDo);
        Assert.Equal([top.Id], charts.InTheirTop50);
        Assert.Equal(Those(toDo, top), charts.Passed.Order());
        Assert.Equal(Those(toDo, top, elsewhere), charts.PassedOnSomeMix.Order());
        Assert.Equal(Those(toDo, top, broken), charts.Played.Order());
    }

    private static IEnumerable<Guid> Those(params Chart[] charts) => charts.Select(chart => chart.Id).Order();

    private static RecordedPhoenixScore ABest(Chart chart, int score, bool isBroken = false) => new(chart.Id, score, null, isBroken, Morning);
}
