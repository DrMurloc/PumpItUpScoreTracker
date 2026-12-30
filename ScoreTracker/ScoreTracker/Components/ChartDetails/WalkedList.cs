using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class WalkedList
{
    private readonly ChartInList[] _charts;
    private readonly string? _folder;

    private int _at;

    private WalkedList(ChartInList[] charts, int at)
    {
        (_charts, _at) = (charts, at);
        _folder = charts.DistinctBy(each => each.Chart.DifficultyDisplay).Count() == 1 ? charts[0].Chart.DifficultyDisplay : null;
    }

    public PlaceInList Place => new(_at + 1, _charts.Length, _folder);

    public ChartInList Here => _charts[_at];

    public Song? Previous => Beside(-1)?.Chart.Song;

    public Song? Next => Beside(1)?.Chart.Song;

    public static WalkedList? From(IEnumerable<ChartInList>? list, Guid opened)
    {
        var charts = list?.DistinctBy(each => each.Chart.Id).ToArray() ?? [];
        var at = Array.FindIndex(charts, each => each.Chart.Id == opened);
        return at < 0 || charts.Length < 2 ? null : new WalkedList(charts, at);
    }

    public bool Walk(int by)
    {
        if (Beside(by) == null) return false;
        _at += by;
        return true;
    }

    public void PutIn(Guid chart, RecordedPhoenixScore? best, PeerStanding? standing)
    {
        var at = Array.FindIndex(_charts, each => each.Chart.Id == chart);
        if (at >= 0) _charts[at] = _charts[at] with { Score = best, Standing = standing };
    }

    private ChartInList? Beside(int by) => _charts.ElementAtOrDefault(_at + by);
}
