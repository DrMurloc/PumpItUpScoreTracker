using System.Text;

namespace ScoreTracker.Catalog.Domain;

internal static class StepFileParser
{
    public static StepFileDocument Parse(string text)
    {
        var songTags = new List<KeyValuePair<string, string>>();
        var charts = new List<List<KeyValuePair<string, string>>>();
        List<KeyValuePair<string, string>>? current = null;

        var tags = 0;
        foreach (var (name, value) in ScanTags(text))
        {
            OneStepFile.Allow(++tags, "tags");
            if (name.Equals("NOTEDATA", StringComparison.OrdinalIgnoreCase))
            {
                current = new List<KeyValuePair<string, string>>();
                charts.Add(current);
            }
            else
            {
                (current ?? songTags).Add(new KeyValuePair<string, string>(name.ToUpperInvariant(), value));
            }
        }

        return new StepFileDocument(
            new StepTagBag(songTags),
            charts.Select(c => new StepChartBlock(new StepTagBag(c))).ToArray());
    }

    public static StepChartBlock? SelectChart(StepFileDocument document, string stepsType, int meter)
    {
        return document.Charts.FirstOrDefault(c =>
            string.Equals(c.Tags.Get("STEPSTYPE"), stepsType, StringComparison.OrdinalIgnoreCase) &&
            c.Meter == meter);
    }

    private static IEnumerable<(string Name, string Value)> ScanTags(string text)
    {
        var stripped = StripComments(text);
        var i = 0;
        while (i < stripped.Length)
        {
            var hash = stripped.IndexOf('#', i);
            if (hash < 0) yield break;
            var end = stripped.IndexOf(';', hash + 1);
            if (end < 0) end = stripped.Length;
            var body = stripped.Substring(hash + 1, end - hash - 1);
            var colon = body.IndexOf(':');
            if (colon >= 0)
                yield return (body[..colon].Trim(), body[(colon + 1)..].Trim());
            i = end + 1;
        }
    }

    private static string StripComments(string text)
    {
        var builder = new StringBuilder(text.Length + 1);
        foreach (var range in text.AsSpan().Split('\n'))
        {
            var line = text.AsSpan()[range];
            var comment = line.IndexOf("//");
            builder.Append(comment < 0 ? line : line[..comment]).Append('\n');
        }

        return builder.ToString();
    }
}

internal sealed record StepFileDocument(StepTagBag SongTags, IReadOnlyList<StepChartBlock> Charts);

internal sealed record StepChartBlock(StepTagBag Tags)
{
    public int Meter => int.TryParse(Tags.Get("METER"), out var meter) ? meter : 0;
    public string StepsType => Tags.Get("STEPSTYPE") ?? string.Empty;
}

internal sealed class StepTagBag
{
    private readonly IReadOnlyList<KeyValuePair<string, string>> _tags;

    public StepTagBag(IReadOnlyList<KeyValuePair<string, string>> tags)
    {
        _tags = tags;
    }

    public string? Get(string name)
    {
        for (var i = _tags.Count - 1; i >= 0; i--)
            if (_tags[i].Key.Equals(name, StringComparison.OrdinalIgnoreCase))
                return _tags[i].Value;
        return null;
    }
}
