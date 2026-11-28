using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>A broken rule of docs/SPECS.md or of the public-repo rules, at a file and line.</summary>
internal sealed record SpecViolation(string Rule, string Where, string Message)
{
    public override string ToString()
    {
        return $"{Where}: {Message}";
    }
}

/// <summary>One requirement: its heading's ID, name and line, and the lines under it.</summary>
internal sealed record SpecRequirement(string Id, string Name, int Line, IReadOnlyList<(int Line, string Text)> Lines);

/// <summary>
///     A spec as the reader found it: its body after the front matter, fenced code blanked, each line with its
///     number, and what the reading itself could not accept.
/// </summary>
internal sealed record SpecFile(
    string Path,
    string[] Lines,
    string? Prefix,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Claims,
    IReadOnlyList<SpecRequirement> Requirements,
    IReadOnlyList<(int Line, string Text)> Body,
    IReadOnlyList<SpecViolation> Problems);

/// <summary>
///     Reads <c>docs/specs/&lt;context&gt;/&lt;feature&gt;.md</c> files the way <c>speclint.py</c> does, so the two
///     agree on every spec: BOM- and CRLF-safe, front matter hand-parsed (stricter than YAML, and no new package),
///     fenced code skipped. The shape problems found while reading are part of the result.
/// </summary>
internal static class SpecReader
{
    public static readonly string[] ClaimKinds = { "routes", "api", "jobs", "discord", "events" };

    private static readonly Regex KeyLine = new(@"^([A-Za-z_][\w-]*):(.*)$");
    private static readonly Regex ClaimLine = new(@"^\s+([A-Za-z_][\w-]*):(.*)$");
    private static readonly Regex ListItem = new(@"^\s+- (.+)$");
    private static readonly Regex RequirementHeading = new(@"^### Requirement: (\S+) (\S.*)$");
    private static readonly Regex Title = new(@"^# \S");
    private static readonly Regex DeepHeading = new(@"^#{5,} ");

    public static string ReadText(string fullPath)
    {
        return File.ReadAllText(fullPath).Replace("\r\n", "\n").Replace('\r', '\n');
    }

    public static SpecFile Read(string path, string text)
    {
        var problems = new List<SpecViolation>();
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var empty = new Dictionary<string, IReadOnlyList<string>>();
        if (lines[0] != "---")
        {
            problems.Add(new SpecViolation("shape", path, "front matter opens with --- on the first line"));
            return new SpecFile(path, lines, null, empty, Array.Empty<SpecRequirement>(),
                Array.Empty<(int, string)>(), problems);
        }

        var end = Array.IndexOf(lines, "---", 1);
        if (end < 0)
        {
            problems.Add(new SpecViolation("shape", path, "front matter never closes"));
            return new SpecFile(path, lines, null, empty, Array.Empty<SpecRequirement>(),
                Array.Empty<(int, string)>(), problems);
        }

        var (prefix, claims) = FrontMatter(path, lines[1..end], problems);
        var body = StripFences(lines[(end + 1)..]);
        var requirements = Body(path, body, end + 2, problems);
        return new SpecFile(path, lines, prefix, claims, requirements,
            body.Select((text, i) => (end + 2 + i, text)).ToArray(), problems);
    }

    private static (string? Prefix, Dictionary<string, IReadOnlyList<string>> Claims) FrontMatter(string path,
        string[] lines, List<SpecViolation> problems)
    {
        string? prefix = null;
        var claims = new Dictionary<string, IReadOnlyList<string>>();
        var seen = new HashSet<string>();
        var i = 0;
        while (i < lines.Length)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                i++;
                continue;
            }

            if (line.TrimStart().StartsWith('#'))
            {
                problems.Add(new SpecViolation("shape", path, "front matter holds a comment line"));
                i++;
                continue;
            }

            var match = KeyLine.Match(line);
            if (!match.Success || line[0] is ' ' or '\t')
            {
                problems.Add(new SpecViolation("shape", path, $"front matter line is not 'key: value': {Clip(line.Trim())}"));
                i++;
                continue;
            }

            var key = match.Groups[1].Value;
            var rest = match.Groups[2].Value.Trim();
            if (!seen.Add(key))
                problems.Add(new SpecViolation("shape", path, $"front matter key '{key}' appears twice"));
            if (key is not ("prefix" or "claims"))
            {
                problems.Add(new SpecViolation("shape", path,
                    $"front matter key '{key}' is not allowed (only prefix and claims; no paths yet)"));
                i++;
                while (i < lines.Length && lines[i].Length > 0 && lines[i][0] is ' ' or '\t')
                    i++;
                continue;
            }

            if (key == "prefix")
            {
                prefix = Unquote(rest);
                i++;
                continue;
            }

            if (rest.Length > 0)
            {
                problems.Add(new SpecViolation("shape", path, "claims must be a map of kinds on the lines below it"));
                i++;
                continue;
            }

