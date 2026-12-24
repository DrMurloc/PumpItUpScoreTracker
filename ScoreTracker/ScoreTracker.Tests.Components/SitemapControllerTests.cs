using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Controllers;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SitemapControllerTests
{
    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task ThePairPlayersLookForFollowsTheTimelinesPairsOnce()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MoMSeasonListing>());

        var result = Assert.IsType<ContentResult>(
            await new SitemapController(mediator.Object).GetSitemap(CancellationToken.None));

        var pairs = XDocument.Parse(result.Content!).Descendants()
            .Where(e => e.Name.LocalName == "loc" && e.Value.Contains("/MixChanges/"))
            .Select(e => new Uri(e.Value).AbsolutePath)
            .ToArray();
        Assert.Equal(new[]
        {
            "/MixChanges/phoenix/rise-arcade", "/MixChanges/rise-arcade/rise", "/MixChanges/rise/phoenix-2",
            "/MixChanges/phoenix/phoenix-2"
        }, pairs.TakeLast(4));
        Assert.Equal(pairs.Length, pairs.Distinct().Count());
    }
}
