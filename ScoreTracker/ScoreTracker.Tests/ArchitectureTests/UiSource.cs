using System;
using System.Collections.Generic;
using System.Linq;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Where the code that draws the site lives, for every ratchet that reads it. In the host that's three folders,
///     because the rest of it is plumbing. A library the site is drawn with is read whole: a new one gets its line in
///     <see cref="Libraries" />, and <see cref="UiSourceTests" /> fails until it has it.
/// </summary>
internal static class UiSource
{
    public const string Host = "ScoreTracker/ScoreTracker/";

    public static readonly string[] Libraries =
    {
        "ScoreTracker/ScoreTracker.Components/",
        "ScoreTracker/ScoreTracker.Storybook/"
    };

    /// <summary>The host's project and every library's.</summary>
    public static readonly string[] Projects = Libraries.Prepend(Host).ToArray();

    private static readonly string[] DrawnFrom =
        Libraries.Concat(new[] { "Pages/", "Components/", "Shared/" }.Select(folder => Host + folder)).ToArray();

    /// <summary>The files that draw the site, with one of the extensions.</summary>
    public static IReadOnlyList<string> Files(params string[] extensions)
    {
        return Under(DrawnFrom, extensions);
    }

    /// <summary>The files with one of the extensions anywhere in the host or a library.</summary>
    public static IReadOnlyList<string> FilesAnywhere(params string[] extensions)
    {
        return Under(Projects, extensions);
    }

    /// <summary>
    ///     Each open tag of the given element with the line it starts on. The tag ends at the first
    ///     <c>&gt;</c> outside a quoted attribute value — values legitimately carry <c>&gt;</c>
    ///     inside quotes (lambdas), so a bare IndexOf would cut tags short.
    /// </summary>
    public static IEnumerable<(string Tag, int Line)> OpenTags(string text, string open)
    {
        var searchFrom = 0;
        while (true)
        {
            var start = text.IndexOf(open, searchFrom, StringComparison.Ordinal);
            if (start < 0) yield break;

            var end = start + open.Length;
            if (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] != '>' && text[end] != '/')
            {
                searchFrom = end;
                continue;
            }

            var inQuotes = false;
            while (end < text.Length && (inQuotes || text[end] != '>'))
            {
                if (text[end] == '"') inQuotes = !inQuotes;
                end++;
            }

            var line = text.AsSpan(0, start).Count('\n') + 1;
            yield return (text[start..(end < text.Length ? end + 1 : end)], line);
            searchFrom = end;
        }
    }

    private static IReadOnlyList<string> Under(IReadOnlyList<string> folders, IReadOnlyList<string> extensions)
    {
        return SourceTree.Files()
            .Where(f => folders.Any(folder => f.StartsWith(folder, StringComparison.Ordinal)))
            .Where(f => extensions.Any(e => f.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
    }
}
