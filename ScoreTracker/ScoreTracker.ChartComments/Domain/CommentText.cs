using System.Text.RegularExpressions;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Translations.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal static partial class CommentText
{
    public const int MaxLength = 500;

    [GeneratedRegex(@"https?://[^\s<>""]+", RegexOptions.IgnoreCase, 100)]
    private static partial Regex UrlPattern();

    private static readonly char[] TrailingNoise = { '.', ',', ';', ':', '!', '?', '"', '\'' };

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var kept = new List<string>(lines.Length);
        foreach (var line in lines)
        {
            var trimmed = line.TrimEnd();
            if (trimmed.Length == 0 && kept.Count > 0 && kept[^1].Length == 0) continue;
            kept.Add(trimmed);
        }

        while (kept.Count > 0 && kept[0].Length == 0) kept.RemoveAt(0);
        while (kept.Count > 0 && kept[^1].Length == 0) kept.RemoveAt(kept.Count - 1);

        return string.Join("\n", kept).Trim();
    }

    public static IReadOnlyList<CommentSpan> Parse(string? text, LinkTrust trust)
    {
        var normalized = Normalize(text);
        if (normalized.Length == 0) return Array.Empty<CommentSpan>();

        var spans = new List<CommentSpan>();
        var lines = normalized.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) spans.Add(CommentSpan.Break);
            AppendLine(lines[i], trust, spans);
        }

        return spans;
    }

    private static void AppendLine(string line, LinkTrust trust, List<CommentSpan> spans)
    {
        var cursor = 0;
        foreach (Match match in UrlPattern().Matches(line))
        {
            var candidate = TrimTrailingNoise(match.Value);
            var uri = LinkTrust.TryParse(candidate);
            if (uri == null) continue;

            if (match.Index > cursor) spans.Add(CommentSpan.OfText(line[cursor..match.Index]));
            spans.Add(CommentSpan.OfLink(candidate, trust.IsTrusted(uri)));
            cursor = match.Index + candidate.Length;
        }

        if (cursor < line.Length) spans.Add(CommentSpan.OfText(line[cursor..]));
    }

    private static string TrimTrailingNoise(string url)
    {
        var end = url.Length;
        while (end > 0)
        {
            var last = url[end - 1];
            if (TrailingNoise.Contains(last)) { end--; continue; }
            if (last == ')' && url.AsSpan(0, end).Count('(') < url.AsSpan(0, end).Count(')')) { end--; continue; }
            break;
        }

        return url[..end];
    }

    private static readonly HashSet<string> TrackingParameters = new(StringComparer.OrdinalIgnoreCase)
        { "fbclid", "gclid", "dclid", "msclkid", "twclid", "ttclid", "igshid", "yclid", "mc_cid", "mc_eid" };

    private static readonly string[] YouTubeHosts = { "youtube.com", "youtu.be" };

    public static string StripTrackingParameters(string normalized)
    {
        return RewriteLinks(normalized, StripTracking);
    }

    public static MarkedCommentText ExtractLinks(string normalized)
    {
        var level = TranslationMarkers.PickLevel(normalized);
        var links = new List<string>();
        var marked = RewriteLinks(normalized, url =>
        {
            links.Add(url);
            return TranslationMarkers.Marker(links.Count, level);
        });

        return new MarkedCommentText(marked, links, level);
    }

    public static IReadOnlyList<string> LinksIn(string normalized)
    {
        var links = new List<string>();
        RewriteLinks(normalized, url =>
        {
            links.Add(url);
            return url;
        });

        return links;
    }

    public static bool LinkSetsMatch(string original, string rendering)
    {
        return new HashSet<string>(LinksIn(original), StringComparer.Ordinal)
            .SetEquals(LinksIn(rendering));
    }

    private static string RewriteLinks(string text, Func<string, string> rewrite)
    {
        var builder = new System.Text.StringBuilder(text.Length);
        var cursor = 0;
        foreach (Match match in UrlPattern().Matches(text))
        {
            var candidate = TrimTrailingNoise(match.Value);
            if (LinkTrust.TryParse(candidate) == null) continue;

            builder.Append(text, cursor, match.Index - cursor);
            builder.Append(rewrite(candidate));
            cursor = match.Index + candidate.Length;
        }

        builder.Append(text, cursor, text.Length - cursor);

        return builder.ToString();
    }

    private static string StripTracking(string url)
    {
        var fragmentAt = url.IndexOf('#');
        var fragment = fragmentAt < 0 ? string.Empty : url[fragmentAt..];
        var beforeFragment = fragmentAt < 0 ? url : url[..fragmentAt];

        var queryAt = beforeFragment.IndexOf('?');
        if (queryAt < 0) return url;

        var host = LinkTrust.TryParse(url)?.Host ?? string.Empty;
        var isYouTube = YouTubeHosts.Any(d =>
            string.Equals(host, d, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));

        var kept = beforeFragment[(queryAt + 1)..]
            .Split('&')
            .Where(parameter =>
            {
                var name = parameter.Split('=', 2)[0];
                return !name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase)
                       && !TrackingParameters.Contains(name)
                       && !(isYouTube && string.Equals(name, "si", StringComparison.OrdinalIgnoreCase));
            })
            .ToArray();

        return kept.Length == 0
            ? beforeFragment[..queryAt] + fragment
            : beforeFragment[..queryAt] + "?" + string.Join("&", kept) + fragment;
    }
}

internal sealed record MarkedCommentText(string Text, IReadOnlyList<string> Links, int MarkerLevel)
{
    public string Substitute(string rendering)
    {
        var result = rendering;
        for (var i = 0; i < Links.Count; i++)
            result = result.Replace(TranslationMarkers.Marker(i + 1, MarkerLevel), Links[i]);

        return result;
    }
}
