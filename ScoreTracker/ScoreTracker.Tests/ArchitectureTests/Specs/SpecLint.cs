using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>
///     docs/SPECS.md's rules and the public-repo rules as functions that return violations, one rule name per
///     kind: <c>shape</c>, <c>safety</c>, <c>ids</c>, <c>prefixes</c>, <c>removed</c>, <c>claims</c>, <c>mentions</c>,
///     <c>index</c> and <c>layout</c>. They are the ERROR rules of <c>speclint.py</c> in the spec-extraction skill,
///     rule for rule; a spec one passes and the other fails is a parity bug to fix on both sides, never an allowance.
/// </summary>
internal static class SpecLint
{
    public static readonly string[] Reserved = { "ADR", "SHA", "AES", "OAEP", "RFC", "ISO", "UTF", "CVE" };

    internal static readonly Regex OutLine = new(@"^- \*\*Out\*\*:");

    internal static readonly Regex StatusLine =
        new(@"^(\*\*)?Status(\*\*)?\s*:|^- \*\*Status\*\*", RegexOptions.IgnoreCase);

    internal static readonly Regex AnyId = new(@"(?<![\w-])([A-Z][A-Z0-9]{1,7})-(\d{3})(?![\w-])");
    internal static readonly Regex IdShape = new(@"^([A-Z][A-Z0-9]{1,7})-(\d{3})$");

    private static readonly Regex PrefixShape = new(@"^[A-Z][A-Z0-9]{1,7}$");
    private static readonly Regex Slug = new(@"^[a-z0-9]+(-[a-z0-9]+)*$");
    private static readonly Regex Step = new(@"^- \*\*(GIVEN|WHEN|THEN|AND|BUT)\*\* \S");
    private static readonly Regex Keyword = new(@"\b(MUST|SHALL)\b");
    private static readonly Regex Weak = new(@"\b(SHOULD|MAY)\b");
    private static readonly Regex RemovedId = new(@"^- ([A-Z][A-Z0-9]{1,7}-\d{3}) ");
    private static readonly Regex RetiredPrefix = new(@"^- ([A-Z][A-Z0-9]{1,7}) \(retired ");
    private static readonly Regex IndexLink = new(@"\]\(([a-z0-9-]+/[a-z0-9-]+\.md)\)");

    private static readonly string[] Synthetic =
        { "example.com", "example.org", "example.net", ".example", ".invalid", ".test", ".localhost", "localhost" };

    private static readonly Regex Email = new(@"[\w.+-]+@((?:[\w-]+\.)+[A-Za-z][\w-]*)");
    private static readonly Regex Url = new(@"\b(?:https?|wss?|ftp)://([^/\s)`'"",<>]+)", RegexOptions.IgnoreCase);

    private static readonly Regex Host = new(
        @"(?<![\w.@/-])((?:[a-z0-9-]+\.)+(?:com|net|org|io|gg|dev|app|co|kr|jp|us|uk|xyz|cloud|ai|me|tv|info|biz))(?![\w-]|\.[\w-])");

    private static readonly Regex Snowflake = new(@"(?<![\w.,])\d{17,20}(?!\w|[.,]\d)");
    private static readonly Regex Webhook = new(@"discord(?:app)?\.com/api/webhooks/", RegexOptions.IgnoreCase);

    private static readonly Regex Connection = new(
        @"\b(?:Server|Data Source|Initial Catalog|User ID|Uid|Pwd|Password|AccountKey|SharedAccessKey|SharedAccessSignature|Endpoint)\s*=\s*[^\s;`]+\s*;",
        RegexOptions.IgnoreCase);

    private static readonly (string Label, Regex Pattern)[] Secrets =
    {
        ("an Anthropic key", new Regex(@"\bsk-ant-[A-Za-z0-9_-]{4,}")),
        ("an API key", new Regex(@"\bsk-[A-Za-z0-9]{20,}")),
        ("a private key", new Regex(@"-----BEGIN (?:[A-Z0-9]+ )*PRIVATE KEY-----")),
        ("an AWS key", new Regex(@"\b(?:AKIA|ASIA)[0-9A-Z]{16}\b")),
        ("a Google key", new Regex(@"\bAIza[0-9A-Za-z_-]{35}")),
        ("a GitHub token", new Regex(@"\b(?:gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})")),
        ("a Slack token", new Regex(@"\bxox[abposr]-[A-Za-z0-9-]{10,}")),
        ("a Discord bot token", new Regex(@"\b[MNO][A-Za-z\d_-]{23,27}\.[A-Za-z\d_-]{6}\.[A-Za-z\d_-]{27,}")),
        ("a JWT", new Regex(@"\beyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}")),
        ("a password or key assignment", new Regex(
            @"\b(?:password|passwd|pwd|client_secret|secret_key|api_key|apikey|access_token|auth_token|bot_token)\s*[=:]\s*[^\s;,&""'<>*`]{4,}",
            RegexOptions.IgnoreCase))
    };

