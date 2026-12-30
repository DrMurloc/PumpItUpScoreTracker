using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Tests.Components;

public sealed class ChartRecordPanelTests : ComponentTestBase
{
    private static readonly Guid ChartId = Guid.NewGuid();
    private readonly Mock<IMediator> _mediator = new();

    public ChartRecordPanelTests()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(new User(Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/avatar.png"), null));
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == DateTimeOffset.UtcNow));

        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { MakeChart(MixEnum.Prime2) }.AsEnumerable());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreJournalEntry>().AsEnumerable());
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private static Chart MakeChart(MixEnum mix) => new(ChartId, mix,
        new Song("Bad Apple!! feat. Nomico", SongType.Arcade, new Uri("https://piu.test/art.png"),
            TimeSpan.FromSeconds(100), "Alstroemeria Records", Bpm.From(140, 140)),
        ChartType.Single, 5, mix, "ANDAMIRO", 400);

    private IRenderedComponent<ChartRecordPanel> RenderPanel(MixEnum mix) =>
        RenderComponent<ChartRecordPanel>(p => p
            .Add(c => c.ChartId, ChartId)
            .Add(c => c.Mix, mix));

    [Fact]
    [Trait("Verifies", "RECORD-009")]
    public void ALegacyMixReadsItsBestFromTheLegacyStore()
    {
        _mediator.Setup(m => m.Send(It.Is<GetXXBestChartAttemptQuery>(q => q.Mix == MixEnum.Prime2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BestXXChartAttempt(MakeChart(MixEnum.Prime2),
                new XXChartAttempt(XXLetterGrade.S, false, (XXScore)255800, DateTimeOffset.UtcNow)));

        var cut = RenderPanel(MixEnum.Prime2);

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("No score yet", cut.Markup);
            Assert.Contains("/letters/s.png", cut.Markup);
            Assert.Contains("255,800", cut.Markup);
        });
        _mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void ALegacyMixAsksForNoScoreRanking()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BestXXChartAttempt(MakeChart(MixEnum.Prime2), null));

        var cut = RenderPanel(MixEnum.Prime2);

        cut.WaitForAssertion(() => Assert.Contains("No score yet", cut.Markup));
        _mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RECORD-004")]
    public async Task RecordingOnALegacyMixWritesALetterGradeNotAPhoenixScore()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BestXXChartAttempt(MakeChart(MixEnum.Prime2), null));

        var cut = RenderPanel(MixEnum.Prime2);
        cut.WaitForAssertion(() => Assert.Contains("No score yet", cut.Markup));

        await cut.Find(".chart-record-edit").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(4, cut.FindAll(".qr-grade-opt").Count));
        await cut.FindAll(".qr-grade-opt")[2].ClickAsync(new MouseEventArgs());
        await cut.Find(".qr-save-btn").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            _mediator.Verify(m => m.Send(It.Is<UpdateXXBestAttemptCommand>(c =>
                    c.Mix == MixEnum.Prime2 && c.LetterGrade == XXLetterGrade.S && !c.IsBroken),
                It.IsAny<CancellationToken>()), Times.Once);
            _mediator.Verify(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(),
                It.IsAny<CancellationToken>()), Times.Never);
        });
    }

    [Fact]
    [Trait("Verifies", "RECORD-001")]
    public async Task RecordingOnPhoenixStillWritesAPhoenixScore()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { MakeChart(MixEnum.Phoenix) }.AsEnumerable());
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecordedPhoenixScore?)null);
        _mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<Guid, PeerStanding>)new Dictionary<Guid, PeerStanding>());

        var cut = RenderPanel(MixEnum.Phoenix);
        cut.WaitForAssertion(() => Assert.Contains("No score yet", cut.Markup));

        await cut.Find(".chart-record-edit").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".qr-grade-opt")));

        var scoreInput = cut.Find(".qr-score-field input");
        await scoreInput.InputAsync(new ChangeEventArgs { Value = "987654" });
        await scoreInput.ChangeAsync(new ChangeEventArgs { Value = "987654" });
        cut.WaitForAssertion(() => Assert.False(cut.Find(".qr-save-btn").HasAttribute("disabled")));
        await cut.Find(".qr-save-btn").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                    c.Mix == MixEnum.Phoenix && c.Score != null && (int)c.Score.Value == 987654),
                It.IsAny<CancellationToken>()), Times.Once);
            _mediator.Verify(m => m.Send(It.IsAny<UpdateXXBestAttemptCommand>(),
                It.IsAny<CancellationToken>()), Times.Never);
        });
    }

    [Fact]
    [Trait("Verifies", "HISTORY-010")]
    public void TheirPlaysStandUnderTheirRecordTheOldestFirstAndWithoutAnyNothingDoes()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BestXXChartAttempt(MakeChart(MixEnum.Prime2), null));
        Assert.Empty(RenderPanel(MixEnum.Prime2).FindAll(".score-journey, .score-journey-empty"));
        var first = new ScoreJournalEntry(new DateTimeOffset(2026, 3, 4, 0, 0, 0, TimeSpan.Zero), ScoreJournalEntry.OfficialImportSource, Guid.NewGuid(), ChartId, 912_000, PhoenixPlate.FairGame, false);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { first, first with { OccurredAt = first.OccurredAt.AddDays(70), Score = 935_000, Mix = MixEnum.Phoenix2 } }.AsEnumerable());

        var plays = RenderPanel(MixEnum.Prime2).FindAll(".score-journey-row").Select(row => string.Join(' ', new[] { ".score-journey-date", ".mud-chip", ".score-journey-score" }.Select(part => row.QuerySelector(part)!.TextContent.Trim())));

        Assert.Equal(new[] { "2026-03-04 Phoenix 912,000", "2026-05-13 Phoenix 2 935,000" }, plays);
    }
}
