using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class WinWords
{
    private const string OfAGem = "[P.B] ";

    public static bool Tells(this SignificantWin win, ActivityStat stat)
    {
        return stat switch
        {
            ActivityStat.Played => true,
            ActivityStat.Titles => win.IsTitle(),
            ActivityStat.Folders => win.Kind == WinKind.FolderComplete,
            ActivityStat.Levels => win.Kind == WinKind.PumbilityLevelUp ||
                                   (win.IsTitle() && win.TitleName?.StartsWith(OfAGem, StringComparison.Ordinal) == true),
            _ => false
        };
    }

    public static IconName Picture(this SignificantWin win)
    {
        return win.Kind switch
        {
            WinKind.FolderComplete => IconName.Folder,
            WinKind.FolderProgress => IconName.Popularity,
            WinKind.FolderFirst => IconName.First,
            WinKind.TopPumbility => IconName.Top50,
            WinKind.PeerElite or WinKind.NotablePg => IconName.Graph,
            WinKind.HardmodeBoard or WinKind.HardmodeTitle => IconName.Hardmode,
            _ => IconName.Titles
        };
    }

    public static string? Level(this SignificantWin win, MixEnum mix)
    {
        return win is { Kind: WinKind.PumbilityLevelUp, Rank: { } index } && mix.UsesPhoenix2Pumbility() &&
               Phoenix2PumbilityLevel.FromIndex(mix, index) is { } level &&
               PumbilityLevelChange.LabelFor(level) is { Length: > 0 } label
            ? label
            : null;
    }

    public static string InWords(this SignificantWin win, IStringLocalizer<App> l)
    {
        return win.Kind switch
        {
            WinKind.NotablePg => l["only {0} have PG", Share(win)],
            WinKind.TopPumbility => l["#{0} PUMBILITY", win.Rank ?? 0],
            WinKind.PeerElite => win.Rank == 1 ? l["#1 of all peers"] : l["Communities: Top {0}% of peers", Percent(win)],
            WinKind.FolderFirst => l["{0} pass in this folder", PlaceText.Ordinal(win.Rank ?? 0, l)],
            WinKind.FolderComplete => l["Communities: Cleared {0}", win.Difficulty ?? ""],
            WinKind.FolderProgress => win.Detail == null
                ? l["{0}% of {1}", win.Rank ?? 0, win.Difficulty ?? ""]
                : l["{0} now {1}", win.Difficulty ?? "", win.Detail],
            WinKind.PumbilityLevelUp => l["Level Up"],
            WinKind.HardmodeBoard => l["#{0} on the Hardmode board", win.Rank ?? 0],
            WinKind.HardmodeTitle => l["Hardmode {0}", win.TitleName ?? ""],
            WinKind.PumbilityTitleSpan when win.Detail is { Length: > 0 } from => TitleSpans.Compact(from, win.TitleName ?? ""),
            _ => win.TitleName ?? ""
        };
    }

    private static bool IsTitle(this SignificantWin win)
    {
        return win.Kind is WinKind.BigTitle or WinKind.RareTitle or WinKind.PumbilityTitleSpan;
    }

    private static int Percent(SignificantWin win)
    {
        return Math.Max(1, (int)Math.Ceiling((win.RarityShare ?? 0) * 100));
    }

    private static string Share(SignificantWin win)
    {
        return $"{((win.RarityShare ?? 0) * 100).ToString("0.#", CultureInfo.CurrentCulture)}%";
    }
}
