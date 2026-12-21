using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>
///     Pins the spec checks' reader and rules on one made-up spec: clean in every encoding a checkout can
///     produce (LF on the Linux agents, CRLF on Windows, CRLF with a BOM from some editors), and one broken rule
///     per row, each found. A reader that quietly stops matching would otherwise turn every spec check green
///     over nothing. Key-shaped and number-shaped rows are assembled from pieces so no scanner reads the
///     source as a secret.
/// </summary>
public sealed class SpecLintTests
{
    private const string SpecPath = "docs/specs/sample/sample-board.md";

    private const string Clean = """
        ---
        prefix: SAMPLE
        claims:
          routes: [/SampleBoard]
          jobs:
            - sample-board-rotation
        ---
        # Sample board - a made-up feature the checks read

        ## Purpose

        A made-up feature in PIU Scores' words: a player records a score on a chart and sees it on the board.

        ## Requirements

        ### Requirement: SAMPLE-001 A recorded score shows on the board
        A signed-in player's recorded score MUST show on the chart's board from the next time it is read.

        | Case | What the board shows |
        |---|---|
        | A broken run | the score, marked broken |

        #### Scenario: a first score
        - **GIVEN** PlayerOne has no score on S21
        - **WHEN** they record 950,000 on S21
        - **THEN** the S21 board lists PlayerOne with 950,000

        ### Requirement: SAMPLE-002 Where questions go
        The board's help text MUST name support@example.com, and it MUST cite SAMPLE-001 for what a score shows.

        #### Scenario: the help text
        - **GIVEN** a visitor on the board
        - **WHEN** they open its help
        - **THEN** it names support@example.com

        """;

    private const string Readme = """
        # Specs

        ## Removed

        - SAMPLE-000 A rule that went (removed 2026-12-20): nobody used it.

        """;

    public static IEnumerable<object[]> Encodings()
    {
        yield return new object[] { "LF" };
        yield return new object[] { "CRLF" };
        yield return new object[] { "CRLF with a BOM" };
    }

