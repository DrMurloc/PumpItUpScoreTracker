using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapCardTests : RecapTestBase
{
    private static readonly TypeSlide Masher = AType(PlayerType2026.PumpMashter, new BadgeProof.PumpMashter(1.6, .7));
    private static readonly WhatHappened GrudgeMatch = new WhatHappened.TheGrudgeMatch(LogIn.Id, [false, true]);
    private static readonly WhatHappened Comeback = new WhatHappened.TheComeback(55, new DateOnly(2026, 10, 2), 391,
        new DateOnly(2026, 7, 9), new DateOnly(2026, 11, 28));

    public static TheoryData<Proof, string, string> WhatEachProofSays => new()
    {
        { new PlainProof.PlaceInTheWorld(1, LogIn.Id), "1st in the world", "Log In S20." },
        { new PlainProof.HardestPass(LogIn.Id, 971_204), "Hardest pass", "Log In S20, 971,204." },
        { new PlainProof.BestScore(999_845, LogIn.Id), "Best Score", "999,845 on Log In S20." },
        { new PlainProof.AheadOf(297, LogIn.Id), "Ahead of 297 people", "Log In S20." },
        { new PlainProof.PerfectGame(LogIn.Id), "A Perfect Game", "Log In S20." },
        { new PlainProof.PerfectGames(3), "Perfect Games", "Three of them." },
        { new PlainProof.TopScoresOnRise(40), "Top score here", "40 Rise charts." },
        { new PlainProof.ChartsPassed(12), "On the board", "12 charts passed." },
        { new PlainProof.ChartsPassedOnPhoenix(1), "On record", "One chart passed on Phoenix." },
        { new PlainProof.TopScoreOnRise(LogIn.Id, 984_849), "Top score here", "Log In S20, 984,849." },
        { new PlainProof.OwesYouOne(LogIn.Id, 848), "Owes You One", "Log In S20. 848 notes, one Miss." },
        { new PlainProof.ChartsPassedOnRise(40), "On record", "40 charts passed on Rise." },
        { new PlainProof.ChartsPassedOnRise(1), "On record", "One chart passed on Rise." },
        { new BadgeProof.AWildNameAppeared(28), "A Wild PLAYERONE Appeared", "The longest wait between two sessions: 28 days." },
        { new BadgeProof.FeetFirst(24, 21), "Feet First", "24 charts with feet and with hands. The feet won 21." },
        { new AchievementProof.TacoCat(969_969, LogIn.Id), "Taco Cat", "969,969 on Log In S20. Read it backward." },
        { new AchievementProof.OkayNowICanGoHome(LogIn.Id, 1), "Okay, Now I Can Go Home", "Log In S20, after one fail, as the last song of the night." },
        { new AchievementProof.WhatsEveryoneComplainingAbout(LogIn.Id, 3, 14), "What’s Everyone Complaining About?", "Log In S20, first try. Three of 14 others did that." },
        { new AchievementProof.Completionist(ChartType.Single, 21, 60, 64), "Completionist", "S21: 60 of 64 charts passed." },
        { new AchievementProof.SpecialSnowflake("[CO-OP] MASTER", .004), "Special Snowflake", "Holds [CO-OP] MASTER. 0.4% of players do." },
        { new AchievementProof.TheWholeSongAndDance(7, LogIn.Id), "The Whole Song and Dance", "All seven charts of Log In." },
        { new AchievementProof.HandHolders(LogIn.Id), "Hand Holders", "Passed the Canon D co-op." }
    };

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawCard(WhatHappened year, TypeSlide? type = null,
        bool isYours = true, params Proof[] proofs)
    {
        return Draw(Seen(DeckOf() with { Year = AYear(year), Type = type, Card = new CardSlide(proofs) }, isYours));
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    public void TheCardLeadsWithTheTypeAndHasTheKindOfYearUnderIt()
    {
        var card = DrawCard(Comeback, Masher).Find(".card");

        Assert.Equal("Pump Mashter", Words(card.QuerySelector("h2")!));
        Assert.Equal("sh-type", card.QuerySelector("h2")!.GetAttribute("data-sheet"));
        Assert.Equal("Stomps through what’s too fast.", Words(card.QuerySelector(".say")!));
        Assert.Equal(("sh-year", "The Comeback 55 days away, then back."),
            (card.QuerySelector(".yr")!.GetAttribute("data-sheet"), string.Join(' ', card.QuerySelectorAll(".yr > span").Select(Words))));
        Assert.Equal("PLAYERONE", Words(card.QuerySelector(".who b")!));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Log In S20, 971,204.")]
    [InlineData(MixEnum.Phoenix, "Log In S21, 971,204.")]
    [InlineData(MixEnum.Rise, null)]
    [Trait("Verifies", "Y26-007")]
    public void AChartHasTheLevelOfTheMixItWasPassedOnAndIsNeverReadFromAnother(MixEnum mix, string? says)
    {
        var card = Draw(Seen(SeenBy(DeckOf() with
        {
            Year = AYear(Comeback), Card = new CardSlide([new PlainProof.HardestPass(LogIn.Id, 971_204) { Mix = mix }])
        }, true), LogIn, LogIn with { Mix = MixEnum.Phoenix, Level = 21 })).Find(".card");

        Assert.Equal(says, card.QuerySelector(".pf li .p") is { } line ? Words(line) : null);
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    public void AWildCardsCardLeadsWithTheKindOfYearAndDoesNotSayWildCard()
    {
        var card = DrawCard(GrudgeMatch, AType(PlayerType2026.WildCard, new BadgeProof.AWildNameAppeared(28))).Find(".card");

        Assert.Equal("The Grudge Match", Words(card.QuerySelector("h2")!));
        Assert.Equal("One chart took over.", Words(card.QuerySelector(".say")!));
        Assert.Equal("sh-year", card.QuerySelector("h2")!.GetAttribute("data-sheet"));
        Assert.DoesNotContain("Wild Card", card.InnerHtml);
    }

    [Theory]
    [InlineData(false, "First year on PIU Scores.")]
    [InlineData(true, "The year it really got going.")]
    [Trait("Verifies", "Y26-007")]
    public void WithoutATypeItLeadsWithTheKindOfYearAndSaysNothingTheYearSlideDenies(bool wasHereBefore, string says)
    {
        var card = DrawCard(new WhatHappened.TheDebut(Array.Empty<SoFar>()) { WasHereBefore = wasHereBefore }).Find(".card");

        Assert.Equal(says, Words(card.QuerySelector(".say")!));
        Assert.Equal(new[] { "The Debut", "The", "Debut" },
            card.QuerySelectorAll("h2.deb .label").Select(label => label.GetAttribute("aria-label")));
        Assert.Null(card.QuerySelector(".yr"));
    }

    [Theory]
    [MemberData(nameof(WhatEachProofSays))]
    [Trait("Verifies", "Y26-007")]
    [Trait("Verifies", "Y26OTHER-011")]
    public void EachLineBelowHasANameAndWhatThePlayerDid(Proof proof, string name, string line)
    {
        var row = Assert.Single(DrawCard(Comeback, Masher, proofs: proof).FindAll(".card .pf li"));

        Assert.Equal((name, line), (Words(row.QuerySelector(".tt")!), Words(row.QuerySelector(".p")!)));
        Assert.Single(row.QuerySelectorAll(proof switch
        {
            BadgeProof => ".bdg img",
            AchievementProof => ".em",
            PlainProof.PerfectGames or PlainProof.TopScoresOnRise or PlainProof.ChartsPassed or PlainProof.ChartsPassedOnPhoenix
                or PlainProof.ChartsPassedOnRise => ".num",
            _ => ".pic .ball"
        }));
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    [Trait("Verifies", "DECK-008")]
    public void ALineOnAChartThatHasLeftPhoenix2SinceIsLeftOut()
    {
        var card = DrawCard(Comeback, Masher, proofs:
            [new PlainProof.HardestPass(Guid.NewGuid(), 971_204), new AchievementProof.TacoCat(969_969, Guid.NewGuid()), new PlainProof.PerfectGames(3)]);

        Assert.Equal("Perfect Games", Words(Assert.Single(card.FindAll(".card .pf .tt"))));
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    [Trait("Verifies", "DECK-015")]
    public void ALineOfWeekdaysIsOnTheCardForThePlayerAlone(bool isYours, int lines)
    {
        var card = DrawCard(Comeback, Masher, isYours, new BadgeProof.CantItsThursday([new SetDay(9, 13, DayOfWeek.Friday)]),
            new PlainProof.PerfectGames(3));

        Assert.Equal(lines, card.FindAll(".card .pf li").Count);
        Assert.Equal(isYours, card.Markup.Contains("Fridays"));
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    public void ItsButtonSharesTheAddressOfThisRecap()
    {
        var button = DrawCard(Comeback, Masher).Find(".card button.share");

        Assert.Equal($"/Player/{PlayerOne}/Recap/2026", button.GetAttribute("data-url"));
        Assert.Equal("PLAYERONE’s 2026", button.GetAttribute("data-share"));
        Assert.Equal("Share", Words(button.QuerySelector(".ask")!));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("ko-KR")]
    [InlineData("ja-JP")]
    [Trait("Verifies", "Y26-007")]
    public void EveryTypeAndEveryKindOfYearFindsItsPlaceOnTheCard(string language)
    {
        In(language);
        foreach (var type in Enum.GetValues<PlayerType2026>().Where(type => type != PlayerType2026.WildCard))
            Assert.NotEmpty(Words(DrawCard(Comeback, AType(type, new BadgeProof.PumpMashter(1.6, .7))).Find(".card h2")));
        foreach (var kind in new[] { GrudgeMatch, Comeback, new WhatHappened.TheCrossover(829, false), new WhatHappened.NewGround(149, 232) })
            Assert.NotEmpty(DrawCard(kind).Find(".card h2").Children);
    }
}