    private static readonly (string Label, Regex Pattern)[] References =
    {
        ("a pull request or issue reference", new Regex(
            @"\b(?:PR|pull request|pull|issue|issues|fix(?:es|ed)?|close[sd]?|resolve[sd]?)\s*#\d+\b",
            RegexOptions.IgnoreCase)),
        ("a pull request or issue reference", new Regex(@"\(#\d+\)")),
        ("a GitHub pull request, issue or commit link",
            new Regex(@"github\.com/[^\s)]+/(?:pull|issues|commit)/", RegexOptions.IgnoreCase)),
        ("a commit reference", new Regex(@"\bcommit\s+[0-9a-f]{7,40}\b", RegexOptions.IgnoreCase))
    };

    /// <summary>docs/SPECS.md's shape for one spec: where it sits, its sections, requirements and scenarios.</summary>
    public static IEnumerable<SpecViolation> Shape(SpecFile spec)
    {
        var parts = spec.Path.Split('/');
        if (parts.Length != 4 || parts[0] != "docs" || parts[1] != "specs" || !parts[3].EndsWith(".md"))
        {
            yield return new SpecViolation("shape", spec.Path, "a spec sits at docs/specs/<bounded-context>/<feature>.md");
            yield break;
        }

        if (!Slug.IsMatch(parts[2]) || !Slug.IsMatch(parts[3][..^3]))
            yield return new SpecViolation("shape", spec.Path, "folder and file names are lowercase and hyphenated");
        foreach (var problem in spec.Problems)
            yield return problem;
        var hasRequirements = spec.Lines.Any(l => l.StartsWith("## ") && l[3..].Trim() == "Requirements");
        if (hasRequirements && spec.Requirements.Count == 0)
            yield return new SpecViolation("shape", spec.Path, "no requirements");
        if (spec.Requirements.Count > 30)
            yield return new SpecViolation("shape", spec.Path,
                $"{spec.Requirements.Count} requirements; 30 is the ceiling - split the feature");
        foreach (var requirement in spec.Requirements)
        foreach (var violation in RequirementShape(spec.Path, requirement))
            yield return violation;
    }

    private static IEnumerable<SpecViolation> RequirementShape(string path, SpecRequirement requirement)
    {
        var where = $"{path}:{requirement.Line}";
        var id = requirement.Id;
        var pre = new List<(int Line, string Text)>();
        var scenarios = new List<(string Name, int Line, List<(int Line, string Text)> Lines)>();
        foreach (var (number, line) in requirement.Lines)
            if (line.StartsWith("#### Scenario: "))
                scenarios.Add((line["#### Scenario: ".Length..].Trim(), number, new List<(int, string)>()));
            else if (scenarios.Count == 0)
                pre.Add((number, line));
            else
                scenarios[^1].Lines.Add((number, line));

        foreach (var (number, line) in pre)
            if (StatusLine.IsMatch(line.Trim()))
                yield return new SpecViolation("shape", $"{path}:{number}",
                    $"{id}: no Status lines - approving a spec confirms it");
        var statement = pre.SkipWhile(l => string.IsNullOrWhiteSpace(l.Text))
            .TakeWhile(l => !string.IsNullOrWhiteSpace(l.Text)).Select(l => l.Text.Trim()).ToArray();
        if (statement.Length == 0)
        {
            yield return new SpecViolation("shape", where, $"{id} has no statement");
            yield break;
        }

        var text = string.Join(" ", statement);
        if (text.StartsWith('|') || text.StartsWith("- ") || text.StartsWith("**"))
            yield return new SpecViolation("shape", where, $"{id}: the first paragraph after the heading is the statement");
        if (!Keyword.IsMatch(text))
            yield return new SpecViolation("shape", where,
                $"{id}: the statement carries no MUST, MUST NOT, SHALL or SHALL NOT");
        if (Weak.IsMatch(text))
            yield return new SpecViolation("shape", where, $"{id}: the statement uses SHOULD or MAY");
        if (scenarios.Count == 0)
            yield return new SpecViolation("shape", where, $"{id} has no scenario");
        foreach (var scenario in scenarios)
        {
            int whens = 0, thens = 0;
            var inTable = false;
            foreach (var (number, line) in scenario.Lines)
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0)
                    continue;
                if (trimmed.StartsWith('|'))
                {
                    inTable = true;
                    continue;
                }

                if (inTable)
                {
                    yield return new SpecViolation("shape", $"{path}:{number}",
                        $"{id}: nothing follows a scenario's examples table");
                    continue;
                }

                var step = Step.Match(trimmed);
                if (!step.Success)
                {
                    yield return new SpecViolation("shape", $"{path}:{number}",
                        $"{id}: a scenario line is '- **GIVEN|WHEN|THEN|AND|BUT** ...': {Clip(trimmed)}");
                    continue;
                }

                if (step.Groups[1].Value == "WHEN") whens++;
                if (step.Groups[1].Value == "THEN") thens++;
            }

