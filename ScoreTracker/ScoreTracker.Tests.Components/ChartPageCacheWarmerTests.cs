using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartPageCacheWarmerTests
{
    [Fact]
    public async Task AStartReadsWhatAChartsPageNeedsOnTheMixVisitorsLandOnFirst()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IEnumerable<Chart>> asked, CancellationToken _) => [ChartOn(((GetChartsQuery)asked).Mix)]);
        var warmed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mixes = new List<MixEnum>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([])
            .Callback((IRequest<IReadOnlyList<ChartVerdictFacet>> asked, CancellationToken _) =>
            {
                mixes.Add(((GetChartVerdictQuery)asked).Mix);
                if (mixes.Count == 2) warmed.SetResult();
            });
        await using var services = new ServiceCollection().AddSingleton(mediator.Object).BuildServiceProvider();

        await new ChartPageCacheWarmer(services, NullLogger<ChartPageCacheWarmer>.Instance).StartAsync(CancellationToken.None);
        await warmed.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([MixEnum.Phoenix2, MixEnum.Phoenix], mixes);
    }

    private static Chart ChartOn(MixEnum mix) =>
        new(Guid.NewGuid(), mix, new Song("Conflict", SongType.Arcade, new Uri("https://example.invalid/conflict.png"), TimeSpan.FromMinutes(2), "Siromaru + Cranky", null), ChartType.Single, 20, mix, null, null);
}
