using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class MatchTests : RandomizerTestBase
{
    private const string Density = "Density__ChartRandomizer";

    [Fact]
    [Trait("Verifies", "RAND-030")]
    [Trait("Verifies", "NAV-016")]
    public async Task AMatchShowsItsNameItsPlayersAndTheOneThingToDo()
    {
        var page = await PageOfAsync("5 level between S20-S22");
        var cards = CardsOn(page);

        await StartAMatchAsync(page, " Friday Bracket, Quarterfinal 2 ", "PlayerTwo", "PlayerThree");

        Assert.True(IsInAMatch(page));
        Assert.Equal("Friday Bracket, Quarterfinal 2", page.Find(".rz-now .piu-eyebrow").TextContent);
        Assert.Equal("PlayerTwo vs PlayerThree", page.Find(".rz-now .who").TextContent);
        Assert.Equal("Protect a chart", page.Find(".rz-now h1").TextContent);
        Assert.Equal(cards.Select(card => card[..card.LastIndexOf(' ')]), InPlay(page));
        Assert.True(Services.GetRequiredService<PageDockService>().FocusMode);
        Assert.Equal("match", JSInterop.Invocations["go"].Single().Arguments[0]);

        await PickAsync(page, "Veto");
        Assert.Equal("Veto a chart", page.Find(".rz-now h1").TextContent);
        await PressInTheMatchAsync(page, "Back to the draw");
        Assert.False(IsInAMatch(page));
        Assert.False(Services.GetRequiredService<PageDockService>().FocusMode);
        Assert.Equal(cards, CardsOn(page));
    }

    [Theory]
    [InlineData("", "", "", "Match", null)]
    [InlineData("  ", " PlayerTwo ", "", "Match", "PlayerTwo")]
    [InlineData("Finals", "", "PlayerThree", "Finals", "PlayerThree")]
    [Trait("Verifies", "RAND-030")]
    public async Task EveryFieldCanStayEmpty(string name, string one, string two, string title, string? who)
    {
        var page = await PageOfAsync("5 level between S20-S22");

        await StartAMatchAsync(page, name, one, two);

        Assert.Equal(title, page.Find(".rz-now .piu-eyebrow").TextContent);
        Assert.Equal(who, page.FindAll(".rz-now .who").SingleOrDefault()?.TextContent);
    }

    [Fact]
    [Trait("Verifies", "RAND-030")]
    public async Task ANameOfMoreThanAHundredLettersStartsNothing()
    {
        var page = await PageOfAsync("5 level between S20-S22");

        await StartAMatchAsync(page, new string('n', 101));

        Assert.False(IsInAMatch(page));
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [Trait("Verifies", "RAND-030")]
    public async Task ADeskOffersAMatchBesideTheTitleFromFiveCardsOn(int cards, bool isOffered)
    {
        var page = await PageOfAsync($"{cards} level between S20-S22");

        Assert.Equal(isOffered, page.FindAll("[data-at-a-desk]").Any(button => button.TextContent.Trim() == "Start a match"));
        Assert.Contains("Start a match", MenuOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    [Trait("Verifies", "RAND-031")]
    public async Task AWholeMatchFromTheFirstMarkToTheLastStepBack()
    {
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page);
        var all = InPlay(page);
        Assert.Equal(("true", "true"), (ArrowIsOff(page), ClearIsOff(page)));

        await PressInTheMatchAsync(page, all[0]);
        await PressInTheMatchAsync(page, all[3]);
        await PickAsync(page, "Veto");
        await PressInTheMatchAsync(page, all[1]);
        Assert.Equal($"{all[1]} is vetoed", Said(page));
        await PressInTheMatchAsync(page, all[3]);
        Assert.Equal([$"{all[0]} (protected)", $"{all[1]} (vetoed)", all[2], $"{all[3]} (vetoed)", all[4]], InPlay(page));
        Assert.Null(ClearIsOff(page));

        await PressInTheMatchAsync(page, "Clear vetoes");
        Assert.Equal([$"{all[0]} (protected)", all[2], all[4]], InPlay(page));
        Assert.Equal([all[1], all[3]], OutOfIt(page));
        Assert.Equal("2 vetoed charts cleared", Said(page));
        Assert.Equal("true", ClearIsOff(page));

        await PressInTheMatchAsync(page, $"Restore {all[3]}");
        Assert.Equal([$"{all[0]} (protected)", all[2], $"{all[3]} (protected)", all[4]], InPlay(page));
        Assert.Equal([all[1]], OutOfIt(page));

        for (var step = 0; step < 6; step++) await PressInTheMatchAsync(page, "Undo");
        Assert.Equal(all, InPlay(page));
        Assert.Equal("true", ArrowIsOff(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    public async Task EachMarkIsHeardAndSoIsItsWayBack()
    {
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page);
        var card = InPlay(page)[0];

        await PressInTheMatchAsync(page, card);
        Assert.Equal($"{card} is protected", Said(page));
        Assert.Contains("Protected", page.Find(".rz-field > li .piu-hide").TextContent);
        await PressInTheMatchAsync(page, card);

        Assert.Equal($"{card}: mark taken back", Said(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-031")]
    public async Task WhenEveryChartIsClearedTheFieldSaysSo()
    {
        var page = await PageOfAsync("2 level = S20");
        await StartAMatchAsync(page);
        await PickAsync(page, "Veto");
        foreach (var card in InPlay(page)) await PressInTheMatchAsync(page, card);

        await PressInTheMatchAsync(page, "Clear vetoes");

        Assert.Equal("Every chart is vetoed", page.Find(".rz-play .piu-empty b").TextContent);
        Assert.Equal(2, OutOfIt(page).Length);
    }

    [Fact]
    [Trait("Verifies", "RAND-032")]
    public async Task ADrawByMistakeEndsTheMatchAndTheArrowBringsItBackWithItsMarks()
    {
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page, "Finals");
        var all = InPlay(page);
        await PressInTheMatchAsync(page, all[2]);
        await PressInTheMatchAsync(page, "Back to the draw");
        Assert.Contains("Back to the match", MenuOn(page));

        await DrawAsync(page);
        Assert.DoesNotContain("Back to the match", MenuOn(page));
        await PressAsync(page, "Undo");
        await PressAsync(page, "Back to the match");

        Assert.Equal("Finals", page.Find(".rz-now .piu-eyebrow").TextContent);
        Assert.Equal([all[0], all[1], $"{all[2]} (protected)", all[3], all[4]], InPlay(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-032")]
    public async Task ACardThatIsSwappedAndABucketDealtAgainLeaveTheMatchGoingOn()
    {
        var page = await PageOfAsync("2 level = S20", "2 level = D20");
        await StartAMatchAsync(page, "Finals");
        var singles = InPlay(page).Where(card => card.StartsWith("Song")).ToArray();
        await PressInTheMatchAsync(page, singles[0]);
        await PressInTheMatchAsync(page, singles[1]);
        await PressInTheMatchAsync(page, "Back to the draw");

        await OpenMenuAsync(page, Array.FindIndex(CardsOn(page), card => card.StartsWith(singles[0])), "Swap");
        await page.FindAll(".rz-bucket .what")[1].ClickAsync(new MouseEventArgs());
        await StrokeAsync(page, "d21");
        await DrawAsync(page);
        await PressAsync(page, "Back to the match");

        Assert.Equal([$"{singles[1]} (protected)"], InPlay(page).Where(card => card.Contains('(')));
        Assert.DoesNotContain(InPlay(page), card => card.StartsWith(singles[0]));
        Assert.Equal(4, InPlay(page).Length);
    }

    [Fact]
    [Trait("Verifies", "RAND-032")]
    public async Task AnotherMatchOverTheSameCardsBeginsWithoutAMark()
    {
        SignIn();
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page, "Finals", "PlayerTwo", "PlayerThree");
        var all = InPlay(page);
        await PressInTheMatchAsync(page, all[0]);
        await PressInTheMatchAsync(page, "Back to the draw");
        Assert.Contains("Start another match", MenuOn(page));

        await StartAMatchAsync(page, "Grand Final");
        await SavesAsync();

        Assert.Equal(all, InPlay(page));
        Assert.Equal(("Grand Final", null), (Kept!.Name, Kept.WhosPlaying));
        Assert.All(Kept.Cards, card => Assert.Equal(DrawCardState.None, card.State));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-030")]
    [Trait("Verifies", "RAND-032")]
    public async Task ASignedInPlayersMatchIsKeptAndAReloadIsInItStill()
    {
        SignIn();
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page, "Finals", "PlayerTwo", "PlayerThree");
        var (saves, all) = (await SavesAsync(), InPlay(page));
        Assert.Equal(("Finals", "PlayerTwo vs PlayerThree"), (Kept!.Name, Kept.WhosPlaying));

        await PressInTheMatchAsync(page, all[1]);
        await PickAsync(page, "Veto");
        await PressInTheMatchAsync(page, all[4]);
        await PressInTheMatchAsync(page, "Clear vetoes");
        await SavesAsync();
        Assert.Equal((saves, true), (Saves, Marks > 0));
        Assert.Equal([DrawCardState.None, DrawCardState.Protected, DrawCardState.None, DrawCardState.None, DrawCardState.Cleared], Kept.Cards.Select(card => card.State));

        DisposeComponents();
        Address("/ChartRandomizer?on=match");
        var again = Page();
        Assert.True(IsInAMatch(again));
        Assert.Equal([all[0], $"{all[1]} (protected)", all[2], all[3]], InPlay(again));
        Assert.Equal([all[4]], OutOfIt(again));
        Assert.Equal("PlayerTwo vs PlayerThree", again.Find(".rz-now .who").TextContent);

        await PressInTheMatchAsync(again, "Back to the draw");
        await DrawAsync(again);
        await SavesAsync();
        Assert.Equal((null, null), (Kept.Name, Kept.WhosPlaying));
        Assert.All(Kept.Cards, card => Assert.Equal(DrawCardState.None, card.State));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AMarkOnCardsAnotherDeviceHasReplacedSaysSoAndTriedAgainTheWholeDrawIsKept()
    {
        SignIn();
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page, "Finals");
        await SavesAsync();
        var all = InPlay(page);
        Kept = AKept(MixEnum.Phoenix2, "level = D20", "Tune 20 1 D20") with { Id = Kept!.Id, Slug = Kept.Slug };

        await PressInTheMatchAsync(page, all[1]);

        await SavesAsync();
        page.WaitForAssertion(() => Assert.Equal("That didn’t save.", JSInterop.Messages().Last().Words));
        await JSInterop.PressInAMessage(page, "TryAgain", JSInterop.Messages().Last().Act);
        await SavesAsync();
        Assert.Equal("Finals", Kept.Name);
        Assert.Equal([DrawCardState.None, DrawCardState.Protected, DrawCardState.None, DrawCardState.None, DrawCardState.None], Kept.Cards.Select(card => card.State));
    }

    [Theory]
    [InlineData("?on=match")]
    [InlineData("?on=something")]
    [InlineData("")]
    [Trait("Verifies", "RAND-030")]
    public void WhoeverOpensItWithoutAMatchSeesTheDraw(string address)
    {
        SignIn();
        Kept = AKept(MixEnum.Phoenix2, "level = D20", "Tune 20 1 D20");
        Address($"/ChartRandomizer{address}");

        var page = Page();

        Assert.False(IsInAMatch(page));
        Assert.Equal(["Tune 20 1 D20"], CardsOn(page));
        Assert.DoesNotContain("Back to the match", MenuOn(page));
        page.WaitForAssertion(() => Assert.Null(JSInterop.Invocations["follow"].Single().Arguments[1]));
    }

    [Theory]
    [InlineData("Finals", null, false)]
    [InlineData(null, "PlayerTwo", false)]
    [InlineData(null, null, true)]
    [Trait("Verifies", "RAND-030")]
    public void ANameAPlayerOrAMarkIsAMatchToGoBackTo(string? name, string? who, bool hasAMark)
    {
        SignIn();
        var kept = AKept(MixEnum.Phoenix2, "level = D20", "Tune 20 1 D20", "Tune 20 2 D20");
        Kept = kept with { Name = name, WhosPlaying = who, Cards = [kept.Cards[0] with { State = hasAMark ? DrawCardState.Protected : DrawCardState.None }, kept.Cards[1]] };

        Assert.Contains("Back to the match", MenuOn(Page()));
    }

    [Fact]
    [Trait("Verifies", "RAND-030")]
    public async Task BackLeavesTheMatchAndForwardIsInItAgain()
    {
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page, "Finals");

        Assert.Null(await page.InvokeAsync(() => page.Instance.Went(null)));
        page.Render();
        Assert.False(IsInAMatch(page));
        Assert.Equal("match", await page.InvokeAsync(() => page.Instance.Went("match")));
        page.Render();
        Assert.True(IsInAMatch(page));

        await page.InvokeAsync(() => page.Instance.Went(null));
        await DrawAsync(page);
        Assert.Null(await page.InvokeAsync(() => page.Instance.Went("match")));
    }

    [Fact]
    [Trait("Verifies", "RAND-007")]
    public async Task TheDrawAndItsMatchAreShownInOneSize()
    {
        SignIn();
        Remembers(Density, "Table");
        var page = await PageOfAsync("5 level between S20-S22");
        await StartAMatchAsync(page);
        Assert.Equal(["1", "2", "3", "4", "5"], page.FindAll(".rz-field .number").Select(number => number.TextContent.Trim()));

        await page.Find(".rz-now .piu-seg input[aria-label=Compact]").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Compact" });
        await PressInTheMatchAsync(page, "Back to the draw");

        Assert.Equal("tile", page.Find(".rz").GetAttribute("data-rz-look"));
        UiSettings.Verify(s => s.SetSetting(Density, "Compact", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RAND-028")]
    public async Task AVetoedChartIsStruckOutAmongTheCopiedCards()
    {
        var page = await PageOfAsync("2 level = S20");
        await StartAMatchAsync(page);
        await PickAsync(page, "Veto");
        await PressInTheMatchAsync(page, InPlay(page)[0]);
        await PressInTheMatchAsync(page, "Clear vetoes");
        await PressInTheMatchAsync(page, "Back to the draw");

        var copied = page.FindAll(".piu-menu [data-copy]").Single(row => row.TextContent.Contains("Copy the cards")).GetAttribute("data-copy");

        Assert.Equal([$"1. ~~{CardsOn(page)[0]}~~", $"2. {CardsOn(page)[1]}"], copied!.Split('\n'));
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AMarkThatWasNotKeptIsSavedWithTheWholeDrawOnTryAgain()
    {
        SignIn();
        var page = await PageOfAsync("2 level = S20");
        await StartAMatchAsync(page, "Finals");
        await SavesAsync();
        SavesFail = true;
        await PressInTheMatchAsync(page, InPlay(page)[0]);
        await SavesAsync();
        await page.InvokeAsync(() => Assert.Contains(JSInterop.Messages(), message => message.Words == "That didn’t save."));
        var failed = JSInterop.Messages().Last(message => message.Words == "That didn’t save.");

        SavesFail = false;
        await JSInterop.PressInAMessage(page, "TryAgain", failed.Act);
        await SavesAsync();

        Assert.Equal(("Finals", DrawCardState.Protected), (Kept!.Name, Kept.Cards[0].State));
    }

    private static string[] MenuOn(IRenderedFragment page) => page.FindAll(".rz-head .piu-menu > [role^=menuitem]").Select(row => row.TextContent.Trim()).ToArray();

    private static string? ArrowIsOff(IRenderedFragment page) => page.Find(".rz-modes > .piu-iconbtn").GetAttribute("aria-disabled");

    private static string? ClearIsOff(IRenderedFragment page) => page.Find(".rz-modes > .piu-btn").GetAttribute("aria-disabled");

    private static string Said(IRenderedFragment page) => page.FindAll(".rz-match p.piu-hide[role=status]")[^1].TextContent;
}
