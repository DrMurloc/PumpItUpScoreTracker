using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed class ListNotes(IStringLocalizer<App> L, DateTimeOffset now)
{
    private const string OneDecimal = "0.0";

    public string? Of(ChartSearchSort? sort, ChartSearchResult result)
    {
        var song = result.Chart.Song;
        return sort switch
        {
            ChartSearchSort.ScoringLevel => LevelOf(result) is { } level ? L["Scoring level {0}", level] : L["Charts: Not rated"],
            ChartSearchSort.PassDifficulty => TierOf(result) is { } tier ? L["Pass: {0}", tier] : L["Charts: Not rated"],
            ChartSearchSort.Popularity => Counted(result.ScoreCount, L["{0} player", 1], L["Recap: {0} players", result.ScoreCount.ToString("N0")]),
            ChartSearchSort.DebutEra => CameOut(result.Chart),
            ChartSearchSort.Bpm => SpeedOf(song, toWords: true) is { } speed ? L["BPM {0}", speed] : L["BPM unknown"],
            ChartSearchSort.Nps => NpsOf(result) is { } nps ? L["NPS {0}", nps] : L["NPS unknown"],
            ChartSearchSort.Duration => LengthOf(song) ?? L["Length unknown"],
            ChartSearchSort.MyRecent => result.My?.RecordedOn is { } day ? HowLongAgo(day) : null,
            ChartSearchSort.MixesItStoodOn => Counted(result.Life.Count, L["{0} mix", 1], L["{0} mixes", result.Life.Count]),
            ChartSearchSort.LevelChanges => Counted(result.LevelChanges, L["{0} change", 1], L["{0} changes", result.LevelChanges]),
            _ => null
        };
    }

    public string? InShort(ChartSearchSort? sort, ChartSearchResult result)
    {
        return sort switch
        {
            ChartSearchSort.ScoringLevel => LevelOf(result),
            ChartSearchSort.PassDifficulty => TierOf(result),
            ChartSearchSort.Popularity => result.ScoreCount.ToString("N0"),
            ChartSearchSort.DebutEra => result.Chart.OriginalMix != result.Chart.Mix || result.Chart.Debut is not { } debut
                ? result.Chart.OriginalMix.GetShortName()
                : VersionStampText.Patch(debut) ?? debut.Version,
            ChartSearchSort.Bpm => SpeedOf(result.Chart.Song, toWords: false),
            ChartSearchSort.Nps => NpsOf(result),
            ChartSearchSort.Duration => LengthOf(result.Chart.Song),
            ChartSearchSort.MyGrade => (result.My?.PhoenixScore ?? result.My?.LegacyScore)?.ToString("N0"),
            ChartSearchSort.MixesItStoodOn => result.Life.Count.ToString(),
            ChartSearchSort.LevelChanges => result.LevelChanges.ToString(),
            _ => Of(sort, result)
        };
    }

    public static string? LevelOf(ChartSearchResult result)
    {
        return (result.ScoringLevel ?? result.CommunityVoteRating)?.ToString(OneDecimal);
    }

    public string? TierOf(ChartSearchResult result)
    {
        return result.PassDifficulty is { } tier and not TierListCategory.Unrecorded ? L[ChartSearchCard.CategoryName(tier)] : null;
    }

    public static string? NpsOf(ChartSearchResult result)
    {
        return result.Nps?.ToString(OneDecimal);
    }

    public string? SpeedOf(Song song, bool toWords)
    {
        if (song.Bpm is not { } bpm) return null;
        var (slowest, fastest) = (Whole(bpm.Min), Whole(bpm.Max));
        return slowest == fastest ? Math.Round(bpm.Min, 2, MidpointRounding.AwayFromZero).ToString("0.##")
            : toWords ? L["{0} to {1}", slowest, fastest] : $"{slowest}–{fastest}";
    }

    private static string? LengthOf(Song song)
    {
        return song.Duration > TimeSpan.Zero ? $"{(int)song.Duration.TotalMinutes}:{song.Duration.Seconds:00}" : null;
    }

    private static string? CameOut(Chart chart)
    {
        if (chart.OriginalMix == chart.Mix) return chart.Debut is { } here ? VersionStampText.Short(here) : null;
        var update = chart.Debut is { } there ? VersionStampText.Patch(there) ?? there.ReleaseDate?.ToString("yyyy") : null;
        return update == null ? chart.OriginalMix.GetShortName() : $"{chart.OriginalMix.GetShortName()} · {update}";
    }

    private string HowLongAgo(DateTimeOffset day)
    {
        var days = (now.UtcDateTime.Date - day.UtcDateTime.Date).Days;
        return days <= 0 ? L["Today"] : Counted(days, L["{0} day ago", days], L["{0} days ago", days]);
    }

    private static string Counted(int count, string one, string many)
    {
        return count == 1 ? one : many;
    }

    private static decimal Whole(decimal speed)
    {
        return Math.Round(speed, MidpointRounding.AwayFromZero);
    }
}
