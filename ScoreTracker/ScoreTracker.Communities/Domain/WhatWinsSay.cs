using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Domain;

internal static class WhatWinsSay
{
    public static IReadOnlyList<double> Of(MixEnum mix, IReadOnlyCollection<SignificantWin> wins)
    {
        var sums = new double[Enum.GetValues<ActivityStat>().Length];
        sums[(int)ActivityStat.Played] = 1;
        sums[(int)ActivityStat.Titles] = wins.Count(IsTitle);
        sums[(int)ActivityStat.Folders] = wins.Count(win => win.Kind == WinKind.FolderComplete);
        sums[(int)ActivityStat.Levels] = wins.Count(win => win.Kind == WinKind.PumbilityLevelUp || IsGem(mix, win));
        return sums;
    }

    private static bool IsTitle(SignificantWin win)
    {
        return win.Kind is WinKind.BigTitle or WinKind.RareTitle or WinKind.PumbilityTitleSpan;
    }

    private static bool IsGem(MixEnum mix, SignificantWin win)
    {
        return IsTitle(win) && mix.UsesPhoenix2Pumbility() &&
               PumbilityLadders.For(mix, PumbilityPool.Total).Any(gem => gem.Name.ToString() == win.TitleName);
    }
}
