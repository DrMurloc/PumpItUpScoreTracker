using ScoreTracker.ScoreLedger.Contracts;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using LeaderboardScope = ScoreTracker.Web.Components.ChartLeaderboardScopes.LeaderboardScope;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class WalkingThroughAListTests : OneChartTestBase
{
    private static readonly Chart Kugutsu = Named("Kugutsu", 20);
    private static readonly Chart Papasito = Named("Papasito", 20);
    private static readonly Chart Odin = Named("Odin", 21);

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-010")]
    public async Task NextShowsTheNextChartOfTheListOnTheTabThatIsOpenAndItsEndsAreOff()
    {
        var dialog = Open(Kugutsu, more: p => p.Add(d => d.List, Listed(NineteenFifty, Kugutsu, Papasito)));
        Assert.Equal(("2 of 3 in S20", "Kugutsu", "1950", "Papasito"), Shown(dialog));
        Assert.All(dialog.FindAll(".foot > .piu-walk"), button => Assert.True(button.HasAttribute("data-leaves")));
        await dialog.FindAll("[role=tab]").Single(tab => tab.TextContent == "Stats").ClickAsync(new MouseEventArgs());

        await NextAsync(dialog);

        Assert.Equal(("3 of 3 in S20", "Papasito", "Kugutsu", null), Shown(dialog));
        Assert.Equal("Stats", OpenTab(dialog));
        Assert.Equal("Papasito S20, 3 of 3 in S20", Plain(dialog, ".titles > [role=status]"));

        await PreviousAsync(dialog);
        await PreviousAsync(dialog);

        Assert.Equal(("1 of 3 in S20", "1950", null, "Kugutsu"), Shown(dialog));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-002")]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData(FeatureState.Live, "XX", "Rise")]
    [InlineData(FeatureState.Dark, null, null)]
    public async Task InAListOverSeveralMixesEachChartIsShownOnItsOwnAndAnotherThanTheMixInViewIsNamed(FeatureState everyMix, string? first, string? third)
    {
        Toggles.Set(FeatureToggle.EveryMix, everyMix);
        var mixes = new[] { MixEnum.XX, MixEnum.Phoenix2, MixEnum.Rise };
        var dialog = Open(NineteenFifty, MixEnum.XX, p => p.Add(d => d.List, () => new[] { NineteenFifty, Kugutsu, Papasito }.Zip(mixes, (chart, mix) => new ChartInList(chart) { Mix = mix })));

        Assert.Equal(first, OnMix());
        await NextAsync(dialog);
        Assert.Null(OnMix());
        await NextAsync(dialog);
        Assert.Equal(third, OnMix());

        Mediator.Verify(m => m.Send(new GetPhoenixScoresForChartQuery(Kugutsu.Id, MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetPhoenixScoresForChartQuery(Papasito.Id, MixEnum.Rise), It.IsAny<CancellationToken>()), Times.Once);

        string? OnMix() => dialog.FindAll(".titles .on-mix").SingleOrDefault()?.TextContent;
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData(ChartType.Single, 20, MixEnum.Phoenix2, "1 of 2")]
    [InlineData(ChartType.HalfDouble, 21, MixEnum.Rise, "1 of 2 in HD21")]
    public void TheFolderIsNamedOnlyWhereEveryChartIsOfOneAndInTheWordsOfTheMix(ChartType type, int level, MixEnum mix, string says)
    {
        var (first, second) = (Named("Uh-Heung", 21, type), Named("Anchor", level, type));

        Assert.Equal(says, Plain(Open(first, mix, p => p.Add(d => d.List, Listed(first, second))), ".titles > .where"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData("none")]
    [InlineData("one chart")]
    [InlineData("others")]
    public void AChartByItselfHasNoPlaceAndNothingBeforeOrAfterIt(string list)
    {
        var dialog = Open(more: p =>
        {
            if (list == "one chart") p.Add(d => d.List, Listed(NineteenFifty, NineteenFifty));
            if (list == "others") p.Add(d => d.List, Listed(Kugutsu, Papasito));
        });

        Assert.Empty(dialog.FindAll(".titles > .where, .piu-walk"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task TheListIsWhatThePageShowedWhenItOpenedAndAPageThatDrawsItselfAgainMovesNothing()
    {
        var (list, times) = (new[] { NineteenFifty, Kugutsu }, 0);
        var dialog = Open(more: p => p.Add(d => d.List, () =>
        {
            times++;
            return list.Select(chart => new ChartInList(chart));
        }));
        await NextAsync(dialog);

        list = [Papasito, NineteenFifty];
        dialog.SetParametersAndRender(p => p.Add(d => d.BoardScope, LeaderboardScope.World));

        Assert.Equal((("2 of 2 in S20", "Kugutsu", "1950", null), 1), (Shown(dialog), times));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task PressedFiveTimesFastTheFifthChartShowsAndNoLateAnswerOfTheOthers()
    {
        SignIn();
        var all = Enumerable.Range(1, 6).Select(at => Named($"Song {at}", 20)).ToArray();
        var (bests, videos) = (all.ToDictionary(chart => chart.Id, _ => new TaskCompletionSource<RecordedPhoenixScore?>()), all.ToDictionary(chart => chart.Id, _ => new TaskCompletionSource<IEnumerable<ChartVideoInformation>>()));
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>())).Returns((GetPhoenixRecordQuery q, CancellationToken _) => bests[q.ChartId].Task);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>())).Returns((GetChartVideosQuery q, CancellationToken _) => videos[q.ChartIds!.Single()].Task);
        var dialog = Open(all[0], more: p => p.Add(d => d.List, Listed(all)));

        var presses = Enumerable.Range(0, 5).Select(_ => NextAsync(dialog)).ToArray();
        foreach (var chart in all.Reverse())
            await dialog.InvokeAsync(() =>
            {
                bests[chart.Id].SetResult(Best(900_000 + 1_000 * (Array.IndexOf(all, chart) + 1), on: chart));
                videos[chart.Id].SetResult([new ChartVideoInformation(chart.Id, new Uri($"https://www.youtube.com/embed/{chart.Song.Name.ToString()[^1]}"), "NEVSISTER")]);
            });
        await Task.WhenAll(presses);

        Assert.Equal(("6 of 6 in S20", "Song 6", "Song 5", null), Shown(dialog));
        Assert.Contains("906,000", Plain(dialog, ".cd-yours"));
        Assert.EndsWith("/6", dialog.FindComponent<ChartVideo>().Instance.Source);
        Assert.Equal("Song 6", dialog.FindComponent<ChartVideo>().Instance.Song.Name);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task WhatThePageKnowsOfAChartShowsAtOnceAndAScoreSavedHereStandsThereOnTheWayBack()
    {
        TheirBestIs(Best(955_000));
        var known = new ChartInList(Kugutsu) { Score = Best(912_345, on: Kugutsu), Standing = Among(7) };
        var dialog = Open(more: p => p.Add(d => d.List, () => [new ChartInList(NineteenFifty), known]));
        var never = new TaskCompletionSource<RecordedPhoenixScore?>();
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == Kugutsu.Id), It.IsAny<CancellationToken>())).Returns(never.Task);

        _ = NextAsync(dialog);
        Assert.Contains("912,345#8 of 27", Plain(dialog, ".cd-yours"));

        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == Kugutsu.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Best(991_204, on: Kugutsu));
        await dialog.InvokeAsync(() => never.SetResult(Best(912_345, on: Kugutsu)));
        await dialog.Find("[data-record]").ClickAsync(new MouseEventArgs());
        await dialog.Find(".piu-rec .digits > input").ChangeAsync(new ChangeEventArgs { Value = "991204" });
        await dialog.Find(".piu-rec").SubmitAsync();
        await PreviousAsync(dialog);
        never = new TaskCompletionSource<RecordedPhoenixScore?>();
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == Kugutsu.Id), It.IsAny<CancellationToken>())).Returns(never.Task);
        _ = NextAsync(dialog);

        Assert.Contains("991,204", Plain(dialog, ".cd-yours"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-017")]
    public async Task AChartSteppedIntoIsNotInTheListAndBackIsItsPlaceInIt()
    {
        AreAlike(Kugutsu, (Odin, .7));
        var dialog = OpenOn(DetailsTab.Stats, more: p => p.Add(d => d.List, Listed(NineteenFifty, Kugutsu, Papasito)));
        await NextAsync(dialog);

        await dialog.InvokeAsync(() => dialog.FindComponent<ChartRow>().Instance.OnOpen.InvokeAsync());
        Assert.Equal(("Back to Kugutsu", "Odin"), (Plain(dialog, ".titles > .where"), Plain(dialog, ".titles .page > span")));
        Assert.Equal(["back"], dialog.FindAll(".foot > .piu-walk").Select(button => button.GetAttribute("data-way")));

        await dialog.Find(".foot > .piu-walk").ClickAsync(new MouseEventArgs());
        await NextAsync(dialog);

        Assert.Equal(("3 of 3 in S20", "Papasito", "Kugutsu", null), Shown(dialog));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task ThePeopleOnTheBoardsAreAskedForOnceForAllTheChartsAndTheBoardThatWasPickedStays()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var dialog = Open(more: p => p.Add(d => d.List, Listed(NineteenFifty, Kugutsu, Papasito)));
        await dialog.Find(".cd-line select").ChangeAsync(new ChangeEventArgs { Value = dialog.FindAll(".cd-line option").Single(option => option.TextContent.Contains("Competitive level")).GetAttribute("value") });

        await NextAsync(dialog);
        await NextAsync(dialog);

        Assert.Contains("Competitive level", dialog.Find(".cd-line option[data-on]").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "VIDEO-004")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnTheQualifierBoardEveryChartGoneToPlaysByItselfAndNowhereElse(bool isTheQualifierBoard)
    {
        var dialog = Open(more: p => p.Add(d => d.AutoPlay, isTheQualifierBoard).Add(d => d.List, Listed(NineteenFifty, Kugutsu)));

        await NextAsync(dialog);

        Assert.Equal((Kugutsu.Song, isTheQualifierBoard), (dialog.FindComponent<ChartVideo>().Instance.Song, dialog.FindComponent<ChartVideo>().Instance.Plays));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        Assert.False(dialog.FindComponent<ChartVideo>().Instance.Plays);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-010")]
    [InlineData(true, "History")]
    [InlineData(false, "Scores")]
    public async Task HistoryStaysOpenUntilItIsKnownThatTheNextChartWasNeverPlayed(bool hasPlayed, string tab)
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var dialog = OpenOn(DetailsTab.History, more: p => p.Add(d => d.List, Listed(NineteenFifty, Kugutsu)));
        var played = new TaskCompletionSource<bool>();
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).Returns(played.Task);

        var next = NextAsync(dialog);
        Assert.Equal("History", OpenTab(dialog));
        await dialog.InvokeAsync(() => played.SetResult(hasPlayed));
        await next;

        Assert.Equal(tab, OpenTab(dialog));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-007")]
    public async Task OfTheChartSearchTheNextChartsPopularityPlacesShowToo()
    {
        var dialog = OpenOn(DetailsTab.Stats, more: p => p.Add(d => d.OfficialPlace, 476).Add(d => d.List, () =>
            [new ChartInList(NineteenFifty), new ChartInList(Kugutsu) { OfficialPlaces = () => Task.FromResult(new OfficialPlaces(1_393, 11)) }]));
        Assert.Contains("#476", Plain(dialog, ".cd-stats"));

        await NextAsync(dialog);

        Assert.Contains("#1,393", Plain(dialog, ".cd-stats"));
        Assert.Contains("#11", Plain(dialog, ".cd-stats"));
        Assert.DoesNotContain("#476", Plain(dialog, ".cd-stats"));
    }

    private static Func<IEnumerable<ChartInList>> Listed(params Chart[] charts) => () => charts.Select(chart => new ChartInList(chart));

    private static PeerStanding Among(int better) => new(30, 26, better, 0, 0, [new PeerStandingSource(PeerSourceKind.CompetitiveLevel, null, null, false, false, 30, 26, better, 0)], null);

    private static (string? Place, string Chart, string? Before, string? After) Shown(IRenderedFragment dialog) =>
        (Plain(dialog, ".titles > .where"), Plain(dialog, ".titles .page > span"), NameOn(dialog, "previous"), NameOn(dialog, "next"));

    private static string? NameOn(IRenderedFragment dialog, string way)
    {
        var button = dialog.Find($".foot > .piu-walk[data-way={way}]");
        Assert.Equal(button.QuerySelector("b") == null, button.HasAttribute("disabled"));
        return button.QuerySelector("b")?.TextContent;
    }

    private static string OpenTab(IRenderedFragment dialog) => Plain(dialog, "[role=tab][aria-selected=true]");

    private static Task NextAsync(IRenderedFragment dialog) => dialog.Find(".foot > .piu-walk[data-way=next]").ClickAsync(new MouseEventArgs());

    private static Task PreviousAsync(IRenderedFragment dialog) => dialog.Find(".foot > .piu-walk[data-way=previous]").ClickAsync(new MouseEventArgs());

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task WhileAScoreIsTypedOrSavedNothingLeadsToAnotherChart()
    {
        SignIn();
        var (saves, told) = (new TaskCompletionSource<ScoreSaveResult>(), new List<ChartScored>());
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Returns(saves.Task);
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == NineteenFifty.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Best(955_000));
        var dialog = Open(more: p => p.Add(d => d.List, Listed(NineteenFifty, Kugutsu)).Add(d => d.OnScored, told.Add));
        await dialog.Find("[data-record]").ClickAsync(new MouseEventArgs());
        Assert.Empty(dialog.FindAll(".piu-walk"));

        await dialog.Find(".piu-rec .digits > input").ChangeAsync(new ChangeEventArgs { Value = "955000" });
        var saving = dialog.Find(".piu-rec").SubmitAsync();
        Assert.Empty(dialog.FindAll(".piu-walk"));
        dialog.SetParametersAndRender(p => p.Add(d => d.Chart, Kugutsu));
        await dialog.InvokeAsync(() => saves.SetResult(new ScoreSaveResult(NineteenFifty.Id, ScoreSaveChange.None)));
        await saving;

        Assert.Equal(("Kugutsu", NineteenFifty.Id), (Plain(dialog, ".titles .page > span"), Assert.Single(told).Chart));
        Assert.Equal(2, dialog.FindAll(".piu-walk").Count);
    }
}
