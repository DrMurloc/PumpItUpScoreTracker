using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Badges
{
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
        new(Badge2026.ExitStageBreak, Bar.AtLeast(.25), year => HowTheyHit.WalkOffs(year).From(10)),

        new(Badge2026.DoYouWorkHere, Bar.AtLeast(.5), WhenTheyPlay.DaysPlayed),
        new(Badge2026.CantItsThursday, Bar.AtLeast(SetWeekdays.ShareOfTwoWeekdays), WhenTheyPlay.DaysOnTwoWeekdays),
        new(Badge2026.AWildNameAppeared, Bar.AtMost(1), WhenTheyPlay.DaysAWeek),
        new(Badge2026.JustOneCredit, Bar.AtMost(60), WhenTheyPlay.MinutesOfASession),
        new(Badge2026.SirWereClosing, Bar.AtLeast(180), WhenTheyPlay.MinutesOfASession),
        new(Badge2026.StretchFirst, Bar.AtLeast(4), WhenTheyPlay.LevelsBelowTheMiddle),
        new(Badge2026.TheNationalAnthem, Bar.AtLeast(.2), WhenTheyPlay.SessionsTheSameSongOpens),

        new(Badge2026.BestTwoOutOfThree, Bar.AtLeast(1 / 3.0), OfFiftyPlays(WhatTheyPlayNext.SameChartAfterALostRun, 10)),
        new(Badge2026.ThatOneDidntCount, Bar.AtLeast(.1), OfFiftyPlays(WhatTheyPlayNext.SameChartAfterAPass, 30)),
        new(Badge2026.TheUsualPlease, Bar.AtLeast(.4), OfFiftyPlays(WhatTheyPlayNext.ChartsPassedInAnEarlierSession, 50)),
        new(Badge2026.NoSecondDates, Bar.AtLeast(.9), OfFiftyPlays(WhatTheyPlayNext.FirstTries, 50)),
        new(Badge2026.ThisIsntOver, Bar.AtLeast(.5), OfFiftyPlays(WhatTheyPlayNext.GoingBackToChartsThatWon, 15)),

        new(Badge2026.NewSongSmell, Bar.AtLeast(.5), OfFiftyPlays(WhatTheyPick.NewSongs, 50)),
        new(Badge2026.BanYaRaisedYouRight, Bar.AtLeast(.12), OfFiftyPlays(WhatTheyPick.SongsFromBeforeFiesta, 50)),
        new(Badge2026.WillDanceForTitles, Bar.AtLeast(.1), OfFiftyPlays(WhatTheyPick.TitleCharts, 50)),
        new(Badge2026.MainDancer, Bar.AtLeast(.2), OfFiftyPlays(WhatTheyPick.KPop, 50)),
        new(Badge2026.PlacesToBe, Bar.AtLeast(.07), OfFiftyPlays(WhatTheyPick.ShortCuts, 50)),
        new(Badge2026.AreWeThereYet, Bar.AtLeast(.05), OfFiftyPlays(WhatTheyPick.LongSongs, 50)),
        new(Badge2026.WhatsTheOtherPadFor, Bar.AtLeast(.95), OfFiftyPlays(WhatTheyPick.Singles, 50)),
        new(Badge2026.IPaidForTheWholeStage, Bar.AtLeast(.8), OfFiftyPlays(WhatTheyPick.Doubles, 50)),
        new(Badge2026.WhosGotPlayer2, Bar.AtLeast(.08),
            OfFiftyPlays(WhatTheyPick.CoOps, 50, WhatTheyPick.HasCoOpsInSeveralSessions)),
        new(Badge2026.OneFolderAtATime, Bar.AtLeast(.25), WhatTheyPick.ChartsOfTheSameFolder),
        new(Badge2026.TheWholeBuffet, Bar.AtLeast(2.9), WhatTheyPick.LevelsApart),
        new(Badge2026.ButDoesItCount, Bar.AtLeast(.95), OfFiftyPlays(WhatTheyPick.PlaysThatCouldHaveCounted, 50)),
        new(Badge2026.PumbilityNeverHeardOfHer, Bar.AtLeast(.5),
            OfFiftyPlays(year => WhatTheyPick.PlaysThatCouldHaveCounted(year).TheRest, 50)),
        new(Badge2026.BeforeItWasCool, Bar.AtLeast(.375),
            OfFiftyPlays(WhatTheyPick.ChartsTheWorldPlaysLeast, 30, year => !year.Holds(Badge2026.EasyModeIsRightThere))),
        new(Badge2026.EasyModeIsRightThere, Bar.AtLeast(.1),
            OfFiftyPlays(WhatTheyPick.HardmodeCharts, 30, year => year.Player.ShowsHardmode)),
        new(Badge2026.IsItMondayYet, Bar.AtLeast(.5), WhatTheyPick.WeeksOnTheWeeklyCharts),
        new(Badge2026.FanClubPresident, Bar.AtLeast(4), WhatTheyPick.TimesTheUsualShareOfOneArtist),

        new(Badge2026.EverybodysPlayerTwo, Bar.AtLeast(5), WhoTheyPlayWith.Partners),
        new(Badge2026.JoinedAtTheBar, Bar.AtLeast(.2), WhoTheyPlayWith.PlaysWithOnePartner),
        new(Badge2026.FeetFirst, Bar.AtLeast(1), WhoTheyPlayWith.ChartsTheFeetWinBy),
        new(Badge2026.LookNoFeet, Bar.AtLeast(1), WhoTheyPlayWith.ChartsTheHandsWinBy),
        new(Badge2026.NoneOfTheAbove, Bar.AtMost(0), OtherBadges)
    }.ToDictionary(badge => badge.Key);

    public static readonly IReadOnlyList<Badge2026> AboutPhoenix2 = All.Keys
        .Except(new[] { Badge2026.NoneOfTheAbove, Badge2026.FeetFirst, Badge2026.LookNoFeet }).ToArray();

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

    private static Func<PlayersYear, Measure?> OfFiftyPlays(Func<PlayersYear, Share> shareOf, int least,
        Func<PlayersYear, bool>? hasTheRest = null)
    {
        return year => year.HasFiftyPlays ? shareOf(year).From(least, hasTheRest?.Invoke(year) ?? true) : null;
    }

    private static Measure? OtherBadges(PlayersYear year)
    {
        return year.HasFiftyPlays
            ? new Measure(AboutPhoenix2.Count(year.Holds))
            : null;
    }
}
