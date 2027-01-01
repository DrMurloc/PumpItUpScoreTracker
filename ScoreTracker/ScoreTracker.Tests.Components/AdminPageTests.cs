using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using AdminPage = ScoreTracker.Web.Pages.Admin.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AdminPageTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    public AdminPageTests()
    {
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Now);
        Services.AddSingleton(clock.Object);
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
        Mediator.Verify(m => m.Send(It.IsAny<GetCrashesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static RunRecord Run(string name, DateTimeOffset endedAt, RunOutcome outcome) =>
        new(Guid.NewGuid(), name, RunKind.Job, endedAt.AddMinutes(-3), endedAt, outcome, 1, TimeSpan.FromMinutes(3), [], 0, 0);

    private string WhatCrashed(params RunRecord[] crashes)
    {
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        Mediator.Setup(m => m.Send(new GetCrashesQuery(Now.AddDays(-7)), It.IsAny<CancellationToken>())).ReturnsAsync(crashes);
        return RenderComponent<AdminPage>().Find("[data-testid=crashed-runs]").TextContent;
    }

    [Fact]
    [Trait("Verifies", "NAV-018")]
    public void TheAdminHomeSaysHowManyRunsCrashedInSevenDaysAndWhichWasTheLatest()
    {
        var at = new DateTimeOffset(2026, 12, 30, 9, 33, 0, TimeSpan.Zero);

        Assert.Equal("2 runs crashed in the last seven days, 1 of them cut short by a restart. The latest: process-pass-tier-list, 2026-12-30 09:33 UTC.",
            WhatCrashed(Run("process-pass-tier-list", at, RunOutcome.Crashed), Run("rebuild-leaderboards", at.AddDays(-2), RunOutcome.CutShort)));
    }

    [Fact]
    [Trait("Verifies", "NAV-018")]
    public void AWeekWithoutACrashSaysSo()
    {
        Assert.Equal("The run log has no crash in the last seven days.", WhatCrashed());
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    public async Task EveryButtonThatStartsWorkInTheBackgroundIsAPressByItsName()
    {
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        var presses = new List<PressCommand>();
        Mediator.Setup(m => m.Send(It.IsAny<PressCommand>(), It.IsAny<CancellationToken>()))
            .Callback((MediatR.IRequest<Guid> press, CancellationToken _) => presses.Add((PressCommand)press)).ReturnsAsync(Guid.NewGuid());
        var page = RenderComponent<AdminPage>();

        foreach (var id in page.FindAll("button[data-testid]").Select(button => button.GetAttribute("data-testid")).ToArray())
            await page.Find($"[data-testid={id}]").ClickAsync(new MouseEventArgs());

        Assert.Equal(new (string, object)[]
        {
            ("Rebuild Latest Sessions", new RebuildLatestSessionsCommand()),
            ("Flush Stuck Score Batches", new FlushOverdueScoreBatchesCommand()),
            ("Backfill Highlights", new BackfillPlayerHighlightsCommand()),
            ("Backfill max combos", new BackfillMaxCombosCommand()),
            ("Backfill stage break causes", new BackfillStageBreakCausesCommand()),
            ("Reprocess step files", new ReprocessStepFilesCommand()),
            ("Re-price Phoenix ratings", new RecalculateMixRatingsCommand(MixEnum.Phoenix)),
            ("Re-price Phoenix 2 ratings", new RecalculateMixRatingsCommand(MixEnum.Phoenix2)),
            ("Re-price Rise ratings", new RecalculateMixRatingsCommand(MixEnum.Rise)),
            ("Re-price Rise Arcade ratings", new RecalculateMixRatingsCommand(MixEnum.RiseArcade)),
            ("Rebuild Phoenix PUMBILITY tier lists", new ProcessPumbilityTierListCommand(MixEnum.Phoenix)),
            ("Rebuild Phoenix 2 PUMBILITY tier lists", new ProcessPumbilityTierListCommand(MixEnum.Phoenix2)),
            ("Rebuild Rise PUMBILITY tier lists", new ProcessPumbilityTierListCommand(MixEnum.Rise)),
            ("Rebuild Rise Arcade PUMBILITY tier lists", new ProcessPumbilityTierListCommand(MixEnum.RiseArcade)),
            ("Rebuild Hardmode charts", new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)),
            ("Rebuild Phoenix Speed tier list", new ProcessSpeedTierListCommand(MixEnum.Phoenix)),
            ("Rebuild Phoenix 2 Speed tier list", new ProcessSpeedTierListCommand(MixEnum.Phoenix2))
        }, presses.Select(press => (press.Button, press.Messages.Single())));
    }
}
