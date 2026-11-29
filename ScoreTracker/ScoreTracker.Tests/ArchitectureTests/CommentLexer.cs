using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>A comment's span in a file's text, and its kind: line, xmldoc, block, razor or html.</summary>
internal readonly record struct CommentSpan(int Start, int End, string Kind);

/// <summary>
///     Finds the comments in C#, Razor, CSS and JS source, with the rules of the spec-extraction skill's
///     <c>comments.py</c>, which removes them: C# and JS are lexed for strings (verbatim, raw, interpolated and
///     template literals, char and regex literals), so a <c>//</c> inside a string is never a comment; in Razor,
///     <c>@code</c>, <c>@functions</c> and <c>@{ }</c> blocks are read as C#, <c>&lt;script&gt;</c> as JS,
///     <c>&lt;style&gt;</c> as CSS, a Razor comment <c>@* *@</c> counts inside each of those too (Razor reads one
///     anywhere in the file), and a markup line whose text starts with <c>//</c> is a C# comment in a control
///     block. The two must agree on every file; a difference is a bug on one side.
/// </summary>
internal static class CommentLexer
{
    public static readonly string[] KeptDocFolders =
    {
        "ScoreTracker/ScoreTracker/Controllers/", "ScoreTracker/ScoreTracker/Dtos/",
        "ScoreTracker/ScoreTracker/Swagger/", "ScoreTracker/ScoreTracker.Tests/ArchitectureTests/"
    };

    public static readonly string[] Extensions = { ".cs", ".razor", ".cshtml", ".css", ".scss", ".js" };

    private static readonly Regex CodeBlock = new(@"\G@(?:code|functions)\s*\{|\G@\{", RegexOptions.Compiled);

    private static readonly HashSet<char> RegexBefore = new("(,=:[!&|?{};+-*%<>~^");

    private static readonly string[] RegexKeywords =
        { "return", "typeof", "case", "do", "else", "in", "of", "void", "yield", "await" };

    /// <summary>EF migrations, generated files and vendored libraries are never read or edited.</summary>
    public static bool IsExcluded(string path)
    {
        var p = "/" + path.Replace('\\', '/');
        return p.Contains("/Migrations/") || p.EndsWith(".Designer.cs") || p.EndsWith(".g.cs")
               || p.Contains("/wwwroot/lib/") || p.Contains("/bin/") || p.Contains("/obj/");
    }

