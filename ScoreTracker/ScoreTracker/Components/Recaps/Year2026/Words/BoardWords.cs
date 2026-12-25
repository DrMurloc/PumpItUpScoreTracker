using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class BoardWords
{
    private const double WithoutADecimalFrom = .0995;

    public static string NameOf(this IStringLocalizer<App> L, GroupBoard2026 board)
    {
        return board switch
        {
            GroupBoard2026.BestScores => L["Best scores on the site"],
            GroupBoard2026.FirstPasses => L["First to pass a chart"],
            GroupBoard2026.WorldBoards => L["Names on the world's boards"],
            GroupBoard2026.DaysInARow => L["Days in a row on a pad"],
            GroupBoard2026.PerfectGames => L["Perfect Games per player"],
            GroupBoard2026.HardPasses => L["Passes at 24 and up per player"],
            GroupBoard2026.Songs => L["Songs per player"],
            GroupBoard2026.Days => L["Days on a pad per player"],
            GroupBoard2026.FullSongsAndRemixes => L["Full Songs and Remixes"],
            GroupBoard2026.Hardmode => L["Hardmode"],
            GroupBoard2026.KPop => L["K-Pop"],
            GroupBoard2026.CoOps => L["Recap: Co-op"],
            GroupBoard2026.SkippedCharts => L["Charts the rest of the world skips"],
            GroupBoard2026.NewCharts => L["Always a new chart"],
            GroupBoard2026.Revenge => L["Went back for revenge"],
            GroupBoard2026.OldScoresBeaten => L["Old scores beaten"],
            GroupBoard2026.TitleCharts => L["Title charts"],
            GroupBoard2026.WeeklyCharts => L["Weekly Charts"],
            GroupBoard2026.SongsFromBeforeFiesta => L["Songs from before Fiesta"],
            GroupBoard2026.PlayedTogether => L["Played together"],
            GroupBoard2026.CoOpsPassedTogether => L["Co-ops passed together"],
            _ => throw new ArgumentOutOfRangeException(nameof(board), board, null)
        };
    }

    public static string? MeaningOf(this IStringLocalizer<App> L, GroupBoard2026 board)
    {
        return board switch
        {
            GroupBoard2026.NewCharts => (string)L["Plays that were a first try."],
            GroupBoard2026.Revenge => L["Lost charts tried again another night."],
            GroupBoard2026.OldScoresBeaten => L["Rematches won."],
            GroupBoard2026.WeeklyCharts => L["Weeks made."],
            GroupBoard2026.PlayedTogether => L["Songs danced with somebody else here."],
            _ => null
        };
    }

    public static Sentence FigureOn(this IStringLocalizer<App> L, GroupBoard2026 board, double figure, int coOps)
    {
        var count = (int)figure;
        return board switch
        {
            GroupBoard2026.BestScores or GroupBoard2026.FirstPasses =>
                Counted(count == 1 ? L["{0} chart"] : L["{0} charts"], count),
            GroupBoard2026.WorldBoards => Counted(count == 1 ? L["Recap: {0} board"] : L["{0} boards"], count),
            GroupBoard2026.DaysInARow or GroupBoard2026.Days =>
                Counted(count == 1 ? L["{0} day"] : L["{0} days"], count),
            GroupBoard2026.PerfectGames => Counted(count == 1 ? L["{0} Perfect Game"] : L["{0} Perfect Games"], count),
            GroupBoard2026.HardPasses => Counted(count == 1 ? L["{0} pass"] : L["{0} passes"], count),
            GroupBoard2026.Songs => Counted(count == 1 ? L["{0} song"] : L["{0} songs"], count),
            GroupBoard2026.Hardmode or GroupBoard2026.SkippedCharts => Share(L["{0} of charts"], figure),
            GroupBoard2026.Revenge => Share(L["{0} of lost charts"], figure),
            GroupBoard2026.OldScoresBeaten => Share(L["{0} of rematches"], figure),
            GroupBoard2026.WeeklyCharts => Share(L["{0} of weeks"], figure),
            GroupBoard2026.PlayedTogether => Share(L["Recap: {0} of songs"], figure),
            GroupBoard2026.CoOpsPassedTogether => new Sentence(L["Recap: {0} of {1}"], SaidValue.Drawn(count), coOps),
            _ => Share(L["{0} of plays"], figure)
        };
    }

    private static Sentence Counted(string text, int count)
    {
        return new Sentence(text, SaidValue.Drawn(count));
    }

    private static Sentence Share(string text, double share)
    {
        return new Sentence(text, SaidValue.DrawnPercent(share, share < WithoutADecimalFrom ? 1 : 0));
    }
}
