using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpDeck;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class TheCardTests
{
    private static readonly Chart DoTheDance = ChartOf("Do the Dance", 15);
    private static readonly Chart Quattuorux = ChartOf("QUATTUORUX", 14);
    private static readonly Chart Slam = ChartOf("Slam", 12);
    private static readonly Chart CanonD = ChartOf("Canon D", 5, ChartType.CoOp);
    private static readonly Chart Conflict = ChartOf("Conflict", 13);

    private static RecapPlayerBuilder Somebody()
    {
        return new RecapPlayerBuilder().Passed(DoTheDance, 930_000).Passed(Quattuorux, 920_000).Passed(Slam, 990_000)
            .Passed(CanonD, 995_000).Played(Conflict, AMadeUpYear.AMondayEvening, isBroken: true);
    }

    private static RecapPlayer[] BehindOn(Chart chart, int people)
    {
        return Enumerable.Range(0, people).Select(_ => new RecapPlayerBuilder().Passed(chart, 910_000).Build()).ToArray();
    }

    private static RecapPlayerBuilder PassingTwelve(Chart[] charts, int greats)
    {
        return Somebody().AtLevel(14).Played(AMadeUpYear.Plays(12, i => charts[i])
            .Select(play => play.Judged(970 - greats - greats / 9, greats, misses: greats / 9))
            .InSessionsOf(12));
    }

    private static string[] NamesOf(IEnumerable<Proof> card)
    {
        return card.Select(proof => proof.GetType().Name).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26-013")]
    public void AQuietYearIsBackedUpByTheirHardestPassWhoTheyAreAheadOfAndTheirBestScore()
    {
        var card = new AMadeUpDeck().Beside(BehindOn(Quattuorux, 96)).Having(Achievement2026.GrandMashter, new Deed { Number = 7 }, 351)
            .CardOf(Somebody());

        Assert.Equal(new Proof[]
        {
            new PlainProof.HardestPass(DoTheDance.Id, 930_000), new PlainProof.AheadOf(96, Quattuorux.Id),
            new PlainProof.BestScore(990_000, Slam.Id)
        }, card);
    }

    [Fact]
    [Trait("Verifies", "Y26-013")]
    public void WithLittleOnRecordTheCardCountsTheirCharts()
    {
        Assert.Equal(new Proof[] { new PlainProof.HardestPass(Slam.Id, 990_000), new PlainProof.ChartsPassed(2) },
            new AMadeUpDeck().Beside(BehindOn(Slam, 9)).CardOf(new RecapPlayerBuilder().Passed(Slam, 990_000).Passed(CanonD)));
        Assert.Equal(new Proof[] { new PlainProof.ChartsPassed(1) },
            new AMadeUpDeck().CardOf(new RecapPlayerBuilder().Passed(CanonD)));
    }

    [Theory]
    [Trait("Verifies", "Y26-013")]
    [InlineData(20, nameof(PlainProof.PlaceInTheWorld))]
    [InlineData(21, nameof(PlainProof.HardestPass))]
    public void APlaceInTheWorldLeadsFromTwentiethUp(int place, string first)
    {
        Assert.Equal(first, NamesOf(new AMadeUpDeck().CardOf(Somebody().Placed(Slam, place)))[0]);
    }

    [Fact]
    [Trait("Verifies", "Y26-013")]
    public void ThenFeetAgainstHandsThenTheRarestAchievementUntilThereAreTwoLines()
    {
        AMadeUpDeck Deck() => new AMadeUpDeck().Having(Achievement2026.HowIsThatAPass, new Deed { Chart = Conflict, Number = 90 }, 40)
            .Having(Achievement2026.GrandMashter, new Deed { Number = 27 }, 20).Holding(Badge2026.EyesBiggerThanYourFeet);

        Assert.Equal(["PlaceInTheWorld", "LookNoFeet", "EyesBiggerThanYourFeet"],
            NamesOf(Deck().Holding(Badge2026.LookNoFeet).CardOf(Somebody().Placed(Slam, 3))));
        Assert.Equal(["PlaceInTheWorld", "GrandMashter", "EyesBiggerThanYourFeet"], NamesOf(Deck().CardOf(Somebody().Placed(Slam, 3))));
        Assert.Equal(["FeetFirst", "GrandMashter", "HardestPass"], NamesOf(Deck().Holding(Badge2026.FeetFirst).CardOf(Somebody())));
        Assert.Equal(["HardestPass", "GrandMashter", "EyesBiggerThanYourFeet"], NamesOf(Deck().CardOf(Somebody())));
    }

    [Theory]
    [Trait("Verifies", "Y26-013")]
    [InlineData(60, "GrandMashter")]
    [InlineData(61, "EyesBiggerThanYourFeet")]
    public void AnAchievementSixtyPeopleHaveComesBeforeABadge(int holders, string second)
    {
        Assert.Equal(["HardestPass", second], NamesOf(new AMadeUpDeck().Holding(Badge2026.EyesBiggerThanYourFeet)
            .Having(Achievement2026.GrandMashter, new Deed { Number = 27 }, holders).CardOf(Somebody())).Take(2));
    }

    [Theory]
    [Trait("Verifies", "Y26-013")]
    [InlineData(350, "GrandMashter")]
    [InlineData(351, "BestScore")]
    public void AnAchievementMoreThan350PeopleHaveIsNotForTheCard(int holders, string second)
    {
        Assert.Equal(second, NamesOf(new AMadeUpDeck().Having(Achievement2026.GrandMashter, new Deed { Number = 27 }, holders)
            .CardOf(Somebody()))[1]);
    }

    [Fact]
    [Trait("Verifies", "Y26-013")]
    public void BadgesComeFromTheOneTheyRankHighestInWithoutTheOnesTheirTypeRestsOn()
    {
        AMadeUpDeck Deck() => new AMadeUpDeck().Holding(Badge2026.EyesBiggerThanYourFeet, behind: 5)
            .Holding(Badge2026.WhatsTheOtherPadFor, behind: 50).Holding(Badge2026.StretchFirst, behind: 40)
            .Holding(Badge2026.NoneOfTheAbove, behind: 60);

        Assert.Equal(["HardestPass", "WhatsTheOtherPadFor", "StretchFirst"], NamesOf(Deck().CardOf(Somebody())));
        Assert.Equal(["HardestPass", "StretchFirst", "EyesBiggerThanYourFeet"],
            NamesOf(Deck().Of(PlayerType2026.Specialist, Badge2026.WhatsTheOtherPadFor).CardOf(Somebody())));
        Assert.Equal(["HardestPass", "WhatsTheOtherPadFor", "EyesBiggerThanYourFeet"],
            NamesOf(Deck().Of(PlayerType2026.Regular).CardOf(Somebody())));
    }

    [Fact]
    [Trait("Verifies", "Y26-013")]
    public void OneLineOfThreeNamesASingleOrADouble()
    {
        var badges = new AMadeUpDeck().Holding(Badge2026.EyesBiggerThanYourFeet).Holding(Badge2026.WhatsTheOtherPadFor);

        Assert.Equal(["PlaceInTheWorld", "EyesBiggerThanYourFeet", "HardestPass"], NamesOf(badges.CardOf(Somebody().Placed(CanonD, 9))));
    }

    [Theory]
    [Trait("Verifies", "Y26-013")]
    [InlineData(10, "AheadOf")]
    [InlineData(9, "BestScore")]
    public void BeingAheadOfTenPeopleIsWorthALine(int people, string second)
    {
        Assert.Equal(second, NamesOf(new AMadeUpDeck().Beside(BehindOn(Quattuorux, people)).CardOf(Somebody()))[1]);
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    public void ASongThatIsToldAlreadyIsPassedOver()
    {
        var told = new Told();
        told.Add(ChartOf("DO THE DANCE - SHORT CUT -", 9).Song);

        var card = new AMadeUpDeck().Beside(BehindOn(Quattuorux, 40)).CardOf(Somebody().Placed(DoTheDance, 2), told);

        Assert.Equal(new Proof[]
            { new PlainProof.AheadOf(40, Quattuorux.Id), new PlainProof.BestScore(990_000, Slam.Id), new PlainProof.ChartsPassed(4) }, card);
    }

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [InlineData(PlayerType2026.CoolHead, Badge2026.GoesDownSwinging)]
    [InlineData(PlayerType2026.Loyalist, Badge2026.NewSongSmell)]
    [InlineData(PlayerType2026.Hipster, Badge2026.MainDancer)]
    public void ABadgeThatContradictsTheirTypeStaysOffTheCard(PlayerType2026 type, Badge2026 badge)
    {
        Assert.Contains(badge.ToString(), NamesOf(new AMadeUpDeck().Of(PlayerType2026.WildCard).Holding(badge).CardOf(Somebody())));
        Assert.DoesNotContain(badge.ToString(), NamesOf(new AMadeUpDeck().Of(type).Holding(badge).CardOf(Somebody())));
    }

    public static TheoryData<Badge2026, WhatHappened> SaidByTheYear => new()
    {
        { Badge2026.NoSecondDates, new WhatHappened.NewGround(30, 40) },
        { Badge2026.NoSecondDates, new WhatHappened.TheRebuild(30, 2, []) },
        { Badge2026.NoSecondDates, new WhatHappened.TheUpgrade(30, 20, []) },
        { Badge2026.BanYaRaisedYouRight, new WhatHappened.NewGround(30, 40) }
    };

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [MemberData(nameof(SaidByTheYear))]
    public void ABadgeThatContradictsTheirYearStaysOffTheCard(Badge2026 badge, WhatHappened what)
    {
        Assert.Contains(badge.ToString(), NamesOf(new AMadeUpDeck().Holding(badge).CardOf(Somebody())));
        Assert.DoesNotContain(badge.ToString(), NamesOf(new AMadeUpDeck().Holding(badge).After(what).CardOf(Somebody())));
    }

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [InlineData(Badge2026.GoesDownSwinging, Badge2026.ExitStageBreak)]
    [InlineData(Badge2026.TheUsualPlease, Badge2026.NoSecondDates)]
    [InlineData(Badge2026.RoughGameGoodTime, Badge2026.SightreadOrSecretPractice)]
    [InlineData(Badge2026.RoughGameGoodTime, Badge2026.ItsCalledGreatForAReason)]
    [InlineData(Badge2026.RoughGameGoodTime, Badge2026.IfAtFirstYouDontSss)]
    [InlineData(Badge2026.AreWeThereYet, Badge2026.PlacesToBe)]
    [InlineData(Badge2026.DoYouWorkHere, Badge2026.JustOneCredit)]
    [InlineData(Badge2026.WhatsTheOtherPadFor, Badge2026.WhosGotPlayer2)]
    [InlineData(Badge2026.NewSongSmell, Badge2026.BanYaRaisedYouRight)]
    public void TwoBadgesThatFightAreNeverOnOneCard(Badge2026 one, Badge2026 other)
    {
        var charts = AMadeUpYear.Charts(12, 14);
        var player = PassingTwelve(charts, 60).Build();
        var lines = new[] { (one, other), (other, one) }.Select(pair => new AMadeUpDeck().Beside(PassingTwelve(charts, 90))
            .Holding(pair.Item1, behind: 50)
            .Holding(pair.Item2, behind: 40).Holding(Badge2026.EyesBiggerThanYourFeet, behind: 30).CardOf(player)).ToArray();

        Assert.All(lines, card => Assert.Equal("EyesBiggerThanYourFeet", NamesOf(card)[2]));
        Assert.Equal([one.ToString(), other.ToString()], lines.Select(card => NamesOf(card)[1]));
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    public void MissesAreNeverBesideAPassWithoutOne()
    {
        var charts = AMadeUpYear.Charts(12, 14);
        AMadeUpDeck Deck() => new AMadeUpDeck().Beside(PassingTwelve(charts, 90)).Holding(Badge2026.LeftItOnRead, behind: 50)
            .Holding(Badge2026.EyesBiggerThanYourFeet);

        Assert.Equal(["HardestPass", "LeftItOnRead", "EyesBiggerThanYourFeet"], NamesOf(Deck().CardOf(PassingTwelve(charts, 60))));
        Assert.Equal(["HardestPass", "NoArrowLeftBehind", "EyesBiggerThanYourFeet"], NamesOf(Deck()
            .Having(Achievement2026.NoArrowLeftBehind, new Deed { Chart = Conflict, Number = 12 }, 20).CardOf(PassingTwelve(charts, 60))));
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    public void TwoAchievementsAboutAFolderAreNotBothTold()
    {
        var folder = new Deed { Folder = new Folder(ChartType.Single, 14), Number = 80, Of = 80 };

        var card = new AMadeUpDeck().Having(Achievement2026.YouKnowPumpItUpDoesntDoLampsRight, folder, 27)
            .Having(Achievement2026.Completionist, folder, 45).Having(Achievement2026.GrandMashter, new Deed { Number = 27 }, 90)
            .CardOf(Somebody());

        Assert.Equal(["HardestPass", "YouKnowPumpItUpDoesntDoLampsRight", "GrandMashter"], NamesOf(card));
    }

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [InlineData("[CO-OP] MASTER", true, false)]
    [InlineData("[CO-OP] MASTER", false, true)]
    [InlineData("[DRILL] EXPERT", true, true)]
    public void ACoOpTitleIsNotToldBesideTheSlideAboutTheirCoOps(string title, bool hasTheSlide, bool isTold)
    {
        var card = new AMadeUpDeck().Having(Achievement2026.SpecialSnowflake, new Deed { Title = title, Number = 5, Of = 700 }, 30)
            .CardOf(Somebody(), new Told { HasTheirCoOps = hasTheSlide });

        Assert.Equal(isTold, NamesOf(card).Contains("SpecialSnowflake"));
    }

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void ALowPassIsNotToldWhenALowerOneWasATypingMistake(bool hasOne, bool isTold)
    {
        var player = Somebody().Build();
        if (hasOne)
            player = player with
            {
                Scores = player.Scores with
                {
                    Mixes = player.Scores.Mixes.ToDictionary(mix => mix.Key, mix => new PlayerOnMix(mix.Key, mix.Value.Plays,
                        mix.Value.PassedCharts) { HasAPassTooLowToBeReal = true })
                }
            };

        var card = new AMadeUpDeck().Having(Achievement2026.HowLowCanYouGo, new Deed { Chart = Conflict, Score = 412_000 }, 40).CardOf(player);

        Assert.Equal(isTold, NamesOf(card).Contains("HowLowCanYouGo"));
    }

    [Theory]
    [Trait("Verifies", "Y26-014")]
    [Trait("Verifies", "Y26BADGE-025")]
    [InlineData(6, 12, true)]
    [InlineData(5, 11, false)]
    [InlineData(0, 0, false)]
    public void TheWeeklyChartsAreToldFromHalfTheWeeksUp(int weeks, int ofWeeks, bool isTold)
    {
        Assert.Equal(isTold, new BadgeProof.IsItMondayYet(weeks, ofWeeks).TellsItsWeeks());
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    public void ABadgeForTheDailyStepAloneIsNotOnTheCard()
    {
        Assert.Equal(["HardestPass", "BestScore", "ChartsPassed"],
            NamesOf(new AMadeUpDeck().Holding(Badge2026.IsItMondayYet, 0).CardOf(Somebody())));
    }

    [Fact]
    [Trait("Verifies", "Y26-014")]
    public void SomeAchievementsHaveNoLineOnTheCard()
    {
        var without = Enum.GetValues<Achievement2026>().Where(achievement => AchievementProofs.ProofOf(achievement, new Deed
        {
            Chart = Slam, Number = 5, Of = 9, Score = 990_000, Title = "[DRILL] EXPERT", Artist = "Doin",
            Folder = new Folder(ChartType.Single, 14)
        }) == null).ToHashSet();

        Assert.Equal(new HashSet<Achievement2026>
        {
            Achievement2026.TheLastStand, Achievement2026.NotOnMyWatch, Achievement2026.OneOfOne, Achievement2026.OneSmallStep,
            Achievement2026.FullHouse, Achievement2026.JustHoldOnToAllFighters, Achievement2026.AnyDayNow,
            Achievement2026.TechnicallyNumberOneInTheWorld, Achievement2026.DinnerForEight, Achievement2026.AndStayDown,
            Achievement2026.ACoolMillion, Achievement2026.ClearlyHasFriends, Achievement2026.FriendshipIsMagic
        }, without);
        Assert.Equal(["HardestPass", "BestScore"], NamesOf(new AMadeUpDeck()
            .Having(Achievement2026.TheLastStand, new Deed { Chart = Conflict }, 3).CardOf(Somebody())).Take(2));
    }
}
