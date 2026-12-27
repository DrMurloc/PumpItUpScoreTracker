using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class RecordAScoreTests : ComponentTestBase
{
    private static readonly User Me = WeekOf.Player("PlayerSeven");

    private readonly Chart _onTheWeek = WeekOf.Chart(ChartType.Single, 21, "Digitalis");
    private readonly Chart _onTheDailyStep = WeekOf.Chart(ChartType.Double, 17, "Bee");
    private readonly Chart _onNeither = WeekOf.Chart(ChartType.Single, 19, "Conflict");
    private readonly List<object> _stored = [];

    public RecordAScoreTests()
    {
        Services.AddSingleton<ILogger<RecordAScore>>(NullLogger<RecordAScore>.Instance);
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Me);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetChartsQuery asked, CancellationToken _) => new[] { _onTheWeek, _onTheDailyStep, _onNeither }.Where(chart => asked.ChartIds!.Contains(chart.Id)));
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new WeeklyTournamentChart(_onTheWeek.Id, WeekOf.End)]);
        StandsOnTheWeek();
        StandsOnTheDailyStep();
        Mediator.Setup(m => m.Send(It.IsAny<RegisterWeeklyChartScoreCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest entered, CancellationToken _) => _stored.Add(entered));
        Mediator.Setup(m => m.Send(It.IsAny<RecordDailyStepScoreCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest entered, CancellationToken _) => _stored.Add(entered));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(MixEnum.Phoenix, "Superb Game", PhoenixPlate.SuperbGame, false)]
    [InlineData(MixEnum.Phoenix, "", null, false)]
    [InlineData(MixEnum.Phoenix, "Broken", PhoenixPlate.RoughGame, true)]
    [InlineData(MixEnum.Phoenix2, "Rough Game", PhoenixPlate.RoughGame, false)]
    [InlineData(MixEnum.Phoenix2, "", null, false)]
    [InlineData(MixEnum.Phoenix2, "Broken", PhoenixPlate.RoughGame, true)]
    [InlineData(MixEnum.Rise, "No Miss", PhoenixPlate.SuperbGame, false)]
    [InlineData(MixEnum.Rise, "", null, false)]
    [InlineData(MixEnum.Rise, "Broken", null, true)]
    [InlineData(MixEnum.RiseArcade, "", null, false)]
    [InlineData(MixEnum.RiseArcade, "Broken", null, true)]
    public async Task WhatIsPickedIsStoredAsTheTableSaysOnAWeeklyChartAndOnTheDailyStep(MixEnum mix, string picked, PhoenixPlate? plate, bool isBroken)
    {
        foreach (var (chart, isDaily) in new[] { (_onTheWeek, false), (_onTheDailyStep, true) })
        {
            var form = await OpenAsync(chart, isDaily, mix);
            await TypeAsync(form, "912,345");
            await PickAsync(form, picked);
            await SaveAsync(form);
        }

        Assert.Equal([
            new RegisterWeeklyChartScoreCommand(new WeeklyTournamentEntry(Me.Id, _onTheWeek.Id, 912_345, plate, isBroken, null, 10), mix, ChallengeEntrySource.Manual),
            new RecordDailyStepScoreCommand(912_345, plate, mix, isBroken)
        ], _stored);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-022")]
    [Trait("Verifies", "DAILY-007")]
    public async Task ItOpensForTheChartThatWasPressedWithYourEntryAndWithNothingFilledInWhenThereIsNone()
    {
        var form = await OpenAsync(_onTheWeek);
        Assert.Equal(("Record a score", "Digitalis", "", "Record"), (form.Find(".head .piu-eyebrow").TextContent, form.Find(".head h2").TextContent, YourScore(form), form.Find("[type=submit]").TextContent.Trim()));
        Assert.Equal(("", "Plate or Broken"), (form.Find(".digits > input").GetAttribute("value") ?? "", form.Find("option[data-on]").TextContent));

        StandsOnTheWeek((WeekOf.Player("PlayerSix"), 990_000, PhoenixPlate.SuperbGame, false), (Me, 963_846, PhoenixPlate.TalentedGame, false));
        Assert.Equal("Your score 963,846", YourScore(await OpenAsync(_onTheWeek)));
        StandsOnTheWeek((Me, 912_345, PhoenixPlate.RoughGame, true));
        Assert.Equal("Broken now at 912,345", YourScore(await OpenAsync(_onTheWeek)));

        Assert.Equal("", YourScore(await OpenAsync(_onTheDailyStep, isDaily: true)));
        StandsOnTheDailyStep(mine: (901_000, PhoenixPlate.FairGame, false));
        form = await OpenAsync(_onTheDailyStep, isDaily: true);
        Assert.Equal(("Bee", "Your score 901,000"), (form.Find(".head h2").TextContent, YourScore(form)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(false, false, "960,000", false, "3,846 under your score, which stays")]
    [InlineData(false, false, "980,000", true, "")]
    [InlineData(true, false, "960,000", false, "3,846 under your score, which stays")]
    [InlineData(true, false, "980,000", true, "This replaces a pass")]
    [InlineData(true, true, "980,000", false, "16,154 over your score, which stays")]
    [InlineData(true, true, "960,000", false, "3,846 under your score")]
    [InlineData(true, true, "960,000", true, "This replaces a pass")]
    public async Task TheFormSaysWhichScoreStaysAndThatAPassGoesOnlyOnTheDailyStep(bool isDaily, bool isLimbo, string typed, bool isBroken, string line)
    {
        StandsOnTheWeek((Me, 963_846, PhoenixPlate.TalentedGame, false));
        StandsOnTheDailyStep(isLimbo, (963_846, PhoenixPlate.TalentedGame, false));
        var form = await OpenAsync(isDaily ? _onTheDailyStep : _onTheWeek, isDaily);

        await TypeAsync(form, typed);
        await PickAsync(form, "Broken");
        if (!isBroken) await PickAsync(form, "");

        Assert.Equal(line, form.Find(".line").TextContent);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData("somebody signed out")]
    [InlineData("a chart that isn't on this week's board")]
    [InlineData("a Daily Step that isn't today's")]
    [InlineData("a weekly chart as the Daily Step")]
    [InlineData("the Daily Step as a weekly chart")]
    [InlineData("a mix without a Daily Step")]
    public async Task TheServerOpensItForNobodyElseAndForNoOtherBoardAndLoadsAPageThatIsBehindOnceMore(string what)
    {
        if (what == "somebody signed out") CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        if (what == "a mix without a Daily Step") Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((DailyStepBoard?)null);
        var (chart, isDaily) = what switch
        {
            "a chart that isn't on this week's board" => (_onNeither, false),
            "a Daily Step that isn't today's" => (_onNeither, true),
            "a weekly chart as the Daily Step" => (_onTheWeek, true),
            "the Daily Step as a weekly chart" => (_onTheDailyStep, false),
            "a mix without a Daily Step" => (_onTheDailyStep, true),
            _ => (_onTheWeek, false)
        };

        var form = await OpenAsync(chart, isDaily);

        Assert.Empty(form.FindAll("dialog"));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(what == "somebody signed out" ? 0 : 1, Loads);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-022")]
    public async Task ThePageIsNotLoadedAgainWithoutAPressOrForAChartThatIsStillThere()
    {
        await OpenAsync(_onTheWeek);
        await OpenAsync(_onTheDailyStep, isDaily: true);

        Assert.Equal(0, Loads);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-022")]
    [Trait("Verifies", "DAILY-007")]
    [Trait("Verifies", "DAILY-008")]
    public async Task OnLimboDayABrokenRunThatPlacesNowhereIsInTheFormWhichSaysThatItStays()
    {
        StandsOnTheDailyStep(isLimbo: true, (590_000, PhoenixPlate.RoughGame, true));
        var form = await OpenAsync(_onTheDailyStep, isDaily: true);
        Assert.Equal("Broken now at 590,000", YourScore(form));

        await TypeAsync(form, "604,000");
        await PickAsync(form, "Broken");
        await PickAsync(form, "");

        Assert.Equal("14,000 over your score, which stays", form.Find(".line").TextContent);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-022")]
    public async Task WhenItCannotBeStoredTheFormSaysSoKeepsWhatWasTypedAndThePageStays()
    {
        Mediator.Setup(m => m.Send(It.IsAny<RegisterWeeklyChartScoreCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());
        var form = await OpenAsync(_onTheWeek);
        await TypeAsync(form, "945,672");
        await PickAsync(form, "Marvelous Game");

        await SaveAsync(form);

        Assert.Equal("There was an error while recording the score.", form.Find("[role=alert]").TextContent.Trim());
        Assert.Equal(("945,672", "Marvelous Game"), (form.Find(".digits > input").GetAttribute("value"), form.Find("option[data-on]").GetAttribute("value")));
        Assert.False(form.Find("[type=submit]").HasAttribute("aria-busy"));
        Assert.Empty(ToldThePage());
        Mediator.Setup(m => m.Send(It.IsAny<RegisterWeeklyChartScoreCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        await SaveAsync(form);
        Assert.Empty(form.FindAll("[role=alert]"));
        Assert.Single(ToldThePage());
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-022")]
    public async Task OnceStoredThePageIsToldWhatWasRecordedOnWhichChartAndNothingIsStoredTwice()
    {
        var form = await OpenAsync(_onTheDailyStep, isDaily: true);
        await TypeAsync(form, "963,846");

        await SaveAsync(form);
        await SaveAsync(form);

        Assert.Equal($"{_onTheDailyStep.Id}.963846", Assert.Single(ToldThePage()));
        Assert.Single(_stored);
        Assert.Equal("true", form.Find("[type=submit]").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task OpenedAgainTheFormIsEmpty()
    {
        var form = await OpenAsync(_onTheWeek);
        await TypeAsync(form, "945,672");
        await PickAsync(form, "Broken");

        await form.InvokeAsync(() => form.Instance.Open(_onTheWeek.Id, false));

        Assert.Equal(("", ""), (form.Find(".digits > input").GetAttribute("value") ?? "", form.Find("option[data-on]").GetAttribute("value")));
    }

    private async Task<IRenderedComponent<RecordAScore>> OpenAsync(Chart chart, bool isDaily = false, MixEnum mix = MixEnum.Phoenix2)
    {
        var form = RenderComponent<RecordAScore>(p => p.Add(each => each.Mix, mix).Add(each => each.Theme, mix));
        Assert.Empty(form.FindAll("dialog"));
        await form.InvokeAsync(() => form.Instance.Open(chart.Id, isDaily));
        return form;
    }

    private void StandsOnTheWeek(params (User Player, int Score, PhoenixPlate? Plate, bool IsBroken)[] entries)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetWeeklyChartEntriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.Select(entry => new WeeklyTournamentEntry(entry.Player.Id, _onTheWeek.Id, entry.Score, entry.Plate, entry.IsBroken, null, 20)));
    }

    private void StandsOnTheDailyStep(bool isLimbo = false, (int Score, PhoenixPlate? Plate, bool IsBroken)? mine = null)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new DailyStepBoard(_onTheDailyStep.Id, WeekOf.Friday, isLimbo, WeekOf.End));
        DailyStepEntry[] standing = [new(WeekOf.Player("PlayerSix").Id, _onTheDailyStep.Id, 555_555, null, false, 20, ChallengeEntrySource.Manual), .. mine is { } entry ? [new DailyStepEntry(Me.Id, _onTheDailyStep.Id, entry.Score, entry.Plate, entry.IsBroken, 20, ChallengeEntrySource.Manual)] : Array.Empty<DailyStepEntry>()];
        Mediator.Setup(m => m.Send(It.IsAny<GetDailyStepEntriesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(standing);
    }

    private int Loads => Services.GetRequiredService<FakeNavigationManager>().History.Count(load => load.Options.ForceLoad);

    private IEnumerable<object?> ToldThePage() => JSInterop.Invocations["weeklyCharts.recorded"].Select(told => told.Arguments.Single());

    private static string YourScore(IRenderedFragment form) => form.FindAll(".piu-tail").SingleOrDefault()?.TextContent ?? "";

    private static Task TypeAsync(IRenderedFragment form, string text) => form.Find(".digits > input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task PickAsync(IRenderedFragment form, string result) => form.Find("select").ChangeAsync(new ChangeEventArgs { Value = result });

    private static Task SaveAsync(IRenderedFragment form) => form.Find("form").SubmitAsync();
}
