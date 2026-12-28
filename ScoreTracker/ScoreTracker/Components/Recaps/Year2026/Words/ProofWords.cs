using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using static ScoreTracker.Web.Components.Recaps.Words.SaidValue;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class ProofWords
{
    public const double HardlyAny = .01;

    public static IReadOnlyList<Sentence>? LineOf(this IStringLocalizer<App> L, Proof? proof, OpenedRecap recap)
    {
        return proof switch
        {
            BadgeProof badge => L.LineOf(badge, recap),
            AchievementProof achievement => L.LineOf(achievement, recap),
            _ => null
        };
    }

    public static SaidValue? WhatItsAbout(this OpenedRecap recap, Proof? proof)
    {
        return proof switch
        {
            BadgeProof.TheNationalAnthem p => ChartOf(p.ChartOfTheSongId) is { } chart ? SongOf(chart) : null,
            AchievementProof.TheWholeSongAndDance p => ChartOf(p.ChartOfTheSongId) is { } chart ? SongOf(chart) : null,
            AchievementProof.OnAChart p => ChartOf(p.ChartId) is { } chart ? (SaidValue)chart : null,
            BadgeProof.FanClubPresident p => Artist(p.Artist),
            AchievementProof.FullDiscography p => Artist(p.Artist),
            BadgeProof.OneFolderAtATime p => Level(p.Type, p.Level),
            AchievementProof.Completionist p => Level(p.Type, p.Level),
            AchievementProof.YouKnowPumpItUpDoesntDoLampsRight p => Level(p.Type, p.Level),
            AchievementProof.SpecialSnowflake p => Title(p.Title),
            _ => null
        };

        Chart? ChartOf(Guid id)
        {
            return recap.ChartOn(MixEnum.Phoenix2, id);
        }
    }

    public static IReadOnlyList<Sentence>? LineOf(this IStringLocalizer<App> L, BadgeProof proof, OpenedRecap recap)
    {
        return proof switch
        {
            BadgeProof.CantItsThursday when !recap.IsYours => null,
            BadgeProof.IsItMondayYet weeks when !weeks.TellsItsWeeks() => null,
            BadgeProof.PumpMashter p =>
                One(L["On hard first passes: {0} times the usual Bads, {1} times the usual Misses."],
                    p.TimesTheBads, p.TimesTheMisses),
            BadgeProof.LeftItOnRead p =>
                One(L["When an arrow goes wrong, it's a Miss {0} of the time. Everybody else: {1}."],
                    Percent(p.Misses), Percent(p.EverybodyElse)),
            BadgeProof.ItsCalledGreatForAReason p =>
                One(L["{0} of slips are Greats. Everybody else: {1}."], Percent(p.Greats), Percent(p.EverybodyElse)),
            BadgeProof.SightreadOrSecretPractice p =>
                One(L["First passes on hard charts land {0} points above other people's."], p.PointsAbove),
            BadgeProof.RoughGameGoodTime p => One(L["The usual first pass on a hard chart: {0}."], p.UsualGrade),
            BadgeProof.GoesDownSwinging p =>
                One(L["On {0} lost runs: {1} times the usual Goods and Bads for every Miss."],
                    p.LostRuns, p.TimesTheGoodsAndBads),
            BadgeProof.EyesBiggerThanYourFeet p => One(L["{0} of {1} plays ended in a break."], p.Breaks, p.Plays),
            BadgeProof.IfAtFirstYouDontSss { Goal: { } goal } p =>
                One(L["Stopped {0} runs once the {1} was gone."], Few(p.StoppedRuns), goal),
            BadgeProof.IfAtFirstYouDontSss p => One(L["Stopped {0} runs once the goal was gone."], Few(p.StoppedRuns)),
            BadgeProof.ExitStageBreak p => One(L["Walked off {0} of {1} lost runs."], p.WalkOffs, p.LostRuns),
            BadgeProof.DoYouWorkHere p => One(L["On a pad {0} of {1} days."], p.Days, p.OfDays),
            BadgeProof.CantItsThursday { Days: [var one] } =>
                One(L["On a pad {0} of {1} {2}."], one.Played, one.Of, On(L, one.Day)),
            BadgeProof.CantItsThursday { Days: [var one, var other] } =>
                One(L["On a pad {0} of {1} {2} and {3} of {4} {5}."],
                    one.Played, one.Of, On(L, one.Day), other.Played, other.Of, On(L, other.Day)),
            BadgeProof.AWildNameAppeared p =>
                One(L["The longest wait between two sessions: {0} days."], Few(p.LongestWaitInDays)),
            BadgeProof.JustOneCredit p =>
                One(L["The usual session: {0}, {1} songs."], Time(L, recap, p.UsualMinutes), Few(p.Songs)),
            BadgeProof.SirWereClosing p =>
                One(L["The usual session: {0}. The longest: {1}."],
                    Time(L, recap, p.UsualMinutes), Time(L, recap, p.LongestMinutes)),
            BadgeProof.StretchFirst p => One(L["The first song sits {0} levels below the rest."], p.LevelsBelow),
            BadgeProof.TheNationalAnthem p =>
                OnPhoenix2(recap, p.ChartOfTheSongId, song => One(L["{0} opened {1} of {2} sessions."],
                    SongOf(song), p.Opened, p.Sessions)),
            BadgeProof.BestTwoOutOfThree p =>
                AndMostPeople(L, p.MostPeople, new Sentence(L["After {0} of {1} fails, the same chart again."],
                    p.SameChart, p.Fails)),
            BadgeProof.ThatOneDidntCount p =>
                AndMostPeople(L, p.MostPeople, new Sentence(L["After {0} of {1} passes, the same chart again."],
                    p.SameChart, p.Passes)),
            BadgeProof.TheUsualPlease p => One(L["{0} of plays were old favorites."], Percent(p.OldFavorites)),
            BadgeProof.NoSecondDates p =>
                One(L["{0} of plays were a chart never touched before, on either game."], Percent(p.NewCharts)),
            BadgeProof.ThisIsntOver p =>
                One(L["Went back another day for {0} of the {1} charts that won."], p.WentBack, p.ChartsThatWon),
            BadgeProof.NewSongSmell p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were songs new in Phoenix 2, {2}."]
                    : L["{0} of {1} plays were songs new in Phoenix 2, {2}."], p.NewSongs, p.Plays, p.MostPeople),
            BadgeProof.BanYaRaisedYouRight p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were songs from before Fiesta, {2}."]
                    : L["{0} of {1} plays were songs from before Fiesta, {2}."], p.OldSongs, p.Plays, p.MostPeople),
            BadgeProof.WillDanceForTitles p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were charts that carry a title, {2}."]
                    : L["{0} of {1} plays were charts that carry a title, {2}."], p.TitleCharts, p.Plays, p.MostPeople),
            BadgeProof.MainDancer p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were K-Pop, {2}."]
                    : L["{0} of {1} plays were K-Pop, {2}."], p.KPop, p.Plays, p.MostPeople),
            BadgeProof.PlacesToBe p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were Short Cuts, {2}."]
                    : L["{0} of {1} plays were Short Cuts, {2}."], p.ShortCuts, p.Plays, p.MostPeople),
            BadgeProof.AreWeThereYet p =>
                Share(L, p.OnlyDated ? L["{0} of {1} dated plays were Full Songs or Remixes, {2}."]
                    : L["{0} of {1} plays were Full Songs or Remixes, {2}."], p.LongSongs, p.Plays, p.MostPeople),
            BadgeProof.WhatsTheOtherPadFor { Doubles: 0 } => One(L["Not one doubles play on Phoenix 2."]),
            BadgeProof.WhatsTheOtherPadFor p =>
                One(p.Doubles == 1 ? L["{0} of {1} plays was doubles."] : L["{0} of {1} plays were doubles."],
                    Few(p.Doubles), p.Plays),
            BadgeProof.IPaidForTheWholeStage { Singles: 0 } => One(L["Not one singles play on Phoenix 2."]),
            BadgeProof.IPaidForTheWholeStage p =>
                One(p.Singles == 1 ? L["{0} of {1} plays was singles."] : L["{0} of {1} plays were singles."],
                    Few(p.Singles), p.Plays),
            BadgeProof.WhosGotPlayer2 p => One(L["{0} of {1} plays were co-ops."], p.CoOps, p.Plays),
            BadgeProof.OneFolderAtATime p =>
                One(L["{0}: {1} of its {2} charts."], Level(p.Type, p.Level), p.Charts, p.OfCharts),
            BadgeProof.TheWholeBuffet p =>
                One(L["{0} to {1} in one session."], Level(p.Type, p.Lowest), Level(p.Type, p.Highest)),
            BadgeProof.ButDoesItCount p =>
                One(L["Once the top 50 was full: {0} of {1} plays could have raised PUMBILITY."],
                    p.CouldHaveCounted, p.Plays),
            BadgeProof.PumbilityNeverHeardOfHer p =>
                One(L["Once the top 50 was full: {0} of {1} plays couldn't have raised PUMBILITY. Played anyway."],
                    p.CouldNotHaveCounted, p.Plays),
            BadgeProof.BeforeItWasCool p =>
                Share(L, L["{0} of {1} charts were ones the world skips, {2}."],
                    p.SkippedCharts, p.Charts, p.MostPeople),
            BadgeProof.EasyModeIsRightThere p =>
                Share(L, L["{0} of {1} charts were Hardmode, {2}."], p.HardmodeCharts, p.Charts, p.MostPeople),
            BadgeProof.IsItMondayYet p => One(L["On the Weekly Charts {0} of {1} weeks."], p.Weeks, p.OfWeeks),
            BadgeProof.FanClubPresident p =>
                One(L["Plays {0} {1} times as often as everybody else."], Artist(p.Artist), p.TimesTheUsual),
            BadgeProof.EverybodysPlayerTwo p => One(L["Played together with {0} people."], Few(p.People)),
            BadgeProof.JoinedAtTheBar p =>
                One(L["{0} of plays were together with the same person."], Percent(p.Together)),
            BadgeProof.FeetFirst p =>
                One(L["{0} charts with feet and with hands. The feet won {1}."], p.Charts, p.FeetWon),
            BadgeProof.LookNoFeet p =>
                One(L["{0} charts with feet and with hands. The hands won {1}."], p.Charts, p.HandsWon),
            _ => null
        };
    }

    public static IReadOnlyList<Sentence>? LineOf(this IStringLocalizer<App> L,
        AchievementProof proof, OpenedRecap recap)
    {
        return proof switch
        {
            AchievementProof.IllBeBack p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}, {1} days later."], chart, p.DaysLater)),
            AchievementProof.OneSingleGreat p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}. The rest was Perfect."], chart)),
            AchievementProof.FullDiscography p =>
                One(L["Every {0} song: all {1}."], Artist(p.Artist), Few(p.Songs)),
            AchievementProof.WhatsEveryoneComplainingAbout p =>
                OnPhoenix2(recap, p.ChartId, chart =>
                    One(L["{0}, first try. {1} of {2} others did that."], chart, Few(p.OthersWhoDid), p.Others)),
            AchievementProof.TacoCat p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0} on {1}. Read it backward."], p.Score, chart)),
            AchievementProof.TenNotesFromHome p =>
                OnPhoenix2(recap, p.ChartId, chart =>
                    One(p.NotesLeft == 1
                            ? L["{0}, {1} note from the end."]
                            : L["{0}, {1} notes from the end."],
                        chart, Few(p.NotesLeft))),
            AchievementProof.OkayNowICanGoHome p =>
                OnPhoenix2(recap, p.ChartId, chart =>
                    One(p.Fails == 1
                            ? L["{0}, after {1} fail, as the last song of the night."]
                            : L["{0}, after {1} fails, as the last song of the night."],
                        chart, Few(p.Fails))),
            AchievementProof.TitleHunter p =>
                One(L["{0} of every title in the game."], Percent(p.Titles)),
            AchievementProof.NewShoes p =>
                One(L["{0} old scores replayed in one night, all of them beaten."], Few(p.BeatenScores)),
            AchievementProof.WhatAreYouDoingUpHere p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["Passed {0}, far above the rest."], chart)),
            AchievementProof.StairwayToHeaven p =>
                One(L["Level {0} to {1}, one song at a time."], p.From, p.To),
            AchievementProof.TheLongWayToAMillion p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["A Perfect Game on {0}, on try {1}."], chart, Few(p.Tries))),
            AchievementProof.Completionist p =>
                One(L["{0}: {1} of {2} charts passed."], Level(p.Type, p.Level), p.Passed, p.Charts),
            AchievementProof.HowLowCanYouGo p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["Passed {0} with {1}."], chart, p.Score)),
            AchievementProof.HowIsThatAPass p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}, passed with {1} Misses."], chart, p.Misses)),
            AchievementProof.RoundEleven p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}, after {1} fails."], chart, Few(p.Fails))),
            AchievementProof.SpecialSnowflake p =>
                One(L["Holds {0}. {1} of players do."], Title(p.Title), Percent(p.Players, 1)),
            AchievementProof.TheWholeSongAndDance p =>
                OnPhoenix2(recap, p.ChartOfTheSongId, song => One(L["All {0} charts of {1}."], Few(p.Charts), SongOf(song))),
            AchievementProof.IPlayed1948D29AndAllIGotWasThisLousyBadge =>
                One(L["Pressed start on 1948 D29."]),
            AchievementProof.YouKnowPumpItUpDoesntDoLampsRight p =>
                One(L["Every {0} there is: {1} of {2}."], Level(p.Type, p.Level), p.Passed, p.Charts),
            AchievementProof.NoArrowLeftBehind p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}: {1} Bads, not one Miss."], chart, p.Bads)),
            AchievementProof.FirstThroughTheWall p =>
                OnPhoenix2(recap, p.ChartId, chart =>
                    One(L["First here to pass {0}. {1} had failed it."], chart, Few(p.FailedBefore))),
            AchievementProof.GrandMashter p =>
                One(L["{0} charts at S24 and up, by any means necessary."], p.Charts),
            AchievementProof.BigFeetOrInjuredBack p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0} on {1}, a wall of brackets."], p.Score, chart)),
            AchievementProof.Twinsies p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0} on {1}. So did the person playing along."], p.Score, chart)),
            AchievementProof.SeriouslyLeaveSomeTitlesForTheRestOfUs p =>
                One(L["{0} of every title in the game."], Percent(p.Titles)),
            AchievementProof.PerfectCouple p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["Two Perfect Games at once on {0}."], chart)),
            AchievementProof.NowYouCanPlayTheGame p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["Passed {0}."], chart)),
            AchievementProof.HandHolders =>
                One(L["Passed the Canon D co-op."]),
            AchievementProof.TheFullReportCard =>
                One(L["Passed with every grade, F to SSS+."]),
            AchievementProof.AndStayDown p =>
                OnPhoenix2(recap, p.ChartId, chart => p.Fails == 1
                    ? One(L["{0}: {1}"], chart, new Sentence(L["Passed after {0} fail."], p.Fails))
                    : One(L["{0}, after {1} fails."], chart, Few(p.Fails))),
            AchievementProof.ACoolMillion p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["A Perfect Game on {0}."], chart)),
            AchievementProof.AnyDayNow p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0}: {1} plays, best {2}."], chart, p.Plays, p.Best)),
            AchievementProof.ClearlyHasFriends p =>
                One(L["{0} of the {1} two-player co-ops, passed."], p.CoOps, p.OfCoOps),
            AchievementProof.FriendshipIsMagic p =>
                One(L["{0} of the {1} two-player co-ops, passed."], p.CoOps, p.OfCoOps),
            AchievementProof.TechnicallyNumberOneInTheWorld p =>
                OnPhoenix2(recap, p.ChartId, chart => One(L["{0} in the world on {1}."], Place(1), chart)),
            AchievementProof.TheLastStand p => OnPhoenix2(recap, p.ChartId, chart => One(L["{0}."], chart)),
            AchievementProof.OneSmallStep p => OnPhoenix2(recap, p.ChartId, chart => One(L["{0}."], chart)),
            _ => throw new ArgumentOutOfRangeException(nameof(proof), proof, null)
        };
    }

    public static (Sentence Name, IReadOnlyList<Sentence>? Line) WordsOf(this IStringLocalizer<App> L, PlainProof proof,
        OpenedRecap recap)
    {
        return proof switch
        {
            PlainProof.PlaceInTheWorld p => (new Sentence(L["{0} in the world"], Place(p.Place)),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0}."], chart))),
            PlainProof.HardestPass p => (new Sentence(L["Hardest pass"]),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0}, {1}."], chart, p.Score))),
            PlainProof.BestScore p => (new Sentence(L["Best Score"]),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0} on {1}."], p.Score, chart))),
            PlainProof.AheadOf p =>
                (new Sentence(L["Ahead of {0} people"], p.People), On(recap, p.Mix, p.ChartId, chart => One(L["{0}."],
                    chart))),
            PlainProof.PerfectGame p => (new Sentence(L["A Perfect Game"]),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0}."], chart))),
            PlainProof.PerfectGames p => (new Sentence(L["Perfect Games"]), One(L["{0} of them."], Few(p.Charts))),
            PlainProof.TopScoresOnRise p => (new Sentence(L["Top score here"]),
                One(L["{0} Rise charts."], Few(p.Charts))),
            PlainProof.TopScoreOnRise p => (new Sentence(L["Top score here"]),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0}, {1}."], chart, p.Score))),
            PlainProof.OwesYouOne p => (new Sentence(L["Owes You One"]),
                On(recap, p.Mix, p.ChartId, chart => One(L["{0}. {1} notes, one Miss."], chart, p.Notes))),
            PlainProof.ChartsPassed p => (new Sentence(L["Recap: On the board"]),
                One(p.Charts == 1 ? L["{0} chart passed."] : L["{0} charts passed."], Few(p.Charts))),
            PlainProof.ChartsPassedOnPhoenix p => (new Sentence(L["On record"]),
                One(p.Charts == 1
                        ? L["{0} chart passed on Phoenix."]
                        : L["{0} charts passed on Phoenix."],
                    Few(p.Charts))),
            PlainProof.ChartsPassedOnRise p => (new Sentence(L["On record"]),
                One(p.Charts == 1 ? L["{0} chart passed on Rise."] : L["{0} charts passed on Rise."], Few(p.Charts))),
            _ => throw new ArgumentOutOfRangeException(nameof(proof), proof, null)
        };
    }

    private static IReadOnlyList<Sentence> One(string text, params IReadOnlyList<SaidValue> values)
    {
        return new[] { new Sentence(text, values) };
    }

    private static IReadOnlyList<Sentence>? OnPhoenix2(OpenedRecap recap, Guid chartId,
        Func<Chart, IReadOnlyList<Sentence>> say)
    {
        return On(recap, MixEnum.Phoenix2, chartId, say);
    }

    private static IReadOnlyList<Sentence>? On(OpenedRecap recap, MixEnum mix, Guid chartId,
        Func<Chart, IReadOnlyList<Sentence>> say)
    {
        return recap.ChartOn(mix, chartId) is { } chart ? say(chart) : null;
    }

    private static IReadOnlyList<Sentence> Share(IStringLocalizer<App> L, string text, int count, int of,
        double mostPeople)
    {
        return AndMostPeople(L, mostPeople, new Sentence(text, count, of, Percent((double)count / of)));
    }

    private static IReadOnlyList<Sentence> AndMostPeople(IStringLocalizer<App> L, double mostPeople, Sentence own)
    {
        return new[]
        {
            own, mostPeople < HardlyAny
                ? new Sentence(L["Most people: hardly any."])
                : new Sentence(L["Most people: {0}."], Percent(mostPeople))
        };
    }

    private static SaidValue Time(IStringLocalizer<App> L, OpenedRecap recap, int minutes)
    {
        var (hours, left) = Math.DivRem(minutes, 60);
        return Duration(recap.Words.Time((hours, left) switch
        {
            (0, _) => recap.Words.Say(L["{0} min"], left),
            (_, 0) => recap.Words.Say(L["{0} h"], hours),
            _ => recap.Words.Say(L["{0} h {1} min"], hours, left)
        }));
    }

    private static SaidValue On(IStringLocalizer<App> L, DayOfWeek day)
    {
        return Weekday(day switch
        {
            DayOfWeek.Monday => L["Mondays"],
            DayOfWeek.Tuesday => L["Tuesdays"],
            DayOfWeek.Wednesday => L["Wednesdays"],
            DayOfWeek.Thursday => L["Thursdays"],
            DayOfWeek.Friday => L["Fridays"],
            DayOfWeek.Saturday => L["Saturdays"],
            _ => L["Sundays"]
        });
    }
}
