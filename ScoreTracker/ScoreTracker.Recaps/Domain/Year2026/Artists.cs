using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Artists
{
    public static readonly Artists OfSongs = new("song-artist-aliases.csv");

    public static readonly Artists OfSteps = new("step-artist-aliases.csv");

    private static readonly Regex Aside = new(@"\s+\((?!\s*(?:feat|ft)\b)[^()]*\)", RegexOptions.IgnoreCase);

    private static readonly Regex Between = new(
        @"\s+(?:&|x|×|\+|/|vs\.?)\s+|＆|\s*\(?\b(?:feat|ft|featuring|remixed by|produced\s?by)(?:\.|\b)\s*|\)\s*$",
        RegexOptions.IgnoreCase);

    private readonly ILookup<Name, Name?> _aliases;

    private Artists(string file)
    {
        using var stream = typeof(Artists).Assembly.GetManifestResourceStream(typeof(Artists), file)!;
        using var reader = new StreamReader(stream);
        _aliases = reader.ReadToEnd().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(line => line.Split(','))
            .ToLookup(row => Name.From(row[0]), row => row[1].Length == 0 ? null : (Name?)Name.From(row[1]));
    }

    public IReadOnlyList<Name> Credited(Name credit)
    {
        return (_aliases.Contains(credit) ? new[] { credit } : Parts(credit))
            .SelectMany(part => _aliases.Contains(part) ? _aliases[part] : new Name?[] { part })
            .OfType<Name>().Distinct().ToArray();
    }

    private static IEnumerable<Name> Parts(Name credit)
    {
        return Between.Split(Aside.Replace(credit, string.Empty))
            .Where(part => !string.IsNullOrWhiteSpace(part)).Select(Name.From);
    }
}
