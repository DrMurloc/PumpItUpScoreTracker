using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed partial record ChannelVideo(string Id, string Title, string Description, TimeSpan Length)
{
    private const string AChart = @"(?:SINGLE|DOUBLE|HALF-?\s?DOUBLE|HD|S|D)\s*\d{1,2}|CO-?OP\s*\(?\s*X?\s*\d\s*\)?";

    public bool IsBackground => !IsOfRise && (Background().IsMatch(Title) || Field("Illustrator") != null || Field("Visualizer") != null);

    public bool IsOfAChart => !IsOfRise && !IsBackground && (Charts.Count > 0 || Field("Step Chart") != null);

    public IReadOnlyList<UpdateChart> Charts => ChartsAtTheEnd().Match(Title) is { Success: true } end
        ? Chart().Matches(end.Groups["charts"].Value).Select(Read).Distinct().ToArray()
        : [];

    public string Song => IsBackground ? Field("Title") ?? Background().Replace(Title, "") : ChartsAtTheEnd().Replace(Tag().Replace(Title, ""), "");

    public string? Artist => Field("Artist");

    public string? BpmAsWritten => Field("BPM");

    public PatchVideoRecord Brief => new(Id, Title) { StepArtist = Charts.Count < 2 ? Field("Step Artist") : null, Channel = Channel };

    public string? Channel { get; init; }

    public PatchVideoRecord BriefFor(UpdateChart chart) => Brief with { StepArtist = StepArtistOf(chart) };

    public static Bpm? BpmIn(string? written)
    {
        var speeds = Number().Matches(written ?? "").Select(number => decimal.Parse(number.Value, CultureInfo.InvariantCulture)).Where(speed => speed > 0).ToArray();
        return speeds.Length == 0 ? (Bpm?)null : Bpm.From(speeds.Min(), speeds.Max());
    }

    public string? StepArtistOf(UpdateChart chart)
    {
        var (charts, written) = (Charts, Field("Step Artist"));
        var each = written?.Split('/', StringSplitOptions.TrimEntries) ?? [];
        if (charts.Count < 2 || each.Length < 2) return written;
        return each.Length == charts.Count ? each[charts.ToList().IndexOf(chart)] : null;
    }

    private bool IsOfRise => OfRise().IsMatch(Title);

    private static UpdateChart Read(Match chart)
    {
        var level = int.Parse(chart.Groups["level"].Value, CultureInfo.InvariantCulture);
        return new UpdateChart(char.ToUpperInvariant(chart.Value[0]) switch { 'S' => ChartType.Single, 'H' => ChartType.HalfDouble, 'C' => ChartType.CoOp, _ => ChartType.Double }, level);
    }

    private string? Field(string name)
    {
        return Fields().Matches(Description).FirstOrDefault(field => field.Groups["name"].Value.Equals(name, StringComparison.OrdinalIgnoreCase))?.Groups["value"].Value.Trim() is { Length: > 0 } value ? value : null;
    }

    [GeneratedRegex(@"^\s*\[[^\]]*\bR[I!]SE\b[^\]]*\]", RegexOptions.IgnoreCase)]
    private static partial Regex OfRise();

    [GeneratedRegex(@"^\s*\[[^\]]*\]\s*")]
    private static partial Regex Tag();

    [GeneratedRegex(@"^\s*\[[^\]]*\]\s*BGA\b\s*[:-]?\s*", RegexOptions.IgnoreCase)]
    private static partial Regex Background();

    [GeneratedRegex($@"(?<![\p{{L}}\p{{Nd}}])(?<charts>(?:{AChart})(?:\s*[,/&+]\s*(?:{AChart}))*)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex ChartsAtTheEnd();

    [GeneratedRegex(@"(?:SINGLE|DOUBLE|HALF-?\s?DOUBLE|HD|S|D|CO-?OP)\s*\(?\s*X?\s*(?<level>\d{1,2})", RegexOptions.IgnoreCase)]
    private static partial Regex Chart();

    [GeneratedRegex(@"\d+(?:\.\d+)?")]
    private static partial Regex Number();

    [GeneratedRegex(@"^[^\p{L}\r\n]*(?<name>\p{L}[\p{L} ]*?)[ \t]*:[ \t]*(?<value>[^\r\n]*)", RegexOptions.Multiline)]
    private static partial Regex Fields();
}
