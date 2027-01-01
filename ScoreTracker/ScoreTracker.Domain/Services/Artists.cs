using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public sealed partial class Artists
{
    private const int LongestMatchInMilliseconds = 10_000;

    public static readonly Artists OfSongs = new("song-artist-aliases.csv");

    public static readonly Artists OfSteps = new("step-artist-aliases.csv");

    public static readonly Name NoCredit = "Unknown";

    private static readonly IReadOnlyDictionary<Name, Name> CreditsTheCatalogLacks = new Dictionary<Name, Name>
    {
        ["Destr0yer"] = "sakuzyo",
        ["Le Nozze di Figaro ~Celebrazione Remix~"] = "Sr. Lan Belmont",
        ["Lucid Dream"] = "Cosmograph",
        ["PRiMA MATERiA"] = "xi",
        ["Solfeggietto"] = "Fiverwater"
    };

    private readonly ILookup<Name, Name?> _aliases;

    private Artists(string file)
    {
        using var stream = typeof(Artists).Assembly.GetManifestResourceStream(typeof(Artists), file)!;
        using var reader = new StreamReader(stream);
        _aliases = reader.ReadToEnd().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(line => line.Split(','))
            .ToLookup(row => Name.From(row[0]), row => row[1].Length == 0 ? null : (Name?)Name.From(row[1]));
    }

    public static IReadOnlyList<Name> WhoMade(Song song)
    {
        return OfSongs.Credited(song.Artist == NoCredit && CreditsTheCatalogLacks.TryGetValue(song.Name, out var artist)
            ? artist
            : song.Artist);
    }

    public static IReadOnlyList<Name> WhoStepped(Chart chart)
    {
        return chart.StepArtist is { } credit && credit != NoCredit ? OfSteps.Credited(credit) : [];
    }

    public IReadOnlyList<Name> Credited(Name credit)
    {
        return (_aliases.Contains(credit) ? new[] { credit } : Parts(credit))
            .SelectMany(part => _aliases.Contains(part) ? _aliases[part] : new Name?[] { part })
            .OfType<Name>().Distinct().ToArray();
    }

    public IReadOnlyList<(string Words, Name? Person)> Pieces(Name credit)
    {
        var (text, taken) = (credit.ToString(), new List<(int From, int To, Name Person)>());
        foreach (var (words, person) in (_aliases.Contains(credit) ? [credit] : Parts(credit)).SelectMany(NamesIn).OrderByDescending(each => each.Words.Length))
            if (FreePlaceOf(words) is { } from) taken.Add((from, from + words.Length, person));

        var (pieces, at) = (new List<(string, Name?)>(), 0);
        foreach (var (from, to, person) in taken.OrderBy(each => each.From))
        {
            if (from > at) pieces.Add((text[at..from], null));
            pieces.Add((text[from..to], person));
            at = to;
        }

        if (at < text.Length) pieces.Add((text[at..], null));
        return pieces;

        int? FreePlaceOf(string words)
        {
            for (var from = text.IndexOf(words, StringComparison.Ordinal); from >= 0; from = text.IndexOf(words, from + 1, StringComparison.Ordinal))
                if (taken.All(each => from >= each.To || from + words.Length <= each.From)) return from;
            return null;
        }
    }

    private IEnumerable<(string Words, Name Person)> NamesIn(Name part)
    {
        return Credited(part) is [var person] ? [(part, person)] : Credited(part).Select(each => (each.ToString(), each));
    }

    private static IEnumerable<Name> Parts(Name credit)
    {
        return Between().Split(Aside().Replace(credit, string.Empty))
            .Where(part => !string.IsNullOrWhiteSpace(part)).Select(Name.From);
    }

    [GeneratedRegex(@"\s+\((?!\s*(?:feat|ft)\b)[^()]*\)", RegexOptions.IgnoreCase, LongestMatchInMilliseconds)]
    private static partial Regex Aside();

    [GeneratedRegex(
        @"\s+(?:&|x|×|\+|/|vs\.?)\s+|＆|\s*\(?\b(?:feat|ft|featuring|remixed by|produced\s?by)(?:\.|\b)\s*|\)\s*$",
        RegexOptions.IgnoreCase, LongestMatchInMilliseconds)]
    private static partial Regex Between();
}
