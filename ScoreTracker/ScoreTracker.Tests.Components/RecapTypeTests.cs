using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapTypeTests : RecapTestBase
{
    private static readonly TypeSlide Masher = AType(PlayerType2026.PumpMashter, new BadgeProof.PumpMashter(1.6, .7));
    private static readonly TypeSlide WildCard = AType(PlayerType2026.WildCard) with
        { WithoutAHabit = new WhatTheyPlayed(196, 140, 7, 26) };
    private static readonly TypeSlide ByTheClock = AType(PlayerType2026.Regular,
        new BadgeProof.CantItsThursday([new SetDay(8, 11, DayOfWeek.Saturday), new SetDay(5, 11, DayOfWeek.Tuesday)]));

    public static TheoryData<BadgeProof, string> WhatEachHabitSays => new()
    {
        { new BadgeProof.PumpMashter(1.6, .7), "On hard first passes: 1.6 times the usual Bads, 0.7 times the usual Misses." },
        { new BadgeProof.LeftItOnRead(.67, .55), "When an arrow goes wrong, it’s a Miss 67% of the time. Everybody else: 55%." },
        { new BadgeProof.RoughGameGoodTime(PhoenixLetterGrade.AAPlus), "The usual first pass on a hard chart: AA+." },
        { new BadgeProof.GoesDownSwinging(33, 5.2), "On 33 lost runs: 5.2 times the usual Goods and Bads for every Miss." },
        { new BadgeProof.IfAtFirstYouDontSss(6, PhoenixLetterGrade.SSSPlus), "Stopped six runs once the SSS+ was gone." },
        { new BadgeProof.IfAtFirstYouDontSss(12, null), "Stopped 12 runs once the goal was gone." },
        { new BadgeProof.JustOneCredit(55, 15), "The usual session: 55 min, 15 songs." },
        { new BadgeProof.SirWereClosing(180, 451), "The usual session: 3 h. The longest: 7 h 31 min." },
        { new BadgeProof.TheNationalAnthem(LogIn.Id, 9, 21), "Log In opened 9 of 21 sessions." },
        { new BadgeProof.BestTwoOutOfThree(165, 269, .078), "After 165 of 269 fails, the same chart again. Most people: 8%." },
        { new BadgeProof.ThatOneDidntCount(28, 224, .004), "After 28 of 224 passes, the same chart again. Most people: hardly any." },
        { new BadgeProof.NewSongSmell(56, 85, .297, false), "56 of 85 plays were songs new in Phoenix 2, 66%. Most people: 30%." },
        { new BadgeProof.MainDancer(1_056, 3_085, .11, true), "1,056 of 3,085 dated plays were K-Pop, 34%. Most people: 11%." },
        { new BadgeProof.WhatsTheOtherPadFor(0, 500), "Not one doubles play on Phoenix 2." },
        { new BadgeProof.WhatsTheOtherPadFor(1, 500), "One of 500 plays was doubles." },
        { new BadgeProof.IPaidForTheWholeStage(30, 383), "30 of 383 plays were singles." },
        { new BadgeProof.OneFolderAtATime(ChartType.Double, 17, 41, 52), "D17: 41 of its 52 charts." },
        { new BadgeProof.TheWholeBuffet(ChartType.Single, 4, 22), "S4 to S22 in one session." },
        { new BadgeProof.FanClubPresident("BanYa", 4.6), "Plays BanYa 4.6 times as often as everybody else." }
    };

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawType(TypeSlide type, bool isYours = true,
        params RecapPerson[] others)
    {
        return Draw(Seen(DeckOf() with { Type = type }, isYours, others));
    }

    [Fact]
    [Trait("Verifies", "Y26-005")]
    public void TheTypeStandsWithItsHabitThePlayersNumbersAndHowManyAreOne()
    {
        var type = DrawType(Masher with { Players = new Dictionary<PlayerType2026, int> { [PlayerType2026.PumpMashter] = 12, [PlayerType2026.Regular] = 218 } }).Find(".type");

        Assert.Equal("Pump Mashter", string.Join(' ', type.QuerySelectorAll("h2 .label").Select(label => label.GetAttribute("aria-label"))));
        Assert.Equal("When a chart gets too fast, you stomp through it.", Words(type.QuerySelector(".how")!));
        Assert.Equal("On hard first passes: 1.6 times the usual Bads, 0.7 times the usual Misses.", Words(type.QuerySelector(".proof")!));
        Assert.Equal("12 of 230 players are one.", Words(type.QuerySelector(".cap")!));
        Assert.Equal(16, type.QuerySelectorAll(".map li").Length);
        Assert.Equal("Pump Mashter", Words(type.QuerySelector(".map .me")!));
    }

    [Theory]
    [MemberData(nameof(WhatEachHabitSays))]
    [Trait("Verifies", "Y26-005")]
    public void TheHabitIsToldInThePlayersOwnNumbers(BadgeProof proof, string says)
    {
        Assert.Equal(says, Words(DrawType(AType(PlayerType2026.Grinder, proof)).Find(".type .proof")));
    }

    [Fact]
    [Trait("Verifies", "Y26-005")]
    public void AWildCardWithoutAHabitReadsWhatTheyPlayed()
    {
        var deck = DrawType(WildCard);

        Assert.Equal("No pattern anyone could name.", Words(deck.Find(".type .how")));
        Assert.Equal("196 songs by 140 artists, from level 7 to 26.", Words(deck.Find(".type .proof")));
        var page = Behind(deck, "sh-type");
        Assert.Equal("There are 43 badges for habits. No single one explains you.", Words(page.QuerySelector(".no")!));
        Assert.Equal(20, page.QuerySelectorAll(".lv .on").Length);
        Assert.Equal(16, page.QuerySelectorAll(".hand li").Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DECK-015")]
    public void ASetOfWeekdaysIsForThePlayerAlone(bool isYours)
    {
        var deck = DrawType(ByTheClock, isYours);

        Assert.Equal("Anyone could set a clock by you.", Words(deck.Find(".type .how")));
        Assert.Equal(isYours, deck.FindAll(".type .proof").Count == 1);
        Assert.Equal(isYours, Behind(deck, "sh-type").QuerySelectorAll(".pr, .br").Length == 2);
        Assert.Equal(isYours, deck.Markup.Contains("Saturday"));
        if (isYours) Assert.Equal("On a pad 8 of 11 Saturdays and 5 of 11 Tuesdays.", Words(deck.Find(".type .proof")));
    }

    [Theory]
    [InlineData(6, 12, true)]
    [InlineData(5, 12, false)]
    [InlineData(0, 0, false)]
    [Trait("Verifies", "Y26BADGE-025")]
    public void TheWeeklyChartsHaveNoNumberUnderHalfTheWeeks(int weeks, int ofWeeks, bool hasANumber)
    {
        var deck = DrawType(AType(PlayerType2026.Regular, new BadgeProof.IsItMondayYet(weeks, ofWeeks)));

        Assert.Equal("You never let a Weekly Chart go by.", Words(deck.Find(".type .how")));
        Assert.Equal(hasANumber ? 1 : 0, deck.FindAll(".type .proof").Count);
        Assert.Equal(hasANumber ? 2 : 0, Behind(deck, "sh-type").QuerySelectorAll(".pr, .br").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-005")]
    public void ThePageBehindItSaysWhyHabitByHabit()
    {
        var page = Behind(DrawType(Masher with
        {
            Habits =
            [
                new Habit(new BadgeProof.PumpMashter(1.6, .8), .957), new Habit(new BadgeProof.GoesDownSwinging(33, 5.2), .996)
            ]
        }), "sh-type");

        Assert.Equal(new[] { "Pump Mashter", "Goes Down Swinging" }, page.QuerySelectorAll("h4").Select(Words));
        Assert.Equal("Far more Bads than other people for every Miss, on hard first passes.", Words(page.QuerySelector(".mn")!));
        Assert.Equal(new[] { "You do this more than 96% of players.", "Hardly anybody does this more than you." },
            page.QuerySelectorAll(".st").Select(Words));
        Assert.Equal(new[] { "--v:100.0%", "--v:62.5%", "--v:50.0%", "--v:62.5%", "--v:100.0%", "--v:19.2%" },
            page.QuerySelectorAll(".br i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal(16, page.QuerySelectorAll(".all li").Length);
        Assert.Equal("Pump Mashter12Stomps through what’s too fast.", Words(page.QuerySelector(".all .me")!));
    }

    [Theory]
    [InlineData(true, 1, "You know one of them.", null)]
    [InlineData(true, 4, "You know 4 of them.", "and 3 more")]
    [InlineData(false, 4, "You’re not the only one.", "and 10 more")]
    [Trait("Verifies", "Y26-005")]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-015")]
    public void WhoIsOneTooIsNamedToThoseWhoMaySeeThemAndCountedOtherwise(bool isYours, int known, string heading,
        string? more)
    {
        var hidden = Enumerable.Range(1, known - 1).Select(_ => Guid.NewGuid()).ToArray();
        var deck = DrawType(Masher with { Known = hidden.Append(PlayerTwo.Id).ToArray() }, isYours, PlayerTwo);
        var too = Behind(deck, "sh-type").QuerySelector(".too")!;

        Assert.Equal(heading, Words(too.QuerySelector("h3")!));
        Assert.Equal("PLAYERTWO", Assert.Single(NamesIn(too)));
        Assert.Equal(more, too.QuerySelector(".and") is { } and ? Words(and) : null);
        Assert.All(hidden, id => Assert.DoesNotContain(id.ToString(), deck.Markup, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    public void NobodyTheViewerMaySeeLeavesTheWholePartOutAndSaysNothing()
    {
        var hidden = Guid.NewGuid();
        var deck = DrawType(Masher with { Known = [hidden] }, false);

        Assert.Null(Behind(deck, "sh-type").QuerySelector(".too"));
        Assert.DoesNotContain(hidden.ToString(), deck.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private", deck.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    public void TwelveAreNamedAtMostAndTheRestCounted()
    {
        var community = Enumerable.Range(1, 96).Select(i => new RecapPerson(Guid.NewGuid(), $"MATE{i}", null)).ToArray();
        var too = Behind(DrawType(Masher with { Known = community.Select(p => p.Id).ToArray() }, true, community), "sh-type")
            .QuerySelector(".too")!;

        Assert.Equal(community.Take(12).Select(p => p.Name), NamesIn(too));
        Assert.Equal("and 84 more", Words(too.QuerySelector(".and")!));
    }

    [Theory]
    [InlineData(6, "Six more plays and you’ll have one.")]
    [InlineData(1, "One more play and you’ll have one.")]
    [InlineData(29, "29 more plays and you’ll have one.")]
    [Trait("Verifies", "Y26-006")]
    public void WhoHasTooFewPlaysReadsHowManyAreMissing(int playsToGo, string says)
    {
        var early = Draw(Seen(DeckOf() with { Early = new EarlySlide(playsToGo) }, true)).Find(".early");
        var said = early.QuerySelector(".go")!;

        Assert.Equal("Too early to call.", early.QuerySelector("h2 .label")!.GetAttribute("aria-label"));
        Assert.Equal(says, $"{said.QuerySelector(".num")?.GetAttribute("aria-label")} {Words(said)}".Trim());
        Assert.Equal(16, early.QuerySelectorAll(".ring .fig.me").Length);
    }

    [Theory]
    [InlineData("ko-KR", "44판", " 더 하면 결과가 나옵니다.")]
    [InlineData("ja-JP", "44回", "あとプレイすると、当確が出ます。")]
    [InlineData("fr-FR", "44", "Encore parties et on vous le dira.")]
    [Trait("Verifies", "Y26-006")]
    public void ANumberDrawnBigTakesItsCounterAlong(string language, string number, string rest)
    {
        In(language);
        var said = Draw(Seen(DeckOf() with { Early = new EarlySlide(44) }, true)).Find(".early .go");

        Assert.Equal(number, said.QuerySelector(".num")!.GetAttribute("aria-label"));
        said.QuerySelector(".num")!.Remove();
        Assert.Equal(rest.Trim(), Words(said));
    }
}