    public static IEnumerable<object[]> Breaks()
    {
        static object[] Row(string name, string find, string replace, string rule, string message)
        {
            return new object[] { name, find, replace, rule, message };
        }

        const string purpose = "sees it on the board.";
        const string statement = "MUST show on the chart's board";
        yield return Row("a paths key", "prefix: SAMPLE\n", "prefix: SAMPLE\npaths: [ScoreTracker/**]\n", "shape",
            "'paths' is not allowed");
        yield return Row("a Status line", "## Purpose\n\n", "## Purpose\n\nStatus: approved\n\n", "shape",
            "no Status lines");
        yield return Row("an Out line", "## Purpose\n\n", "## Purpose\n\n- **Out**: the official import\n\n", "shape",
            "no Out lines");
        yield return Row("SHOULD in a statement", statement, "SHOULD show on the chart's board", "shape",
            "SHOULD or MAY");
        yield return Row("a statement with no MUST", statement, "shows on the chart's board", "shape",
            "carries no MUST");
        yield return Row("two WHENs", "- **WHEN** they record 950,000 on S21\n",
            "- **WHEN** they record 950,000 on S21\n- **WHEN** they record 960,000 on S21\n", "shape",
            "has 2 WHEN steps");
        yield return Row("no THEN", "- **THEN** the S21 board", "- **AND** the S21 board", "shape", "has no THEN");
        yield return Row("a malformed requirement heading", "### Requirement: SAMPLE-002 Where",
            "### Requirement SAMPLE-002 Where", "shape", "'### Requirement: <ID> <name>'");
        yield return Row("a duplicate ID", "SAMPLE-002 Where", "SAMPLE-001 Where", "ids", "is already used");
        yield return Row("an ID with another prefix", "SAMPLE-002 Where", "OTHER-002 Where", "ids",
            "does not take the spec's prefix");
        yield return Row("a reserved prefix", "prefix: SAMPLE", "prefix: ADR", "prefixes", "is reserved");
        yield return Row("a mention of no live requirement", "cite SAMPLE-001", "cite SAMPLE-009", "mentions",
            "SAMPLE-009 names no live requirement");
        yield return Row("a mention of no live requirement in the Purpose", purpose, purpose + " See SAMPLE-009.",
            "mentions", "SAMPLE-009 names no live requirement");
        yield return Row("a real email", purpose, purpose + " Write to player@" + "gmail.com.", "safety",
            "email address outside the example domains");
        yield return Row("a hostname", purpose, purpose + " It mirrors scores.contoso" + ".com.", "safety",
            "hostname");
        yield return Row("a real URL", purpose, purpose + " See https://" + "contoso.com/board.", "safety",
            "URL with a real host");
        yield return Row("an Anthropic key", purpose, purpose + " Key " + "sk-" + "ant-" + "abcd1234efgh.", "safety",
            "an Anthropic key");
        yield return Row("a Discord webhook URL", purpose, purpose + " Posts to discord.com/api/" + "webhooks/1/abc.",
            "safety", "a Discord webhook URL");
        yield return Row("an 18-digit number", purpose, purpose + " Channel " + "123456789" + "012345678.", "safety",
            "a 17-20 digit number");
        yield return Row("a connection string", purpose, purpose + " Server=" + "db;Database=scores;", "safety",
            "connection string");
        yield return Row("a pull request number", purpose, purpose + " Added in (#" + "388).", "safety",
            "a pull request or issue reference");
        yield return Row("a GitHub pull request link", purpose, purpose + " See github" + ".com/owner/repo/pull/1.",
            "safety", "a GitHub pull request, issue or commit link");
        yield return Row("a README that lists a spec", "# Specs\n", "# Specs\n\n- [Sample board](sample/sample-board.md)\n",
            "readme", "it links sample/sample-board.md");
        yield return Row("a README with no register", "## Removed", "## Gone", "readme", "no '## Removed' register");
        yield return Row("a removed ID used again", "SAMPLE-000 A rule", "SAMPLE-002 A rule", "removed",
            "SAMPLE-002 was removed");
    }

    [Theory]
    [MemberData(nameof(Encodings))]
    public void TheCleanSpecHasNoViolationInAnyEncoding(string encoding)
    {
        var text = ReadBack(Normalize(Clean), encoding);
        var violations = SpecTree.Of(new Dictionary<string, string> { [SpecPath] = text }, Normalize(Readme))
            .Violations();
        Assert.True(violations.Count == 0, string.Join("\n", violations));
        var spec = SpecReader.Read(SpecPath, text);
        Assert.Equal("SAMPLE", spec.Prefix);
        Assert.Equal(new[] { "SAMPLE-001", "SAMPLE-002" }, spec.Requirements.Select(r => r.Id));
        Assert.Equal(new[] { "/SampleBoard" }, spec.Claims["routes"]);
        Assert.Equal(new[] { "sample-board-rotation" }, spec.Claims["jobs"]);
    }

    [Theory]
    [MemberData(nameof(Breaks))]
    public void EachBrokenRuleIsFound(string name, string find, string replace, string rule, string message)
    {
        var clean = Normalize(Clean);
        var readme = Normalize(Readme);
        Assert.True(clean.Contains(find) || readme.Contains(find), $"the row '{name}' finds nothing to change");
        var violations = SpecTree.Of(
                new Dictionary<string, string> { [SpecPath] = clean.Replace(find, replace) }, readme.Replace(find, replace))
            .Violations();
        Assert.Contains(violations, v => v.Rule == rule && v.Message.Contains(message, StringComparison.Ordinal));
    }

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n");
    }

    private static string ReadBack(string text, string encoding)
    {
        var body = encoding == "LF" ? text : text.Replace("\n", "\r\n");
        var bytes = Encoding.UTF8.GetBytes(body);
        if (encoding.EndsWith("BOM", StringComparison.Ordinal))
            bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(bytes).ToArray();
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, bytes);
            return SpecReader.ReadText(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
