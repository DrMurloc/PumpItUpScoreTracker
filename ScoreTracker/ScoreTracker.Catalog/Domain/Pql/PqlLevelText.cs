using System.Globalization;
using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly partial record struct PqlLevelText(PqlLevel Level, PqlPlace Place, bool IsNeat)
{
    private const string Sides =
        "half[- ]?doubles?|single[- ]performances?|double[- ]performances?|singles?|doubles?|co[- ]?ops?|hdb?|sp|dp|[sdc]";

    private const string OldNames =
        "another(?:[- ]?(?:normal|hard|crazy|freestyle|nightmare))?|easy|normal|hard|crazy|freestyle|nightmare|practice";

    private const string NeatOldNames =
        "another(?:normal|hard|crazy|freestyle|nightmare)?|easy|normal|hard|crazy|freestyle|nightmare|practice";

    private const string LevelEnd = @"([0-9]{1,2})(?:'?s)?(?![0-9\p{L}_]|[.:][0-9])";

    private const string SideEnd = @"(?![\p{L}\p{N}_])";

    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    public static PqlLevelText? At(string view, int at, bool withOldNames)
    {
        var match = (withOldNames ? ALevelByAnyName() : ALevel()).Match(view, at);
        if (!match.Success) return null;
        var side = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
        return new PqlLevelText(
            new PqlLevel(side == "" ? PqlSide.Either : PqlSides.Named(side),
                int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture)),
            new PqlPlace(at, at + match.Length), ANeatLevel().IsMatch(match.Value));
    }

    public static (PqlSide Side, int End, bool IsNeat)? SideAt(string view, int at, bool withOldNames)
    {
        var match = (withOldNames ? ASideByAnyName() : ASideHere()).Match(view, at);
        return match.Success
            ? (PqlSides.Named(match.Value), at + match.Length, ANeatSide().IsMatch(match.Value))
            : null;
    }

    public static bool IsASide(string word)
    {
        return ASide().IsMatch(word);
    }

    public static bool IsALevelInThePlural(string view, int at)
    {
        return APluralLevel().IsMatch(view, at);
    }

    [GeneratedRegex($@"\G(?:({Sides})(?:\s+for)?\s*(?:[x×]\s*)?|([x×])\s*)?{LevelEnd}", Options)]
    private static partial Regex ALevel();

    [GeneratedRegex($@"\G(?:({OldNames}|{Sides})(?:\s+for)?\s*(?:[x×]\s*)?|([x×])\s*)?{LevelEnd}", Options)]
    private static partial Regex ALevelByAnyName();

    [GeneratedRegex($@"^(?:s|d|hd|sp|dp|coop|{NeatOldNames})?[0-9]{{1,2}}\z", Options)]
    private static partial Regex ANeatLevel();

    [GeneratedRegex($@"\G(?:{Sides}){SideEnd}", Options)]
    private static partial Regex ASideHere();

    [GeneratedRegex($@"\G(?:{OldNames}|{Sides}){SideEnd}", Options)]
    private static partial Regex ASideByAnyName();

    [GeneratedRegex($@"^(?:s|d|coop|{NeatOldNames})\z", Options)]
    private static partial Regex ANeatSide();

    [GeneratedRegex(@"^(?:half-?doubles?|singles?|doubles?|co-?ops?|hdb?|sp|dp|[sdc])\z", Options)]
    private static partial Regex ASide();

    [GeneratedRegex(@"\G[0-9]{1,2}s(?![\p{L}\p{N}])", Options)]
    private static partial Regex APluralLevel();
}
