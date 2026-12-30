using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Competition.MoM;
using ScoreTracker.Web.Services.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class MoMSubmitPageTests : ComponentTestBase
{
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid BoardId = Guid.NewGuid();
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(105);

    public MoMSubmitPageTests()
    {
        Services.AddSingleton(Mock.Of<IUiSettingsAccessor>());
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private static Chart Chart(string name, int level, int seconds) =>
        new(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(Name.From(name), SongType.Arcade, new Uri("https://example.invalid/s.png"),
                TimeSpan.FromSeconds(seconds), Name.From("artist"), null),
            ChartType.Double, DifficultyLevel.From(level), MixEnum.Phoenix, null, null);

    private static MoMSessionChart Row(Chart chart, int score, int points) =>
        new(chart, score, PhoenixPlate.MarvelousGame, false, points, 0, (int)chart.Level + .5, null);

    private void Draft(IReadOnlyList<MoMSessionChart>? charts = null, bool published = false,
        TimeSpan? songTime = null, TimeSpan? beforeLast = null)
    {
        var rows = charts ?? new[] { Row(Chart("Gargoyle", 20, 115), 986121, 868) };
        var song = songTime ?? TimeSpan.FromTicks(rows.Sum(r => r.Chart.Song.Duration.Ticks));
        var view = new MoMDraftView(SessionId, BoardId, Guid.NewGuid(), "Summer 2026", MixEnum.Phoenix2,
            ChartType.Double, published, Window, song,
            beforeLast ?? (rows.Count == 0 ? TimeSpan.Zero : song - rows[^1].Chart.Song.Duration),
            rows.Sum(r => r.SessionScore), null, rows);
        Mediator.Setup(m => m.Send(It.IsAny<GetMoMDraftQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(view);
    }

    private IRenderedComponent<Submit> Render() =>
        RenderComponent<Submit>(p => p.Add(x => x.SessionId, SessionId));

    [Fact]
    [Trait("Verifies", "MOMREC-003")]
    public void TheDraftLeadsWithTheBudgetAndSaysWhoCanSeeIt()
    {
        Draft();

        var cut = Render();

        Assert.Contains("Draft · only you can see this", cut.Find("[data-testid=mom-submit-state]").TextContent);
        Assert.Contains("Phoenix 2", cut.Find(".pmb-eyebrow").TextContent);
        Assert.Contains("Summer 2026", cut.Find(".pmb-eyebrow").TextContent);
        var budget = cut.Find("[data-testid=mom-budget]");
        Assert.Contains("0:01:55", budget.TextContent);
        Assert.Contains("of 1:45:00", budget.TextContent);
        Assert.DoesNotContain("blocked", budget.ClassName);
        Assert.Contains("A chart may start until the bar is full", budget.TextContent);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-003")]
    public void ASessionWhoseChartsBeforeTheLastFillTheWindowCannotTakeAnother()
    {
        Draft(songTime: TimeSpan.FromMinutes(110), beforeLast: TimeSpan.FromMinutes(106));

        var cut = Render();

        var budget = cut.Find("[data-testid=mom-budget]");
        Assert.Contains("blocked", budget.ClassName);
        Assert.Contains("Window full", budget.TextContent);
        Assert.Contains("Nothing more can start.", budget.TextContent);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-003")]
    [Trait("Verifies", "MOMREC-006")]
    public void TheClosingChartOverhangsAndTheWindowIsFullBehindIt()
    {
        Draft(songTime: TimeSpan.FromMinutes(107), beforeLast: TimeSpan.FromMinutes(103));

        var cut = Render();

        var budget = cut.Find("[data-testid=mom-budget]");
        Assert.Contains("closing chart", cut.Find("[data-testid=mom-session-row]").TextContent);
        Assert.Contains("Window full", budget.TextContent);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-006")]
    public void EveryChartIsARowWithItsPositionAndItsPoints()
    {
        Draft(new[]
        {
            Row(Chart("Gargoyle", 20, 115), 986121, 868),
            Row(Chart("Ugly Dee", 17, 96), 970915, 368),
            Row(Chart("4NT", 20, 105), 992796, 838)
        });

        var cut = Render();

        var rows = cut.FindAll("[data-testid=mom-session-row]");
        Assert.Equal(3, rows.Count);
        Assert.Contains("1", rows[0].QuerySelector(".mom-ordn")!.TextContent);
        Assert.Contains("Ugly Dee", rows[1].TextContent);
        Assert.Contains("368 pts", rows[1].TextContent);
        Assert.Contains("2,074", cut.Find(".mom-sess-total").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-012")]
    public void AnEmptyDraftSaysSoAndCannotBePublished()
    {
        Draft(Array.Empty<MoMSessionChart>());

        var cut = Render();

        Assert.NotEmpty(cut.FindAll("[data-testid=mom-session-empty]"));
        Assert.True(cut.Find("[data-testid=mom-publish]").HasAttribute("disabled"));
    }

    private IRenderedFragment WithItsDialogs() => Render(page =>
    {
        page.OpenComponent<MudDialogProvider>(0);
        page.CloseComponent();
        page.OpenComponent<Submit>(1);
        page.AddAttribute(2, nameof(Submit.SessionId), (Guid?)SessionId);
        page.CloseComponent();
    });

    private static Task PressAsync(IRenderedFragment page, string testId) => page.Find($"[data-testid={testId}]").ClickAsync(new MouseEventArgs());

    [Fact]
    [Trait("Verifies", "MOMREC-002")]
    public void RecordingOnABoardOpensADraftOnItInPlaceOfTheAddress()
    {
        Mediator.Setup(m => m.Send(new CreateMoMDraftCommand(BoardId), It.IsAny<CancellationToken>())).ReturnsAsync(SessionId);

        RenderComponent<Submit>(p => p.Add(x => x.BoardId, BoardId));

        var sent = Assert.Single(Services.GetRequiredService<FakeNavigationManager>().History);
        Assert.Equal(($"/MarchOfMurlocs/Session/{SessionId}/Edit", true), (sent.Uri, sent.Options.ReplaceHistoryEntry));
    }

    [Fact]
    [Trait("Verifies", "MOMREC-009")]
    public async Task TheNightThatIsPickedInTheDialogGoesIntoTheDraftAndThePageShowsIt()
    {
        var night = new DateTimeOffset(2026, 7, 12, 20, 0, 0, TimeSpan.Zero);
        var (slam, gargoyle) = (Chart("Slam", 24, 120), Chart("Gargoyle", 20, 115));
        var plays = new[] { (slam, night.AddDays(-1)), (slam, night), (gargoyle, night.AddMinutes(4)) }
            .Select((play, at) => new MoMImportPlay(at, play.Item1, play.Item2, 980_000 + at, PhoenixPlate.MarvelousGame, false, false, false)).ToArray();
        Mediator.Setup(m => m.Send(new GetMoMImportCandidatesQuery(SessionId), It.IsAny<CancellationToken>())).ReturnsAsync(new MoMImportCandidates(ChartType.Double, Window, plays,
            [new MoMImportBlock(0, 0, plays[0].PlayedAt, plays[0].PlayedAt, 1, TimeSpan.FromMinutes(2), TimeSpan.Zero, false, null), new MoMImportBlock(1, 2, plays[1].PlayedAt, plays[2].PlayedAt, 2, TimeSpan.FromMinutes(4), TimeSpan.Zero, false, TimeSpan.FromDays(1))],
            1, 2, new MoMImportChecks(2, 2_100, TimeSpan.FromMinutes(4), false, TimeSpan.FromMinutes(6), false, null, null, null, [], 0, 0)));
        Mediator.Setup(m => m.Send(It.IsAny<ImportMoMDraftFromJournalCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new MoMImportResult(2, 0, 0, 0, []))
            .Callback(() => Draft([Row(slam, 980_001, 1_450), Row(gargoyle, 980_002, 650)]));
        Draft([]);
        var page = WithItsDialogs();

        var opened = PressAsync(page, "mom-open-import");
        page.WaitForAssertion(() => Assert.Equal(3, page.FindAll("[data-testid=mom-import-play]").Count));
        Assert.Equal("Add 2 charts", page.Find("[data-testid=mom-import-add]").TextContent.Trim());
        await PressAsync(page, "mom-import-add");
        await opened;

        Mediator.Verify(m => m.Send(new ImportMoMDraftFromJournalCommand(SessionId, night, night.AddMinutes(4)), It.IsAny<CancellationToken>()), Times.Once);
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("[data-testid=mom-session-row]").Count));
        Assert.Contains("2 charts", page.Find("[data-testid=mom-budget]").TextContent);
    }

    [Theory]
    [Trait("Verifies", "MOMREC-012")]
    [InlineData("Back", false)]
    [InlineData("Publish", true)]
    public async Task PublishAsksOnceMoreAndOnlyAYesPutsItOnTheBoard(string answer, bool isPublished)
    {
        Draft();
        Mediator.Setup(m => m.Send(It.IsAny<PublishMoMSessionCommand>(), It.IsAny<CancellationToken>())).Callback(() => Draft(published: true));
        var page = WithItsDialogs();

        var pressed = PressAsync(page, "mom-publish");
        page.WaitForAssertion(() => Assert.Contains("Cannot be edited afterwards — delete and record again instead.", page.Find(".mud-dialog").TextContent));
        Mediator.Verify(m => m.Send(It.IsAny<PublishMoMSessionCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        await page.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == answer).ClickAsync(new MouseEventArgs());
        await pressed;

        Mediator.Verify(m => m.Send(new PublishMoMSessionCommand(SessionId), It.IsAny<CancellationToken>()), Times.Exactly(isPublished ? 1 : 0));
        page.WaitForAssertion(() => Assert.Contains(isPublished ? "on the board" : "Draft", page.Find("[data-testid=mom-submit-state]").TextContent));
        Assert.Equal(isPublished ? 1 : 0, page.FindAll("[data-testid=mom-published]").Count);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-013")]
    public void ThePublishedStateReplacesTheFormAndOffersTheImageFirst()
    {
        Draft(published: true);

        var cut = Render();

        Assert.Contains("on the board", cut.Find("[data-testid=mom-submit-state]").TextContent);
        var published = cut.Find("[data-testid=mom-published]");
        Assert.Contains("Frozen: to change it, delete and record again.", published.TextContent);
        Assert.Contains("Download image", published.QuerySelectorAll("a")[0].TextContent);
        Assert.Empty(cut.FindAll("[data-testid=mom-entry]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-budget]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-session-remove]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-publish]"));
    }

    [Fact]
    [Trait("Verifies", "MOMREC-001")]
    public void SomeoneElsesSessionIsNotDrawnAtAll()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMoMDraftQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MoMDraftView?)null);

        var cut = Render();

        Assert.NotEmpty(cut.FindAll("[data-testid=mom-submit-missing]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-session]"));
    }

    [Fact]
    [Trait("Verifies", "MOMREC-001")]
    public void ASignedOutVisitorIsToldNothingAboutTheSession()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        Draft();

        var cut = Render();

        Assert.NotEmpty(cut.FindAll("[data-testid=mom-submit-missing]"));
        Mediator.Verify(m => m.Send(It.IsAny<GetMoMDraftQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MOMREC-014")]
    public void APublishedSessionCanBeTakenOffTheBoard()
    {
        Draft(published: true);

        var cut = Render();

        Assert.Contains("Frozen", cut.Find("[data-testid=mom-published]").TextContent);
        Assert.Single(cut.FindAll("[data-testid=mom-delete-published]"));
    }

    [Fact]
    [Trait("Verifies", "MOMREC-013")]
    public void DownloadImageLandsWhereTheImageIsMade()
    {
        Draft(published: true);

        var cut = Render();

        var buttons = cut.FindAll("[data-testid=mom-published] a");
        var download = buttons.Single(b => b.TextContent.Contains("Download image"));
        Assert.EndsWith("?download=1", download.GetAttribute("href"));
    }
}
