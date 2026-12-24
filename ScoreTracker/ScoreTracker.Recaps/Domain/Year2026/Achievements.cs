using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Achievements
{
    public static readonly IReadOnlyDictionary<Achievement2026, Func<PlayersYear, Others, Deed?>> All =
        new Dictionary<Achievement2026, Func<PlayersYear, Others, Deed?>>
        {
            [Achievement2026.AndStayDown] = (year, _) => ComingBack.PassedAfterFails(year, 1),
            [Achievement2026.RoundEleven] = (year, _) => ComingBack.PassedAfterFails(year, ComingBack.FailsOfRoundEleven),
            [Achievement2026.IllBeBack] = (year, _) => ComingBack.PassedAMonthLater(year),
            [Achievement2026.OkayNowICanGoHome] = (year, _) => ComingBack.PassedWithTheLastSong(year),
            [Achievement2026.TheLongWayToAMillion] = (year, _) => ComingBack.PerfectAfterManyTries(year),

            [Achievement2026.ACoolMillion] = (year, _) => ScoresAndPlates.PerfectGame(year),
            [Achievement2026.OneSingleGreat] = (year, _) => ScoresAndPlates.OneGreatAndTheRestPerfect(year),
            [Achievement2026.AnyDayNow] = (year, _) => ScoresAndPlates.AlmostPerfectAgainAndAgain(year),
            [Achievement2026.TacoCat] = (year, _) => ScoresAndPlates.TheSameBackward(year),
            [Achievement2026.HowLowCanYouGo] = (year, _) => ScoresAndPlates.LowestPass(year),
            [Achievement2026.NoArrowLeftBehind] = (year, _) => ScoresAndPlates.ManyBadsAndNoMiss(year),
            [Achievement2026.DinnerForEight] = (year, _) => ScoresAndPlates.EveryPlate(year),
            [Achievement2026.TheFullReportCard] = (year, _) => ScoresAndPlates.EveryGrade(year),

            [Achievement2026.TenNotesFromHome] = (year, _) => AgainstTheOdds.AFewNotesFromTheEnd(year),
            [Achievement2026.HowIsThatAPass] = AgainstTheOdds.PassedWhatOthersFail,
            [Achievement2026.WhatsEveryoneComplainingAbout] = AgainstTheOdds.PassedOnTheFirstTry,
            [Achievement2026.FirstThroughTheWall] = AgainstTheOdds.FirstToPassAWall,

            [Achievement2026.FullDiscography] = (year, _) => EverythingOfSomething.EverySongOfAnArtist(year),
            [Achievement2026.TheWholeSongAndDance] = (year, _) => EverythingOfSomething.EveryChartOfASong(year),
            [Achievement2026.Completionist] = (year, _) => EverythingOfSomething.NearlyAFolder(year),
            [Achievement2026.YouKnowPumpItUpDoesntDoLampsRight] = (year, _) => EverythingOfSomething.AWholeFolder(year),
            [Achievement2026.ClearlyHasFriends] = (year, _) => EverythingOfSomething.MoreThanATenthOfTheCoOpsForTwo(year),
            [Achievement2026.FriendshipIsMagic] = (year, _) => EverythingOfSomething.MoreThanHalfOfTheCoOpsForTwo(year),
            [Achievement2026.TitleHunter] = (year, _) => EverythingOfSomething.AQuarterOfTheTitles(year),
            [Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs] =
                (year, _) => EverythingOfSomething.MoreThanHalfOfTheTitles(year),
            [Achievement2026.SpecialSnowflake] = EverythingOfSomething.ATitleHardlyAnybodyHolds,

            [Achievement2026.WhatAreYouDoingUpHere] = (year, _) => ChartsThatSpeak.FarAboveTheRest(year),
            [Achievement2026.NowYouCanPlayTheGame] = (year, _) => ChartsThatSpeak.ADoubleOfTheHighestLevels(year),
            [Achievement2026.GrandMashter] = (year, _) => ChartsThatSpeak.ManyHardSinglesAnyWhichWay(year),
            [Achievement2026.BigFeetOrInjuredBack] = (year, _) => ChartsThatSpeak.CleanOnAWallOfBrackets(year),
            [Achievement2026.HandHolders] = (year, _) => ChartsThatSpeak.CanonDForTwo(year),
            [Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge] = (year, _) => ChartsThatSpeak.AnyRunOf1948D29(year),
            [Achievement2026.TechnicallyNumberOneInTheWorld] = (year, _) => ChartsThatSpeak.FirstInTheWorld(year),

            [Achievement2026.NewShoes] = (year, _) => OneSession.EveryOldScoreBeaten(year),
            [Achievement2026.StairwayToHeaven] = (year, _) => OneSession.OneLevelHigherEachSong(year),

            [Achievement2026.Twinsies] = (year, _) => InTheSameSecond.TheSameScore(year),
            [Achievement2026.PerfectCouple] = (year, _) => InTheSameSecond.APerfectGameEach(year),

            [Achievement2026.TheLastStand] = FlagAndCommunity.TheOnlyOneToPassIt,
            [Achievement2026.OneSmallStep] = FlagAndCommunity.TheFirstUnderTheFlag,
            [Achievement2026.FullHouse] = FlagAndCommunity.EverybodyOnTheSameDay,
            [Achievement2026.NotOnMyWatch] = FlagAndCommunity.TheOnlyOneUnderTheFlagThatDay,
            [Achievement2026.JustHoldOnToAllFighters] = FlagAndCommunity.TheOnlyOneInTheCommunityThatDay,

            [Achievement2026.OneOfOne] = TwoBadgesNobodyElseHolds
        };

    public static IReadOnlyDictionary<Achievement2026, Deed> Of(RecapPlayer player,
        IReadOnlyDictionary<Badge2026, MeasuredBadge> badges, Others others)
    {
        if (!player.Scores.Mixes.ContainsKey(MixEnum.Phoenix2)) return new Dictionary<Achievement2026, Deed>();

        var year = new PlayersYear(player, others.Crowd, badges);
        return All.Select(achievement => (achievement.Key, Deed: achievement.Value(year, others)))
            .Where(achievement => achievement.Deed != null)
            .ToDictionary(achievement => achievement.Key, achievement => achievement.Deed!);
    }

    public static IReadOnlyDictionary<Achievement2026, int> HoldersAmong(
        IReadOnlyCollection<IReadOnlyDictionary<Achievement2026, Deed>> players)
    {
        return All.Keys.ToDictionary(key => key, key => players.Count(player => player.ContainsKey(key)));
    }

    private static Deed? TwoBadgesNobodyElseHolds(PlayersYear year, Others others)
    {
        var held = Badges.AboutPhoenix2.Where(year.Holds).ToArray();
        return held.SelectMany((one, i) => held.Skip(i + 1).Select(other => (One: one, Other: other)))
            .Any(pair => !others.HoldBoth(pair.One, pair.Other, year.Person))
            ? new Deed()
            : null;
    }
}
