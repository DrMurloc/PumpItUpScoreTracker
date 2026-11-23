using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The code carries no comments (owner, 2026-11-23). What a feature must do is its spec in <c>docs/specs/</c>,
///     and the test that proves a rule names it with a <c>Verifies</c> trait; a comment beside the code is a third
///     copy that nothing checks, and it drifts - three comments on the weekly board said a broken entry has no plate
///     while the code stored one. Two kinds stay, because something reads them: the <c>///</c> docs Swagger prints
///     for the public API (the Web host's <c>Controllers/</c>, <c>Dtos/</c> and <c>Swagger/</c>) and the
///     architecture tests' own docs, which state each ratchet's rule.
///     <para>
///         The spec extraction removes the comments one vertical at a time, so <see cref="CommentFree" /> names the
///         code it has reached and grows with each vertical until it is the whole tree. EF migrations (never
///         edited), generated files and vendored libraries are never read. What counts as a comment is
///         <see cref="CommentLexer" />'s rule.
///     </para>
/// </summary>
public sealed class CodeCarriesNoCommentsTests
{
    private static readonly string[] CommentFree =
    {
        "ScoreTracker/ScoreTracker.WeeklyChallenge/",
        "ScoreTracker/ScoreTracker/Components/Challenges/",
        "ScoreTracker/ScoreTracker/Pages/Competition/WeeklyCharts.razor",
        "ScoreTracker/ScoreTracker/Controllers/Api/WeeklyChartsController.cs",
        "ScoreTracker/ScoreTracker/Controllers/Api/V2/WeeklyChartsController.cs",
        "ScoreTracker/ScoreTracker/wwwroot/js/challenge-board.js",
        "ScoreTracker/ScoreTracker.Domain/Events/DailyStepScoreObservedEvent.cs",
        "ScoreTracker/ScoreTracker.Domain/Events/UserWeeklyChartsProgressedEvent.cs",
        "ScoreTracker/ScoreTracker.Domain/Records/ChallengeEntrySource.cs",
        "ScoreTracker/ScoreTracker.Domain/Records/WeeklyPlacingRow.cs",
        "ScoreTracker/ScoreTracker.Domain/Records/WeeklyTournamentChart.cs",
        "ScoreTracker/ScoreTracker.Domain/Records/WeeklyTournamentEntry.cs",
        "ScoreTracker/ScoreTracker.Domain/SecondaryPorts/IDailyStepReader.cs",
        "ScoreTracker/ScoreTracker.Domain/SecondaryPorts/IWeeklyPlacingReader.cs",
        "ScoreTracker/ScoreTracker.Domain/SecondaryPorts/IWeeklyTournamentRepository.cs",
        "ScoreTracker/ScoreTracker.Domain/Services/DailyStepLimboPolicy.cs",
        "ScoreTracker/ScoreTracker.Domain/Services/WeeklyChartSuggestionPolicy.cs",
        "ScoreTracker/ScoreTracker.Tests.Api/WeeklyChartsApiShapeTests.cs",
        "ScoreTracker/ScoreTracker.Tests.Components/ChallengeComponentsTests.cs",
        "ScoreTracker/ScoreTracker.Tests.E2E/WeeklyChartsTests.cs",
        "ScoreTracker/ScoreTracker.Tests.Integration/EFWeeklyTourneyRepositoryTests.cs",
        "ScoreTracker/ScoreTracker.Tests/ApplicationTests/DailyStepSagaTests.cs",
        "ScoreTracker/ScoreTracker.Tests/ApplicationTests/WeeklyTournamentSagaStaticsTests.cs",
        "ScoreTracker/ScoreTracker.Tests/ApplicationTests/WeeklyTournamentSagaTests.cs",
        "ScoreTracker/ScoreTracker.Tests/DomainTests/DailyStepLimboPolicyTests.cs",
        "ScoreTracker/ScoreTracker.Tests/DomainTests/WeeklyBoardOrderTests.cs",
        "ScoreTracker/ScoreTracker.Tests/DomainTests/WeeklyChartSuggestionPolicyTests.cs",
        "ScoreTracker/ScoreTracker.Tests/ArchitectureTests/Specs/",
        "ScoreTracker/ScoreTracker.Tests/ArchitectureTests/CommentLexer.cs",
        "ScoreTracker/ScoreTracker.Tests/ArchitectureTests/CodeCarriesNoCommentsTests.cs"
    };

