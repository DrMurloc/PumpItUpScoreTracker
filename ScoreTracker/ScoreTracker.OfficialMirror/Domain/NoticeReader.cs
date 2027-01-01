using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal static partial class NoticeReader
{
    private static readonly IReadOnlyDictionary<string, ChartType> Kinds = new Dictionary<string, ChartType>(StringComparer.OrdinalIgnoreCase)
    {
        ["S"] = ChartType.Single, ["D"] = ChartType.Double, ["HD"] = ChartType.HalfDouble
    };

    private enum Section
    {
        None,
        NewSongs,
        ArcadeCharts
    }

    public static string? VersionIn(string title) => OfPhoenix2().IsMatch(title) && AVersion().Match(title) is { Success: true } version ? version.Groups[1].Value : null;

    public static UpdateNotice Read(IEnumerable<string> lines)
    {
        var (songs, unread, section, promised) = (new List<NoticeSong>(), new List<string>(), Section.None, 0);
        string? channel = null;
        DateOnly? day = null;
        foreach (var line in lines)
        {
            if (Created().Match(line) is { Success: true } created)
                day = DateOnly.ParseExact(created.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            else if (Heading().Match(line) is { Success: true } heading)
            {
                var words = heading.Groups[1].Value;
                section = NewSongs().IsMatch(words) ? Section.NewSongs : ArcadeCharts().IsMatch(words) ? Section.ArcadeCharts : Section.None;
                channel = section == Section.ArcadeCharts && Quoted().Match(words) is { Success: true } quoted ? quoted.Groups[1].Value : null;
                if (section != Section.None && Promised().Match(words) is { Success: true } number) promised += int.Parse(number.Groups[1].Value, CultureInfo.InvariantCulture);
            }
            else if (Title().Match(line) is { Success: true } title)
            {
                if (section == Section.NewSongs) songs.Add(new NoticeSong(NameIn(title.Groups[1].Value)));
                else unread.Add(line);
            }
            else if (section == Section.NewSongs && songs.Count > 0 && Field().Match(line) is { Success: true } field) songs[^1] = With(songs[^1], field.Groups[1].Value, field.Groups[2].Value.Trim());
            else if (section == Section.ArcadeCharts && Channel().Match(line) is { Success: true } named) channel = named.Groups[1].Value;
            else if (section == Section.ArcadeCharts && Bullet().Match(line) is { Success: true } bullet) songs.Add(new NoticeSong(NameIn(bullet.Groups[1].Value)) { Category = channel });
        }

        return new UpdateNotice(day, songs, promised, unread);
    }

    private static NoticeSong With(NoticeSong song, string field, string value)
    {
        switch (field.ToLowerInvariant())
        {
            case "artist": return song with { Artist = value };
            case "bpm": return song with { Bpm = value };
            case "category": return song with { Category = value };
            default:
                var charts = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(written => (Written: written, Chart: ChartIn(written))).ToArray();
                return song with { Charts = charts.Select(each => each.Chart).OfType<UpdateChart>().Distinct().ToArray(), Unread = charts.Where(each => each.Chart == null).Select(each => each.Written).ToArray() };
        }
    }

    private static UpdateChart? ChartIn(string written)
    {
        if (CoOp().Match(written) is { Success: true } coOp) return new UpdateChart(ChartType.CoOp, int.Parse(coOp.Groups[1].Value, CultureInfo.InvariantCulture));
        return ALevel().Match(written) is { Success: true } level ? new UpdateChart(Kinds[level.Groups[1].Value], int.Parse(level.Groups[2].Value, CultureInfo.InvariantCulture)) : null;
    }

    private static string NameIn(string title) => ForWhom().Replace(title, "").Trim();

    [GeneratedRegex(@"\bPHOENIX\s*2\b", RegexOptions.IgnoreCase)]
    private static partial Regex OfPhoenix2();

    [GeneratedRegex(@"\bv\s*(\d+(?:\.\d+)+)", RegexOptions.IgnoreCase)]
    private static partial Regex AVersion();

    [GeneratedRegex(@"^Date Created\s*:\s*(\d{4}-\d{2}-\d{2})", RegexOptions.IgnoreCase)]
    private static partial Regex Created();

    [GeneratedRegex(@"^\d+\.\s*(.+)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^New\b.*\bSongs?\b", RegexOptions.IgnoreCase)]
    private static partial Regex NewSongs();

    [GeneratedRegex("Arcade Charts Added", RegexOptions.IgnoreCase)]
    private static partial Regex ArcadeCharts();

    [GeneratedRegex(@"\((\d+)\s*songs?\)", RegexOptions.IgnoreCase)]
    private static partial Regex Promised();

    [GeneratedRegex("['‘’]([^'‘’]+)['‘’]")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"^\d+\)\s*Title\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex Title();

    [GeneratedRegex(@"^(Artist|BPM|Category|Step charts)\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex Field();

    [GeneratedRegex(@"added to the (.+?) channel in ARCADE MIX", RegexOptions.IgnoreCase)]
    private static partial Regex Channel();

    [GeneratedRegex(@"^-\s*(.+)$")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"\s*-?\s*\(\*?\s*Premium Mode[^)]*\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ForWhom();

    [GeneratedRegex(@"^(HD|S|D)\s*(\d{1,2})$", RegexOptions.IgnoreCase)]
    private static partial Regex ALevel();

    [GeneratedRegex(@"^CO-?OP\s*\(?\s*X?\s*(\d)\s*\)?$", RegexOptions.IgnoreCase)]
    private static partial Regex CoOp();
}
