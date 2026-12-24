using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Types;

public sealed record Bar(double You, double? MostPeople = null, string? Name = null, string? Kind = null)
{
    public double Full { get; init; } = 1;
}

public static class Bars
{
    public static string Long(double part, double full)
    {
        return Invariant($"{part / full * 100:0.0}%");
    }

    public static IReadOnlyList<Bar> Of(BadgeProof proof, IStringLocalizer<App> L)
    {
        return proof switch
        {
            BadgeProof.PumpMashter p =>
                Times(new Bar(p.TimesTheBads, 1, L["Bads"], "bad"), new Bar(p.TimesTheMisses, 1, L["Misses"], "ms")),
            BadgeProof.GoesDownSwinging p => Times(new Bar(p.TimesTheGoodsAndBads, 1)),
            BadgeProof.LeftItOnRead p => [new Bar(p.Misses, p.EverybodyElse)],
            BadgeProof.ItsCalledGreatForAReason p => [new Bar(p.Greats, p.EverybodyElse)],
            BadgeProof.EyesBiggerThanYourFeet p => [Share(p.Breaks, p.Plays)],
            BadgeProof.ExitStageBreak p => [Share(p.WalkOffs, p.LostRuns)],
            BadgeProof.DoYouWorkHere p => [Share(p.Days, p.OfDays)],
            BadgeProof.CantItsThursday { Days: [var day, ..] } => [Share(day.Played, day.Of)],
            BadgeProof.TheNationalAnthem p => [Share(p.Opened, p.Sessions)],
            BadgeProof.BestTwoOutOfThree p => [Share(p.SameChart, p.Fails, p.MostPeople)],
            BadgeProof.ThatOneDidntCount p => [Share(p.SameChart, p.Passes, p.MostPeople)],
            BadgeProof.TheUsualPlease p => [new Bar(p.OldFavorites)],
            BadgeProof.NoSecondDates p => [new Bar(p.NewCharts)],
            BadgeProof.ThisIsntOver p => [Share(p.WentBack, p.ChartsThatWon)],
            BadgeProof.NewSongSmell p => [Share(p.NewSongs, p.Plays, p.MostPeople)],
            BadgeProof.BanYaRaisedYouRight p => [Share(p.OldSongs, p.Plays, p.MostPeople)],
            BadgeProof.WillDanceForTitles p => [Share(p.TitleCharts, p.Plays, p.MostPeople)],
            BadgeProof.MainDancer p => [Share(p.KPop, p.Plays, p.MostPeople)],
            BadgeProof.PlacesToBe p => [Share(p.ShortCuts, p.Plays, p.MostPeople)],
            BadgeProof.AreWeThereYet p => [Share(p.LongSongs, p.Plays, p.MostPeople)],
            BadgeProof.WhatsTheOtherPadFor { Doubles: > 0 } p =>
                [Share(p.Plays - p.Doubles, p.Plays) with { Name = L["Singles"] }],
            BadgeProof.IPaidForTheWholeStage { Singles: > 0 } p =>
                [Share(p.Plays - p.Singles, p.Plays) with { Name = L["Doubles"] }],
            BadgeProof.WhosGotPlayer2 p => [Share(p.CoOps, p.Plays)],
            BadgeProof.OneFolderAtATime p => [Share(p.Charts, p.OfCharts)],
            BadgeProof.ButDoesItCount p => [Share(p.CouldHaveCounted, p.Plays)],
            BadgeProof.PumbilityNeverHeardOfHer p => [Share(p.CouldNotHaveCounted, p.Plays)],
            BadgeProof.BeforeItWasCool p => [Share(p.SkippedCharts, p.Charts, p.MostPeople)],
            BadgeProof.EasyModeIsRightThere p => [Share(p.HardmodeCharts, p.Charts, p.MostPeople)],
            BadgeProof.IsItMondayYet p => [Share(p.Weeks, p.OfWeeks)],
            BadgeProof.JoinedAtTheBar p => [new Bar(p.Together)],
            _ => Array.Empty<Bar>()
        };
    }

    private static Bar Share(int part, int of, double? mostPeople = null)
    {
        return new Bar((double)part / of, mostPeople >= ProofWords.HardlyAny ? mostPeople : null);
    }

    private static IReadOnlyList<Bar> Times(params Bar[] bars)
    {
        var full = Math.Max(1, bars.Max(bar => bar.You));
        return bars.Select(bar => bar with { Full = full }).ToArray();
    }
}
