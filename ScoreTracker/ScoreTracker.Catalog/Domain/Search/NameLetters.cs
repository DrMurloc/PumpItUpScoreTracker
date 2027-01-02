using System.Globalization;
using System.Text;

namespace ScoreTracker.Catalog.Domain.Search;

internal readonly record struct NameWord(string Letters, string Written);

internal static class NameLetters
{
    private const char FirstHiragana = 'ぁ';
    private const char LastHiragana = 'ゖ';
    private const int FromHiraganaToKatakana = 'ァ' - FirstHiragana;
    private const char FirstKoreanEnding = '\u11a8';

    private static readonly string[] KoreanEndings =
        "ᄀ ᄁ ᄀᄉ ᄂ ᄂᄌ ᄂᄒ ᄃ ᄅ ᄅᄀ ᄅᄆ ᄅᄇ ᄅᄉ ᄅᄐ ᄅᄑ ᄅᄒ ᄆ ᄇ ᄇᄉ ᄉ ᄊ ᄋ ᄌ ᄎ ᄏ ᄐ ᄑ ᄒ".Split(' ');

    public static IReadOnlyList<NameWord> WordsOf(string text)
    {
        var words = new List<NameWord>();
        var word = new StringBuilder();
        foreach (var letter in Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text)).Normalize().EnumerateRunes())
            if (Rune.IsLetter(letter) || Rune.IsNumber(letter) || (word.Length > 0 && IsAMark(letter))) word.Append(letter.ToString());
            else Finish();
        Finish();
        return words;

        void Finish()
        {
            var written = word.ToString().ToLowerInvariant();
            word.Clear();
            if (Fold(written) is { Length: > 0 } letters) words.Add(new NameWord(letters, written));
        }
    }

    public static string FirstLetterOf(string name)
    {
        return WordsOf(name).Select(word => word.Letters[0]).FirstOrDefault() is var letter && char.IsAsciiLetter(letter) ? $"{char.ToUpperInvariant(letter)}" : "#";
    }

    private static string Fold(string word)
    {
        var folded = new StringBuilder();
        foreach (var letter in word.Replace("œ", "oe").Replace("æ", "ae").Normalize(NormalizationForm.FormKD).EnumerateRunes())
            if (letter.Value is var code and >= FirstKoreanEnding && code - FirstKoreanEnding < KoreanEndings.Length)
                folded.Append(KoreanEndings[code - FirstKoreanEnding]);
            else if (letter.Value is >= FirstHiragana and <= LastHiragana) folded.Append((char)(letter.Value + FromHiraganaToKatakana));
            else if (Rune.IsLetter(letter) || Rune.IsNumber(letter)) folded.Append(Rune.ToLowerInvariant(letter).ToString());
        return folded.ToString();
    }

    private static bool IsAMark(Rune letter)
    {
        return Rune.GetUnicodeCategory(letter) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }
}
