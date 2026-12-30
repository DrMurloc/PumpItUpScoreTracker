using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Pages.Tools;
using System.Text.Json;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class RandomizerPageTests : RandomizerTestBase
{
    private const string Density = "Density__ChartRandomizer";

    [Fact]
    [Trait("Verifies", "RAND-019")]
    public void AFirstVisitFindsThreeCardsFromS15ToS18()
    {
        var page = Page();

        Assert.Equal(3, CardsOn(page).Length);
        Assert.Equal("level between S15-S18", FilterOn(page));
        Assert.Equal("Draw 3", DrawSays(page));
        Assert.Equal("small", page.Find(".rz").GetAttribute("data-form"));
        Assert.Null(page.Find(".rz").GetAttribute("data-rz-folded"));
    }

    [Theory]
    [InlineData("S1 S2 S5 S7 S8 S9 S10 D4", "level >= S7")]
    [InlineData("S14 S15 S16", "level >= S15")]
    [InlineData("S3 D16", "level = S")]
    [Trait("Verifies", "RAND-019")]
    public void AMixWithoutTheseLevelsOpensWithItsFourHighest(string levels, string filter)
    {
        On(MixEnum.Extra, new AMixToFilter(MixEnum.Extra).With(levels.Split(' ').SelectMany((level, i) => new[] { $"A{i} {level}", $"B{i} {level}", $"C{i} {level}" }).ToArray()));

        var page = Page();

        Assert.Equal(filter, FilterOn(page));
        Assert.Equal(3, CardsOn(page).Length);
    }

    [Fact]
    [Trait("Verifies", "RAND-019")]
    public void AMixWithoutAChartSaysSo()
    {
        On(MixEnum.Pro, new AMixToFilter(MixEnum.Pro));

        var page = Page();

        Assert.Empty(CardsOn(page));
        Assert.Empty(page.FindAll("[data-down]"));
        Assert.StartsWith("No chart has this level.", page.Find(".rz-few p").TextContent);
        Assert.Equal("Nothing to draw", DrawSays(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-018")]
    [Trait("Verifies", "RAND-019")]
    [Trait("Verifies", "RAND-004")]
    public async Task ADrawOnAnotherMixDoesNotShowAndIsNotTouchedUntilSomethingChanges()
    {
        SignIn();
        Kept = AKept(MixEnum.Rise, "level = S20", "Song 20 1 S20", "Song 20 2 S20");
        var (rise, slug) = (Kept, Kept.Slug);

        var page = Page();
        Assert.Equal("level between S15-S18", FilterOn(page));
        Assert.Equal(0, Saves);
        Assert.Same(rise, Kept);

        await OpenMenuAsync(page, 0, "Keep");
        Assert.Equal(1, await SavesAsync());
        Assert.Equal((MixEnum.Phoenix2, slug), (Kept!.Mix, Kept.Slug));
        Assert.True(Kept.Cards[0].IsKept);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-018")]
    public async Task AKeptDrawThatDoesNotLieThereOutlivesAStrokeThatIsTakenBack(bool isAFriendsOpen)
    {
        SignIn();
        var own = Kept = AKept(isAFriendsOpen ? MixEnum.Phoenix2 : MixEnum.Rise, "level = D20", "Tune 20 1 D20", "Tune 20 2 D20");
        var friends = new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, 1, "level = S20")]), []).Add(Charts.IdOf("Song 20 3 S20"));
        if (isAFriendsOpen) Address($"/ChartRandomizer#{DrawLink.Write(friends)}");
        var page = Page();
        var cards = CardsOn(page);

        await StrokeAsync(page, "s20 s21 s22");
        await PressAsync(page, "Undo");

        Assert.Equal(cards, CardsOn(page));
        Assert.Equal(0, await SavesAsync());
        Assert.Same(own, Kept);
        Assert.Empty(JSInterop.Invocations["history.replaceState"]);
    }

    [Fact]
    [Trait("Verifies", "RAND-018")]
    [Trait("Verifies", "RAND-019")]
    [Trait("Verifies", "RAND-005")]
    public void AKeptDrawComesBackWithItsPlanOnItsMix()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = D20", "Tune 20 2 D20", "Tune 20 1 D20");

        var page = Page();

        Assert.Equal(["Tune 20 2 D20", "Tune 20 1 D20"], CardsOn(page));
        Assert.Equal("level = D20", FilterOn(page));
        Assert.Equal("Draw 2", DrawSays(page));
        Assert.NotNull(page.Find(".rz").GetAttribute("data-rz-folded"));
        Assert.Equal(0, Saves);
    }

    [Fact]
    [Trait("Verifies", "RAND-019")]
    public void ADrawFromBeforeThereWerePlansGetsOneFromTheSettingsOfItsMix()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, null, "Tune 20 2 D20", "Song 12 1 S12");
        Remembers(RememberedSettings.Key, Settings(MixEnum.Phoenix2, doubles: 20, cards: 2));

        var page = Page();

        Assert.Equal(["Tune 20 2 D20", "Song 12 1 S12, Picked"], CardsOn(page));
        Assert.Equal("level = D20", FilterOn(page));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "level = D20", 4)]
    [InlineData(MixEnum.Rise, "level between S15-S18", 3)]
    [Trait("Verifies", "RAND-019")]
    [Trait("Verifies", "RAND-018")]
    public void SettingsRememberedOnThisMixDealTheFirstCards(MixEnum remembered, string filter, int cards)
    {
        SignIn();
        Remembers(RememberedSettings.Key, Settings(remembered, doubles: 20, cards: 4));

        var page = Page();

        Assert.Equal((filter, cards), (FilterOn(page), CardsOn(page).Length));
        Assert.Equal(0, Saves);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-005")]
    public async Task WhatWasChangedAndNotDrawnIsNotKept()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level between S18-S20", "Song 18 1 S18", "Song 19 1 S19", "Song 20 1 S20");
        var page = Page();

        await StrokeAsync(page, "s21 s22 s23");
        Assert.Equal(0, Saves);
        await OpenMenuAsync(page, 0, "Later");
        Assert.Equal(1, await SavesAsync());

        Assert.Equal("level between S18-S20", Kept!.Plan!.Buckets.Single().Filter);
        Assert.Equal([2, 1, 3], new[] { "Song 18 1 S18", "Song 19 1 S19", "Song 20 1 S20" }.Select(name => Kept.Cards.Single(card => card.ChartId == Charts.IdOf(name)).Order));
        DisposeComponents();
        var again = Page();
        Assert.Equal(("level between S18-S20", "Draw 3"), (FilterOn(again), DrawSays(again)));

        await StrokeAsync(again, "s21 s22 s23");
        await DrawAsync(again);
        Assert.Equal(2, await SavesAsync());
        Assert.Equal("level between S21-S23", Kept!.Plan!.Buckets.Single().Filter);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task OpenedAgainWhileASaveIsUnderWayThePageWaitsForItAndShowsEveryCard()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = S20", "Song 20 1 S20", "Song 20 2 S20", "Song 20 3 S20");
        var page = Page();
        var mayEnd = new TaskCompletionSource();
        SavesMayEnd = mayEnd.Task;
        for (var i = 0; i < 3; i++) await page.Find(".rz-more button").ClickAsync(new MouseEventArgs());
        var dealt = CardsOn(page);
        Assert.Equal(6, dealt.Length);
        DisposeComponents();

        var again = RenderComponent<RandomizerPage>();
        Assert.Empty(again.FindAll(".rz-line"));
        mayEnd.SetResult();
        again.WaitForElement(".rz-line");

        Assert.Equal(dealt, CardsOn(again));
        Assert.Equal("Draw 6", DrawSays(again));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ASaveThatFailedIsTriedAgainWithWhatLiesThereByNow()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = S20", "Song 20 1 S20", "Song 20 2 S20", "Song 20 3 S20");
        var page = Page();
        SavesFail = true;
        await OpenMenuAsync(page, 0, "Later");
        Assert.Equal(0, await SavesAsync());
        var failed = await UntilItSaysItDidNotSaveAsync(page);

        SavesFail = false;
        await OpenMenuAsync(page, 1, "Later");
        Assert.Equal(1, await SavesAsync());
        await JSInterop.PressInAMessage(page, "TryAgain", failed.Act);

        Assert.Equal(2, await SavesAsync());
        Assert.Equal(CardsOn(page), Kept!.Cards.Select(card => new[] { 1, 2, 3 }.Select(i => $"Song 20 {i} S20").Single(name => Charts.IdOf(name) == card.ChartId)));
    }

    [Fact]
    [Trait("Verifies", "RAND-005")]
    public async Task CardsThatWereNeverTurnedOverAreNotKept()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = S20", "Song 20 1 S20", "Song 20 2 S20");
        var page = Page();
        await page.Find(".rz-go .rz-number input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "5" });

        await page.Find("[data-down] > .back").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, await SavesAsync());
        Assert.Equal((3, 3), (Kept!.Plan!.Buckets.Single().Cards, Kept.Cards.Count));
    }

    [Fact]
    [Trait("Verifies", "RAND-001")]
    [Trait("Verifies", "RAND-028")]
    public async Task AVisitorsDrawIsNeverKeptAndTheirLinkHoldsIt()
    {
        var page = await PageOfAsync("2 level = S20", "1 level = D21");
        await OpenMenuAsync(page, 1, "Keep");
        var cards = CardsOn(page);
        Assert.Equal(0, Saves);

        var link = LinkOn(page)!;
        Assert.StartsWith("http://localhost/Mix/Set?mix=Phoenix2&redirectUrl=%2fChartRandomizer#", link);
        DisposeComponents();
        Address($"/ChartRandomizer{link[link.IndexOf('#')..]}");
        var friend = Page();

        Assert.Equal(cards, CardsOn(friend));
        Assert.Equal(["2 cards from S20", "1 card from D21"], RowsOn(friend));
        Assert.Equal("Draw 2", DrawSays(friend));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-028")]
    public async Task WhoeverOpensAFriendsLinkKeepsTheirOwnUntilTheyChangeWhatLiesThere()
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = D20", "Tune 20 1 D20");
        var (own, friends) = (Kept, new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, 1, "level = S20")]), []).Add(Charts.IdOf("Song 20 3 S20")));
        Address($"/ChartRandomizer#{DrawLink.Write(friends)}");

        var page = Page();
        Assert.Contains("Song 20 3 S20, Picked", CardsOn(page));
        Assert.Same(own, Kept);

        await DrawAsync(page);
        Assert.Equal(1, await SavesAsync());
        Assert.Equal(own.Slug, Kept!.Slug);
        Assert.Single(JSInterop.Invocations["dropTheLink"]);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-028")]
    public async Task CopyingTheLinkKeepsADrawThatIsNotKeptYet()
    {
        SignIn();
        var page = Page();
        Assert.Null(LinkOn(page));

        await CopyTheLinkAsync(page);

        Assert.Equal(1, await SavesAsync());
        var link = $"http://localhost/Randomizer/Live/{Kept!.Slug}";
        Assert.Equal(link, JSInterop.Invocations["copies"].Single().Arguments[0]);
        Assert.Equal("Link copied", JSInterop.Messages().Single().Words);
        Assert.Equal(link, LinkOn(page));
        await CopyTheLinkAsync(page);
        Assert.Equal((1, 1), (Saves, JSInterop.Invocations["copies"].Count));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-028")]
    public async Task OnASecondPageTheLinkIsTheOneOfTheDrawTheFirstPageKept()
    {
        SignIn();
        var (first, second) = (Page(), Page());
        await DrawAsync(first);
        Assert.Equal(1, await SavesAsync());

        await CopyTheLinkAsync(second);

        Assert.Equal(LinkOn(first), LinkOn(second));
        Assert.Equal(LinkOn(first), JSInterop.Invocations["copies"].Single().Arguments[0]);
    }

    [Fact]
    [Trait("Verifies", "RAND-028")]
    public async Task ALinkTheBrowserWouldNotCopyIsNotCalledCopiedAndIsThereForTheNextPress()
    {
        SignIn();
        BrowserCopies(false);
        var page = Page();

        await CopyTheLinkAsync(page);

        Assert.Equal("That didn’t work.", JSInterop.Messages().Single().Words);
        Assert.EndsWith($"/Randomizer/Live/{Kept!.Slug}", LinkOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-028")]
    public async Task AStepBackAfterCopyingTheLinkIsKeptUnderIt()
    {
        SignIn();
        var page = Page();
        await page.Find(".rz-go .rz-number input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "2" });
        await CopyTheLinkAsync(page);
        Assert.Equal((1, 2), (await SavesAsync(), Kept!.Cards.Count));

        await PressAsync(page, "Undo");

        Assert.Equal((2, 3), (await SavesAsync(), Kept!.Cards.Count));
    }

    [Theory]
    [InlineData("#b=3~~level = S20 and songType = 'Remixx'&c=")]
    [InlineData("#b=99~~level = S20&c=")]
    [InlineData("#b=3~0-20&c=")]
    [InlineData("#b=3~0-20-99999_0-21-1~level between S20-S21&c=")]
    [InlineData("#b=3~~level = S20&b=3~~&c=A&o=7")]
    [InlineData("#c=nonsense")]
    [InlineData("#top")]
    [Trait("Verifies", "RAND-028")]
    public void AnAddressNobodyCanReadOpensThePageAsWithout(string behind)
    {
        Address($"/ChartRandomizer{behind}");

        var page = Page();

        Assert.Equal("level between S15-S18", FilterOn(page));
    }

    [Theory]
    [InlineData("Table", "row")]
    [InlineData("Comfortable", "tile")]
    [InlineData(null, "tile")]
    [Trait("Verifies", "RAND-007")]
    public void TheSizeSomebodyChoseIsRememberedAndComfortableIsCompact(string? saved, string look)
    {
        SignIn();
        if (saved != null) Remembers(Density, saved);

        var page = Page();

        Assert.Equal(look, page.Find(".rz").GetAttribute("data-rz-look"));
        UiSettings.Verify(s => s.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RAND-007")]
    public async Task ARowSaysItsPlaceAndAVisitorsChoiceIsNotRemembered(bool isSignedIn)
    {
        if (isSignedIn) SignIn();
        var page = Page();

        await page.FindAll(".piu-menu button").Single(row => row.TextContent.Trim() == "Table").ClickAsync(new MouseEventArgs());

        Assert.Equal(["1", "2", "3"], page.FindAll(".rz-line .number").Select(number => number.TextContent.Trim()));
        UiSettings.Verify(s => s.SetSetting(Density, "Table", It.IsAny<CancellationToken>()), Times.Exactly(isSignedIn ? 1 : 0));
    }

    [Fact]
    public async Task RunAsTournamentMakesOneAndOpensItAndAVisitorIsNotOfferedIt()
    {
        const string offer = "Run as tournament";
        Mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyTournamentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Assert.DoesNotContain(offer, RenderComponent<ChartRandomizer>().Markup);

        SignIn();
        var page = RenderComponent<ChartRandomizer>();
        await page.FindAll(".mud-chip").Single(chip => chip.TextContent.Contains(offer)).ClickAsync(new MouseEventArgs());
        var create = () => page.FindAll(".rand-create-tournament button").Single(button => button.TextContent.Contains("Create"));
        Assert.True(create().HasAttribute("disabled"));
        await page.Find(".rand-create-tournament input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Example Weekly" });
        await create().ClickAsync(new MouseEventArgs());

        var made = Mediator.Invocations.Select(call => call.Arguments[0]).OfType<CreateUnlistedTournamentCommand>().Single();
        Assert.Equal("Example Weekly", made.Name);
        Assert.EndsWith($"/ChartRandomizer?tournament={made.TournamentId}", Services.GetRequiredService<FakeNavigationManager>().Uri);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix)]
    [Trait("Verifies", "PRESET-001")]
    public async Task TodaysPageOpensWithOneNameOnTwoMixesAndActsOnTheOneInView(MixEnum inView)
    {
        SignIn();
        On(inView);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyTournamentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Presets.AddRange([new SavedRandomizerSettings("Finals", new RandomSettings(), MixEnum.Phoenix), new SavedRandomizerSettings("finals", new RandomSettings(), MixEnum.Phoenix2)]);
        var page = RenderComponent<ChartRandomizer>();

        var saved = page.FindComponents<MudSelect<string>>().Single(select => select.Instance.Label == "Saved Settings");
        await page.InvokeAsync(() => saved.Instance.ValueChanged.InvokeAsync("Finals"));
        await page.InvokeAsync(() => page.Find("button[aria-label='Share these settings']").ClickAsync(new MouseEventArgs()));
        for (var press = 0; press < 2; press++) await page.InvokeAsync(() => page.FindAll(".rand-drawer-footer button").Single(button => button.TextContent.Trim() is "Delete" or "Tap again to delete").ClickAsync(new MouseEventArgs()));

        Mediator.Verify(m => m.Send(It.Is<CreateSettingsShareLinkCommand>(share => share.Mix == inView && share.SettingsName == "Finals"), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<DeleteRandomSettingsCommand>(delete => delete.Mix == inView && delete.SettingsName == "Finals"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void OnlyWhoeverHasTheToggleGetsTheNewPage()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var page = RenderComponent<ChartRandomizer>();
        Assert.Empty(page.FindComponents<RandomizerPage>());

        var tournaments = $"/ChartRandomizer?tournament={Guid.NewGuid()}";
        Address(tournaments);
        Assert.Empty(page.FindComponents<RandomizerPage>());
        Assert.Single(page.FindAll(".rand-countline"));
        Assert.EndsWith(tournaments, Services.GetRequiredService<FakeNavigationManager>().Uri);

        Address("/ChartRandomizer");
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Live);
        Assert.Single(RenderComponent<ChartRandomizer>().FindComponents<RandomizerPage>());
    }

    private static string Settings(MixEnum mix, int doubles, int cards)
    {
        var settings = new RandomSettings { Count = cards };
        settings.DoubleLevelWeights[doubles] = 1;
        return JsonSerializer.Serialize(new { Settings = settings, Mix = mix });
    }

    private static Task CopyTheLinkAsync(IRenderedFragment page) => page.FindAll(".piu-menu button").Single(row => row.TextContent.Contains("Copy a link")).ClickAsync(new MouseEventArgs());
}
