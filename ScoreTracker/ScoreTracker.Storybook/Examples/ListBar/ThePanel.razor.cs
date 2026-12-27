using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Examples.ListBar;

public sealed partial class ThePanel
{
    private static readonly NumberSpan _every = new(1, 28);

    private static readonly int[] _atEachLevel = [1, 2, 3, 3, 4, 5, 5, 7, 8, 9, 10, 12, 14, 17, 19, 22, 26, 31, 34, 36, 33, 29, 24, 18, 12, 8, 4, 2];

    private static readonly IReadOnlyDictionary<string, double> _shares = new Dictionary<string, double> { ["EXC"] = .2, ["FEFEMZ"] = .3, ["NIMGO"] = .25, ["SUNNY"] = .25 };

    private static readonly IReadOnlyDictionary<(string Type, string Passed), int> _charts = new Dictionary<(string, string), int>
    {
        [("Singles", "Yes")] = 206, [("Singles", "Not yet")] = 77, [("Doubles", "Yes")] = 266, [("Doubles", "Not yet")] = 103
    };

    private IReadOnlySet<string> _types = new HashSet<string> { "Doubles" };
    private IReadOnlySet<string> _passed = new HashSet<string> { "Not yet" };
    private IReadOnlySet<string> _artists = new HashSet<string> { "SUNNY", "EXC" };
    private NumberSpan _levels = new(21, 24);

    private string Letter => _types.Count == 1 ? _types.Single()[..1] : "";

    private static HashSet<string> Only(string one) => [one];

    private int Found(IReadOnlySet<string> types, IReadOnlySet<string> passed)
    {
        var (from, to) = ((int)_levels.From!, (int)_levels.To);
        var share = (double)_atEachLevel[(from - 1)..to].Sum() / _atEachLevel.Sum() * (_artists.Count == 0 ? 1 : _artists.Sum(artist => _shares[artist]));
        return _charts.Where(each => (types.Count == 0 || types.Contains(each.Key.Type)) && (passed.Count == 0 || passed.Contains(each.Key.Passed))).Sum(each => (int)Math.Round(each.Value * share));
    }

    private void Clear() => (_types, _passed, _artists, _levels) = (new HashSet<string>(), new HashSet<string>(), new HashSet<string>(), _every);

    private static Task<IReadOnlyList<Found<string>>> FindStepArtist(string words, CancellationToken cancel) =>
        Task.FromResult(Closest.Among(_shares.Keys.Select(artist => new Found<string>(artist, FoundKind.Plain, artist)), words));
}
