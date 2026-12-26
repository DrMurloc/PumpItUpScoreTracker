using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Structural ratchet for the shipped stylesheets (2026-08-06).
///     <para>
///         A single missing <c>}</c> does not fail a build, does not fail a page, and does not
///         look like anything in review — it silently swallows <b>every rule after it</b> into
///         the unterminated block, which the browser then discards. It was found when
///         <c>.rvl-absent</c> shipped without its closing brace and took the Community Tools
///         secret block with it; nobody noticed until a new page landed further down the file
///         and rendered as unstyled markup.
///     </para>
///     <para>
///         The same applies to an unterminated comment: <c>/*</c> without <c>*/</c> eats the
///         rest of the file. Both are invisible until something downstream breaks, which is
///         exactly what a ratchet is for.
///     </para>
/// </summary>
public sealed class StylesheetStructureTests
{
    [Fact]
    public void EveryShippedStylesheetIsStructurallyBalanced()
    {
        var failures = new List<string>();

        foreach (var file in Stylesheets())
        {
            var (depth, unterminatedComment, openedAt, strayClose) = Scan(SourceTree.ReadAllText(file));

            if (unterminatedComment)
                failures.Add($"{file}: a comment is never closed — every rule after it is dead.");
            if (strayClose > 0)
                failures.Add($"{file}: {strayClose} closing brace(s) with nothing open, first at line {strayClose}.");
            if (depth > 0)
                failures.Add($"{file}: {depth} unclosed brace(s), opened at line(s) " +
                             $"{string.Join(", ", openedAt.Take(5))} — every rule after that point is dead.");
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    ///     A browser keeps one list, for all rules together, of what to restyle when the answer to a
    ///     <c>:has(</c> further left may have changed. One rule that ends in anything at all
    ///     (<c>&gt;*</c>, <c>&gt;:not(.x)</c>) puts every element on that list, so whatever appears on a
    ///     page restyles the whole page, and a slow phone shows it at every key. Such a rule names what
    ///     it ends in.
    /// </summary>
    [Fact]
    public void ARuleThatAsksHasNamesWhatItEndsIn()
    {
        var failures = Stylesheets().SelectMany(file => Selectors(SourceTree.ReadAllText(file)).Where(RestylesAnything)
            .Select(selector => $"{file}: {selector}")).ToArray();

        Assert.True(failures.Length == 0, string.Join(Environment.NewLine, failures));
    }

    [Theory]
    [InlineData(".a:has(.b)>*", true)]
    [InlineData(".a:has(>.b)>:not(.c)", true)]
    [InlineData(".a:has(.b) :is(.c,:first-child)", true)]
    [InlineData(":is(.a:has(.b),.c)>:hover::before", true)]
    [InlineData(".a:has(.b)>.c:not(.d)", false)]
    [InlineData(".a:has(.b) :where(.c,input)::before", false)]
    [InlineData(".a:has(>*)", false)]
    [InlineData(".a>:not(.b)", false)]
    public void AnythingIsWhatHasNoName(string selector, bool restylesAnything)
    {
        Assert.Equal(restylesAnything, RestylesAnything(selector));
    }

    private static bool RestylesAnything(string selector)
    {
        var parts = Split(selector, ' ', '>', '+', '~');
        return string.Concat(parts.SkipLast(1)).Contains(":has(", StringComparison.Ordinal) && !Names(parts[^1]);
    }

    private static bool Names(string part)
    {
        var pseudos = Split(part, ':');
        return part[0] != ':' && pseudos[0] != "*" || pseudos.Any(pseudo =>
            pseudo.Split('(', 2) is ["is" or "where", var any] && Split(any[..^1], ',').All(Names));
    }

    private static IEnumerable<string> Selectors(string css)
    {
        return Uncommented(css).Split('{', '}', ';').Select(text => text.Trim())
            .Where(text => text.Contains(":has(", StringComparison.Ordinal) && text[0] != '@')
            .SelectMany(text => Split(text, ','));
    }

    private static string Uncommented(string css)
    {
        return string.Concat(css.Split("/*").Select((text, at) => at == 0 ? text : text[(text.IndexOf("*/", StringComparison.Ordinal) + 2)..]));
    }

    private static string[] Split(string text, params char[] at)
    {
        var depth = 0;
        var marked = text.Select(c =>
        {
            if (c is '(' or '[') depth++;
            if (c is ')' or ']') depth--;
            return depth == 0 && (at.Contains(c) || at.Contains(' ') && char.IsWhiteSpace(c)) ? '\0' : c;
        });
        return string.Concat(marked).Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    ///     Brace depth outside comments and strings. A naive character count is not enough:
    ///     braces and comment markers legitimately appear inside quoted values (content:, url(),
    ///     font names), and counting those produces a false alarm that trains people to ignore
    ///     this test.
    /// </summary>
    private static (int Depth, bool UnterminatedComment, List<int> OpenedAt, int StrayClose) Scan(string css)
    {
        var depth = 0;
        var line = 1;
        var strayClose = 0;
        var openedAt = new List<int>();
        var inComment = false;
        var quote = '\0';

        for (var i = 0; i < css.Length; i++)
        {
            var c = css[i];
            if (c == '\n') line++;

            if (inComment)
            {
                if (c == '*' && i + 1 < css.Length && css[i + 1] == '/')
                {
                    inComment = false;
                    i++;
                }

                continue;
            }

            if (quote != '\0')
            {
                if (c == '\\') i++;
                else if (c == quote) quote = '\0';
                continue;
            }

            if (c == '/' && i + 1 < css.Length && css[i + 1] == '*')
            {
                inComment = true;
                i++;
            }
            else if (c is '"' or '\'')
            {
                quote = c;
            }
            else if (c == '{')
            {
                depth++;
                openedAt.Add(line);
            }
            else if (c == '}')
            {
                if (depth == 0) strayClose = line;
                else
                {
                    depth--;
                    openedAt.RemoveAt(openedAt.Count - 1);
                }
            }
        }

        return (depth, inComment, openedAt, strayClose);
    }

    private static IEnumerable<string> Stylesheets()
    {
        return UiSource.FilesAnywhere(".css")
            .Where(f => UiSource.Projects.Any(p => f.StartsWith(p + "wwwroot/", StringComparison.Ordinal)))
            .Where(f => !f.EndsWith(".min.css", StringComparison.OrdinalIgnoreCase));
    }
}
