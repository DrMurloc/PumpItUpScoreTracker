using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Songs;

internal sealed class SongStory
{
    private readonly List<MixEnum> _away = [];
    private readonly List<SongStoryLine> _lines = [];
    private readonly List<MixEnum> _quiet = [];
    private readonly SongLineage _song;
    private MixEnum? _before;

    private SongStory(SongLineage song)
    {
        _song = song;
    }

    public static IReadOnlyList<SongStoryLine> Of(SongLineage song, IReadOnlyCollection<MixEnum> withSongs)
    {
        var (story, had) = (new SongStory(song), song.GetMixes());
        foreach (var mix in withSongs.Where(mix => had.Contains(mix) || IsBetween(mix, had)).OrderBy(mix => mix.DisplayOrder()))
            if (had.Contains(mix)) story.Tell(mix, had[0]);
            else story._away.Add(mix);
        story.TellTheQuietOnes();
        return story._lines;
    }

    private static bool IsBetween(MixEnum mix, IReadOnlyList<MixEnum> had)
    {
        return !mix.IsBesideTheMainLine() && mix.DisplayOrder() > had[0].DisplayOrder() &&
               mix.DisplayOrder() < had[^1].DisplayOrder();
    }

    private void Tell(MixEnum mix, MixEnum first)
    {
        var events = EventsOn(mix, first).Where(each => each.Charts.Count > 0).ToArray();
        if (!mix.IsBesideTheMainLine())
        {
            if (_away.Count > 0)
            {
                TellTheQuietOnes();
                _lines.Add(new SongStoryLine(_away.ToArray(), false, []));
                _away.Clear();
            }

            _before = mix;
        }

        if (events.Length == 0)
        {
            _quiet.Add(mix);
            return;
        }

        TellTheQuietOnes();
        _lines.Add(new SongStoryLine([mix], true, events));
    }

    private void TellTheQuietOnes()
    {
        if (_quiet.Count == 0) return;
        _lines.Add(new SongStoryLine(_quiet.ToArray(), true, []));
        _quiet.Clear();
    }

    private IEnumerable<SongStoryEvent> EventsOn(MixEnum mix, MixEnum first)
    {
        var isBeside = mix.IsBesideTheMainLine();
        var here = _song.Charts.Where(chart => chart.In(mix) != null).ToArray();
        yield return Event(mix == first ? SongEvent.ArrivesWith : SongEvent.New, mix, here.Where(chart => chart.On[0].Mix == mix));
        if (isBeside) yield break;

        var wereThere = here.Where(chart => chart.On[0].Mix != mix)
            .Select(chart => (Chart: chart, Before: LastBefore(mix, chart))).ToArray();
        yield return Event(SongEvent.Joins, mix, wereThere.Where(chart => chart.Before == null).Select(chart => chart.Chart));
        yield return Event(_away.Count > 0 ? SongEvent.BackAfterABreak : SongEvent.Back, mix,
            wereThere.Where(chart => chart.Before != null && chart.Before.Mix != _before).Select(chart => chart.Chart));

        var moved = wereThere.Where(chart => chart.Before != null && IsAnotherLevel(chart.Before, chart.Chart.In(mix)!))
            .Select(chart => new ChartInAStory(chart.Chart.In(mix)!, chart.Before)).ToArray();
        if (mix.HasTheOldScale()) yield return InOrder(SongEvent.Rerated, moved);
        else
        {
            var onOneScale = moved.Where(chart => !chart.Before!.Mix.HasTheOldScale()).ToArray();
            yield return InOrder(SongEvent.NewScale, moved.Except(onOneScale));
            yield return InOrder(SongEvent.Uprated, onOneScale.Where(chart => chart.Chart.Level > chart.Before!.Level));
            yield return InOrder(SongEvent.Downrated, onOneScale.Where(chart => chart.Chart.Level < chart.Before!.Level));
        }

        if (_before is { } before)
            yield return Event(SongEvent.Gone, before, _song.Charts.Where(chart => chart.In(before) != null && chart.In(mix) == null));
    }

    private static Chart? LastBefore(MixEnum mix, ChartLineage chart)
    {
        return chart.On.LastOrDefault(on => !on.Mix.IsBesideTheMainLine() && on.Mix.DisplayOrder() < mix.DisplayOrder());
    }

    private static bool IsAnotherLevel(Chart before, Chart now)
    {
        return before.Type != ChartType.CoOp && (before.Mix.HasTheOldScale() != now.Mix.HasTheOldScale() ||
                                                 before.Slot != now.Slot || before.Level != now.Level);
    }

    private static SongStoryEvent Event(SongEvent what, MixEnum mix, IEnumerable<ChartLineage> charts)
    {
        return InOrder(what, charts.Select(chart => new ChartInAStory(chart.In(mix)!)));
    }

    private static SongStoryEvent InOrder(SongEvent what, IEnumerable<ChartInAStory> charts)
    {
        return new SongStoryEvent(what, charts.InTheSongsOrder(chart => chart.Chart).ToArray());
    }
}
