using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public sealed class ListedCharts(IStringLocalizer<App> L, ShownList list, ListNotes notes)
{
    public IReadOnlyList<ChartItem> In(UiDensity look, IEnumerable<ChartSearchResult> charts)
    {
        return charts.Select(result => ItemOf(result, look)).ToArray();
    }

    public static IReadOnlyList<TrailStop> TrailOf(IEnumerable<ChartOnAMix> life)
    {
        return life.Select(on => new TrailStop(on.Mix, on.Level) { Slot = on.Slot, Best = ScoreOf(on.My) }).ToArray();
    }

    public static ScoreEntry? ScoreOf(ChartSearchMyState? best, bool withItsPlate = false)
    {
        return best switch
        {
            null => null,
            { LegacyGrade: { } letter } => new ScoreEntry(letter, isBroken: best.IsBroken),
            _ when best.PhoenixScore is { } score => new ScoreEntry(PhoenixScore.From(score), ResultOf(best, withItsPlate)),
            _ => new ScoreEntry(ResultOf(best, withItsPlate))
        };
    }

    public static string? InkOf(ChartSearchMyState best)
    {
        return best is { IsBroken: false, PhoenixGrade: { } grade } ? $"--score:{ThemeScales.GradeColor(grade)}" : null;
    }

    public static IReadOnlyList<Skill> SkillsOf(ChartSearchResult result, IStringLocalizer<App> L)
    {
        return result.Badges.Select(badge => new Skill(L[badge.DisplayName], IdentityChips.KindOf(badge.Category))).ToArray();
    }

    public static ChartItem ItemOf(Chart chart, IReadOnlyList<ChartOnAMix> life, MixEnum inView, bool isOfSeveral, PlayersCharts? theirs)
    {
        return new ChartItem(chart, chart.Mix)
        {
            Debut = isOfSeveral ? null : chart.OriginalMix, Trail = isOfSeveral ? TrailOf(life) : null, SongHref = chart.Song.PagePath(),
            NamesItsMix = isOfSeveral && chart.Mix != inView, ShowScore = theirs != null, Score = ScoreOf(life.FirstOrDefault(on => on.Mix == chart.Mix)?.My),
            Yours = theirs?.StatesOf(chart.Id) ?? []
        };
    }

    private ChartItem ItemOf(ChartSearchResult result, UiDensity look)
    {
        var (chart, note) = (result.Chart, notes.Of(list.Asked.Sort, result));
        var isByBpm = list.Asked.Sort == ChartSearchSort.Bpm && look == UiDensity.Comfortable;
        return ItemOf(chart, result.Life, list.Mix, list.IsOfSeveral, list.Reader == null ? null : list.Theirs) with
        {
            Score = ScoreOf(result.My),
            Skills = look == UiDensity.Comfortable && !list.IsOfSeveral ? SkillsOf(result, L) : [], ShowCredits = look != UiDensity.Compact, IsSortedByBpm = isByBpm,
            Note = isByBpm ? null : note
        };
    }

    private static ScoreResult ResultOf(ChartSearchMyState best, bool withItsPlate)
    {
        return best.IsBroken ? ScoreResult.Broken : withItsPlate ? best.PhoenixPlate : default(ScoreResult);
    }
}
