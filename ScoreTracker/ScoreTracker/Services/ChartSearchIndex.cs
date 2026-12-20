using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public sealed class ChartSearchIndex
{
    private static readonly Regex DifficultyRegex =
        new(@"\s(S|D|C)[0-9]{1,2}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly IReadOnlyDictionary<string, Chart> _byName;

    private ChartSearchIndex(IReadOnlyDictionary<string, Chart> byName)
    {
        _byName = byName;
    }

    public static ChartSearchIndex Empty { get; } =
        new(new Dictionary<string, Chart>(StringComparer.OrdinalIgnoreCase));

    public static ChartSearchIndex Build(IEnumerable<Chart> charts)
    {
        var byName = charts
            .GroupBy(NameOf, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        return new ChartSearchIndex(byName);
    }

    public static string NameOf(Chart chart) => chart.Song.Name + " " + chart.DifficultyDisplay;

    public IReadOnlyDictionary<string, Chart> ByName => _byName;

    public bool TryGet(string name, out Chart chart) => _byName.TryGetValue(name, out chart!);

    public IEnumerable<string> SearchNames(string term) => Matches(term).Select(kv => kv.Key);

    public IEnumerable<Chart> Search(string term) => Matches(term).Select(kv => kv.Value);

    private IEnumerable<KeyValuePair<string, Chart>> Matches(string term)
    {
        term ??= string.Empty;
        ChartType? type = null;
        DifficultyLevel? level = null;
        var difficultyMatch = DifficultyRegex.Match(term);
        if (difficultyMatch.Success &&
            DifficultyLevel.TryParseShortHand(difficultyMatch.Value.Trim(), out var parsedType, out var parsedLevel))
        {
            type = parsedType;
            level = parsedLevel;
            term = term[..difficultyMatch.Index];
        }

        var text = term.Trim();
        return _byName
            .Where(c => type == null || level == null || (c.Value.Type == type && c.Value.Level == level))
            .Where(c => text.Length == 0 || c.Key.Contains(text, StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => text.Length == 0
                ? c.Value.Song.Name.ToString()
                : c.Value.Song.Name == text
                    ? "a" + c.Value.Song.Name
                    : "b" + c.Value.Song.Name)
            .ThenBy(c => c.Value.Type)
            .ThenBy(c => c.Value.Level);
    }
}
