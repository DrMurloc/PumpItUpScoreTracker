using System.Net;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Examples.ListBar;

public sealed partial class TheWorkingList
{
    private const int Tiles = 15;
    private const int Cards = 6;
    private const int MostSteps = 20;

    private static readonly Choice<string>[] _orders = SampleOrder.Of("PUMBILITY", "Score", "Level", "Length", "Chart");

    private static readonly Column<ChartItem>[] _columns = [new("Length", item => item.Chart.Song.Duration.ToString(@"m\:ss")) { Number = true, SortKey = item => item.Chart.Song.Duration }];

    private static readonly IReadOnlySet<string> _none = new HashSet<string>();

    private static readonly SortBy _usual = new("PUMBILITY", Down: true);

    private static readonly IReadOnlyDictionary<string, (int From, int To)> _seconds = new Dictionary<string, (int, int)> { [SampleFilters.Short] = (0, 119), [SampleFilters.Middling] = (120, 150), [SampleFilters.Long] = (151, 0) };

    private (SampleFilters Filters, SortBy Sort)[] _before = [];

    private SampleFilters _filters = new SampleFilters { Levels = new NumberSpan(20, 23) }.With(SampleFilters.Type, SampleFilters.Singles).With(SampleFilters.Length, SampleFilters.Short);
    private SortBy _sort = _usual;
    private SampleScore[] _found = [];
    private UiDensity _density;
    private int _page = 1;

    protected override void OnInitialized() => _found = _filters.Found;

    private int PerPage => _density == UiDensity.Compact ? Tiles : Cards;

    private int Shown => Math.Min(_found.Length, _page * PerPage);

    private string ShowWords => _found.Length == 0 ? "No charts" : $"Show {SampleFilters.Counted(_found.Length)}";

    private IReadOnlyList<AppliedFilter> Applied => _filters.Applied().Select(filter => filter with { Off = EventCallback.Factory.Create(this, () => Go(_filters.Without(filter.Field!), _sort)) }).ToArray();

    private IReadOnlySet<string> In(string field) => _filters.In(field);

    private Choice<string>[] AnswersTo(string field) => _filters.AnswersTo(field);

    private EventCallback<IReadOnlySet<string>> Picks(string field) => EventCallback.Factory.Create<IReadOnlySet<string>>(this, picked => Go(_filters.With(field, picked), _sort));

    private void PickLevels(NumberSpan levels) => Go(_filters with { Levels = levels }, _sort);

    private void Clear() => Go(new SampleFilters(), _sort);

    private void Reorder(SortBy sort) => Go(_filters, sort);

    private void Go(SampleFilters filters, SortBy sort)
    {
        _before = [.. _before.TakeLast(MostSteps - 1), (_filters, _sort)];
        Show(filters, sort);
    }

    private void GoBack()
    {
        if (_before.Length == 0) return;
        var (filters, sort) = _before[^1];
        _before = _before[..^1];
        Show(filters, sort);
    }

    private void Show(SampleFilters filters, SortBy sort) => (_filters, _sort, _found, _page) = (filters, sort, filters.Found, 1);

    private string Address
    {
        get
        {
            var parts = new List<(string Name, string Value)>();
            if (_filters.Levels != SampleFilters.EveryLevel) parts.AddRange([("LevelMin", $"{_filters.Levels.From}"), ("LevelMax", $"{_filters.Levels.To}")]);
            if (_filters.Letter.Length > 0) parts.Add(("Type", _filters.Letter == "S" ? "Single" : "Double"));
            if (In(SampleFilters.Top) is { Count: 1 } top) parts.Add(("Top50", top.Contains(SampleFilters.InTheTop) ? "In" : "Out"));
            foreach (var (set, name) in new[] { (SampleFilters.Grade, "PhxGrade"), (SampleFilters.Artist, "Artist"), (SampleFilters.Plate, "PhxPlate") })
                if (In(set).Count > 0) parts.Add((name, string.Join(',', In(set).Select(WebUtility.UrlEncode))));
            var lengths = In(SampleFilters.Length).Select(length => _seconds[length]).ToArray();
            if (lengths.Length > 0 && lengths.Min(length => length.From) is > 0 and var least) parts.Add(("DurMin", $"{least}"));
            if (lengths.Length > 0 && lengths.All(length => length.To > 0)) parts.Add(("DurMax", $"{lengths.Max(length => length.To)}"));
            if (_sort != _usual) parts.AddRange([("Sort", _sort.Name), ("Dir", _sort.Down ? "desc" : "asc")]);
            return string.Join('&', parts.Select(part => $"{part.Name}={part.Value}"));
        }
    }
}