            i++;
            while (i < lines.Length && (string.IsNullOrWhiteSpace(lines[i]) || lines[i][0] is ' ' or '\t'))
            {
                var sub = lines[i];
                if (string.IsNullOrWhiteSpace(sub))
                {
                    i++;
                    continue;
                }

                var kindMatch = ClaimLine.Match(sub);
                if (!kindMatch.Success)
                {
                    problems.Add(new SpecViolation("shape", path, $"claims line is not '<kind>: [..]': {Clip(sub.Trim())}"));
                    i++;
                    continue;
                }

                var kind = kindMatch.Groups[1].Value;
                var value = kindMatch.Groups[2].Value.Trim();
                if (claims.ContainsKey(kind))
                    problems.Add(new SpecViolation("shape", path, $"claims kind '{kind}' appears twice"));
                i++;
                List<string> items;
                if (value.Length > 0)
                {
                    items = InlineList(value) ?? new List<string>();
                    if (InlineList(value) == null)
                        problems.Add(new SpecViolation("shape", path,
                            $"claims.{kind} must be a list: [a, b] or '- item' lines"));
                }
                else
                {
                    items = new List<string>();
                    while (i < lines.Length && ListItem.Match(lines[i]) is { Success: true } item)
                    {
                        items.Add(Unquote(item.Groups[1].Value));
                        i++;
                    }
                }

                claims[kind] = items;
            }
        }

        return (prefix, claims);
    }

    private static List<SpecRequirement> Body(string path, string[] body, int bodyBase, List<SpecViolation> problems)
    {
        var titles = body.Count(l => Title.IsMatch(l));
        if (titles != 1)
            problems.Add(new SpecViolation("shape", path, $"exactly one '# ' title, found {titles}"));
        var sections = body.Select((l, i) => (Line: i, Text: l)).Where(x => x.Text.StartsWith("## "))
            .Select(x => (x.Line, Name: x.Text[3..].Trim())).ToArray();
        var names = sections.Select(s => s.Name).ToArray();
        if (!names.SequenceEqual(new[] { "Purpose", "Requirements" }))
            problems.Add(new SpecViolation("shape", path,
                $"the sections are ## Purpose then ## Requirements, found [{string.Join(", ", names)}]"));
        if (!names.Contains("Requirements"))
            return new List<SpecRequirement>();

        var requirementsAt = sections.First(s => s.Name == "Requirements").Line;
        if (names.Contains("Purpose"))
        {
            var purposeAt = sections.First(s => s.Name == "Purpose").Line;
            if (purposeAt < requirementsAt &&
                string.IsNullOrWhiteSpace(string.Join("\n", body[(purposeAt + 1)..requirementsAt])))
                problems.Add(new SpecViolation("shape", path, "Purpose is empty"));
        }

        for (var i = 0; i < requirementsAt; i++)
        {
            var trimmed = body[i].Trim();
            var where = $"{path}:{bodyBase + i}";
            if (SpecLint.OutLine.IsMatch(trimmed))
                problems.Add(new SpecViolation("shape", where, "no Out lines"));
            if (SpecLint.StatusLine.IsMatch(trimmed))
                problems.Add(new SpecViolation("shape", where, "no Status lines"));
            if (body[i].StartsWith("### ") || body[i].StartsWith("#### "))
                problems.Add(new SpecViolation("shape", where, "headings below ## sit only under Requirements"));
        }

        var requirements = new List<SpecRequirement>();
        List<(int, string)>? current = null;
        string? id = null, name = null;
        var at = 0;
        for (var i = requirementsAt + 1; i < body.Length; i++)
        {
            var line = body[i];
            var number = bodyBase + i;
            if (line.StartsWith("### "))
            {
                Flush();
                var match = RequirementHeading.Match(line);
                if (!match.Success)
                {
                    problems.Add(new SpecViolation("shape", $"{path}:{number}",
                        $"a third-level heading is '### Requirement: <ID> <name>': {Clip(line)}"));
                    continue;
                }

                (id, name, at, current) = (match.Groups[1].Value, match.Groups[2].Value, number, new List<(int, string)>());
            }
            else if (line.StartsWith("#### ") && !line.StartsWith("#### Scenario: "))
            {
                problems.Add(new SpecViolation("shape", $"{path}:{number}",
                    $"a fourth-level heading is '#### Scenario: <name>': {Clip(line)}"));
            }
            else if (DeepHeading.IsMatch(line))
            {
                problems.Add(new SpecViolation("shape", $"{path}:{number}", "no headings below level 4"));
            }
            else if (current != null)
            {
                current.Add((number, line));
            }
            else if (!string.IsNullOrWhiteSpace(line))
            {
                problems.Add(new SpecViolation("shape", $"{path}:{number}",
                    "text under Requirements before the first requirement"));
            }
        }

        Flush();
        return requirements;

        void Flush()
        {
            if (current != null && id != null && name != null)
                requirements.Add(new SpecRequirement(id, name, at, current));
            current = null;
            id = name = null;
        }
    }

    private static string[] StripFences(string[] lines)
    {
        var fence = false;
        var result = new string[lines.Length];
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().StartsWith("```"))
            {
                fence = !fence;
                result[i] = "";
                continue;
            }

            result[i] = fence ? "" : lines[i];
        }

        return result;
    }

    private static List<string>? InlineList(string value)
    {
        if (!(value.StartsWith('[') && value.EndsWith(']')))
            return null;
        var inner = value[1..^1].Trim();
        return inner.Length == 0
            ? new List<string>()
            : inner.Split(',').Where(x => x.Trim().Length > 0).Select(Unquote).ToList();
    }

    private static string Unquote(string value)
    {
        value = value.Trim();
        return value.Length >= 2 && value[0] == value[^1] && value[0] is '"' or '\'' ? value[1..^1] : value;
    }

    private static string Clip(string text)
    {
        return text.Length <= 70 ? text : text[..70];
    }
}
