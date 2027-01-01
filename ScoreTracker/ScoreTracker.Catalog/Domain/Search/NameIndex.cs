using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed record ChartsByName(IReadOnlySet<Guid> Charts, string? Meant);

internal sealed class NameIndex
{
    private const int LettersToLookInside = 3;
    private const int LettersToComeNear = 4;
    private const int LettersToMissTwo = 7;

    private readonly IReadOnlyList<Entry> _names;
    private readonly ILookup<char, KeyValuePair<string, string>> _words;

    public NameIndex(ChartCatalog catalog, IReadOnlyDictionary<Name, Name> koreanNames)
    {
        var charts = new Dictionary<string, HashSet<Guid>>(StringComparer.Ordinal);
        foreach (var lineage in catalog.Songs)
        {
            var song = lineage.Charts[0].On[0].Song;
            Add([song.Name, ..Credited(song.Artist, Artists.WhoMade(song))], lineage.Charts);
            if (koreanNames.TryGetValue(song.Name, out var korean)) Add([korean], lineage.Charts);
        }

        foreach (var steps in catalog.Charts.GroupBy(chart => chart.On[0].StepArtist))
            if (steps.Key is { } credit) Add(Credited(credit, Artists.WhoStepped(steps.First().On[0])), steps);

        _names = charts.Select(name => new Entry(NameLetters.WordsOf(name.Key), name.Value)).ToArray();
        _words = _names.SelectMany(name => name.Words.Select(word => (word.Letters, word.Written, name.Charts.Count)))
            .GroupBy(word => word.Letters, StringComparer.Ordinal)
            .OrderByDescending(word => word.Sum(each => each.Count)).ThenBy(word => word.Key, StringComparer.Ordinal)
            .Select(word => KeyValuePair.Create(word.Key, word.First().Written)).ToLookup(word => word.Key[0]);

        void Add(IEnumerable<Name> names, IEnumerable<ChartLineage> those)
        {
            var ids = those.Where(chart => chart.On.Any(on => !on.IsGhost)).Select(chart => chart.Id).ToArray();
            foreach (var name in names)
                if (charts.TryGetValue(name, out var known)) known.UnionWith(ids);
                else charts[name] = ids.ToHashSet();
        }
    }

    public ChartsByName Find(IReadOnlyList<NameWord> words)
    {
        var asSaid = ChartsWith(words);
        if (asSaid.Count > 0) return new ChartsByName(asSaid, null);

        var near = words.Select(Nearest).TakeWhile(word => _names.Any(name => name.Has(word.Letters))).ToArray();
        var meant = near.Length < words.Count || near.SequenceEqual(words) ? asSaid : ChartsWith(near);
        return new ChartsByName(meant, meant.Count > 0 ? string.Join(' ', near.Select(word => word.Written)) : null);
    }

    private static IEnumerable<Name> Credited(Name credit, IEnumerable<Name> people)
    {
        return credit == Artists.NoCredit ? people : people.Append(credit);
    }

    private HashSet<Guid> ChartsWith(IReadOnlyList<NameWord> words)
    {
        HashSet<Guid>? found = null;
        foreach (var word in words.DistinctBy(word => word.Letters))
        {
            if (found?.Count == 0) break;
            var those = _names.Where(name => name.Has(word.Letters)).SelectMany(name => name.Charts);
            if (found == null) found = those.ToHashSet();
            else found.IntersectWith(those);
        }

        var together = string.Concat(words.Select(word => word.Letters));
        return (found ?? []).Union(_names.Where(name => name.Whole.StartsWith(together, StringComparison.Ordinal))
            .SelectMany(name => name.Charts)).ToHashSet();
    }

    private NameWord Nearest(NameWord typed)
    {
        var alike = _words[typed.Letters[0]];
        if (typed.Letters.Length < LettersToComeNear || alike.Any(word => word.Key.StartsWith(typed.Letters, StringComparison.Ordinal)))
            return typed;
        var most = typed.Letters.Length < LettersToMissTwo ? 1 : 2;
        return alike.Where(word => Math.Abs(word.Key.Length - typed.Letters.Length) <= most)
            .Select(word => (Word: word, Off: LettersOff(typed.Letters, word.Key))).Where(word => word.Off <= most)
            .OrderBy(word => word.Off).Select(word => new NameWord(word.Word.Key, word.Word.Value)).FirstOrDefault(typed);
    }

    private static int LettersOff(string typed, string word)
    {
        var (beforeLast, last, current) = (new int[word.Length + 1], new int[word.Length + 1], new int[word.Length + 1]);
        for (var column = 0; column <= word.Length; column++) last[column] = column;
        for (var row = 1; row <= typed.Length; row++)
        {
            current[0] = row;
            for (var column = 1; column <= word.Length; column++)
            {
                var isTheSame = typed[row - 1] == word[column - 1];
                current[column] = Math.Min(Math.Min(last[column], current[column - 1]) + 1, last[column - 1] + (isTheSame ? 0 : 1));
                if (row > 1 && column > 1 && typed[row - 1] == word[column - 2] && typed[row - 2] == word[column - 1])
                    current[column] = Math.Min(current[column], beforeLast[column - 2] + 1);
            }

            (beforeLast, last, current) = (last, current, beforeLast);
        }

        return last[word.Length];
    }

    private sealed class Entry(IReadOnlyList<NameWord> words, IReadOnlySet<Guid> charts)
    {
        public IReadOnlyList<NameWord> Words => words;

        public string Whole { get; } = string.Concat(words.Select(word => word.Letters));

        public IReadOnlySet<Guid> Charts => charts;

        public bool Has(string word)
        {
            return words.Any(each => each.Letters.StartsWith(word, StringComparison.Ordinal)) ||
                   (word.Length >= LettersToLookInside && Whole.Contains(word, StringComparison.Ordinal));
        }
    }
}
