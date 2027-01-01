using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Mixes;

internal sealed record ComparedChart(ChartLineage Life, Chart? Was, Chart? Now)
{
    public bool IsFromBefore { get; init; }

    public Guid Song => Life.SongId;

    public Chart Shown => Now ?? Was!;

    public int? Levels => Was != null && Now != null ? LevelChange.Between(Was, Now) : null;

    public int? Notes => Was?.NoteCount > 0 && Now?.NoteCount > 0 ? Now.NoteCount - Was.NoteCount : null;
}

internal sealed class MixComparison
{
    private readonly ComparedChart[] _charts;
    private readonly Dictionary<MixChange, IReadOnlyList<ComparedChart>> _kinds = [];
    private readonly HashSet<Guid> _songsHere;
    private readonly HashSet<Guid> _songsThere;

    public MixComparison(ChartCatalog catalog, MixEnum from, MixEnum to)
    {
        (From, To) = (from, to);
        var oldest = Math.Min(from.DisplayOrder(), to.DisplayOrder());
        var all = catalog.Charts.Select(chart => new ComparedChart(chart, On(chart, from), On(chart, to))
        {
            IsFromBefore = chart.On.Any(on => !on.IsGhost && !on.Mix.IsBesideTheMainLine() && on.Mix.DisplayOrder() < oldest)
        }).ToArray();
        _charts = all.Where(chart => chart.Was != null || chart.Now != null).ToArray();
        _songsThere = _charts.Where(chart => chart.Was != null).Select(chart => chart.Song).ToHashSet();
        _songsHere = _charts.Where(chart => chart.Now != null).Select(chart => chart.Song).ToHashSet();

        var stayed = _charts.Where(chart => chart.Was != null && chart.Now != null).ToArray();
        var came = _charts.Where(chart => chart.Was == null).ToLookup(chart => chart.IsFromBefore);
        var songsFromBefore = all.Where(chart => chart.IsFromBefore).Select(chart => chart.Song).ToHashSet();
        var arrived = came[false].ToLookup(chart => _songsThere.Contains(chart.Song) || songsFromBefore.Contains(chart.Song));
        if (AreOnOneScale)
        {
            _kinds[MixChange.Uprated] = stayed.Where(chart => chart.Levels > 0).ToArray();
            _kinds[MixChange.Downrated] = stayed.Where(chart => chart.Levels < 0).ToArray();
        }

        _kinds[MixChange.NewSongs] = arrived[false].ToArray();
        _kinds[MixChange.NewCharts] = arrived[true].ToArray();
        _kinds[MixChange.Back] = came[true].ToArray();
        _kinds[MixChange.Left] = _charts.Where(chart => chart.Now == null).ToArray();
        if (stayed.Any(chart => chart.Notes != null)) _kinds[MixChange.Restepped] = stayed.Where(chart => chart.Notes is not (null or 0)).ToArray();
        NotesNobodyKnows = stayed.Count(chart => chart.Notes == null);
    }

    public MixEnum From { get; }

    public MixEnum To { get; }

    public bool AreOnOneScale => LevelChange.AreOnOneScale(From, To);

    public int NotesNobodyKnows { get; }

    public IReadOnlyDictionary<MixChange, int> Counts => _kinds.ToDictionary(kind => kind.Key,
        kind => kind.Key == MixChange.NewSongs ? kind.Value.DistinctBy(chart => chart.Song).Count() : kind.Value.Count);

    public IReadOnlyList<ComparedChart> Of(MixChange kind)
    {
        return _kinds.GetValueOrDefault(kind, []);
    }

    public bool IsAWholeSong(MixChange kind, ComparedChart chart)
    {
        return kind switch
        {
            MixChange.NewSongs => true,
            MixChange.Back => !_songsThere.Contains(chart.Song),
            MixChange.Left => !_songsHere.Contains(chart.Song),
            _ => false
        };
    }

    public ChartsInTheList? InTheChartList(MixChange kind)
    {
        return kind switch
        {
            MixChange.Uprated => ThatSay(PqlLife.Uprated, kind),
            MixChange.Downrated => ThatSay(PqlLife.Downrated, kind),
            MixChange.Back => ThatSay(PqlLife.Back, kind),
            MixChange.NewSongs or MixChange.NewCharts => new ChartsInTheList(To, $"{PqlFields.OnMix} <> {Named(From)}", _charts.Count(chart => chart.Was == null)),
            MixChange.Left => new ChartsInTheList(From, $"{PqlFields.OnMix} <> {Named(To)}", Of(kind).Count),
            _ => null
        };
    }

    private ChartsInTheList? ThatSay(string change, MixChange kind)
    {
        var (those, filter) = (Of(kind).Select(chart => chart.Life.Id).ToHashSet(), $"{PqlFields.Change} = {PqlText.Quote(change)}");
        var found = _charts.Where(chart => chart.Now is { } now && PqlLife.ChangesOf(now, chart.Life.On.Where(on => !on.IsGhost).ToArray())?.Contains(change) == true).ToArray();
        if (AreThose(found)) return new ChartsInTheList(To, filter, those.Count);
        return AreThose(found.Where(chart => chart.Was != null)) ? new ChartsInTheList(To, $"{filter} and {PqlFields.OnMix} = {Named(From)}", those.Count) : null;

        bool AreThose(IEnumerable<ComparedChart> some)
        {
            return those.SetEquals(some.Select(chart => chart.Life.Id));
        }
    }

    private static Chart? On(ChartLineage chart, MixEnum mix)
    {
        return chart.In(mix) is { IsGhost: false } there ? there : null;
    }

    private static string Named(MixEnum mix)
    {
        return PqlText.Quote(PqlFields.MixNames[mix]);
    }
}
