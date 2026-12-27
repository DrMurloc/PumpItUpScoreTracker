using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Types
{
    private const int FailsOfASiege = 8;

    public static readonly IReadOnlyDictionary<PlayerType2026, TypeOfPlayer> All = new TypeOfPlayer[]
    {
        new(PlayerType2026.WildCard, [Badge2026.AWildNameAppeared], []),
        new(PlayerType2026.Regular,
            [Badge2026.DoYouWorkHere, Badge2026.CantItsThursday, Badge2026.IsItMondayYet, Badge2026.TheNationalAnthem],
            [Badge2026.AWildNameAppeared]),
        new(PlayerType2026.PumpMashter, [Badge2026.PumpMashter, Badge2026.GoesDownSwinging],
            [Badge2026.ExitStageBreak, Badge2026.LeftItOnRead, Badge2026.SightreadOrSecretPractice]),
        new(PlayerType2026.Trendsetter, [Badge2026.NewSongSmell, Badge2026.MainDancer],
            [Badge2026.TheUsualPlease, Badge2026.BanYaRaisedYouRight]),
        new(PlayerType2026.Specialist, [Badge2026.WhatsTheOtherPadFor, Badge2026.IPaidForTheWholeStage], []),
        new(PlayerType2026.PartyPlayer,
            [Badge2026.EverybodysPlayerTwo, Badge2026.JoinedAtTheBar, Badge2026.WhosGotPlayer2],
            [Badge2026.WhatsTheOtherPadFor]),
        new(PlayerType2026.Collector,
            [Badge2026.OneFolderAtATime, Badge2026.WillDanceForTitles, Badge2026.ButDoesItCount],
            [Badge2026.PumbilityNeverHeardOfHer, Badge2026.AWildNameAppeared]),
        new(PlayerType2026.Grinder,
            [Badge2026.BestTwoOutOfThree, Badge2026.ThatOneDidntCount, Badge2026.ThisIsntOver],
            [Badge2026.NoSecondDates, Badge2026.ExitStageBreak]),
        new(PlayerType2026.Perfectionist,
            [Badge2026.SightreadOrSecretPractice, Badge2026.ItsCalledGreatForAReason, Badge2026.IfAtFirstYouDontSss],
            [Badge2026.RoughGameGoodTime, Badge2026.EyesBiggerThanYourFeet]),
        new(PlayerType2026.Hipster,
            [Badge2026.BeforeItWasCool, Badge2026.EasyModeIsRightThere, Badge2026.BanYaRaisedYouRight],
            [Badge2026.MainDancer, Badge2026.NewSongSmell]),
        new(PlayerType2026.Explorer,
            [Badge2026.NoSecondDates, Badge2026.TheWholeBuffet, Badge2026.PumbilityNeverHeardOfHer],
            [Badge2026.TheUsualPlease, Badge2026.ThatOneDidntCount, Badge2026.BestTwoOutOfThree, Badge2026.OneFolderAtATime]),
        new(PlayerType2026.PassPusher, [Badge2026.RoughGameGoodTime, Badge2026.EyesBiggerThanYourFeet],
            [Badge2026.SightreadOrSecretPractice, Badge2026.ItsCalledGreatForAReason, Badge2026.IfAtFirstYouDontSss]),
        new(PlayerType2026.CoolHead, [Badge2026.LeftItOnRead, Badge2026.ExitStageBreak],
            [Badge2026.GoesDownSwinging, Badge2026.BestTwoOutOfThree]),
        new(PlayerType2026.QuickStop, [Badge2026.JustOneCredit, Badge2026.PlacesToBe],
            [Badge2026.SirWereClosing, Badge2026.AreWeThereYet, Badge2026.DoYouWorkHere]),
        new(PlayerType2026.Marathoner, [Badge2026.SirWereClosing, Badge2026.AreWeThereYet],
            [Badge2026.JustOneCredit, Badge2026.PlacesToBe]),
        new(PlayerType2026.Loyalist, [Badge2026.TheUsualPlease, Badge2026.FanClubPresident],
            [Badge2026.NoSecondDates, Badge2026.NewSongSmell])
    }.ToDictionary(type => type.Key);

    private static readonly IReadOnlySet<Badge2026> AboutDaysAndSessions = new HashSet<Badge2026>
    {
        Badge2026.DoYouWorkHere, Badge2026.CantItsThursday, Badge2026.SirWereClosing, Badge2026.JustOneCredit,
        Badge2026.TheNationalAnthem, Badge2026.IsItMondayYet, Badge2026.AWildNameAppeared, Badge2026.OneFolderAtATime,
        Badge2026.TheWholeBuffet, Badge2026.TheUsualPlease, Badge2026.ThisIsntOver
    };

    private static readonly IReadOnlyDictionary<Badge2026, Func<PlayersYear, bool>> BigEnoughToNameSomebody =
        new Dictionary<Badge2026, Func<PlayersYear, bool>>
        {
            [Badge2026.PlacesToBe] = year => WhatTheyPick.ShortCuts(year).InPercent >= 10,
            [Badge2026.AreWeThereYet] = year => WhatTheyPick.LongSongs(year).InPercent >= 10,
            [Badge2026.WhosGotPlayer2] = year => WhatTheyPick.CoOps(year).Value >= .1,
            [Badge2026.FanClubPresident] = year => WhatTheyPick.TheArtistOf(year)!.Value.Charts * 10 >= year.Phoenix2.Plays.Count,
            [Badge2026.WillDanceForTitles] = year => WhatTheyPick.TitleCharts(year).InPercent >= 12,
            [Badge2026.ThatOneDidntCount] = year => WhatTheyPlayNext.SameChartAfterAPass(year).InPercent >= 12,
            [Badge2026.EasyModeIsRightThere] = year => WhatTheyPick.HardmodeCharts(year).Value >= .14,
            [Badge2026.BanYaRaisedYouRight] = year => WhatTheyPick.SongsFromBeforeFiesta(year).InPercent >= 16,
            [Badge2026.MainDancer] = year => WhatTheyPick.KPop(year).InPercent >= 20,
            [Badge2026.EverybodysPlayerTwo] = year => WhoTheyPlayWith.PlaysWithSomebody(year).Value >= .2,
            [Badge2026.JoinedAtTheBar] = year => WhoTheyPlayWith.PlaysWithTheSamePerson(year.InTheCrowd).InPercent >= 25,
            [Badge2026.TheNationalAnthem] = year => year.ValueOf(Badge2026.TheNationalAnthem) >= .25,
            [Badge2026.NoSecondDates] = year => WhatTheyPlayNext.ChartsNewOnBothGames(year).Value >= .6
        };

    public static ChosenType? Of(PlayersYear year, BadgeRanks ranks, PumbilityHabit habit, ChosenType? before = null)
    {
        if (!year.HasFiftyPlays) return null;
        if (year.Holds(Badge2026.PumpMashter)) return new ChosenType(PlayerType2026.PumpMashter, Badge2026.PumpMashter);
        if (before is { Behind: { } behind } && year.Holds(behind)) return before;

        return All.Values.Where(type => !type.SpokenAgainstBy.Any(year.Holds))
                .Select(type => (type.Key, Badges: type.CarriedBy.Where(badge => CanSpeakForAType(year, badge, habit))
                    .Select(badge => (Badge: badge, ranks.Of(year, badge).Worth)).ToArray()))
                .Where(type => type.Badges.Length > 0)
                .OrderByDescending(type => type.Badges.Sum(badge => badge.Worth))
                .ThenBy(type => type.Key.ToString(), StringComparer.Ordinal)
                .Select(type => new ChosenType(type.Key, type.Badges.MaxBy(badge => badge.Worth).Badge)).FirstOrDefault()
            ?? new ChosenType(PlayerType2026.WildCard, null);
    }

    private static bool CanSpeakForAType(PlayersYear year, Badge2026 badge, PumbilityHabit habit)
    {
        return year.Holds(badge)
            && (!BigEnoughToNameSomebody.TryGetValue(badge, out var isBigEnough) || isBigEnough(year))
            && (badge != Badge2026.ButDoesItCount || habit.IsClearFor(year))
            && (year.HasDatesOnMostPlays || !AboutDaysAndSessions.Contains(badge))
            && (badge is not (Badge2026.LeftItOnRead or Badge2026.ExitStageBreak) || !KeepsFailingOneChart(year));
    }

    private static bool KeepsFailingOneChart(PlayersYear year)
    {
        return year.Phoenix2.Plays.Where(play => play.IsAFail && play.Chart.IsASingleOrDouble())
            .CountBy(play => play.Chart.Id).Any(chart => chart.Value >= FailsOfASiege);
    }
}

internal sealed record TypeOfPlayer(PlayerType2026 Key, IReadOnlyList<Badge2026> CarriedBy,
    IReadOnlyList<Badge2026> SpokenAgainstBy);

internal sealed record ChosenType(PlayerType2026 Type, Badge2026? Behind);
