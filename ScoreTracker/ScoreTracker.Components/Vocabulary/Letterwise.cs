using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace ScoreTracker.Components;

internal sealed class Letterwise
{
    private const int FirstKoreanEnding = 0x11a8;

    private static readonly string[] KoreanEndings =
        "ᄀ ᄁ ᄀᄉ ᄂ ᄂᄌ ᄂᄒ ᄃ ᄅ ᄅᄀ ᄅᄆ ᄅᄇ ᄅᄉ ᄅᄐ ᄅᄑ ᄅᄒ ᄆ ᄇ ᄇᄉ ᄉ ᄊ ᄋ ᄌ ᄎ ᄏ ᄐ ᄑ ᄒ".Split(' ');

    private static readonly ConditionalWeakTable<string, Letterwise> Read = [];

    private readonly bool[] _startsAWord;
    private readonly (int From, int To)[] _places;

    private Letterwise(string text)
    {
        var (letters, starts, places) = (new StringBuilder(), new List<bool>(), new List<(int, int)>());
        var (at, isNext) = (0, true);
        foreach (var rune in text.EnumerateRunes())
        {
            var (from, to) = (at, at += rune.Utf16SequenceLength);
            foreach (var part in rune.IsAscii ? $"{rune}".EnumerateRunes() : rune.ToString().Normalize(NormalizationForm.FormKD).EnumerateRunes())
            {
                if (!Rune.IsLetter(part) && !Rune.IsNumber(part))
                {
                    isNext |= !IsAMark(part);
                    continue;
                }

                foreach (var letter in Plain(part))
                {
                    letters.Append(letter);
                    starts.Add(isNext);
                    places.Add((from, to));
                    isNext = false;
                }
            }
        }

        (Letters, _startsAWord, _places) = (letters.ToString(), [.. starts], [.. places]);
    }

    public string Letters { get; }

    public static Letterwise Of(string text) => Read.GetValue(text, each => new Letterwise(each));

    public Closeness Hold(string letters) => Find(letters).How;

    public (int From, int To)? PlaceOf(string letters) =>
        Find(letters) is { At: >= 0 and var at } ? (_places[at].From, _places[at + letters.Length - 1].To) : null;

    private (Closeness How, int At) Find(string letters)
    {
        var inside = -1;
        for (var at = letters.Length == 0 ? -1 : Letters.IndexOf(letters, StringComparison.Ordinal); at >= 0; at = Letters.IndexOf(letters, at + 1, StringComparison.Ordinal))
        {
            if (_startsAWord[at]) return (at == 0 ? Closeness.StartsTheName : Closeness.StartsAWord, at);
            if (inside < 0 && !_startsAWord.AsSpan(at, letters.Length).Contains(true)) inside = at;
        }

        return (inside < 0 ? Closeness.Not : Closeness.InsideAWord, inside);
    }

    private static string Plain(Rune part) =>
        KoreanEndings.ElementAtOrDefault(part.Value - FirstKoreanEnding) ?? Rune.ToLowerInvariant(part).ToString();

    private static bool IsAMark(Rune part) =>
        Rune.GetUnicodeCategory(part) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
}

internal enum Closeness
{
    StartsTheName,
    StartsAWord,
    InsideAWord,
    InAnyOrder,
    Not
}
