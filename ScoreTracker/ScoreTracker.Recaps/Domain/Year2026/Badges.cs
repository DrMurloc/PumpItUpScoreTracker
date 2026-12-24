using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Badges
{
    private static readonly IReadOnlySet<Badge2026> NotLookedAtByNoneOfTheAbove = new HashSet<Badge2026>
    {
        Badge2026.NoneOfTheAbove, Badge2026.FeetFirst, Badge2026.LookNoFeet
    };

    public static readonly IReadOnlyDictionary<Badge2026, Badge> All = new Badge[]
    {
        new(Badge2026.PumpMashter, Bar.AtLeast(1.5), HowTheyHit.BadsForEveryMiss),
        new(Badge2026.LeftItOnRead, Bar.AtLeast(.07), HowTheyHit.MoreMissesAmongTheSlips),
        new(Badge2026.ItsCalledGreatForAReason, Bar.AtLeast(.08), HowTheyHit.MoreGreatsAmongTheSlips),
        new(Badge2026.SightreadOrSecretPractice, Bar.AtLeast(54), HowTheyHit.PeopleNearbyBelow),
        new(Badge2026.RoughGameGoodTime, Bar.AtMost(6), HowTheyHit.PeopleNearbyBelow),
        new(Badge2026.GoesDownSwinging, Bar.AtLeast(2), HowTheyHit.FightInLostRuns),
        new(Badge2026.EyesBiggerThanYourFeet, Bar.AtLeast(.5), HowTheyHit.PlaysFailed),
        new(Badge2026.IfAtFirstYouDontSss, Bar.AtLeast(.05), HowTheyHit.PlaysStopped),
        new(Badge2026.ExitStageBreak, Bar.AtLeast(.25), HowTheyHit.FailsWalkedOff),

        new(Badge2026.DoYouWorkHere, Bar.AtLeast(.5), WhenTheyPlay.DaysPlayed),
        new(Badge2026.CantItsThursday, Bar.AtLeast(SetWeekdays.ShareOfTwoWeekdays), WhenTheyPlay.DaysOnTwoWeekdays),
        new(Badge2026.AWildNameAppeared, Bar.AtMost(1), WhenTheyPlay.DaysAWeek),
        new(Badge2026.JustOneCredit, Bar.AtMost(60), WhenTheyPlay.MinutesOfASession),
        new(Badge2026.SirWereClosing, Bar.AtLeast(180), WhenTheyPlay.MinutesOfASession),
        new(Badge2026.StretchFirst, Bar.AtLeast(4), WhenTheyPlay.LevelsBelowTheMiddle),
        new(Badge2026.TheNationalAnthem, Bar.AtLeast(.2), WhenTheyPlay.SessionsTheSameSongOpens),

        new(Badge2026.BestTwoOutOfThree, Bar.AtLeast(1 / 3.0), WhatTheyPlayNext.SameChartAfterALostRun),
        new(Badge2026.ThatOneDidntCount, Bar.AtLeast(.1), WhatTheyPlayNext.SameChartAfterAPass),
        new(Badge2026.TheUsualPlease, Bar.AtLeast(.4), WhatTheyPlayNext.ChartsPassedInAnEarlierSession),
        new(Badge2026.NoSecondDates, Bar.AtLeast(.9), WhatTheyPlayNext.FirstTries),
        new(Badge2026.ThisIsntOver, Bar.AtLeast(.5), WhatTheyPlayNext.GoingBackToChartsThatWon),

        new(Badge2026.NewSongSmell, Bar.AtLeast(.5), WhatTheyPick.NewSongs),
        new(Badge2026.BanYaRaisedYouRight, Bar.AtLeast(.12), WhatTheyPick.SongsFromBeforeFiesta),
        new(Badge2026.WillDanceForTitles, Bar.AtLeast(.1), WhatTheyPick.TitleCharts),
        new(Badge2026.MainDancer, Bar.AtLeast(.2), WhatTheyPick.KPop),
        new(Badge2026.PlacesToBe, Bar.AtLeast(.07), WhatTheyPick.ShortCuts),
        new(Badge2026.AreWeThereYet, Bar.AtLeast(.05), WhatTheyPick.LongSongs),
        new(Badge2026.WhatsTheOtherPadFor, Bar.AtLeast(.95), WhatTheyPick.Singles),
        new(Badge2026.IPaidForTheWholeStage, Bar.AtLeast(.8), WhatTheyPick.Doubles),
        new(Badge2026.WhosGotPlayer2, Bar.AtLeast(.08), WhatTheyPick.CoOps),
        new(Badge2026.OneFolderAtATime, Bar.AtLeast(.25), WhatTheyPick.ChartsOfTheSameFolder),
        new(Badge2026.TheWholeBuffet, Bar.AtLeast(2.9), WhatTheyPick.LevelsApart),
        new(Badge2026.ButDoesItCount, Bar.AtLeast(.95), WhatTheyPick.PlaysThatCouldHaveCounted),
        new(Badge2026.PumbilityNeverHeardOfHer, Bar.AtLeast(.5), WhatTheyPick.PlaysThatCouldNotHaveCounted),
        new(Badge2026.BeforeItWasCool, Bar.AtLeast(.375), WhatTheyPick.ChartsTheWorldPlaysLeast),
        new(Badge2026.EasyModeIsRightThere, Bar.AtLeast(.1), WhatTheyPick.HardmodeCharts),
        new(Badge2026.IsItMondayYet, Bar.AtLeast(.5), WhatTheyPick.WeeksOnTheWeeklyCharts),
        new(Badge2026.FanClubPresident, Bar.AtLeast(4), WhatTheyPick.TimesTheUsualShareOfOneArtist),

        new(Badge2026.EverybodysPlayerTwo, Bar.AtLeast(5), WhoTheyPlayWith.Partners),
        new(Badge2026.JoinedAtTheBar, Bar.AtLeast(.2), WhoTheyPlayWith.PlaysWithOnePartner),
        new(Badge2026.FeetFirst, Bar.AtLeast(1), WhoTheyPlayWith.ChartsTheFeetWinBy),
        new(Badge2026.LookNoFeet, Bar.AtLeast(1), WhoTheyPlayWith.ChartsTheHandsWinBy),
        new(Badge2026.NoneOfTheAbove, Bar.AtMost(0), OtherBadges)
    }.ToDictionary(badge => badge.Key);

    public static IReadOnlyDictionary<Badge2026, MeasuredBadge> Of(RecapPlayer player, Crowd crowd)
    {
        var year = new PlayersYear(player, crowd);
        return All.Keys.Select(key => (Key: key, Measured: year.Measured(key)))
            .Where(badge => badge.Measured != null)
            .ToDictionary(badge => badge.Key, badge => badge.Measured!.Value);
    }

    public static IReadOnlyDictionary<Badge2026, int> HoldersAmong(
        IReadOnlyCollection<IReadOnlyDictionary<Badge2026, MeasuredBadge>> players)
    {
        return All.Keys.ToDictionary(key => key,
            key => players.Count(player => player.TryGetValue(key, out var measured) && measured.IsEarned));
    }

    private static Measure? OtherBadges(PlayersYear year)
    {
        return year.HasFiftyPlays
            ? new Measure(All.Keys.Count(key => !NotLookedAtByNoneOfTheAbove.Contains(key) && year.Holds(key)))
            : null;
    }
}
