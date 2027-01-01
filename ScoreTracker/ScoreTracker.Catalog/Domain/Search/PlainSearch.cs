using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed partial record PlainSearch(IReadOnlyList<NameWord> Words, PqlCondition? Level, string? LevelAsSaid)
{
    private const int MostLetters = 200;

    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    public bool AsksNothing => Words.Count == 0 && Level == null;

    public static PlainSearch Read(string? text, PqlWords words)
    {
        var said = WhatIsRead(text);
        return ALevel().Match(said) is { Success: true } level && LevelOf(level, words) is { } condition
            ? new PlainSearch(NameLetters.WordsOf($"{said[..level.Index]} {said[(level.Index + level.Length)..]}"), condition,
                level.Value.Trim())
            : new PlainSearch(NameLetters.WordsOf(said), null, null);
    }

    public static string WhatIsRead(string? text)
    {
        return text is { Length: > MostLetters } ? text[..MostLetters] : text ?? "";
    }

    private static PqlCondition? LevelOf(Match said, PqlWords words)
    {
        var side = PqlSides.Named(said.Groups["side"].Value);
        var (from, to) = (NumberOf(said, "from"), NumberOf(said, "to"));
        if (!words.SomeMixHas(side) || (said.Groups["other"] is { Success: true } other && PqlSides.Named(other.Value) != side))
            return null;
        if (!new PqlLevel(side, from).Exists || !new PqlLevel(side, to).Exists) return null;
        var up = said.Groups["up"].Success;
        return new PqlCondition(PqlFields.Level, to != null ? PqlOp.Between : up ? PqlOp.AtLeast : PqlOp.Is,
            [to == null ? new PqlValue(At(from)) : new PqlValue(At(Math.Min(from!.Value, to.Value)), At(Math.Max(from.Value, to.Value)))]);

        PqlAtom At(int? number)
        {
            return PqlAtom.Of(new PqlLevel(side, number));
        }
    }

    private static int? NumberOf(Match said, string end)
    {
        return said.Groups[end] is { Success: true } number ? int.Parse(number.Value, CultureInfo.InvariantCulture) : null;
    }

    [GeneratedRegex("""
        (?<=^|\s)
        (?:
          (?<side>singles?|doubles?|hd|sp|dp|(?:another\s?)?(?:normal|hard|crazy|freestyle|nightmare)|another|easy|practice|[sd])
          \s?(?<from>[0-9]{1,2})(?:(?<up>\+)|\s?-\s?(?:(?<other>[sd])?(?<to>[0-9]{1,2}))?)?
        | (?<side>co-?op)(?:\s?[x×]?\s?(?<from>[2-5]))?
        | (?<side>c)(?<from>[2-5])
        )
        (?=\s|$)
        """, Options | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex ALevel();
}