    public static bool IsSource(string path)
    {
        return Extensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase)) && !IsExcluded(path);
    }

    /// <summary>Every comment in the file.</summary>
    public static IReadOnlyList<CommentSpan> Comments(string path, string text)
    {
        var extension = System.IO.Path.GetExtension(path).ToLowerInvariant();
        switch (extension)
        {
            case ".cs":
                return CSharp(text, 0, false, out _);
            case ".razor":
            case ".cshtml":
                return Razor(text);
            case ".js":
                return Js(text, 0, false, out _);
            case ".css":
                return Css(text, 0, text.Length);
            case ".scss":
                var blocks = Css(text, 0, text.Length);
                var lines = Js(text, 0, false, out _)
                    .Where(s => s.Kind == "line" && !blocks.Any(b => b.Start <= s.Start && s.Start < b.End));
                return blocks.Concat(lines).OrderBy(s => s.Start).ToList();
            default:
                return Array.Empty<CommentSpan>();
        }
    }

    /// <summary>The comments the code must not carry: all of them but Swagger's and the ratchets' XML docs.</summary>
    public static IReadOnlyList<CommentSpan> Forbidden(string path, string text)
    {
        var keepDocs = KeptDocFolders.Any(f => path.Replace('\\', '/').StartsWith(f, StringComparison.Ordinal));
        return Comments(path, text).Where(s => !(keepDocs && s.Kind == "xmldoc")).ToList();
    }

    /// <summary>The text with every comment blanked out, for scans that must never read a comment.</summary>
    public static string WithoutComments(string path, string text)
    {
        var chars = text.ToCharArray();
        foreach (var span in Comments(path, text))
            for (var k = span.Start; k < span.End; k++)
                if (chars[k] != '\n')
                    chars[k] = ' ';
        return new string(chars);
    }

    private static int EndOfLine(string text, int i)
    {
        var j = text.IndexOf('\n', i);
        return j < 0 ? text.Length : j;
    }

    private static List<CommentSpan> CSharp(string text, int i, bool closeBrace, out int end, bool razor = false)
    {
        var n = text.Length;
        var spans = new List<CommentSpan>();
        var depth = 0;
        while (i < n)
        {
            var c = text[i];
            if (razor && RazorCommentEnd(text, i, n) is { } razorEnd)
            {
                spans.Add(new CommentSpan(i, razorEnd, "razor"));
                i = razorEnd;
                continue;
            }

            if (c == '/' && At(text, i, "///") && !At(text, i, "////"))
            {
                var j = EndOfLine(text, i);
                spans.Add(new CommentSpan(i, j, "xmldoc"));
                i = j;
                continue;
            }

            if (c == '/' && At(text, i, "//"))
            {
                var j = EndOfLine(text, i);
                spans.Add(new CommentSpan(i, j, "line"));
                i = j;
                continue;
            }

            if (c == '/' && At(text, i, "/*"))
            {
                var j = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                j = j < 0 ? n : j + 2;
                spans.Add(new CommentSpan(i, j, "block"));
                i = j;
                continue;
            }

            if (c is '"' or '$' or '@' && SkipCSharpString(text, i) is { } stringEnd)
            {
                i = stringEnd;
                continue;
            }

            if (c == '\'')
            {
                i = SkipChar(text, i);
                continue;
            }

            if (closeBrace)
            {
                if (c == '{')
                {
                    depth++;
                }
                else if (c == '}')
                {
                    if (depth == 0)
                    {
                        end = i;
                        return spans;
                    }

                    depth--;
                }
            }

            i++;
        }

        end = n;
        return spans;
    }

    private static int? SkipCSharpString(string text, int i)
    {
        var n = text.Length;
        var j = i;
        var dollars = 0;
        while (j < n && text[j] == '$')
        {
            dollars++;
            j++;
        }

        var verbatim = false;
        if (j < n && text[j] == '@')
        {
            verbatim = true;
            j++;
            while (j < n && text[j] == '$')
            {
                dollars++;
                j++;
            }
        }

        if (j >= n || text[j] != '"')
            return null;
        var q = j;
        while (q < n && text[q] == '"')
            q++;
        var run = q - j;
        if (run >= 3 && !verbatim)
        {
            var close = text.IndexOf(new string('"', run), q, StringComparison.Ordinal);
            return close < 0 ? n : close + run;
        }

        var k = j + 1;
        var depth = 0;
        var interpolated = dollars > 0;
        while (k < n)
        {
            var ch = text[k];
            if (verbatim)
            {
                if (ch == '"')
                {
                    if (k + 1 < n && text[k + 1] == '"')
                    {
                        k += 2;
                        continue;
                    }

                    if (depth == 0)
                        return k + 1;
                }
            }
            else
            {
                if (ch == '\n' && depth == 0)
                    return k;
                if (ch == '\\')
                {
                    k += 2;
                    continue;
                }

                if (ch == '"' && depth == 0)
                    return k + 1;
            }

            if (interpolated)
            {
                if (ch == '{')
                {
                    if (depth == 0 && k + 1 < n && text[k + 1] == '{')
                    {
                        k += 2;
                        continue;
                    }

                    depth++;
                }
                else if (ch == '}' && depth > 0)
                {
                    depth--;
                }
                else if (ch == '"' && depth > 0 && SkipCSharpString(text, k) is { } inner)
                {
                    k = inner;
                    continue;
                }
            }

            k++;
        }

        return n;
    }

    private static int SkipChar(string text, int i)
    {
        var limit = Math.Min(text.Length, i + 10);
        var close = IndexOf(text, '\'', i + 1, limit);
        if (close < 0 || text.IndexOf('\n', i, close - i) >= 0)
            return i + 1;
        if (text[i + 1] == '\\' && close == i + 2)
        {
            close = IndexOf(text, '\'', i + 3, limit);
            if (close < 0)
                return i + 1;
        }

        return close + 1;
    }

    private static List<CommentSpan> Js(string text, int i, bool closeBrace, out int end, bool razor = false)
    {
        var n = text.Length;
        var spans = new List<CommentSpan>();
        var depth = 0;
        while (i < n)
        {
            var c = text[i];
            if (razor && RazorCommentEnd(text, i, n) is { } razorEnd)
            {
                spans.Add(new CommentSpan(i, razorEnd, "razor"));
                i = razorEnd;
                continue;
            }

            if (At(text, i, "//"))
            {
                var j = EndOfLine(text, i);
                spans.Add(new CommentSpan(i, j, "line"));
                i = j;
                continue;
            }

            if (At(text, i, "/*"))
            {
                var j = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                j = j < 0 ? n : j + 2;
                spans.Add(new CommentSpan(i, j, "block"));
                i = j;
                continue;
            }

            if (c is '"' or '\'')
            {
                var k = i + 1;
                while (k < n && text[k] != c && text[k] != '\n')
                    k += text[k] == '\\' ? 2 : 1;
                i = k + 1;
                continue;
            }

            if (c == '`')
            {
                var k = i + 1;
                while (k < n && text[k] != '`')
                {
                    if (text[k] == '\\')
                    {
                        k += 2;
                        continue;
                    }

                    if (At(text, k, "${"))
                    {
                        spans.AddRange(Js(text, k + 2, true, out var holeEnd));
                        k = holeEnd + 1;
                        continue;
                    }

                    k++;
                }

                i = k + 1;
                continue;
            }

            if (c == '/' && RegexAllowed(text, i))
            {
                var k = i + 1;
                var inClass = false;
                while (k < n && text[k] != '\n')
                {
                    if (text[k] == '\\')
                    {
                        k += 2;
                        continue;
                    }

                    if (text[k] == '[')
                        inClass = true;
                    else if (text[k] == ']')
                        inClass = false;
                    else if (text[k] == '/' && !inClass)
                        break;
                    k++;
                }

                i = k + 1;
                continue;
            }

            if (closeBrace)
            {
                if (c == '{')
                {
                    depth++;
                }
                else if (c == '}')
                {
                    if (depth == 0)
                    {
                        end = i;
                        return spans;
                    }

                    depth--;
                }
            }

            i++;
        }

        end = n;
        return spans;
    }

    private static bool RegexAllowed(string text, int i)
    {
        var j = i - 1;
        while (j >= 0 && text[j] is ' ' or '\t' or '\r' or '\n')
            j--;
        if (j < 0 || RegexBefore.Contains(text[j]))
            return true;
        var start = j;
        while (start >= 0 && (char.IsLetterOrDigit(text[start]) || text[start] is '_' or '$'))
            start--;
        var word = text.Substring(start + 1, j - start);
        return word.Length > 0 && !char.IsDigit(word[0]) && RegexKeywords.Contains(word);
    }

    private static List<CommentSpan> Css(string text, int i, int stop, bool razor = false)
    {
        var spans = new List<CommentSpan>();
        while (i < stop)
        {
            var c = text[i];
            if (razor && RazorCommentEnd(text, i, stop) is { } razorEnd)
            {
                spans.Add(new CommentSpan(i, razorEnd, "razor"));
                i = razorEnd;
                continue;
            }

            if (At(text, i, "/*"))
            {
                var j = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                j = j < 0 || j + 2 > stop ? stop : j + 2;
                spans.Add(new CommentSpan(i, j, "block"));
                i = j;
                continue;
            }

            if (c is '"' or '\'')
            {
                var k = i + 1;
                while (k < stop && text[k] != c && text[k] != '\n')
                    k += text[k] == '\\' ? 2 : 1;
                i = k + 1;
                continue;
            }

            i++;
        }

        return spans;
    }

    private static List<CommentSpan> Razor(string text)
    {
        var n = text.Length;
        var spans = new List<CommentSpan>();
        var i = 0;
        while (i < n)
        {
            var c = text[i];
            if (c == '@' && At(text, i, "@*"))
            {
                var j = text.IndexOf("*@", i + 2, StringComparison.Ordinal);
                j = j < 0 ? n : j + 2;
                spans.Add(new CommentSpan(i, j, "razor"));
                i = j;
                continue;
            }

            if (c == '<' && At(text, i, "<!--"))
            {
                var j = text.IndexOf("-->", i + 4, StringComparison.Ordinal);
                j = j < 0 ? n : j + 3;
                spans.Add(new CommentSpan(i, j, "html"));
                i = j;
                continue;
            }

            if (c == '@' && CodeBlock.Match(text, i) is { Success: true } block)
            {
                spans.AddRange(CSharp(text, block.Index + block.Length, true, out var blockEnd, razor: true));
                i = blockEnd + 1;
                continue;
            }

            if (c == '<' && (AtIgnoreCase(text, i, "<script") || AtIgnoreCase(text, i, "<style")))
            {
                var tag = AtIgnoreCase(text, i, "<script") ? "script" : "style";
                var openEnd = text.IndexOf('>', i);
                var close = openEnd >= 0
                    ? text.IndexOf("</" + tag, openEnd + 1, StringComparison.OrdinalIgnoreCase)
                    : -1;
                if (openEnd >= 0 && close >= 0 && text[openEnd - 1] != '/')
                {
                    spans.AddRange(tag == "script"
                        ? Js(text[..close], openEnd + 1, false, out _, razor: true)
                        : Css(text, openEnd + 1, close, razor: true));
                    i = close;
                    continue;
                }
            }

            if (c == '/' && At(text, i, "//"))
            {
                var lineStart = text.LastIndexOf('\n', Math.Max(0, i - 1)) + 1;
                if (i == 0 || string.IsNullOrWhiteSpace(text[lineStart..i]))
                {
                    var j = EndOfLine(text, i);
                    spans.Add(new CommentSpan(i, j, At(text, i, "///") ? "xmldoc" : "line"));
                    i = j;
                    continue;
                }
            }

            i++;
        }

        return spans;
    }

    private static int? RazorCommentEnd(string text, int i, int limit)
    {
        if (i + 2 > limit || !At(text, i, "@*"))
            return null;
        var j = text.IndexOf("*@", i + 2, limit - (i + 2), StringComparison.Ordinal);
        return j < 0 ? limit : j + 2;
    }

    private static bool At(string text, int i, string token)
    {
        return i + token.Length <= text.Length && string.CompareOrdinal(text, i, token, 0, token.Length) == 0;
    }

    private static bool AtIgnoreCase(string text, int i, string token)
    {
        return i + token.Length <= text.Length &&
               string.Compare(text, i, token, 0, token.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }

    private static int IndexOf(string text, char value, int start, int limit)
    {
        if (start >= limit)
            return -1;
        return text.IndexOf(value, start, limit - start);
    }
}
