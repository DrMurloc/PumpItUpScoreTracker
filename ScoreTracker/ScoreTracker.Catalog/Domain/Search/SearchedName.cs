namespace ScoreTracker.Catalog.Domain.Search;

internal sealed class SearchedName
{
    private const int LettersToLookInside = 3;

    private readonly string _whole;

    public SearchedName(string name)
    {
        Words = NameLetters.WordsOf(name);
        _whole = string.Concat(Words.Select(word => word.Letters));
    }

    public IReadOnlyList<NameWord> Words { get; }

    public bool Has(string word)
    {
        return Words.Any(each => each.Letters.StartsWith(word, StringComparison.Ordinal)) ||
               (word.Length >= LettersToLookInside && _whole.Contains(word, StringComparison.Ordinal));
    }

    public bool StartsWith(string together)
    {
        return _whole.StartsWith(together, StringComparison.Ordinal);
    }

    public bool Fits(IReadOnlyList<NameWord> words)
    {
        return words.All(word => Has(word.Letters)) || StartsWith(string.Concat(words.Select(word => word.Letters)));
    }
}
