using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapForEverybodyElseTests : RecapTestBase
{
    private const string ToImport = "/Mix/Set?mix=Phoenix2&redirectUrl=/UploadPhoenixScores";

    private static readonly string TheirPage = $"/Player/{PlayerOne}";
    private static readonly HelloSlide AtTheDoor = new(813, false);
    private static readonly Chart Slam = ChartOf("Slam", ChartType.Single, 5);
    private static readonly Chart Repentance = ChartOf("Repentance", ChartType.Single, 6);
    private static readonly Chart OnPhoenix = ChartOn(MixEnum.Phoenix, "Vector", ChartType.Double, 24);
    private static readonly Chart OnRise = ChartOn(MixEnum.Rise, "1948", ChartType.HalfDouble, 28);

    private static NameGotHereFirstSlide OnBoards(params int[] weeks)
    {
        return new NameGotHereFirstSlide(weeks.Select((boards, week) => new WeekOnTheBoards(new DateOnly(2026, 9, 6).AddDays(7 * week), boards)).ToArray());
    }

    private IElement SlideOf(RecapDeck deck, string slide, bool isYours = true)
    {
        return Draw(Seen(SeenBy(deck, isYours), LogIn, Slam, Repentance, OnPhoenix, OnRise)).Find($".s.{slide}");
    }

    private string?[] SlidesOf(RecapDeck deck, bool isYours)
    {
        return Draw(Seen(SeenBy(deck, isYours), LogIn, OnPhoenix)).FindAll("main > .s").Select(slide => slide.GetAttribute("data-s")).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26-001")]
    [Trait("Verifies", "Y26OTHER-001")]
    [Trait("Verifies", "Y26OTHER-017")]
    public void TheWelcomeStandsInPlaceOfTheCoverAndWhatComesNextIsForThePlayerAlone()
    {
        var year = AYear(new WhatHappened.TheRebuild(61, 0, []));
        var ahead = new AheadSlide(24, new ScoreOnAMix(MixEnum.Phoenix2, LogIn.Id, 931_000), true);
        var card = new CardSlide([]);
        var welcomed = DeckOf(goodbye: new GoodbyeSlide(415, null)) with
        {
            Hello = AtTheDoor, NameGotHereFirst = OnBoards(3), Brought = new BroughtSlide(MixEnum.Phoenix2, 3), Ahead = ahead, Year = year, Card = card
        };
        var onPhoenixAlone = DeckOf(new CoverSlide([MixEnum.Phoenix], false)) with
        {
            Year = year, HardestPass = new ScoreOnAMix(MixEnum.Phoenix, OnPhoenix.Id, 939_007),
            Ahead = ahead with { Score = new ScoreOnAMix(MixEnum.Phoenix, OnPhoenix.Id, 939_007) }, Card = card, Next = WhatComesNext.Phoenix2
        };

        Assert.Equal(["hello", "known", "brought", "bye", "ahead", "year", "invite", "card"], SlidesOf(welcomed, true));
        Assert.Equal(["cover", "year", "best", "ahead", "invite", "card", "next"], SlidesOf(onPhoenixAlone, true));
        Assert.Equal(["cover", "year", "best", "ahead", "card", "yours"], SlidesOf(onPhoenixAlone, false));
        Assert.Contains("in", Draw(Seen(SeenBy(welcomed, true), LogIn)).Find(".s.hello").ClassList);
    }

    [Theory]
    [InlineData(1, "1st player through the door.", null)]
    [InlineData(813, "813th player through the door.", "812th")]
    [Trait("Verifies", "Y26OTHER-003")]
    public void WelcomeSaysTheirNameAndTheirPlaceAtTheDoor(int place, string line, string? theOneBefore)
    {
        var hello = SlideOf(DeckOf() with { Hello = AtTheDoor with { Place = place } }, "hello");

        Assert.Equal("Welcome to PIU Scores", Words(hello.QuerySelector("h1")!));
        Assert.Equal(["PLAYERONE"], hello.QuerySelectorAll(".nm [role=img]").Select(row => row.GetAttribute("aria-label")));
        Assert.Equal(TheirPage, hello.QuerySelector(".nm")!.GetAttribute("href"));
        Assert.Equal(theOneBefore, hello.QuerySelector(".no i[aria-hidden=true]")?.TextContent);
        hello.QuerySelector(".no i")?.Remove();
        Assert.Equal(line, Words(hello.QuerySelector(".nth")!));
    }

    [Theory]
    [InlineData(false, "Step on")]
    [InlineData(true, "Press on")]
    [Trait("Verifies", "Y26OTHER-008")]
    public void TheWelcomeLiesOverAPadOrAKeyboard(bool isOnKeyboard, string says)
    {
        var hello = SlideOf(DeckOf() with { Hello = AtTheDoor with { IsOnKeyboard = isOnKeyboard } }, "hello");

        Assert.Equal(says, hello.QuerySelector("button[data-go=next]")!.GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(1, null, false, "By the time you showed up, one of the world's boards already had it.", null)]
    [InlineData(126, 7, true, "By the time you showed up, 126 of the world's boards already had it.", "Best since: 7th in the world, Log In S20.")]
    [InlineData(4, 48, false, "By the time you showed up, 4 of the world's boards already had it.", "Best since: 48th in the world.")]
    [Trait("Verifies", "Y26OTHER-004")]
    public void YourNameGotHereFirstSaysOnHowManyBoardsAndTheirBestPlace(int boards, int? best, bool withItsChart, string had, string? since)
    {
        var known = SlideOf(DeckOf() with
        {
            Hello = AtTheDoor, NameGotHereFirst = OnBoards(200, boards) with { BestPlace = best, ChartOfTheBestPlace = withItsChart ? LogIn.Id : null }
        }, "known");

        Assert.Equal("Your name got here first.", Words(known.QuerySelector("h2")!));
        Assert.Equal(had.Replace('\'', '’'), Words(known.QuerySelector(".had")!));
        Assert.Equal(since, known.QuerySelector(".low p") is { } line ? Words(line) : null);
        Assert.Equal(["Sep 6", "Sep 13"], known.QuerySelectorAll(".wk small").Select(Words));
        Assert.Equal(["200", $"{boards}"], known.QuerySelectorAll(".wk .up b").Select(Words));
        Assert.Equal(withItsChart ? 1 : 0, known.QuerySelectorAll(".pic").Length);
    }

    public static TheoryData<BroughtSlide, string, string[]> WhatTheyBrought => new()
    {
        {
            new BroughtSlide(MixEnum.Phoenix2, 2) { Plays = 2, Since = new DateOnly(2026, 9, 21), IsUndefeated = true, ChartsByName = [Of(Slam, 931_000), Of(Repentance, 940_000)] },
            "Undefeated.", ["Two plays, back to September 21.", "Two charts passed: Slam S5 and Repentance S6."]
        },
        {
            new BroughtSlide(MixEnum.Phoenix2, 1) { Plays = 1, ChartsByName = [Of(Slam, 931_000)] },
            "What you walked in with", ["One play.", "One chart passed: Slam S5."]
        },
        {
            new BroughtSlide(MixEnum.Phoenix2, 235) { Plays = 285, Since = new DateOnly(2026, 8, 3), Titles = 45 },
            "What you walked in with", ["285 plays, back to August 3.", "235 charts passed.", "45 titles."]
        },
        {
            new BroughtSlide(MixEnum.Phoenix2, 0) { Plays = 12, ChartsOnRise = 1 },
            "What you walked in with", ["12 plays.", "And 1 chart on Rise."]
        },
        {
            new BroughtSlide(MixEnum.Phoenix, 260) { ChartsOnRise = 17 },
            "What you walked in with", ["260 charts passed on Phoenix.", "And 17 charts on Rise."]
        },
        {
            new BroughtSlide(MixEnum.Phoenix, 1), "What you walked in with", ["1 chart passed on Phoenix."]
        },
        {
            new BroughtSlide(MixEnum.Rise, 1) { ChartsByName = [new ScoreOnAMix(MixEnum.Rise, OnRise.Id, 984_849)], PerfectGames = 1 },
            "What you walked in with", ["One chart passed on Rise: 1948 HD28.", "One Perfect Game."]
        },
        {
            new BroughtSlide(MixEnum.Rise, 528) { PerfectGames = 445 }, "What you walked in with", ["528 charts passed on Rise.", "445 Perfect Games."]
        }
    };

    private static ScoreOnAMix Of(Chart chart, int score)
    {
        return new ScoreOnAMix(MixEnum.Phoenix2, chart.Id, score);
    }

    [Theory]
    [MemberData(nameof(WhatTheyBrought))]
    [Trait("Verifies", "Y26OTHER-005")]
    public void WhatTheyWalkedInWithIsSaidInItsOwnWords(BroughtSlide slide, string title, string[] lines)
    {
        var brought = SlideOf(DeckOf() with { Hello = AtTheDoor, Brought = slide }, "brought");

        var said = brought.QuerySelectorAll(".said p, .n li").Select(line => line.QuerySelector("svg.num") == null
            ? Words(line)
            : string.Join(' ', line.Children.Select(part => part.GetAttribute("aria-label") ?? Words(part))));
        Assert.Equal(title, brought.QuerySelector("h2 [role=img]")?.GetAttribute("aria-label") ?? Words(brought.QuerySelector("h2")!));
        Assert.Equal(lines, said);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(150, 150)]
    [InlineData(1_643, 150)]
    [Trait("Verifies", "Y26OTHER-005")]
    public void EveryPlayIsACoinOnTheHeapUntilThereIsNoRoom(int plays, int coins)
    {
        var brought = SlideOf(DeckOf() with { Hello = AtTheDoor, Brought = new BroughtSlide(MixEnum.Phoenix2, 9) { Plays = plays } }, "brought");

        Assert.Equal(coins, brought.QuerySelectorAll(".heap i").Length);
    }

    [Theory]
    [InlineData(true, "Already ahead of 278 people.")]
    [InlineData(false, "Ahead of 278 people.")]
    [Trait("Verifies", "Y26OTHER-006")]
    public void AheadOfThisManyNamesTheChartAndTheScore(bool isAlready, string title)
    {
        var ahead = SlideOf(DeckOf(new CoverSlide([MixEnum.Phoenix2], false)) with { Ahead = new AheadSlide(278, Of(LogIn, 999_557), isAlready) }, "ahead");

        Assert.Equal(title, $"{Words(ahead.QuerySelector(".be")!)} {ahead.QuerySelector("h2 svg")!.GetAttribute("aria-label")} {Words(ahead.QuerySelector(".af")!)}");
        Assert.Equal("Log In S20: 999,557.", Words(ahead.QuerySelector(".on .tx")!));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(278)]
    [InlineData(5_000)]
    [Trait("Verifies", "Y26OTHER-006")]
    public void EveryOneOfThemStandsBehindThem(int people)
    {
        var ahead = SlideOf(DeckOf(new CoverSlide([MixEnum.Phoenix2], false)) with { Ahead = new AheadSlide(people, Of(LogIn, 999_557), false) }, "ahead");

        Assert.All(ahead.QuerySelectorAll(".crowd"), crowd => Assert.Equal(people, crowd.QuerySelectorAll(".row")
            .Sum(row => int.Parse(row.GetAttribute("style")!.Split("--k:")[1].Split(';')[0]))));
        Assert.Equal(5, ahead.QuerySelectorAll(".crowd").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-010")]
    public void TheHardestPassIsDrawnAsAResult()
    {
        var best = SlideOf(DeckOf(new CoverSlide([MixEnum.Rise], true)) with { HardestPass = new ScoreOnAMix(MixEnum.Rise, OnRise.Id, 984_849) }, "best");

        Assert.Equal(("Your hardest pass", "1948 HD28", "984,849"),
            (Words(best.QuerySelector("h2")!), Words(best.QuerySelector(".what")!), best.QuerySelector(".one > svg.num")!.GetAttribute("aria-label")));
        Assert.Contains("half", best.QuerySelector(".orb")!.ClassList);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-010")]
    [Trait("Verifies", "DECK-008")]
    public void AChartThatHasLeftItsGameSinceTakesItsSlideAlongAndTheDeckStillOpens()
    {
        var gone = new ScoreOnAMix(MixEnum.Phoenix, Guid.NewGuid(), 984_849);
        var deck = DeckOf(new CoverSlide([MixEnum.Phoenix], false)) with { HardestPass = gone, Ahead = new AheadSlide(40, gone, false) };

        Assert.Equal(["cover", "ahead"], SlidesOf(deck, true));
        Assert.Empty(SlideOf(deck, "ahead").QuerySelectorAll(".on"));
    }

    [Theory]
    [InlineData(WhatComesNext.ImportAfterEverySession, "From here on, every play counts.", "Import after every session and you keep them all.", "Import my scores", "/UploadPhoenixScores")]
    [InlineData(WhatComesNext.KeepTheWatcherOpen, "From here on, every play counts.", "With the PIU Scores Watcher open, each one comes in by itself.", "See my scores", "/Player/11111111-1111-1111-1111-111111111111")]
    [InlineData(WhatComesNext.Phoenix2, "Phoenix 2 is waiting.", null, "Import my scores", ToImport)]
    [Trait("Verifies", "Y26OTHER-012")]
    public void WhatComesNextLeadsWhereItSays(WhatComesNext next, string title, string? how, string press, string to)
    {
        var slide = SlideOf(DeckOf(new CoverSlide([MixEnum.Phoenix], false)) with { Next = next }, "next");

        Assert.Equal((title, how), (Words(slide.QuerySelector("h2")!), slide.QuerySelector(".tx") is { } said ? Words(said) : null));
        Assert.Equal((press, to), (slide.QuerySelector("a.lane")!.GetAttribute("aria-label"), slide.QuerySelector("a.lane")!.GetAttribute("href")));
        Assert.Equal(8, slide.QuerySelectorAll("a.lane .p:not(.me)").Length);
        Assert.Empty(slide.QuerySelectorAll("a.lane .fig"));
    }

    [Theory]
    [InlineData(false, "Sign in and import once. It takes about a minute.", "Sign in", "/Login?returnUrl=%2FRecap%2F2026")]
    [InlineData(true, "Your own 2026 is one step away.", "Open mine", "/Recap/2026")]
    [Trait("Verifies", "Y26OTHER-017")]
    [Trait("Verifies", "SIGNIN-008")]
    public void YourTurnIsTheLastSlideOfAnybodyElsesRecap(bool isSignedIn, string how, string press, string to)
    {
        var deck = Draw(Seen(SeenBy(DeckOf(new CoverSlide([MixEnum.Phoenix2], false)), false) with { IsSeenBySomebodySignedIn = isSignedIn }, LogIn));

        var yours = deck.FindAll("main > .s")[^1];

        Assert.Equal(("yours", "Your turn."), (yours.GetAttribute("data-s"), Words(yours.QuerySelector("h2")!)));
        Assert.Equal($"What kind of player are you? {how}", Words(yours.QuerySelector(".tx")!));
        Assert.Equal((press, to), (yours.QuerySelector("a.lamps")!.GetAttribute("aria-label"), yours.QuerySelector("a.lamps")!.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-013")]
    public void AnAccountWithNothingOnRecordIsShownTheWayIn()
    {
        var page = Draw(Without(new InPlaceOfARecap.NothingOnRecord(new UsualImport(89, 72, 15))));
        var empty = page.Find(".s.empty");

        Assert.Equal("The pad’s all yours.", Words(empty.QuerySelector("h2")!));
        Assert.Equal(["One import fills this in. It takes about a minute.", "It usually brings 89 plays, 72 passed charts and 15 titles."],
            empty.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal([("Import my scores", ToImport), ("I play RISE", "/Mix/Set?mix=Rise&redirectUrl=/UploadPhoenixScores")],
            empty.QuerySelectorAll("a:not(.np)").Select(way => (way.GetAttribute("aria-label") ?? Words(way), way.GetAttribute("href")!)));
        Assert.Single(page.FindAll(".s"));
        Assert.Single(Draw(Without(new InPlaceOfARecap.NothingOnRecord(null))).FindAll(".tx p"));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-016")]
    public void WhoeverWaitsForTheirFirstRecapReadsThatItShowsUpByItself()
    {
        var waiting = Draw(Without(new InPlaceOfARecap.OnItsWay())).Find(".s.empty");

        Assert.Equal("Your scores are in. Your recap shows up here by itself, usually within a minute.", Words(waiting.QuerySelector(".tx")!));
        Assert.Equal([("See my scores", TheirPage)], waiting.QuerySelectorAll("a:not(.np)").Select(way => (way.GetAttribute("aria-label")!, way.GetAttribute("href")!)));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    [InlineData("ja-JP")]
    [InlineData("ko-KR")]
    [Trait("Verifies", "Y26OTHER-016")]
    public void WhatIsWrittenOnThePanelOfThePadStaysOnItsFaceOnEveryScreen(string language)
    {
        const double capitalsPerEm = .7;
        In(language);

        var panels = Draw(Without(new InPlaceOfARecap.OnItsWay())).FindAll(".lamps .c");

        Assert.Equal(3, panels.Count);
        Assert.All(panels, panel =>
        {
            var face = panel.QuerySelector("polygon[fill='var(--gold)']")!.GetAttribute("points")!.Split(' ')
                .Select(corner => double.Parse(corner.Split(',')[1], CultureInfo.InvariantCulture)).ToArray();
            var lines = panel.QuerySelectorAll("text").Select(line =>
            {
                var placed = line.GetAttribute("transform")!.Split([' ', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
                var size = double.Parse(line.GetAttribute("style")!.Split(':', 'p')[1], CultureInfo.InvariantCulture);
                var foot = double.Parse(placed[2], CultureInfo.InvariantCulture);
                return (Top: foot - capitalsPerEm * size * double.Parse(placed[5], CultureInfo.InvariantCulture), Foot: foot);
            }).ToArray();
            Assert.InRange(lines.Min(line => line.Top), face.Min() - .5, face.Max());
            Assert.InRange(lines.Max(line => line.Foot), face.Min(), face.Max() + .5);
        });
    }

    [Theory]
    [InlineData(239, 6, "239 Phoenix passes, six Perfect Games among them.")]
    [InlineData(1_239, 1, "1,239 Phoenix passes, one Perfect Game among them.")]
    [InlineData(60, 0, "60 Phoenix passes.")]
    [InlineData(1, 0, "1 Phoenix pass.")]
    [InlineData(1, 1, "1 Phoenix pass.")]
    [Trait("Verifies", "Y26OTHER-014")]
    public void RightWhereYouLeftThemCountsWhatIsOnPhoenix(int passes, int perfectGames, string line)
    {
        var kept = Draw(Without(new InPlaceOfARecap.NothingThisYear(passes, perfectGames, new ScoreOnAMix(MixEnum.Phoenix, LogIn.Id, 960_200)))).Find(".s.kept");

        Assert.Equal("Right where you left them.", Words(kept.QuerySelector("h2")!));
        Assert.Equal([line, "The hardest: iRELLiA S22, 960,200."], kept.QuerySelectorAll(".cap").Select(Words));
        Assert.Equal(Math.Min(perfectGames, 15), kept.QuerySelectorAll(".plates g").Length);
        Assert.Equal([ToImport], kept.QuerySelectorAll("a:not(.np)").Select(way => way.GetAttribute("href")));
        Assert.Equal("Import my scores Import once, and your 2026 fills in.", Words(kept.QuerySelector(".press")!));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-014")]
    public void WithNothingOnPhoenixItSaysNoNumbers()
    {
        var kept = Draw(Without(new InPlaceOfARecap.NothingThisYear(0, 0, null))).Find(".s.kept");

        Assert.Equal("Right where you left them.", Words(kept.QuerySelector("h2")!));
        Assert.Empty(kept.QuerySelectorAll(".cap, svg.num, .plates, .pic"));
        Assert.DoesNotContain("0", Words(kept).Replace("2026", string.Empty));
    }

    [Theory]
    [InlineData(120, "Your 120 plays are here to stay, and everything from now on counts for the next one.", "See my scores")]
    [InlineData(1, "Your first play is here to stay, and everything from now on counts for the next one.", "See my scores")]
    [InlineData(0, "Everything from now on counts for the next one.", "Import my scores")]
    [Trait("Verifies", "Y26OTHER-015")]
    public void OnceTheYearIsClosedTheyAreEarlyForTheNext(int plays, string line, string press)
    {
        var page = Draw(Without(new InPlaceOfARecap.TooLate(plays), true));
        var late = page.Find(".s.late");

        Assert.Equal("You’re early for 2027.", Words(late.QuerySelector("h2")!));
        Assert.Equal(["The 2026 recap closed on January 31.", line], late.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal((press, plays > 0 ? TheirPage : ToImport), (late.QuerySelector("a.lane")!.GetAttribute("aria-label"), late.QuerySelector("a.lane")!.GetAttribute("href")));
        Assert.Single(page.FindAll(".s"));
    }

    [Theory]
    [InlineData(false, "No 2026 recap here yet.", "One import would change that.")]
    [InlineData(true, "No 2026 recap here.", null)]
    [Trait("Verifies", "Y26OTHER-018")]
    public void SomebodyWithoutARecapSatThisOneOutAndYourTurnComesAfterIt(bool isFinal, string line, string? andThen)
    {
        var page = Draw(Without(new InPlaceOfARecap.SatThisOneOut(), isFinal, false));
        var none = page.Find(".s.none");

        Assert.Equal("PLAYERONE sat this one out.", Words(none.QuerySelector("h2")!));
        Assert.Equal(new[] { line, andThen }.OfType<string>(), none.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal(("See PLAYERONE’s page", TheirPage), (Words(none.QuerySelector(".press")!), none.QuerySelector(".press")!.GetAttribute("href")));
        Assert.Equal(["none", "yours"], page.FindAll("main > .s").Select(slide => slide.GetAttribute("data-s")));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-016")]
    [Trait("Verifies", "DECK-020")]
    public void OnlyThePagesThatCanStillTurnIntoARecapAskAgainAndNoneSaysHowFreshItIs()
    {
        InPlaceOfARecap[] pages = [new InPlaceOfARecap.NothingOnRecord(null), new InPlaceOfARecap.OnItsWay(), new InPlaceOfARecap.NothingThisYear(0, 0, null),
            new InPlaceOfARecap.TooLate(3), new InPlaceOfARecap.SatThisOneOut()];

        var asking = pages.Select(page => Draw(Without(page)).Find("main")).ToArray();

        Assert.Equal(["NothingOnRecord", "OnItsWay", "NothingThisYear", null, null], asking.Select(page => page.GetAttribute("data-asks-again")));
        Assert.All(asking, page => Assert.Empty(page.QuerySelectorAll(".stamp")));
        Assert.False(Draw(Opened(DeckOf(new CoverSlide([MixEnum.Phoenix2], false)))).Find("main").HasAttribute("data-asks-again"));
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-007")]
    public void OnPhoenixAloneTheThirdCabinetIsTheirSecond()
    {
        var charm = new MoreDoor.ThirdCabinetsTheCharm(7) { Newest = MixEnum.Phoenix, Best = [new ThenAndNow(OnPhoenix.Id, null, 939_007)] };
        var deck = Draw(Seen(SeenBy(DeckOf(new CoverSlide([MixEnum.Phoenix], false)) with { More = new MoreSlide([new MoreDoor.WhosGotPlayer2(6), charm]) }, true),
            OnPhoenix));

        Assert.Contains("Third Cabinet’s the Charm Seven charts passed on XX and again on Phoenix.", Words(deck.Find(".s.more")));
        var page = Behind(deck, "sh-third");
        Assert.Equal("Seven charts passed on XX and again on Phoenix.", Words(page.QuerySelector(".why")!));
        Assert.Equal(["XX", "Phoenix"], page.QuerySelectorAll(".cb .mq").Select(Words));
        Assert.Equal(["The best of them", "Phoenix"], page.QuerySelectorAll("th").Select(Words));
        Assert.Equal(["Vector D24", "939,007"], page.QuerySelectorAll("td").Select(Words));
    }
}
