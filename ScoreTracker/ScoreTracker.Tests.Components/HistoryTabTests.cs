using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;

namespace ScoreTracker.Tests.Components;

public sealed class HistoryTabTests : OneChartTestBase
{
    private const string History = "[data-panel=History]";

    [Fact]
    [Trait("Verifies", "HISTORY-016")]
    public void EveryPlayIsThereTheNewestFirstAgainstTheirBestOnItsOwnMix()
    {
        TheirBestIs(Best(935_000));
        Played(
            On(MixEnum.XX, 1) with { LegacyGrade = XXLetterGrade.A, IsBroken = true },
            On(MixEnum.XX, 2) with { LegacyGrade = XXLetterGrade.S, LegacyScore = 12_640_500 },
            On(MixEnum.Phoenix, 3, 941_806),
            On(MixEnum.Phoenix2, 4) with { IsStageBroken = true, IsBroken = true, Judgements = new JudgementCounts(1_000, 91, 0, 0, 0) },
            On(MixEnum.Phoenix2, 5, 912_000, PhoenixPlate.FairGame),
            On(MixEnum.Rise, 6, 985_628),
            On(MixEnum.Phoenix2, 7, 935_000, PhoenixPlate.MarvelousGame),
            On(MixEnum.Phoenix2, 8, 940_000) with { IsBroken = true },
            On(MixEnum.Phoenix2, 9, 930_297, PhoenixPlate.TalentedGame));

        var dialog = OpenOn(DetailsTab.History);

        Assert.Equal(
        [
            "Phoenix 2 | 930,297 | −4,703", "Phoenix 2 | 940,000Broken | ", "Phoenix 2 | 935,000Best | +23,000", "Rise | 985,628 | Account: New pass", "Phoenix 2 | 912,000 | Account: New pass",
            "Phoenix 2 | Stage break · 93% in | ", "Phoenix | 941,806 | Account: New pass", "XX | 12,640,500 | Account: New pass", "XX | Broken | "
        ], Read(dialog));
        Assert.Equal([PhoenixPlate.TalentedGame, null, PhoenixPlate.MarvelousGame, null, PhoenixPlate.FairGame, null, null, null], dialog.FindComponents<Score>().Where(score => score.Instance.Size == Size.Small).Select(score => score.Instance.Value.Result.Plate));
        Assert.Equal("2026-07-09T00:00:00Z", dialog.Find($"{History} tbody time").GetAttribute("datetime"));
    }

    [Theory]
    [Trait("Verifies", "HISTORY-016")]
    [InlineData(MixEnum.Phoenix, 1_091, "Stage break")]
    [InlineData(MixEnum.Phoenix2, null, "Stage break")]
    [InlineData(MixEnum.Phoenix2, 1_091, "Stage break · 93% in")]
    public void AStageBreakSaysHowFarOnlyOnTheMixShownAndWithItsJudgments(MixEnum mix, int? judged, string says)
    {
        TheirBestIs(null);
        Played(On(mix, 1) with { IsStageBroken = true, IsBroken = true, Judgements = judged is { } notes ? new JudgementCounts(notes, 0, 0, 0, 0) : null });

        Assert.Equal([$"{mix.GetName()} | {says} | "], Read(OpenOn(DetailsTab.History)));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-016")]
    public void AMixScoredInLettersHasNoPointsToSetAgainstTheirBest()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new BestXXChartAttempt(NineteenFifty, new XXChartAttempt(XXLetterGrade.S, false, null, When)));
        Played(On(MixEnum.XX, 1) with { LegacyGrade = XXLetterGrade.A }, On(MixEnum.XX, 2) with { LegacyGrade = XXLetterGrade.S });

        var dialog = OpenOn(DetailsTab.History, mix: MixEnum.XX);

        Assert.Equal(["When", "Score"], dialog.FindAll($"{History} thead th").Select(Plain));
        Assert.Equal(["XX | Best", "XX | A"], Read(dialog));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-007")]
    [Trait("Verifies", "HISTORY-016")]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void ItIsOfferedToWhoeverPlayedTheChartOnAnyMixAndToNobodyElse(bool isSignedIn, bool hasPlayed, bool isOffered)
    {
        if (isSignedIn) TheirBestIs(null);
        Mediator.Setup(m => m.Send(new HasPlayedChartQuery(NineteenFifty.Id), It.IsAny<CancellationToken>())).ReturnsAsync(hasPlayed);

        var dialog = OpenOn(DetailsTab.History);

        Assert.Equal(isOffered, dialog.FindAll("[role=tab]").Select(Plain).Contains("History"));
        Assert.Equal(isOffered ? "History" : "Scores", Plain(dialog, "[role=tab][aria-selected=true]"));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>()), isOffered ? Times.Once : Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>()), isSignedIn ? Times.Once : Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    public async Task ARememberedHistoryTabWaitsUntilItIsKnownWhetherTheyPlayedIt()
    {
        SignIn();
        UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("History");
        var played = new TaskCompletionSource<bool>();
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).Returns(played.Task);
        var dialog = Open();
        Assert.Empty(dialog.FindAll("[role=tab]"));
        Assert.True(dialog.Find(".cd-about").HasAttribute("data-waits"));

        await dialog.InvokeAsync(() => played.SetResult(true));

        dialog.WaitForAssertion(() => Assert.Equal("History", Plain(dialog, "[role=tab][aria-selected=true]")));
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task WhenItCanNotBeReadItSaysSoAndAPressAsksAgain()
    {
        TheirBestIs(Best(935_000));
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Raw words")).ReturnsAsync([On(MixEnum.Phoenix2, 1, 935_000)]);
        var dialog = OpenOn(DetailsTab.History);
        Assert.DoesNotContain("Raw words", dialog.Markup);

        await dialog.Find($"{History} .piu-notice button").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Phoenix 2 | 935,000 | Account: New pass"], Read(dialog));
    }

    private static ScoreJournalEntry On(MixEnum mix, int day, int? score = null, PhoenixPlate? plate = null) =>
        new(new DateTimeOffset(2026, 7, day, 0, 0, 0, TimeSpan.Zero), ScoreJournalEntry.OfficialImportSource, Owner.Id, NineteenFifty.Id, score, plate, false, mix);

    private void Played(params ScoreJournalEntry[] plays)
    {
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mediator.Setup(m => m.Send(new GetChartScoreJourneyQuery(NineteenFifty.Id, null), It.IsAny<CancellationToken>())).ReturnsAsync(plays);
    }

    private static string[] Read(IRenderedFragment dialog) => dialog.FindAll($"{History} tbody tr").Select(row => string.Join(" | ", row.Children.Select(cell => cell.QuerySelector("small") is { } mix ? Plain(mix) : string.Concat(cell.QuerySelectorAll(".n, .broken, .piu-tag").Select(Plain)) is { Length: > 0 } score ? score : Plain(cell)))).ToArray();
}
