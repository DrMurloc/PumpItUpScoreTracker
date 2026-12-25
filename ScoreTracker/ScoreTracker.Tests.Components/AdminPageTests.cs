using System;
using System.Linq;
using System.Threading;
using Bunit;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using AdminPage = ScoreTracker.Web.Pages.Admin.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AdminPageTests : ComponentTestBase
{
    public AdminPageTests()
    {
        Services.AddSingleton(Mock.Of<IBus>());
        Services.AddSingleton(Mock.Of<IChartRepository>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetSearchCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SearchCountRecord(true, 412, 57, 23), new SearchCountRecord(false, 98, 11, 4) });
    }

    [Fact]
    [Trait("Verifies", "NAV-018")]
    [Trait("Verifies", "SEARCH-028")]
    public void TheAdminHomeShowsTheMonthsSearchesForPhonesAndDesktops()
    {
        CurrentUser.SetupGet(c => c.User).Returns(Owner);

        var table = RenderComponent<AdminPage>().Find("[data-testid=search-counts]");

        Assert.Equal(new[] { "Screen", "Searches", "Found nothing", "Questions that found nothing" },
            table.QuerySelectorAll("th").Select(cell => cell.TextContent));
        Assert.Equal(new[] { "Phones 412 57 23", "Desktops 98 11 4" }, table.QuerySelectorAll("tbody tr")
            .Select(row => string.Join(' ', row.QuerySelectorAll("td").Select(cell => cell.TextContent))));
        Mediator.Verify(m => m.Send(It.IsAny<GetSearchCountsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-028")]
    public void NobodyElseIsToldHowSearchesEnd()
    {
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), Name.From("PlayerOne"), true, null,
            new Uri("https://example.com/one.png"), null));

        RenderComponent<AdminPage>();

        Mediator.Verify(m => m.Send(It.IsAny<GetSearchCountsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
