using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed record FoundByName<T>(IReadOnlySet<T> Those, IReadOnlyList<NameWord> Words, string? Meant);

internal static class NameIndex
{
    public static NameIndex<Guid> OfCharts(ChartCatalog catalog, IReadOnlyDictionary<Name, Name> koreanNames, bool withTheStepArtists = true)
    {
        return new NameIndex<Guid>(Names().SelectMany(those => those.Names.Select(name => (name.ToString(),
            those.Charts.Where(chart => chart.On.Any(on => !on.IsGhost)).Select(chart => chart.Id)))));

        IEnumerable<(IEnumerable<Name> Names, IEnumerable<ChartLineage> Charts)> Names()
        {
            foreach (var lineage in catalog.Songs)
            {
                var song = lineage.Song;
                yield return ([song.Name, ..Credited(song.Artist, Artists.WhoMade(song))], lineage.Charts);
                if (koreanNames.TryGetValue(song.Name, out var korean)) yield return ([korean], lineage.Charts);
            }

            foreach (var steps in withTheStepArtists ? catalog.Charts.GroupBy(chart => chart.On[0].StepArtist) : [])
                if (steps.Key is { } credit) yield return (Credited(credit, Artists.WhoStepped(steps.First().On[0])), steps);
        }
    }

    public static NameIndex<Name> OfPeople(IEnumerable<Person> people)
    {
        return new NameIndex<Name>(people.SelectMany(person => person.KnownAs.Select(name => (name, (IEnumerable<Name>)[person.Name]))));
    }

    private static IEnumerable<Name> Credited(Name credit, IEnumerable<Name> people)
    {
        return credit == Artists.NoCredit ? people : people.Append(credit);
    }
}

internal sealed class NameIndex<T> where T : notnull
{
    private const int LettersToComeNear = 4;
    private const int LettersToMissTwo = 7;

    private readonly IReadOnlyList<Entry> _names;
    private readonly ILookup<char, KeyValuePair<string, string>> _words;

    public NameIndex(IEnumerable<(string Name, IEnumerable<T> Those)> names)
    {
        _names = names.GroupBy(name => name.Name, name => name.Those, StringComparer.Ordinal)
            .Select(name => new Entry(new SearchedName(name.Key), name.SelectMany(those => those).ToHashSet())).ToArray();
        _words = _names.SelectMany(name => name.Name.Words.Select(word => (word.Letters, word.Written, name.Those.Count)))
            .GroupBy(word => word.Letters, StringComparer.Ordinal)
            .OrderByDescending(word => word.Sum(each => each.Count)).ThenBy(word => word.Key, StringComparer.Ordinal)
            .Select(word => KeyValuePair.Create(word.Key, word.First().Written)).ToLookup(word => word.Key[0]);
    }

    public FoundByName<T> Find(IReadOnlyList<NameWord> words)
    {
        var asSaid = With(words);
        if (asSaid.Count > 0) return new FoundByName<T>(asSaid, words, null);

        var near = words.Select(Nearest).TakeWhile(word => _names.Any(name => name.Name.Has(word.Letters))).ToArray();
        var meant = near.Length < words.Count || near.SequenceEqual(words) ? asSaid : With(near);
        return meant.Count > 0
            ? new FoundByName<T>(meant, near, string.Join(' ', near.Select(word => word.Written)))
            : new FoundByName<T>(meant, words, null);
    }

    private HashSet<T> With(IReadOnlyList<NameWord> words)
    {
        HashSet<T>? found = null;
        foreach (var word in words.DistinctBy(word => word.Letters))
        {
            if (found?.Count == 0) break;
            var those = _names.Where(name => name.Name.Has(word.Letters)).SelectMany(name => name.Those);
            if (found == null) found = those.ToHashSet();
            else found.IntersectWith(those);
        }

        var together = string.Concat(words.Select(word => word.Letters));
        return (found ?? []).Union(_names.Where(name => name.Name.StartsWith(together))
            .SelectMany(name => name.Those)).ToHashSet();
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

    private sealed record Entry(SearchedName Name, IReadOnlySet<T> Those);
}
