using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Events;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Pages.Randomizer;
using ScoreTracker.Web.Pages.Tools;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class TournamentTests : TournamentTestBase
{
    [Fact]
    [Trait("Verifies", "TDRAW-017")]
    [Trait("Verifies", "TDRAW-019")]
    public void AVisitorSeesEveryMatchWithItsCardsAndNothingTheStaffHas()
    {
        AMatch("Pools #1", "Song 15 1 S15, Song 15 2 S15", "Pool A", drawn: 300, ended: 200, marks: [(0, DrawCardState.Vetoed)]);
        AMatch("Quarterfinals #1", who: "PlayerTwo vs PlayerThree", drawn: 9, changed: 4, marks: [(1, DrawCardState.Vetoed), (3, DrawCardState.Protected), (4, DrawCardState.Cleared)]);
        Rounds.Add(ARound("Pools", "level = S15", 5));

        var page = Open();

        Assert.Equal(("Bumble Bee Brawl", "LIVE"), (page.Find("h1").TextContent, page.Find(".piu-pagehead .piu-tag").TextContent.Trim()));
        Assert.Equal(["Quarterfinals #1"], MatchesOn(page));
        Assert.Equal("PlayerTwo vs PlayerThree", page.Find(".rz-whom").TextContent);
        Assert.Equal(["Song 20 1", "Song 20 2 (vetoed)", "Song 20 3", "Tune 21 1 (protected)", "Tune 21 2 (vetoed)"], CardsIn(page, "Quarterfinals #1"));
        Assert.Equal("2026-12-28T11:56:00Z", SaysOf(page, "Quarterfinals #1"));
        Assert.Equal(["Done (many) 1", "What each round draws"], page.FindAll(".piu-fold > summary").Select(fold => fold.TextContent));
        Assert.All(page.FindAll(".piu-fold"), fold => Assert.False(fold.HasAttribute("open")));
        Assert.Equal(["Pools #1"], DoneOn(page));
        Assert.Contains("5 from", page.Find(".piu-fold .rz-said").TextContent);
        Assert.Empty(page.FindAll(".piu-dock, .rz-acts, #rz-new, #rz-edit"));
        Assert.DoesNotContain("New match", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetTournamentRolesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-017")]
    public async Task WithoutAnActiveMatchThePageSaysSoAndTheDoneOnesAreOpen()
    {
        var page = Open();
        Assert.Equal("No matches yet", page.Find(".rz-none").TextContent);
        Assert.Empty(page.FindAll(".piu-pagehead .piu-tag"));

        var match = AMatch("Pools #1", ended: 3);
        await ElsewhereAsync(match, now => now);

        page.WaitForAssertion(() => Assert.Equal("No active matches", page.Find(".rz-none").TextContent));
        Assert.True(page.Find(".piu-fold").HasAttribute("open"));
    }

    [Theory]
    [InlineData(TournamentRole.HeadTournamentOrganizer, false, true, true)]
    [InlineData(TournamentRole.TournamentOrganizer, false, true, true)]
    [InlineData(TournamentRole.Assistant, false, true, false)]
    [InlineData(null, true, true, true)]
    [InlineData(null, false, false, false)]
    [Trait("Verifies", "TDRAW-002")]
    [Trait("Verifies", "TDRAW-021")]
    public void EachRoleFindsWhatTheTableSays(TournamentRole? role, bool isTheMaintainer, bool operates, bool deletes)
    {
        Holds(role);
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(isTheMaintainer);
        var (on, done) = (AMatch("Quarterfinals #1"), AMatch("Pools #1", drawn: 90, ended: 50));

        var page = Open(At(on));

        Assert.Equal(operates, OffersInTheBar(page, "Protect and veto") && OffersInTheBar(page, "End match") && page.FindAll(".rz-acts [role=menuitem]").Select(row => row.TextContent.Trim()).SequenceEqual(["Edit this match", "Change the draw"]));
        Assert.Equal(operates, page.FindAll($"[commandfor={NewMatch.Name}]").Count > 0);
        Assert.Equal(operates ? 1 : 0, page.FindAll("#rz-edit").Count);
        Assert.Equal(deletes ? 1 : 0, page.FindAll("#rz-edit .piu-confirm").Count);
        Assert.Single(page.FindAll("#rz-share"));

        page = Open(At(done));
        Assert.Equal(operates, OffersInTheBar(page, "Restore"));
        Assert.Equal(operates ? ["Edit this match"] : [], page.FindAll(".rz-acts [role=menuitem]").Select(row => row.TextContent.Trim()));
        Assert.False(OffersInTheBar(page, "Protect and veto") || OffersInTheBar(page, "End match"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-019")]
    [Trait("Verifies", "TDRAW-012")]
    public async Task AMarkIsSaidInWordsForThreeMinutesOnAPageThatWasOpen()
    {
        var match = AMatch("Quarterfinals #1", drawn: 20);
        var page = Open();
        Assert.Equal(["Quarterfinals #1"], MatchesOn(page));

        await MarkedElsewhereAsync(match, 3, DrawCardState.Vetoed);
        page.WaitForAssertion(() => Assert.Equal("Vetoed Tune 21 1", SaysOf(page, "Quarterfinals #1")));
        Assert.Equal(["Quarterfinals #1 (new)"], MatchesOn(page));
        Assert.Equal("2026-12-28T12:00:00Z", SaysOf(Open(), "Quarterfinals #1"));

        Clock.Goes(60);
        await MarkedElsewhereAsync(match, 3, DrawCardState.None);
        page.WaitForAssertion(() => Assert.Equal("2026-12-28T12:01:00Z", SaysOf(page, "Quarterfinals #1")));
        await MarkedElsewhereAsync(match, 0, DrawCardState.Protected);
        page.WaitForAssertion(() => Assert.Equal("Protected Song 20 1", SaysOf(page, "Quarterfinals #1")));

        Clock.Goes(240);
        await page.InvokeAsync(page.Instance.Look);
        Assert.Equal(("2026-12-28T12:01:00Z", "Quarterfinals #1"), (SaysOf(page, "Quarterfinals #1"), MatchesOn(page).Single()));
        Assert.Equal(3 + 2 + 2, Reads);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-019")]
    public void AChartTheMixNoLongerHoldsIsLeftOut()
    {
        var match = AMatch("Pools #1", "Song 15 1 S15, Song 15 2 S15");
        _ = ElsewhereAsync(match, now => now with { Cards = [now.Cards[0] with { ChartId = Guid.NewGuid() }, now.Cards[1]] });

        Assert.Equal(["Song 15 2"], CardsIn(Open(), "Pools #1"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-020")]
    [Trait("Verifies", "TDRAW-018")]
    public async Task TheNewestDrawStandsFirstQuietOnesAtTheEndAndOnlyTheClockMovesThem()
    {
        var (first, _, _) = (AMatch("Quarterfinals #1", drawn: 40, changed: 30), AMatch("Quarterfinals #2", drawn: 2), AMatch("Pools #3", drawn: 20, changed: 120));
        AMatch("Pools #2", drawn: 3000, changed: 1439);
        AMatch("Pools #1", drawn: 3000, changed: 1441);
        AMatch("Teams #1", drawn: 100, ended: 9);
        var page = Open();
        string[] order = ["Quarterfinals #2", "Quarterfinals #1", "Pools #3", "Pools #2"];
        Assert.Equal(order, MatchesOn(page).Select(name => name.Replace(" (new)", "")));
        Assert.Equal(["Pools #1", "Teams #1"], DoneOn(page));

        await MarkedElsewhereAsync(first, 0, DrawCardState.Vetoed);
        page.WaitForAssertion(() => Assert.Contains("Quarterfinals #1 (new)", MatchesOn(page)));
        Assert.Equal(order, MatchesOn(page).Select(name => name.Replace(" (new)", "")));

        Clock.Goes(59 * 60);
        Assert.Equal("", await page.InvokeAsync(page.Instance.Look) is var at ? at.Replace($"/Tournament/{Tournament}", "") : null);
        Assert.Equal(["Quarterfinals #1", "Quarterfinals #2", "Pools #3"], MatchesOn(page));
        Assert.Equal(["Pools #2", "Pools #1", "Teams #1"], DoneOn(page));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-021")]
    public async Task APressMakesAMatchLargeAndEachStepHasItsAddress()
    {
        Holds(TournamentRole.Assistant);
        var (one, two, done) = (AMatch("Quarterfinals #1", drawn: 3), AMatch("Teams #1", drawn: 5, marks: [(0, DrawCardState.Cleared)]), AMatch("Pools #1", drawn: 90, ended: 50, marks: [(0, DrawCardState.Cleared)]));
        var page = Open();
        Assert.Single(JSInterop.Invocations["play"]);
        page.HasWhatItsScriptLooksFor(".rz-tour[data-settles] .rz-live", ".rz-tour .rz-on:not([data-large]) > .rz-one[data-match] .rz-open");

        await PressTheMatchAsync(page, "Quarterfinals #1");
        page.HasWhatItsScriptLooksFor(".rz-on[data-large] > .rz-one[data-large] .rz-open");
        Assert.Equal(["Quarterfinals #1 (large)", "Teams #1"], MatchesOn(page));
        Assert.Empty(CardsIn(page, "Teams #1"));
        Assert.Equal("Quarterfinals #1 · Bumble Bee Brawl", TitleOf(page));

        await PressTheMatchAsync(page, "Teams #1");
        Assert.Equal(["Teams #1 (large)", "Quarterfinals #1"], MatchesOn(page));
        Assert.Equal((4, "Song 20 1"), (InPlay(page).Length, OutOfIt(page).Single()));

        await PressTheMatchAsync(page, "Teams #1");
        Assert.Equal("Teams #1 (large)", MatchesOn(page)[0]);
        Clock.Goes(1);
        await PressTheMatchAsync(page, "Teams #1");
        Assert.Equal(["Quarterfinals #1", "Teams #1"], MatchesOn(page));
        Assert.Equal("Song 20 1 (vetoed)", CardsIn(page, "Teams #1")[0]);

        await PressAsync(page, ".piu-fold .title", row => row.TextContent == "Pools #1");
        Assert.Equal(["Pools #1 (large)", "Quarterfinals #1", "Teams #1"], MatchesOn(page));
        Assert.Equal(("Song 20 1 (vetoed)", 5, 0), (InPlay(page)[0], InPlay(page).Length, OutOfIt(page).Length));
        Assert.Equal("Done 2026-12-28T11:10:00Z", SaysOf(page, "Pools #1"));

        await page.InvokeAsync(page.Instance.Shut);
        Assert.Equal([$"go {one.Slug}", $"go {done.Slug}", $"turn {two.Slug}", "leave ", "leave "], Steps);
        Assert.Equal([(one.Slug, null), (two.Slug, one.Slug), (null, two.Slug), (done.Slug, null), (null, done.Slug)], Came());
        Assert.Equal("Bumble Bee Brawl", TitleOf(page));

        Assert.EndsWith(At(two), await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}{At(two)}")));
        Assert.Equal("Teams #1 (large)", MatchesOn(page)[0]);
        Assert.Equal((two.Slug, (Guid?)null), Came()[^1]);
        Assert.Empty(JSInterop.Invocations["rise"]);
        Assert.EndsWith("?on=match", await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}{At(two)}?on=match")));
        Assert.Single(JSInterop.Invocations["rise"]);
        Assert.Equal($"/Tournament/{Tournament}", await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}/Match/{Guid.NewGuid()}")));
        Assert.Equal(["Quarterfinals #1", "Teams #1"], MatchesOn(page));
        Assert.Equal(((Guid?)null, two.Slug), Came()[^1]);

        (Guid? Large, Guid? Was)[] Came() => JSInterop.Invocations["came"].Select(call => ((Guid?)call.Arguments[0], (Guid?)call.Arguments[1])).ToArray();
    }

    [Theory]
    [InlineData("?on=match", "", null)]
    [InlineData("?on=draw", "", null)]
    [InlineData("?on=match", "?on=match", TournamentRole.Assistant)]
    [InlineData("?on=draw", "?on=draw", TournamentRole.Assistant)]
    [Trait("Verifies", "TDRAW-021")]
    [Trait("Verifies", "TDRAW-027")]
    public void AnAddressOpensWhereItSaysForWhoeverMaySeeIt(string on, string opens, TournamentRole? role)
    {
        Holds(role);
        var (match, done) = (AMatch("Quarterfinals #1", marks: [(0, DrawCardState.Protected), (1, DrawCardState.Vetoed)]), AMatch("Pools #1", drawn: 90, ended: 50));

        Assert.Equal($"/Tournament/{Tournament}{At(match)}{opens}", OpenedAt(Open(At(match) + on)));
        Assert.Equal($"/Tournament/{Tournament}{At(done)}", OpenedAt(Open(At(done) + on)));
        Assert.Equal($"/Tournament/{Tournament}{(on == "?on=draw" ? opens : "")}", OpenedAt(Open(on)));
        Assert.Equal($"/Tournament/{Tournament}", OpenedAt(Open($"/Match/{Guid.NewGuid()}{on}")));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-021")]
    public async Task ALargeMatchNamesItsMixWhenAnotherIsInViewAndAChartOpensItsDetailsOnIt()
    {
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        var match = AMatch("Quarterfinals #1", who: "PlayerTwo vs PlayerThree");
        var page = Open(At(match));

        Assert.Equal("PlayerTwo vs PlayerThreePhoenix 2", page.Find(".rz-whom").TextContent);
        await page.FindAll(".rz-field > li a, .rz-field > li button")[1].ClickAsync(new MouseEventArgs());
        var details = page.FindComponent<ChartDetailsDialog>();
        Assert.Equal((true, "Song 20 2", MixEnum.Phoenix2), (details.Instance.Visible, details.Instance.Chart!.Song.Name.ToString(), details.Instance.Mix));
        Assert.Equal(true, JSInterop.Invocations["details"].Last().Arguments[0]);

        await page.InvokeAsync(page.Instance.CloseDetails);
        Assert.False(details.Instance.Visible);
        await page.InvokeAsync(page.Instance.Shut);
        Assert.Empty(page.FindAll(".rz-whom small"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-023")]
    public async Task NewMatchOffersThePresetsTheLastOneFirstAndAPressMakesAMatchOnThePresetsMix()
    {
        Holds(TournamentRole.Assistant);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        Rounds.AddRange([ARound("Finals", "level = S20 and songType = 'Remix'", 3), ARound("Pools", "level = S15", 5), ARound("Teams", "level = S20", 9), new SavedRandomizerSettings("Empty", new RandomSettings())]);
        AMatch("Pools #12", drawn: 500, ended: 400);
        AMatch("Teams #1", drawn: 9);
        AMatch("Match #4", drawn: 2);
        var page = Open();

        await TurnAsync(page, NewMatch.Name, true);
        Assert.Equal(["Teams", "Pools", "Finals", "Set it up on the page"], RowsIn(page));
        Assert.Equal(["#2", "#13", "", ""], page.FindAll("#rz-new .piu-listrow").Select(row => row.QuerySelector(".end")?.TextContent ?? ""));
        var nothing = page.FindAll("#rz-new .piu-listrow")[2];
        Assert.Equal(("Nothing to draw", 0), (nothing.QuerySelector(".note")!.TextContent, nothing.QuerySelectorAll("button").Length));

        await ElsewhereAsync(AMatch("Pools #13", drawn: 1), now => now);
        page.WaitForAssertion(() => Assert.Contains("#14", page.Find("#rz-new").TextContent));
        Assert.Equal(["Teams", "Pools", "Finals", "Set it up on the page"], RowsIn(page));
        await page.Find("#rz-new input").ChangeAsync(new ChangeEventArgs { Value = " Pool A " });
        await TurnAsync(page, NewMatch.Name, false);
        Assert.Equal(" Pool A ", page.Find("#rz-new input").GetAttribute("value"));

        await PickARoundAsync(page, "Pools");
        Assert.Equal((1, "Pools #14", "Pool A", MixEnum.Phoenix2, 5), (Sent.Count, Newest!.Name, Newest.WhosPlaying, Newest.Mix, Newest.Cards.Count));
        Assert.Equal("Pools #14 (large)", MatchesOn(page)[0]);
        Assert.Equal(("Pools #14 is ready", $"go {Newest.Slug}"), (Said.Single(), Steps.Single()));
        Assert.Empty(page.FindAll(".rz-match"));
        Assert.Equal("", page.Find("#rz-new input").GetAttribute("value") ?? "");
        Assert.Equal("Pools", RowsIn(page)[0]);

        await UndoAsync();
        Assert.Equal("Pools #13", Newest.Name);
        page.WaitForAssertion(() => Assert.Equal(["Pools #13 (new)", "Match #4 (new)", "Teams #1"], MatchesOn(page)));
        Assert.Equal("leave ", Steps[^1]);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "RAND-029")]
    public async Task ASecondQuickPressMakesNoSecondMatchAndTooFewChartsAreSaid()
    {
        Holds(TournamentRole.TournamentOrganizer);
        Rounds.Add(ARound("Teams", "level = S20", 9));
        var page = Open();
        await TurnAsync(page, NewMatch.Name, true);
        Line = new TaskCompletionSource();

        var row = page.FindAll("#rz-new button.title")[0];
        var presses = Task.WhenAll(row.ClickAsync(new MouseEventArgs()), row.ClickAsync(new MouseEventArgs()));
        Line.SetResult();
        await presses;

        Assert.Single(Sent);
        Assert.Equal(6, Newest!.Cards.Count);
        Assert.Equal("Only 6 charts fit.", Said.Single());
        Assert.True(page.Find(".rz-tour").HasAttribute("data-settles"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-023")]
    [Trait("Verifies", "TDRAW-024")]
    public async Task SetUpOnThePageItIsAMatchWithItsFirstCards()
    {
        Holds(TournamentRole.Assistant);
        AMatch("Match #1", drawn: 60, ended: 50);
        var page = Open();
        await TurnAsync(page, NewMatch.Name, true);
        await page.Find("#rz-new input").ChangeAsync(new ChangeEventArgs { Value = "Pool C" });
        await PressAsync(page, "#rz-new button.title", row => row.TextContent == "Set it up on the page");

        Assert.Equal("go ?on=draw", Steps.Single());
        Assert.Equal(("Match #2", "Pool C", 0), (page.Find(".rz-head h1").TextContent, page.Find(".rz-head .piu-lede").TextContent, page.FindAll(".rz-head .piu-tag").Count));
        Assert.Equal((3, 0), (page.FindAll(".rz-line > [data-down]").Count, Sent.Count));

        Line = new TaskCompletionSource();
        await DrawAsync(page);
        await DrawAsync(page);
        Line.SetResult();
        page.WaitForAssertion(() => Assert.Equal((2, 1, 1), (Sent.Count, Sent.OfType<DrawMatchCommand>().Count(), Sent.OfType<KeepMatchCommand>().Count())));
        page.WaitForAssertion(() => Assert.Equal(CardsOn(page), NamesOf(Newest!)));
        Assert.Equal(("Match #2", "Pool C", $"turn {Newest!.Slug}?on=draw"), (Newest.Name, Newest.WhosPlaying, Steps[^1]));
        Assert.Single(page.FindAll(".rz-head .piu-tag"));

        await PressAsync(page, ".rz-back");
        Assert.Equal(("Match #2 (large)", $"leave {Newest.Slug}", "Match #2 is ready"), (MatchesOn(page)[0], Steps[^1], Said.Single()));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    public async Task WhoeverLeavesBeforeTheFirstCardHasMadeNoMatch()
    {
        Holds(TournamentRole.Assistant);
        var page = Open("?on=draw");
        Assert.Equal(3, page.FindAll(".rz-line > [data-down]").Count);

        await PressAsync(page, ".rz-back");

        Assert.Equal(("No matches yet", "leave ", 0, 0), (page.Find(".rz-none").TextContent, Steps.Single(), Sent.Count, Said.Length));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-008")]
    [Trait("Verifies", "TDRAW-018")]
    public async Task ANameIsEditedAndWhatIsTypedStaysWhileSomebodyElseChangesTheMatch()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Finals #1", drawn: 20);
        var page = Open(At(match));
        await TurnAsync(page, EditMatch.Name, true);
        await WriteAsync(page, 0, "  ");
        await PressAsync(page, "#rz-edit .foot button", button => button.TextContent.Trim() == "Save");
        Assert.Contains("Give it a name.", page.Find("#rz-edit").TextContent);
        Assert.Empty(Sent);

        await WriteAsync(page, 0, "  Grand Final  ");
        await ElsewhereAsync(match, now => now with { Name = "Finals", WhosPlaying = "PlayerTwo" });
        page.WaitForAssertion(() => Assert.Equal("Finals (large)", MatchesOn(page)[0]));
        Assert.Equal("  Grand Final  ", page.FindAll("#rz-edit input")[0].GetAttribute("value"));

        await WriteAsync(page, 1, "PlayerTwo vs PlayerThree");
        await PressAsync(page, "#rz-edit .foot button", button => button.TextContent.Trim() == "Save");
        Assert.Equal(("Grand Final", "PlayerTwo vs PlayerThree", match.Slug, match.UpdatedAt), (Now(match).Name, Now(match).WhosPlaying, Now(match).Slug, Now(match).UpdatedAt));
        page.WaitForAssertion(() => Assert.Equal("Grand Final (large)", MatchesOn(page)[0]));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-025")]
    [Trait("Verifies", "TDRAW-011")]
    [Trait("Verifies", "NAV-016")]
    public async Task ThePhoneGoesToThePlayersAndComesBackWithTheirMarks()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Quarterfinals #1", who: "PlayerTwo vs PlayerThree");
        var page = Open(At(match));

        await PressInTheBarAsync(page, "Protect and veto");
        Assert.True(IsInMatchMode(page));
        Assert.True(Services.GetRequiredService<PageDockService>().FocusMode);
        Assert.Equal(("Quarterfinals #1", "PlayerTwo vs PlayerThree"), (page.Find(".rz-now .piu-eyebrow").TextContent, page.Find(".rz-now .who").TextContent));
        await PickAsync(page, "Veto");
        await PressInTheMatchAsync(page, "Song 20 1");
        await PressInTheMatchAsync(page, "Tune 21 2");
        await PressInTheMatchAsync(page, "Bumble Bee Brawl");

        Assert.False(IsInMatchMode(page));
        Assert.Equal([$"go {match.Slug}?on=match", $"leave {match.Slug}"], Steps);
        Assert.Equal(["Song 20 1 (vetoed)", "Song 20 2", "Song 20 3", "Tune 21 1", "Tune 21 2 (vetoed)"], InPlay(page));
        Assert.Equal([true, false, false, false, true], Now(match).Cards.Select(card => card.State == DrawCardState.Vetoed));

        await PressInTheBarAsync(page, "Protect and veto");
        await PressInTheMatchAsync(page, "Undo");
        Assert.Equal(DrawCardState.None, Now(match).Cards[4].State);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    public async Task QuickMarksHoldOverASlowLineWhateverIsReadMeanwhile()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Quarterfinals #1");
        var page = Open($"{At(match)}?on=match");
        Line = new TaskCompletionSource();

        await PressInTheMatchAsync(page, "Song 20 1");
        await PressInTheMatchAsync(page, "Song 20 2");
        var before = Reads;
        await MarkedElsewhereAsync(match, 4, DrawCardState.Vetoed);
        page.WaitForAssertion(() => Assert.True(Reads > before));
        Assert.Equal(["Song 20 1 (protected)", "Song 20 2 (protected)", "Song 20 3", "Tune 21 1", "Tune 21 2"], InPlay(page));

        Line.SetResult();
        page.WaitForAssertion(() => Assert.Equal(["Song 20 1 (protected)", "Song 20 2 (protected)", "Song 20 3", "Tune 21 1", "Tune 21 2 (vetoed)"], InPlay(page)));
        Assert.Equal(2, Now(match).Cards.Count(card => card.State == DrawCardState.Protected));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    public async Task WhatWasReadBeforeAMarkNeverTakesTheMarkOffThePage()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Quarterfinals #1");
        var page = Open($"{At(match)}?on=match");
        var (old, next, asked) = (new TaskCompletionSource<DrawDto?>(), new TaskCompletionSource<DrawDto?>(), 0);
        Mediator.Setup(m => m.Send(new GetDrawBySlugQuery(match.Slug), It.IsAny<CancellationToken>())).Returns(() => asked++ == 0 ? old.Task : next.Task);
        await MarkedElsewhereAsync(match, 4, DrawCardState.Vetoed);
        Until(() => asked == 1);
        var before = Now(match);

        await PressInTheMatchAsync(page, "Song 20 1");
        old.SetResult(before);
        Until(() => asked == 2);
        Assert.Equal("Song 20 1 (protected)", InPlay(page)[0]);

        next.SetResult(Now(match));
        page.WaitForAssertion(() => Assert.Equal(["Song 20 1 (protected)", "Song 20 2", "Song 20 3", "Tune 21 1", "Tune 21 2 (vetoed)"], InPlay(page)));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    [Trait("Verifies", "TDRAW-011")]
    public async Task AStepBackTakesBackOnlyWhatThisPageDid()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Teams #1");
        var (one, two) = (Open($"{At(match)}?on=match"), Open($"{At(match)}?on=match"));
        foreach (var page in new[] { one, two }) await PickAsync(page, "Veto");

        await PressInTheMatchAsync(one, "Song 20 1");
        two.WaitForAssertion(() => Assert.Equal("Song 20 1 (vetoed)", InPlay(two)[0]));
        await PressInTheMatchAsync(two, "Song 20 2");
        await PickAsync(two, "Protect");
        await PressInTheMatchAsync(two, "Song 20 1");
        one.WaitForAssertion(() => Assert.Equal(["Song 20 1 (protected)", "Song 20 2 (vetoed)"], InPlay(one)[..2]));
        Assert.True(one.Find(".rz-modes button").HasAttribute("aria-disabled"));

        await PressInTheMatchAsync(one, "Song 20 3");
        await PressInTheMatchAsync(one, "Undo");
        two.WaitForAssertion(() => Assert.Equal(["Song 20 1 (protected)", "Song 20 2 (vetoed)", "Song 20 3"], InPlay(two)[..3]));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    [Trait("Verifies", "TDRAW-011")]
    public async Task ChangeTheDrawIsOnTheMatchsMixAndEverybodySeesItAtOnce()
    {
        Holds(TournamentRole.Assistant);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        var match = AMatch("Quarterfinals #1", who: "PlayerTwo vs PlayerThree", marks: [(1, DrawCardState.Vetoed)]);
        var (page, watcher) = (Open(At(match)), Open(At(match)));

        await PressAsync(page, ".rz-bar [role=menuitem]", row => row.TextContent.Trim() == "Change the draw");
        Assert.Equal(($"go {match.Slug}?on=draw", MixEnum.Phoenix2), (Steps.Single(), page.FindComponent<TheDraw>().Instance.Opens.Mix));
        Assert.Equal(("Quarterfinals #1", "LIVE", "PlayerTwo vs PlayerThree"), (page.Find(".rz-head h1").TextContent, page.Find(".rz-head .piu-tag").TextContent.Trim(), page.Find(".rz-head .piu-lede").TextContent));
        Assert.Equal(Finals.Split(", "), CardsOn(page));

        await StrokeAsync(page, "S20");
        Assert.Empty(Sent);
        await OpenMenuAsync(page, 0, "Take out");
        watcher.WaitForAssertion(() => Assert.Equal(["Song 20 2 (vetoed)", "Song 20 3", "Tune 21 1", "Tune 21 2"], InPlay(watcher)));

        await PressAsync(page, ".rz-back");
        Assert.Equal(("Quarterfinals #1 (large)", $"leave {match.Slug}"), (MatchesOn(page)[0], Steps[^1]));
        Assert.DoesNotContain(Said, words => words.EndsWith("is ready"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    public async Task WhenEveryDealtCardIsReplacedItIsSaidAndUndoBringsBackTheCardsAndMarks()
    {
        Holds(TournamentRole.TournamentOrganizer);
        var match = AMatch("Quarterfinals #1");
        var page = Open($"{At(match)}?on=draw");
        await MarkedElsewhereAsync(match, 2, DrawCardState.Protected);
        page.WaitForState(() => page.FindComponent<TheDraw>().Instance.Lies.Draw.Cards[2].State == DrawCardState.Protected);
        var before = Now(match).Cards;

        await DrawAsync(page);
        page.WaitForAssertion(() => Assert.Empty(before.Select(card => card.PullId).Intersect(Now(match).Cards.Select(card => card.PullId))));
        Assert.All(Now(match).Cards, card => Assert.Equal(DrawCardState.None, card.State));
        await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}{At(match)}"));
        Assert.Equal("Quarterfinals #1 is ready", Said[^1]);

        await UndoAsync();
        Assert.Equal(before, Now(match).Cards);
        page.WaitForAssertion(() => Assert.Equal("Song 20 3 (protected)", InPlay(page)[2]));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-012")]
    [Trait("Verifies", "TDRAW-026")]
    [Trait("Verifies", "TDRAW-024")]
    public async Task ADrawThatIsOpenFollowsSomebodyElsesCardsAndTakesThemBackWithNoStep()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Quarterfinals #1");
        var page = Open($"{At(match)}?on=draw");
        await OpenMenuAsync(page, 0, "Take out");
        Assert.False(page.Find(".rz-go > button").HasAttribute("aria-disabled"));

        await ElsewhereAsync(match, now => now with { Name = "Semifinals #1", UpdatedAt = Clock.Now, Cards = [.. now.Cards.Take(2), new DrawCardDto(Guid.NewGuid(), Charts.IdOf("Tune 22 1 D22"), 3, DrawCardState.None, 1)] });
        page.WaitForAssertion(() => Assert.Equal(["Song 20 2 S20", "Song 20 3 S20", "Tune 22 1 D22"], CardsOn(page)));
        page.WaitForAssertion(() => Assert.Equal("Semifinals #1", page.Find(".rz-head h1").TextContent));
        Assert.True(page.Find(".rz-go > button").HasAttribute("aria-disabled"));

        await PressAsync(page, ".rz-back");
        Assert.DoesNotContain(Said, words => words.EndsWith("is ready"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    [Trait("Verifies", "TDRAW-011")]
    public async Task TheStepsOfADrawAreStillThereWhenItIsOpenedAgain()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Quarterfinals #1", filter: null);
        var page = Open($"{At(match)}?on=draw");
        Assert.Equal(5, page.FindComponent<TheDraw>().Instance.Lies.Draw.Plan.Buckets.Single().Cards);
        await OpenMenuAsync(page, 0, "Take out");
        await PressAsync(page, ".rz-back");

        await PressAsync(page, ".rz-bar [role=menuitem]", row => row.TextContent.Trim() == "Change the draw");
        await PressAsync(page, ".rz-go > button");

        Assert.Equal(Finals.Split(", "), CardsOn(page));
        page.WaitForAssertion(() => Assert.Equal(Finals.Split(", "), NamesOf(Now(match))));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-022")]
    public async Task EndMatchPutsItUnderDoneOnceAndUndoAndRestoreBringItBackAsItWas()
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Teams #1", drawn: 30, changed: 20, marks: [(0, DrawCardState.Protected), (1, DrawCardState.Vetoed)]);
        AMatch("Pools #1", drawn: 90, ended: 50);
        var page = Open(At(match));

        await PressInTheBarAsync(page, "End match");
        Assert.Equal(["Teams #1", "Pools #1"], DoneOn(page));
        Assert.Equal(("leave ", "Teams #1 is done"), (Steps.Single(), Said.Single()));
        Assert.Equal("No active matches", page.Find(".rz-none").TextContent);

        await UndoAsync();
        Assert.Equal((match.Cards, match.UpdatedAt, null), (Now(match).Cards, Now(match).UpdatedAt, Now(match).DoneAt));
        page.WaitForAssertion(() => Assert.Equal(["Teams #1"], MatchesOn(page)));

        await ElsewhereAsync(match, now => now with { DoneAt = Clock.Now.AddHours(-1) });
        page.WaitForAssertion(() => Assert.Equal(["Pools #1", "Teams #1"], DoneOn(page)));
        await PressAsync(page, ".piu-fold .title", row => row.TextContent == "Teams #1");
        await PressInTheBarAsync(page, "Restore");
        page.WaitForAssertion(() => Assert.Equal(["Teams #1 (large)"], MatchesOn(page)));
        Assert.Equal((null, Clock.Now), (Now(match).DoneAt, Now(match).UpdatedAt));
        Assert.True(OffersInTheBar(page, "Protect and veto"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-010")]
    public async Task ADeletedMatchComesBackWithItsMarksAndItsAddress()
    {
        Holds(TournamentRole.TournamentOrganizer);
        var match = AMatch("Pools #2", marks: [(1, DrawCardState.Vetoed)]);
        AMatch("Pools #1", ended: 5);
        var (page, link) = (Open(At(match)), Open(At(match)));
        Assert.Equal("Delete Pools #2?", page.Find("#rz-edit .piu-confirm .words b").TextContent);
        Assert.Empty(Sent);

        await TurnAsync(page, EditMatch.Name, true);
        await PressAsync(page, "#rz-edit [data-yes]");
        Assert.False(IsThere(match));
        page.WaitForAssertion(() => Assert.Equal((0, "leave ", "Pools #2 is deleted"), (MatchesOn(page).Length, Steps[0], Said.Single())));
        link.WaitForAssertion(() => Assert.Equal("No active matches", link.Find(".rz-none").TextContent));

        await UndoAsync();
        Assert.Equal(match, Now(match));
        link.WaitForAssertion(() => Assert.Equal("Song 20 2 (vetoed)", CardsIn(link, "Pools #2")[1]));
        Assert.Equal($"/Tournament/{Tournament}{At(match)}", OpenedAt(Open(At(match))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?on=match")]
    [InlineData("?on=draw")]
    [Trait("Verifies", "TDRAW-012")]
    public async Task AMatchThatIsEndedElsewhereIsLargeAsDoneAndOneThatIsDeletedLeavesAllTheOthers(string on)
    {
        Holds(TournamentRole.Assistant);
        var (match, _) = (AMatch("Pools #2"), AMatch("Pools #3", drawn: 5));
        var page = Open(At(match) + on);

        await ElsewhereAsync(match, now => now with { DoneAt = Clock.Now });
        page.WaitForAssertion(() => Assert.True(OffersInTheBar(page, "Restore")));
        Assert.Equal(["Pools #2 (large)", "Pools #3"], MatchesOn(page));
        Assert.False(page.Find(".rz-tour").HasAttribute("hidden"));
        Assert.Equal(on == "" ? [] : [$"leave {match.Slug}"], Steps);
        Assert.Empty(Said);

        await ElsewhereAsync(match, now => now with { DoneAt = null });
        page.WaitForAssertion(() => Assert.True(OffersInTheBar(page, "End match")));
        await page.InvokeAsync(() => page.Instance.Went($"/Tournament/{Tournament}{At(match)}{on}"));
        await ElsewhereAsync(match, null);
        page.WaitForAssertion(() => Assert.Equal(["Pools #3"], MatchesOn(page)));
        Assert.False(page.Find(".rz-tour").HasAttribute("hidden"));
        Assert.Equal("leave ", Steps[^1]);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(60)]
    [Trait("Verifies", "TDRAW-017")]
    public void OpeningThePageAsksForFourThingsHoweverManyMatchesThereAre(int matches)
    {
        Holds(TournamentRole.Assistant);
        Rounds.Add(ARound("Pools", "level = S15", 5));
        for (var match = 0; match < matches; match++) AMatch($"Pools #{match + 1}", drawn: match, ended: match % 2 == 0 ? 0 : null);

        Open();

        var inMemory = new[] { "GetChartsQuery", "GetPqlHelpQuery", "GetNextDealQuery", "FindChartsQuery" };
        Assert.Equal(["GetTournamentDiscordChannelQuery", "GetTournamentDrawsQuery", "GetTournamentRandomSettingsQuery", "GetTournamentRolesQuery"],
            Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).Where(asked => !inMemory.Contains(asked)).Order());
        Assert.Equal(1, Mediator.Invocations.Count(call => call.Arguments[0] is GetChartsQuery));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-012")]
    public async Task OneChangeLoadsOneMatchDisturbsNoOtherTournamentAndNobodyWaits()
    {
        var (match, _) = (AMatch("Pools #1"), AMatch("Pools #2"));
        var page = Open();
        var bridge = new DrawUpdatedUiBridge(Services.GetRequiredService<IUiNotificationHub>());
        var before = Reads;
        await bridge.Handle(new DrawUpdatedEvent(match.Id, match.Slug, Guid.NewGuid()), default);
        await bridge.Handle(new DrawUpdatedEvent(Guid.NewGuid(), Guid.NewGuid()), default);
        Assert.Equal(before, Reads);

        var answer = new TaskCompletionSource<DrawDto?>();
        Mediator.Setup(m => m.Send(new GetDrawBySlugQuery(match.Slug), It.IsAny<CancellationToken>())).Returns(answer.Task);
        for (var change = 0; change < 5; change++) Assert.True(ElsewhereAsync(match, now => now).IsCompletedSuccessfully);
        answer.SetResult(match with { Name = "Pools #9" });

        page.WaitForAssertion(() => Assert.Contains("Pools #9", MatchesOn(page)));
        Mediator.Verify(m => m.Send(It.IsAny<GetTournamentDrawsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<GetDrawBySlugQuery>(asked => asked.Slug != match.Slug), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("?on=match")]
    [InlineData("?on=draw")]
    [Trait("Verifies", "TDRAW-027")]
    public async Task APhoneThatHearsNothingForAMinuteLosesNoPageWhenItsMatchIsDeleted(string on)
    {
        Holds(TournamentRole.Assistant);
        var match = AMatch("Pools #2");
        JSInterop.SetupModule("./js/chart-randomizer.js").SetupVoid("stop", _ => true).SetException(new TaskCanceledException());
        JSInterop.SetupModule("./js/tournament.js").SetupVoid("leave", _ => true).SetException(new TaskCanceledException());
        var page = Open(At(match) + on);

        await ElsewhereAsync(match, null);
        page.WaitForAssertion(() => Assert.Equal("No matches yet", page.Find(".rz-none").TextContent));
        Assert.Equal((1, 1), (JSInterop.Invocations["stop"].Count, JSInterop.Invocations["leave"].Count));

        await ElsewhereAsync(AMatch("Pools #4"), now => now);
        page.WaitForAssertion(() => Assert.Equal(["Pools #4"], MatchesOn(page)));
        Assert.Equal($"/Tournament/{Tournament}", await page.InvokeAsync(page.Instance.Look));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-016")]
    [Trait("Verifies", "TDRAW-002")]
    public async Task WhoeverHasJustLostTheirRoleReadsWhyAndLosesTheButtons()
    {
        Holds(TournamentRole.Assistant);
        Rounds.Add(ARound("Pools", "level = S15", 5));
        var match = AMatch("Quarterfinals #1");
        var (page, marking) = (Open(), Open($"{At(match)}?on=match"));

        Holds(null);
        Refusal = new NotAuthorizedException("operate this tournament's draws");
        await PickARoundAsync(page, "Pools");
        Assert.Equal((NoRole, 1), (Said.Single(), MatchesOn(page).Length));
        Assert.Empty(page.FindAll(".piu-dock, #rz-new"));

        await PressInTheMatchAsync(marking, "Song 20 1");
        marking.WaitForAssertion(() => Assert.False(marking.Find(".rz-tour").HasAttribute("hidden")));
        Assert.Equal((NoRole, "Song 20 1"), (Said[^1], InPlay(marking)[0]));
        Assert.Empty(marking.FindAll(".rz-match, .piu-dock"));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-016")]
    [Trait("Verifies", "TDRAW-026")]
    public async Task AMarkOnAMatchThatIsGoneOrDoneIsNotMadeAndThePageLivesOn()
    {
        Holds(TournamentRole.Assistant);
        var (gone, done) = (AMatch("Pools #1"), AMatch("Pools #2"));
        var (one, two) = (Open($"{At(gone)}?on=match"), Open($"{At(done)}?on=match"));
        Line = new TaskCompletionSource();
        await PressInTheMatchAsync(one, "Song 20 1");
        await PressInTheMatchAsync(two, "Song 20 1");
        await ElsewhereAsync(gone, null);
        await ElsewhereAsync(done, now => now with { DoneAt = Clock.Now });

        Line.SetResult();

        one.WaitForAssertion(() => Assert.Equal(["Pools #2"], DoneOn(one)));
        Assert.Equal("This draw no longer exists.", Said.Single());
        two.WaitForAssertion(() => Assert.Equal(["Pools #2 (large)"], MatchesOn(two)));
        Assert.Equal("Song 20 1", InPlay(two)[0]);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-028")]
    public async Task ShareIsAboutTheTournamentOrTheLargeMatch()
    {
        var match = AMatch("Quarterfinals #1");
        var page = Open();
        Assert.Equal(("Bumble Bee Brawl", $"http://localhost/Tournament/{Tournament}"), Shared());

        await PressTheMatchAsync(page, "Quarterfinals #1");
        Assert.Equal(("Quarterfinals #1", $"http://localhost/Tournament/{Tournament}{At(match)}"), Shared());
        Assert.Contains("Watch on your phone", page.Find("#rz-share").TextContent);
        Assert.Equal("Link copied", page.Find("#rz-share [data-copy]").GetAttribute("data-said"));
        Assert.NotEmpty(page.FindAll("#rz-share .piu-qr path"));
        Assert.Equal(122, $"https://piuscores.arroweclip.se/Tournament/{Tournament}{At(match)}".Length);

        (string, string) Shared() => (page.Find("#rz-share .piu-eyebrow").TextContent, page.Find("#rz-share [data-copy]").GetAttribute("data-copy")!);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-017")]
    [Trait("Verifies", "PAGE-012")]
    public void AnIdNoTournamentHasIsNotFoundAndThePageIsBehindTheToggle()
    {
        var notFound = 0;
        Services.GetRequiredService<FakeNavigationManager>().OnNotFound += (_, _) => notFound++;
        Mediator.Setup(m => m.Send(new GetTournamentNameQuery(Tournament), It.IsAny<CancellationToken>())).ReturnsAsync("Friday Bracket");

        var page = RenderComponent<TournamentPage>(p => p.Add(t => t.TournamentId, Tournament));
        Assert.Equal(("Friday Bracket", 0), (page.FindComponent<TheTournament>().Instance.Name, notFound));
        RenderComponent<TournamentPage>(p => p.Add(t => t.TournamentId, Guid.NewGuid()));
        Assert.Equal(1, notFound);

        Assert.Equal(FeatureToggle.Randomizer, typeof(TournamentPage).GetCustomAttributes(typeof(BehindToggleAttribute), false).Cast<BehindToggleAttribute>().Single().Toggle);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-017")]
    [Trait("Verifies", "SPECTATE-011")]
    public void BothOldAddressesLeadThereForWhoeverHasTheToggleAndTakeTheirOwnStep()
    {
        var match = AMatch("Round 1");
        Mediator.Setup(m => m.Send(It.IsAny<GetRandomSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var nav = Services.GetRequiredService<FakeNavigationManager>();

        RenderComponent<RandomizerSpectate>(p => p.Add(s => s.Slug, match.Slug));
        LeadsTo($"/Tournament/{Tournament}{At(match)}");
        Address($"/ChartRandomizer?tournament={Tournament}");
        RenderComponent<ChartRandomizer>();
        LeadsTo($"/Tournament/{Tournament}");

        void LeadsTo(string address)
        {
            Until(() => nav.Uri.EndsWith(address));
            Assert.True(nav.History.First() is { Options: { ForceLoad: true, ReplaceHistoryEntry: true } } step && step.Uri.EndsWith(address));
        }
    }

    private static void Until(Func<bool> isSo) => Assert.True(SpinWait.SpinUntil(isSo, TimeSpan.FromSeconds(10)));

    private static bool IsInMatchMode(IRenderedFragment page) => page.FindAll(".rz-match").Count > 0 && page.Find(".rz-tour").HasAttribute("hidden");

    private static string[] RowsIn(IRenderedFragment page) => page.FindAll("#rz-new .title").Select(row => row.TextContent).ToArray();

    private string[] NamesOf(DrawDto match) => match.Cards.Select(card => Charts.NameOf(card.ChartId)).ToArray();

    private static Task WriteAsync(IRenderedFragment page, int field, string text) => page.InvokeAsync(() => page.FindAll("#rz-edit input")[field].ChangeAsync(new ChangeEventArgs { Value = text }));
}
