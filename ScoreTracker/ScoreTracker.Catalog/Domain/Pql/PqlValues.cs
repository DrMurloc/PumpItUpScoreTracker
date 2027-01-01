using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlValues
{
    private const int NotHere = int.MaxValue;

    private static readonly IReadOnlyDictionary<string, string[]> OtherSpellings = new Dictionary<string, string[]>
    {
        ["Single"] = ["Singles"],
        ["Double"] = ["Doubles"],
        ["Co-op"] = ["CoOp", "Co-ops", "CoOps", "Co op", "C"],
        ["Half-Double"] = ["Half-Doubles", "HD", "HDB"],
        ["Single Performance"] = ["Single Performances", "SP"],
        ["Double Performance"] = ["Double Performances", "DP"],
        ["R!SE Vol.1"] = ["RiseVol1", "Rise Vol.1", "Rise Vol 1", "Rise"],
        ["World Music"] = ["World"],
        ["Full Song"] = ["Full Songs", "Full"],
        ["Short Cut"] = ["Short Cuts", "Shortcut"],
        ["Remix"] = ["Remixes"],
        ["Overrated"] = ["1+ Level Easier"],
        ["Underrated"] = ["1+ Level Harder"],
        ["To Do"] = ["ToDo", "To-Do", "To Do list", "Todos"],
        ["Favorites"] = ["Favorite", "Favourites", "Favourite", "Favs"],
        ["PUMBILITY"] = ["Top 50", "Top50"],
        [PqlLife.Uprated] = ["Up", "Harder", "Uprated from"],
        [PqlLife.Downrated] = ["Down", "Easier", "Downrated from"],
        [PqlLife.Back] = ["Came back", "Back again", "Returned", "Revived"],
        ["RG"] = ["Rough Game"],
        ["FG"] = ["Fair Game"],
        ["TG"] = ["Talented Game"],
        ["MG"] = ["Marvelous Game", "Marvellous Game"],
        ["SG"] = ["Superb Game", "No Miss", "NM"],
        ["EG"] = ["Extreme Game"],
        ["UG"] = ["Ultimate Game", "Full Combo", "FC"],
        ["PG"] = ["Perfect Game", "Perfect Games", "PGs"]
    };

    private static readonly IReadOnlyDictionary<string, string[]> LongNamesOfTheMixes = Enum.GetValues<MixEnum>()
        .ToDictionary(mix => mix.GetShortName(), mix => new[] { mix.GetName(), mix.ToString() });

    private readonly Dictionary<string, string> _elsewhere = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _exact = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _loose = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _ranks = new(StringComparer.Ordinal);
    private readonly bool _areVersions;

    public PqlValues(IReadOnlyList<string> all, bool areVersions = false, IEnumerable<string>? elsewhere = null,
        IEnumerable<string>? onTheOthers = null)
    {
        All = all;
        _areVersions = areVersions;
        foreach (var value in all)
            _ranks.TryAdd(value, _ranks.Count);

        var asTyped = all.Concat(onTheOthers ?? []).ToArray();
        foreach (var value in asTyped) _exact.TryAdd(PqlText.Same(value), value);

        var spellings = asTyped.SelectMany(value => Spellings(value).Select(other => (Value: value, Other: other)))
            .ToArray();
        foreach (var (value, other) in spellings) _exact.TryAdd(PqlText.Same(other), value);
        if (!areVersions)
            foreach (var (value, other) in all.Select(value => (value, value)).Concat(spellings))
                _loose.TryAdd(PqlText.Squeeze(other), value);

        foreach (var value in elsewhere ?? [])
        foreach (var said in new[] { PqlText.Same(value), OtherV(PqlText.Same(value)) })
            if (!_exact.ContainsKey(said)) _elsewhere.TryAdd(said, value);

        Said = _exact.Keys.Concat(_elsewhere.Keys)
            .Concat(all.Select(PqlText.Same).SelectMany(name => new[]
                { name.Replace('-', ' '), name.Replace(' ', '-'), name.Replace(" ", "").Replace("-", "") }))
            .Where(said => Find(said) != null)
            .Distinct(StringComparer.Ordinal)
            .OrderByDescending(said => said.Length)
            .ToArray();
    }

    public IReadOnlyList<string> All { get; }

    public IReadOnlyList<string> Said { get; }

    public int RankOf(string value)
    {
        if (_ranks.TryGetValue(value, out var rank)) return rank;
        return _areVersions && VersionStartingWith(PqlText.Same(value)) is { } own ? _ranks[own] : NotHere;
    }

    public bool IsHere(string value)
    {
        return _ranks.ContainsKey(value);
    }

    public bool HasOneLike(string value)
    {
        return RankOf(value) != NotHere;
    }

    public bool IsExact(string said)
    {
        return _exact.ContainsKey(PqlText.Same(said));
    }

    public string? FindExact(string said)
    {
        return _exact.GetValueOrDefault(PqlText.Same(said));
    }

    public string? Find(string said)
    {
        if (_exact.TryGetValue(PqlText.Same(said), out var exact)) return exact;
        return _areVersions
            ? VersionStartingWith(PqlText.Same(said)) ?? _elsewhere.GetValueOrDefault(PqlText.Same(said))
            : _loose.GetValueOrDefault(PqlText.Squeeze(said));
    }

    public PqlValues LookedAtWith(IEnumerable<PqlValues> others)
    {
        return new PqlValues(All, _areVersions, _elsewhere.Values.Distinct(), others.SelectMany(each => each.All));
    }

    public static IEnumerable<string> SpellingsOf(string value)
    {
        return OtherSpellings.GetValueOrDefault(value) ?? LongNamesOfTheMixes.GetValueOrDefault(value, []);
    }

    private IEnumerable<string> Spellings(string value)
    {
        if (!_areVersions) return SpellingsOf(value);
        return [OtherV(PqlText.Same(value))];
    }

    private string? VersionStartingWith(string said)
    {
        if (!FirstTwoNumbers().IsMatch(said)) return null;
        foreach (var start in new[] { said, OtherV(said) })
        {
            var those = All.Where(value => PqlText.Same(value).StartsWith($"{start}.", StringComparison.Ordinal))
                .ToArray();
            if (those.Length > 0) return those.Length == 1 ? those[0] : null;
        }

        return null;
    }

    private static string OtherV(string version)
    {
        return version.StartsWith('v') ? version[1..] : $"v{version}";
    }

    [GeneratedRegex(@"^v?[0-9]+\.[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex FirstTwoNumbers();
}