    public static IEnumerable<object[]> Snippets()
    {
        static object[] Row(string extension, string source, int comments)
        {
            return new object[] { extension, source, comments };
        }

        yield return Row(".cs", "x(); // a trailing note", 1);
        yield return Row(".cs", "/// <summary>A doc</summary>\nclass A { }", 1);
        yield return Row(".cs", "int a /* inline */ = 1;", 1);
        yield return Row(".cs", "var u = \"https://example.com//board\";", 0);
        yield return Row(".cs", "var v = @\"a // \"\"quoted\"\" b\";", 0);
        yield return Row(".cs", "var i = $\"{(on ? \"x\" : \"y\")} // still text\";", 0);
        yield return Row(".cs", "var r = \"\"\"\n    // raw text\n    \"\"\";", 0);
        yield return Row(".cs", "var q = '\"'; var w = '\\''; // after two chars", 1);
        yield return Row(".razor", "@* a note *@\n<div>// text in markup</div>", 1);
        yield return Row(".razor", "@if (on)\n{\n    // a note in a control block\n    <b>hi</b>\n}", 1);
        yield return Row(".razor", "@code {\n    private string s = \"//not\"; // a note\n}", 1);
        yield return Row(".razor", "<a href=\"https://example.com//x\">x</a>\n<!-- a note -->", 1);
        yield return Row(".razor", "<script>\n    const u = 'http://x'; // a note\n</script>", 1);
        yield return Row(".js", "const re = /\\/\\//g; // a regex, then a note", 1);
        yield return Row(".js", "const t = `a ${b /* in a hole */} // text`;", 1);
        yield return Row(".js", "const u = \"http://x\"; const d = a / b / c;", 0);
        yield return Row(".css", ".a { background: url(\"//cdn.example.com/x.png\"); } /* a note */", 1);
    }

    [Fact]
    public void TheCodeTheExtractionHasReachedCarriesNoComments()
    {
        var files = SourceTree.Files().Where(CommentLexer.IsSource).Where(f => CommentFree.Any(e => Covers(e, f)))
            .ToList();
        var unmatched = CommentFree.Where(e => !files.Any(f => Covers(e, f))).ToList();
        Assert.True(unmatched.Count == 0, "CommentFree names no source file: " + string.Join(", ", unmatched));
        foreach (var extension in new[] { ".cs", ".razor", ".js" })
            Assert.Contains(files, f => f.EndsWith(extension, StringComparison.Ordinal));

        var found = new List<string>();
        foreach (var file in files)
        {
            var text = SourceTree.ReadAllText(file);
            found.AddRange(CommentLexer.Forbidden(file, text)
                .Select(s => $"{file}:{text.Take(s.Start).Count(c => c == '\n') + 1} [{s.Kind}]"));
        }

        Assert.True(found.Count == 0,
            $"{found.Count} comment(s) in code that carries none. What the code must do is its spec in docs/specs, " +
            "and the test that proves it names the requirement; delete the comment, and put a rule that is missing " +
            "into the spec:\n" + string.Join("\n", found.Take(50)));
    }

    [Theory]
    [MemberData(nameof(Snippets))]
    public void TheLexerFindsCommentsAndNothingElse(string extension, string source, int comments)
    {
        Assert.Equal(comments, CommentLexer.Comments("snippet" + extension, source).Count);
    }

    private static bool Covers(string entry, string file)
    {
        return entry.EndsWith('/') ? file.StartsWith(entry, StringComparison.Ordinal) : file == entry;
    }
}
