using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RecapSlideRulesTests
{
    private const int LettersOfASummary = 4_000;

    private static readonly IReadOnlyDictionary<Achievement2026, Achieved> TheMostEachAchievementKeeps =
        new Dictionary<Achievement2026, Achieved>
        {
            [Achievement2026.AndStayDown] = OnAChart(9_999), [Achievement2026.RoundEleven] = OnAChart(9_999),
            [Achievement2026.IllBeBack] = OnAChart(396), [Achievement2026.OkayNowICanGoHome] = OnAChart(999),
            [Achievement2026.TheLongWayToAMillion] = OnAChart(9_999), [Achievement2026.ACoolMillion] = OnAChart(),
            [Achievement2026.OneSingleGreat] = OnAChart(), [Achievement2026.AnyDayNow] = OnAChart(9_999, score: 999_999),
            [Achievement2026.TacoCat] = OnAChart(score: 999_999), [Achievement2026.HowLowCanYouGo] = OnAChart(score: 449_999),
            [Achievement2026.NoArrowLeftBehind] = OnAChart(999), [Achievement2026.DinnerForEight] = WithoutAChart(),
            [Achievement2026.TheFullReportCard] = WithoutAChart(), [Achievement2026.TenNotesFromHome] = OnAChart(10),
            [Achievement2026.HowIsThatAPass] = OnAChart(999), [Achievement2026.WhatsEveryoneComplainingAbout] = OnAChart(9_999, 9_999),
            [Achievement2026.FirstThroughTheWall] = OnAChart(9_999), [Achievement2026.FullDiscography] = WithoutAChart(999),
            [Achievement2026.TheWholeSongAndDance] = OnAChart(99), [Achievement2026.Completionist] = WithoutAChart(999, 999),
            [Achievement2026.YouKnowPumpItUpDoesntDoLampsRight] = WithoutAChart(999, 999),
            [Achievement2026.ClearlyHasFriends] = WithoutAChart(999, 999),
            [Achievement2026.FriendshipIsMagic] = WithoutAChart(999, 999), [Achievement2026.TitleHunter] = WithoutAChart(999, 999),
            [Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs] = WithoutAChart(999, 999),
            [Achievement2026.SpecialSnowflake] = WithoutAChart(99, 9_999), [Achievement2026.WhatAreYouDoingUpHere] = OnAChart(28),
            [Achievement2026.NowYouCanPlayTheGame] = OnAChart(), [Achievement2026.GrandMashter] = WithoutAChart(999, 999),
            [Achievement2026.BigFeetOrInjuredBack] = OnAChart(score: 1_000_000), [Achievement2026.HandHolders] = OnAChart(),
            [Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge] = OnAChart(),
            [Achievement2026.NewShoes] = WithoutAChart(999), [Achievement2026.StairwayToHeaven] = OnAChart(28),
            [Achievement2026.Twinsies] = OnAChart(score: 999_999), [Achievement2026.PerfectCouple] = OnAChart(),
            [Achievement2026.TechnicallyNumberOneInTheWorld] = OnAChart(300, 300), [Achievement2026.TheLastStand] = OnAChart(999),
            [Achievement2026.OneSmallStep] = OnAChart(), [Achievement2026.FullHouse] = WithoutAChart(9_999),
            [Achievement2026.NotOnMyWatch] = WithoutAChart(366), [Achievement2026.JustHoldOnToAllFighters] = WithoutAChart(366),
            [Achievement2026.OneOfOne] = WithoutAChart()
        };

    private static Achieved OnAChart(int? number = null, int? of = null, int? score = null)
    {
        return new Achieved(Guid.NewGuid(), number, of, score);
    }

    private static Achieved WithoutAChart(int? number = null, int? of = null)
    {
        return new Achieved(null, number, of, null);
    }

    private static OlderMixesSlide SongsFromAllBut(params MixEnum[] missing)
    {
        return new OlderMixesSlide(OlderMixes.CameOutIn.Keys
            .Where(mix => mix is not (MixEnum.Phoenix or MixEnum.Phoenix2))
            .Select(mix => new SongsOfAMix(mix, missing.Contains(mix) ? 0 : 4)).ToArray());
    }

    private static TwoSongsOfADay TwoSongs(MixEnum oldest, MixEnum newest, int minutes = 10)
    {
        return new TwoSongsOfADay(new DateOnly(2026, 8, 1), new SongOfAMix(Guid.NewGuid(), oldest),
            new SongOfAMix(Guid.NewGuid(), newest), minutes);
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void ThreeMixesMissingIsStillEveryPump()
    {
        var slide = SongsFromAllBut(MixEnum.Rebirth, MixEnum.Exceed2, MixEnum.Zero);

        Assert.Equal(22, slide.Mixes.Count);
        Assert.Equal(OlderMixesForm.EveryPump, slide.Form());
        Assert.Equal(new[] { MixEnum.Rebirth, MixEnum.Exceed2, MixEnum.Zero }, slide.Missing());
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void FourMissingOrTheFirstOfAllMissingOrOnRiseItIsNot()
    {
        Assert.Equal(OlderMixesForm.OlderPumps,
            SongsFromAllBut(MixEnum.Rebirth, MixEnum.Exceed2, MixEnum.Zero, MixEnum.Nx).Form());
        Assert.Equal(OlderMixesForm.OlderPumps, SongsFromAllBut(MixEnum.FirstDanceFloor).Form());
        Assert.Equal(OlderMixesForm.OlderPumps, (SongsFromAllBut() with { IsOnRise = true }).Form());
    }

    [Theory]
    [InlineData(MixEnum.Prime, MixEnum.Phoenix2, OlderMixesForm.OlderPumps)]
    [InlineData(MixEnum.Fiesta, MixEnum.Phoenix2, OlderMixesForm.TimeMachine)]
    [InlineData(MixEnum.FirstDanceFloor, MixEnum.Prime, OlderMixesForm.TimeMachine)]
    [Trait("Verifies", "Y26-009")]
    public void TwoSongsOfOneDayAreATimeMachineFromFifteenYearsApart(MixEnum oldest, MixEnum newest, OlderMixesForm form)
    {
        var slide = SongsFromAllBut(MixEnum.FirstDanceFloor) with { TwoSongs = TwoSongs(oldest, newest) };

        Assert.Equal(form, slide.Form());
    }

    [Theory]
    [InlineData(90, true)]
    [InlineData(91, false)]
    [Trait("Verifies", "Y26-009")]
    public void TheMinutesBetweenTwoSongsAreToldUpToNinety(int minutes, bool areTold)
    {
        Assert.Equal(areTold, TwoSongs(MixEnum.Prime, MixEnum.Phoenix2, minutes).WerePlayedCloseTogether());
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void EveryPumpThereEverWasHasItsYear()
    {
        Assert.Equal(24, OlderMixes.CameOutIn.Count);
        Assert.Equal(OlderMixes.CameOutIn.Values.Order(), OlderMixes.CameOutIn.Values);
    }

    [Fact]
    [Trait("Verifies", "Y26-010")]
    public void TheLadderIsTheMixsOwnCoOpTitlesFromTheFirstUp()
    {
        var titles = Phoenix2TitleList.BuildList().OfType<Phoenix2CoOpTitle>().ToArray();

        Assert.Equal(13, titles.Length);
        Assert.Equal(titles.Select(title => title.RequiredRating).Order(), CoOpLadder.Rungs.Select(rung => rung.Rating));
        Assert.Equal(("[CO-OP] LV.1", "LV.1", 1_000),
            (CoOpLadder.Rungs[0].Title, CoOpLadder.Rungs[0].Name, CoOpLadder.Rungs[0].Rating));
        Assert.Equal("MASTER", CoOpLadder.Rungs[^1].Name);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [Trait("Verifies", "Y26-011")]
    public void HandsAndFeetAreComparedFromFiveChartsPlayedBothWays(int charts, bool areCompared)
    {
        var slide = new RiseSlide(20, 0, new ScoreOnRise(Guid.NewGuid(), MixEnum.Rise, 900_000))
        {
            PlayedBothWays = new BothWays(charts, 1, 1, Array.Empty<FeetAndHands>(), Array.Empty<FeetAndHands>())
        };

        Assert.Equal(areCompared, slide.HandsAgainstFeet() != null);
        Assert.Equal(charts - 2, slide.PlayedBothWays.Ties());
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void SomebodysStoriesAreTheOnesWorthAskingAboutFirstFirstAndOnlyThoseWithAChart()
    {
        var (played, reversed) = (Guid.NewGuid(), Guid.NewGuid());
        var summary = new RecapSummary(false)
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
            {
                [Achievement2026.TacoCat] = new(reversed, null, null, 987_789),
                [Achievement2026.TitleHunter] = new(null, 12, null, null),
                [Achievement2026.RoundEleven] = new(null, 11, null, null),
                [Achievement2026.AnyDayNow] = new(played, 14, null, 996_020)
            }
        };

        Assert.Equal(new[] { (Achievement2026.AnyDayNow, played), (Achievement2026.TacoCat, reversed) },
            summary.Stories().Select(story => (story.Achievement, story.ChartId)));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void SomebodyWithEverythingThereIsToHaveStillFitsTheirSummarysColumn()
    {
        var longest = new RecapSummary(true)
        {
            Type = Enum.GetValues<PlayerType2026>().MaxBy(type => type.ToString().Length),
            Year = Enum.GetValues<KindOfYear2026>().MaxBy(year => year.ToString().Length),
            Badges = Enum.GetValues<Badge2026>(),
            Achievements = TheMostEachAchievementKeeps
        };

        Assert.Equal(Enum.GetValues<Achievement2026>().Order(), TheMostEachAchievementKeeps.Keys.Order());
        Assert.InRange(RecapJson.Write(longest).Length, 1, LettersOfASummary);
    }
}