            if (whens != 1)
                yield return new SpecViolation("shape", $"{path}:{scenario.Line}",
                    $"{id} scenario '{scenario.Name}' has {whens} WHEN steps (exactly one)");
            if (thens < 1)
                yield return new SpecViolation("shape", $"{path}:{scenario.Line}",
                    $"{id} scenario '{scenario.Name}' has no THEN");
        }
    }

    /// <summary>The public-repo rules: nothing a public repo must not carry, on any line of a spec.</summary>
    public static IEnumerable<SpecViolation> Safety(SpecFile spec)
    {
        for (var i = 0; i < spec.Lines.Length; i++)
        {
            var line = spec.Lines[i];
            var where = $"{spec.Path}:{i + 1}";
            foreach (Match m in Email.Matches(line))
                if (!IsSynthetic(m.Groups[1].Value.ToLowerInvariant()))
                    yield return new SpecViolation("safety", where, $"email address outside the example domains: {m.Value}");
            foreach (Match m in Url.Matches(line))
            {
                var host = m.Groups[1].Value.ToLowerInvariant().Split(':')[0].Split('@')[^1];
                if (!IsSynthetic(host))
                    yield return new SpecViolation("safety", where, $"URL with a real host: {m.Value}");
            }

            foreach (Match m in Host.Matches(line))
                if (!IsSynthetic(m.Groups[1].Value))
                    yield return new SpecViolation("safety", where, $"hostname: {m.Groups[1].Value}");
            if (Webhook.IsMatch(line))
                yield return new SpecViolation("safety", where, "a Discord webhook URL");
            if (Snowflake.Match(line) is { Success: true } id)
                yield return new SpecViolation("safety", where, $"a 17-20 digit number (a Discord id?): {id.Value}");
            if (Connection.IsMatch(line))
                yield return new SpecViolation("safety", where, "looks like a connection string");
            foreach (var (label, pattern) in Secrets)
                if (pattern.IsMatch(line))
                    yield return new SpecViolation("safety", where, $"looks like {label}");
            foreach (var (label, pattern) in References)
                if (pattern.Match(line) is { Success: true } reference)
                    yield return new SpecViolation("safety", where, $"{label}: {reference.Value}");
        }
    }

    /// <summary>
    ///     The rules that read the whole tree: IDs unique and on their spec's prefix, prefixes well formed and
    ///     declared once, nothing removed used again, every surface claimed once, every ID-shaped mention live.
    /// </summary>
    public static IEnumerable<SpecViolation> Tree(IReadOnlyList<SpecFile> specs, string? index)
    {
        var (removedIds, retiredPrefixes) = RemovedRegister(index);
        var prefixes = new Dictionary<string, string>();
        var ids = new Dictionary<string, string>();
        var claims = new Dictionary<(string, string), string>();
        var mentions = new List<(string Where, string Token, string Prefix)>();
        var violations = new List<SpecViolation>();
        foreach (var spec in specs)
        {
            string? specPrefix = null;
            var prefix = spec.Prefix;
            if (prefix == null || !PrefixShape.IsMatch(prefix))
                violations.Add(new SpecViolation("prefixes", spec.Path,
                    $"prefix missing or malformed (two to eight capitals or digits, starting with a letter): {prefix}"));
            else if (Reserved.Contains(prefix))
                violations.Add(new SpecViolation("prefixes", spec.Path,
                    $"prefix {prefix} is reserved (it already means something in this repo's text)"));
            else if (retiredPrefixes.Contains(prefix))
                violations.Add(new SpecViolation("removed", spec.Path,
                    $"prefix {prefix} was retired (the index's Removed register); take a new one"));
            else if (prefixes.TryGetValue(prefix, out var owner))
                violations.Add(new SpecViolation("prefixes", spec.Path, $"prefix {prefix} already declared by {owner}"));
            else
            {
                prefixes[prefix] = spec.Path;
                specPrefix = prefix;
            }

            foreach (var (kind, items) in spec.Claims)
            {
                if (!SpecReader.ClaimKinds.Contains(kind))
                    violations.Add(new SpecViolation("claims", spec.Path,
                        $"claim kind '{kind}' is not one of {string.Join(", ", SpecReader.ClaimKinds.Order())}"));
                if (items.Count == 0)
                    violations.Add(new SpecViolation("claims", spec.Path, $"claims.{kind} is empty"));
                foreach (var item in items)
                {
                    var key = (kind, item.Trim().ToLowerInvariant());
                    if (claims.TryGetValue(key, out var claimant))
                        violations.Add(new SpecViolation("claims", spec.Path,
                            $"{kind} '{item}' is already claimed by {claimant}"));
                    else
                        claims[key] = spec.Path;
                }
            }

            foreach (var requirement in spec.Requirements)
            {
                var where = $"{spec.Path}:{requirement.Line}";
                var shape = IdShape.Match(requirement.Id);
                if (!shape.Success)
                    violations.Add(new SpecViolation("ids", where, $"identifier malformed (<PREFIX>-<NNN>): {requirement.Id}"));
                else if (specPrefix != null && shape.Groups[1].Value != specPrefix)
                    violations.Add(new SpecViolation("ids", where,
                        $"{requirement.Id} does not take the spec's prefix {specPrefix}"));
                if (removedIds.Contains(requirement.Id))
                    violations.Add(new SpecViolation("removed", where,
                        $"{requirement.Id} was removed (the index's Removed register); IDs are never reused"));
                if (ids.TryGetValue(requirement.Id, out var first))
                    violations.Add(new SpecViolation("ids", where, $"{requirement.Id} is already used at {first}"));
                ids[requirement.Id] = where;
                foreach (var (number, line) in requirement.Lines)
                foreach (Match m in AnyId.Matches(line))
                    mentions.Add(($"{spec.Path}:{number}", m.Value, m.Groups[1].Value));
            }
        }

        foreach (var (where, token, prefix) in mentions)
            if (prefixes.ContainsKey(prefix) && !ids.ContainsKey(token))
                violations.Add(new SpecViolation("mentions", where, $"{token} names no live requirement"));
        return violations;
    }

    /// <summary>The index links exactly the specs on disk, each line showing its prefix, and keeps a Removed register.</summary>
    public static IEnumerable<SpecViolation> Index(IReadOnlyList<SpecFile> specs, string? index)
    {
        const string where = "docs/specs/README.md";
        if (index == null)
        {
            yield return new SpecViolation("index", where, "the index is missing");
            yield break;
        }

        if (!index.Contains("## Removed"))
            yield return new SpecViolation("index", where, "no '## Removed' register");
        var listed = IndexLink.Matches(index.Split("## Removed")[0]).Select(m => m.Groups[1].Value).ToHashSet();
        var onDisk = specs.Select(s => s.Path["docs/specs/".Length..]).ToHashSet();
        foreach (var spec in onDisk.Order().Where(s => !listed.Contains(s)))
            yield return new SpecViolation("index", where, $"the index does not list {spec}");
        foreach (var spec in listed.Order().Where(s => !onDisk.Contains(s)))
            yield return new SpecViolation("index", where, $"the index lists {spec}, which is not on disk");
        var lines = index.Split('\n');
        foreach (var spec in specs.Where(s => s.Prefix != null))
        {
            var shortPath = spec.Path["docs/specs/".Length..];
            var line = lines.FirstOrDefault(l => l.Contains($"]({shortPath})"));
            if (line != null && !line.Contains($"({spec.Prefix})"))
                yield return new SpecViolation("index", where,
                    $"the line for {shortPath} does not show its prefix ({spec.Prefix})");
        }
    }

    /// <summary>docs/specs holds its README and &lt;context&gt;/&lt;feature&gt;.md files, nothing else and nothing deeper.</summary>
    public static IEnumerable<SpecViolation> Layout(IEnumerable<string> filesUnderSpecs)
    {
        foreach (var file in filesUnderSpecs)
        {
            var parts = file.Split('/');
            if (parts.Length == 3 && parts[2] == "README.md")
                continue;
            if (parts.Length == 4 && parts[3].EndsWith(".md"))
                continue;
            yield return new SpecViolation("layout", file, parts.Length > 4
                ? "docs/specs holds context folders one level down, nothing deeper"
                : "nothing else goes in docs/specs: the README and <context>/<feature>.md specs only");
        }
    }

    public static (HashSet<string> Ids, HashSet<string> Prefixes) RemovedRegister(string? index)
    {
        var ids = new HashSet<string>();
        var prefixes = new HashSet<string>();
        if (index == null || !index.Contains("## Removed"))
            return (ids, prefixes);
        foreach (var line in index.Split("## Removed", 2)[1].Split('\n'))
        {
            if (RemovedId.Match(line) is { Success: true } id)
                ids.Add(id.Groups[1].Value);
            if (RetiredPrefix.Match(line) is { Success: true } prefix)
                prefixes.Add(prefix.Groups[1].Value);
        }

        return (ids, prefixes);
    }

    private static bool IsSynthetic(string host)
    {
        return Synthetic.Any(s => host.EndsWith(s, StringComparison.Ordinal));
    }

    private static string Clip(string text)
    {
        return text.Length <= 60 ? text : text[..60];
    }
}
