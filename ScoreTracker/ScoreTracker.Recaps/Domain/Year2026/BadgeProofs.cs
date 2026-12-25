using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class BadgeProofs
{
    private const int LevelsBelowTheirOwn = 2;
    private const int WeekdaysTold = 2;
    private const int DaysOfAWeekday = 2;

    private static readonly IReadOnlyDictionary<Badge2026, Func<PlayersYear, MostPeople, BadgeProof?>> All =
        new Dictionary<Badge2026, Func<PlayersYear, MostPeople, BadgeProof?>>
        {
            [Badge2026.PumpMashter] = (year, _) => HowTheyHit.TimesTheUsual(year) is var (bads, misses)
                ? new BadgeProof.PumpMashter(bads, misses)
                : null,
            [Badge2026.LeftItOnRead] = (year, _) => HowTheyHit.MissesAmongTheSlips(year) is var (own, others)
                ? new BadgeProof.LeftItOnRead(own, others)
                : null,
            [Badge2026.ItsCalledGreatForAReason] = (year, _) => HowTheyHit.GreatsAmongTheSlips(year) is var (own, others)
                ? new BadgeProof.ItsCalledGreatForAReason(own, others)
                : null,
            [Badge2026.SightreadOrSecretPractice] = (year, _) => HowTheyHit
                .PointsAboveOthers(year.Phoenix2, year.Person, year.Crowd.HardFirstPasses) is { } points
                ? new BadgeProof.SightreadOrSecretPractice((int)Math.Round(points))
                : null,
            [Badge2026.RoughGameGoodTime] = (year, _) => TheUsualGradeOfAHardPass(year) is { } grade
                ? new BadgeProof.RoughGameGoodTime(grade)
                : null,
            [Badge2026.GoesDownSwinging] = (year, _) => new BadgeProof.GoesDownSwinging(
                JudgedRuns.LostRunsOf(year.Phoenix2).Count, year.ValueOf(Badge2026.GoesDownSwinging)),
            [Badge2026.EyesBiggerThanYourFeet] = Counted(HowTheyHit.Fails,
                share => new BadgeProof.EyesBiggerThanYourFeet(share.Part, share.All)),
            [Badge2026.IfAtFirstYouDontSss] = (year, _) => new BadgeProof.IfAtFirstYouDontSss(HowTheyHit.Stops(year).Part,
                HowTheyHit.TheGoalOfTheStops(year)),
            [Badge2026.ExitStageBreak] = Counted(HowTheyHit.WalkOffs,
                share => new BadgeProof.ExitStageBreak(share.Part, share.All)),

            [Badge2026.DoYouWorkHere] = (year, _) => OwnDays.Of(year.Player) is var days
                ? new BadgeProof.DoYouWorkHere(days.Played.Count, days.All)
                : null,
            [Badge2026.CantItsThursday] = (year, _) => new BadgeProof.CantItsThursday(TheirWeekdays(OwnDays.Of(year.Player))),
            [Badge2026.AWildNameAppeared] = (year, _) =>
                new BadgeProof.AWildNameAppeared(OwnDays.Of(year.Player).Waits().Max()),
            [Badge2026.JustOneCredit] = (year, _) => new BadgeProof.JustOneCredit(
                (int)year.ValueOf(Badge2026.JustOneCredit),
                (int)Math.Round(Middle.Of(year.Phoenix2.Sessions.Select(session => (double)session.Count)))),
            [Badge2026.SirWereClosing] = (year, _) => new BadgeProof.SirWereClosing(
                (int)year.ValueOf(Badge2026.SirWereClosing), (int)WhenTheyPlay.MinutesOfEachSession(year).Max()),
            [Badge2026.StretchFirst] = (year, _) => new BadgeProof.StretchFirst(year.ValueOf(Badge2026.StretchFirst)),
            [Badge2026.TheNationalAnthem] = (year, _) => WhenTheyPlay.TheOpeningSong(year) is var (song, sessions)
                ? new BadgeProof.TheNationalAnthem(year.Crowd.Charts.AChartOf(song).Id, sessions.Part, sessions.All)
                : null,

            [Badge2026.BestTwoOutOfThree] = AgainstMostPeople(Badge2026.BestTwoOutOfThree, (_, share, most) =>
                new BadgeProof.BestTwoOutOfThree(share.Part, share.All, most)),
            [Badge2026.ThatOneDidntCount] = AgainstMostPeople(Badge2026.ThatOneDidntCount, (_, share, most) =>
                new BadgeProof.ThatOneDidntCount(share.Part, share.All, most)),
            [Badge2026.TheUsualPlease] = (year, _) => new BadgeProof.TheUsualPlease(year.ValueOf(Badge2026.TheUsualPlease)),
            [Badge2026.NoSecondDates] = (year, _) => new BadgeProof.NoSecondDates(WhatTheyPlayNext.ChartsNewOnBothGames(year).Value),
            [Badge2026.ThisIsntOver] = Counted(WhatTheyPlayNext.GoingBackToChartsThatWon,
                share => new BadgeProof.ThisIsntOver(share.Part, share.All)),

            [Badge2026.NewSongSmell] = AgainstMostPeople(Badge2026.NewSongSmell, (year, share, most) =>
                new BadgeProof.NewSongSmell(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.BanYaRaisedYouRight] = AgainstMostPeople(Badge2026.BanYaRaisedYouRight, (year, share, most) =>
                new BadgeProof.BanYaRaisedYouRight(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.WillDanceForTitles] = AgainstMostPeople(Badge2026.WillDanceForTitles, (year, share, most) =>
                new BadgeProof.WillDanceForTitles(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.MainDancer] = AgainstMostPeople(Badge2026.MainDancer, (year, share, most) =>
                new BadgeProof.MainDancer(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.PlacesToBe] = AgainstMostPeople(Badge2026.PlacesToBe, (year, share, most) =>
                new BadgeProof.PlacesToBe(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.AreWeThereYet] = AgainstMostPeople(Badge2026.AreWeThereYet, (year, share, most) =>
                new BadgeProof.AreWeThereYet(share.Part, share.All, most, !year.HasDatesOnMostPlays)),
            [Badge2026.WhatsTheOtherPadFor] = Counted(WhatTheyPick.Doubles,
                share => new BadgeProof.WhatsTheOtherPadFor(share.Part, share.All)),
            [Badge2026.IPaidForTheWholeStage] = Counted(WhatTheyPick.Singles,
                share => new BadgeProof.IPaidForTheWholeStage(share.Part, share.All)),
            [Badge2026.WhosGotPlayer2] = Counted(WhatTheyPick.CoOps,
                share => new BadgeProof.WhosGotPlayer2(share.Part, share.All)),
            [Badge2026.OneFolderAtATime] = (year, _) => WhatTheyPick.TheFolderPlayedMost(year) is var (folder, share)
                ? new BadgeProof.OneFolderAtATime(folder.Type, folder.Level, share.Part, share.All)
                : null,
            [Badge2026.TheWholeBuffet] = (year, _) => WhatTheyPick.TheWidestSession(year) is var (type, lowest, highest)
                ? new BadgeProof.TheWholeBuffet(type, lowest, highest)
                : null,
            [Badge2026.ButDoesItCount] = Counted(WhatTheyPick.PlaysThatCouldHaveCounted,
                share => new BadgeProof.ButDoesItCount(share.Part, share.All)),
            [Badge2026.PumbilityNeverHeardOfHer] = Counted(year => WhatTheyPick.PlaysThatCouldHaveCounted(year).TheRest,
                share => new BadgeProof.PumbilityNeverHeardOfHer(share.Part, share.All)),
            [Badge2026.BeforeItWasCool] = AgainstMostPeople(Badge2026.BeforeItWasCool, (_, share, most) =>
                new BadgeProof.BeforeItWasCool(share.Part, share.All, most)),
            [Badge2026.EasyModeIsRightThere] = AgainstMostPeople(Badge2026.EasyModeIsRightThere, (_, share, most) =>
                new BadgeProof.EasyModeIsRightThere(share.Part, share.All, most)),
            [Badge2026.IsItMondayYet] = Counted(WhatTheyPick.WeeksOfTheWeeklyCharts,
                share => new BadgeProof.IsItMondayYet(share.Part, share.All)),
            [Badge2026.FanClubPresident] = (year, _) => WhatTheyPick.TheArtistOf(year) is { } artist
                ? new BadgeProof.FanClubPresident(artist.Artist, artist.TimesTheUsual)
                : null,

            [Badge2026.EverybodysPlayerTwo] = (year, _) =>
                new BadgeProof.EverybodysPlayerTwo((int)year.ValueOf(Badge2026.EverybodysPlayerTwo)),
            [Badge2026.JoinedAtTheBar] = (year, _) => new BadgeProof.JoinedAtTheBar(year.ValueOf(Badge2026.JoinedAtTheBar)),
            [Badge2026.FeetFirst] = (year, _) => WhoTheyPlayWith.ChartsPassedBothWays(year.Player) is var charts
                ? new BadgeProof.FeetFirst(charts.Count, charts.Count(chart => chart.Feet > chart.Hands))
                : null,
            [Badge2026.LookNoFeet] = (year, _) => WhoTheyPlayWith.ChartsPassedBothWays(year.Player) is var charts
                ? new BadgeProof.LookNoFeet(charts.Count, charts.Count(chart => chart.Hands > chart.Feet))
                : null
        };

    public static BadgeProof? ProofOf(this PlayersYear year, Badge2026 badge, MostPeople mostPeople)
    {
        return year.Holds(badge) && All.TryGetValue(badge, out var proof) ? proof(year, mostPeople) : null;
    }

    private static Func<PlayersYear, MostPeople, BadgeProof?> Counted(Func<PlayersYear, Share> shareOf,
        Func<Share, BadgeProof?> proof)
    {
        return (year, _) => proof(shareOf(year));
    }

    private static Func<PlayersYear, MostPeople, BadgeProof?> AgainstMostPeople(Badge2026 badge,
        Func<PlayersYear, Share, double, BadgeProof> proof)
    {
        return (year, mostPeople) => proof(year, MostPeople.Compared[badge](year), mostPeople.On(badge));
    }

    private static PhoenixLetterGrade? TheUsualGradeOfAHardPass(PlayersYear year)
    {
        var scores = year.Phoenix2.Plays.Where(play => play is { IsBroken: false, Score: not null })
            .DistinctBy(pass => pass.Chart.Id)
            .Where(pass => pass.Chart.IsASingleOrDouble() && pass.Chart.Level >= TheirOwnLevel(year, pass.Chart) - LevelsBelowTheirOwn)
            .Select(pass => (double)pass.Score!.Value).ToArray();
        return scores.Length == 0
            ? null
            : PhoenixScore.From((int)Middle.Of(scores)).LetterGradeFor(MixEnum.Phoenix2);
    }

    private static double TheirOwnLevel(PlayersYear year, Chart chart)
    {
        return (chart.Type == ChartType.Single
            ? year.Player.Ratings?.SinglesCompetitiveLevel
            : year.Player.Ratings?.DoublesCompetitiveLevel) ?? 0;
    }

    private static IReadOnlyList<SetDay> TheirWeekdays(OwnDays days)
    {
        return days.Played.GroupBy(day => day.DayOfWeek)
            .OrderByDescending(weekday => weekday.Count()).ThenBy(weekday => ((int)weekday.Key + 6) % 7)
            .Take(WeekdaysTold).Where((weekday, i) => i == 0 || weekday.Count() >= DaysOfAWeekday)
            .Select(weekday => new SetDay(weekday.Count(), days.HowMany(weekday.Key), weekday.Key)).ToArray();
    }
}
