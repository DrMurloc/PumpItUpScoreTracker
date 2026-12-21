using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     No tracked text cites the design docs. They were the record of why the code is the way it is until each
///     feature had a spec; the spec extraction retired them, and their history is in git, so a citation of one now
///     points at nothing. Code and docs cite the requirement that holds the rule instead (docs/SPECS.md).
///     <para>
///         Two checks: (1) no C#, Razor, CSS, JS, Python, JSON, markdown or YAML file holds the retired folder's
///         path, and no markdown link inside <c>docs/</c> lands in it; (2) every relative <c>.md</c> link inside
///         <c>docs/</c> lands on a file. EF migrations are exempt from the first: an applied migration is never
///         edited, so its old comments keep the paths they were written with. Section and decision anchors are not
///         checked.
///     </para>
/// </summary>
public sealed class DesignDocCitationTests
{
    private static readonly string[] TextExtensions =
        { ".cs", ".razor", ".cshtml", ".css", ".js", ".py", ".json", ".md", ".yml", ".yaml" };

    private static readonly string[] Exempt = { "ScoreTracker/ScoreTracker.Data/Migrations/" };

    private static readonly string Folder = "docs/" + "design/";

    private static readonly Regex MarkdownLink = new(@"\]\(([^)\s]+?\.md)(?:#[^)\s]*)?\)", RegexOptions.Compiled);

    private static readonly Regex AnyLink = new(@"\]\(([^)\s]+)\)", RegexOptions.Compiled);

    private static readonly Regex Scheme = new(@"^[a-zA-Z][a-zA-Z0-9+.-]*:", RegexOptions.Compiled);

    public static IEnumerable<object[]> Lines()
    {
        static object[] Row(string file, string line, bool cites)
        {
            return new object[] { file, line, cites };
        }

        yield return Row("ScoreTracker/X.cs", "/// The rule (" + Folder + "old-plan.md D27).", true);
        yield return Row("ScoreTracker/X.cs", "a path written " + Folder.Replace('/', '\\') + "old-plan.md", true);
        yield return Row("docs/SPECS.md", "[the doc](" + "design" + "/old-plan.md#scope)", true);
        yield return Row("docs/specs/README.md", "[the doc](../" + "design" + "/old-plan.md)", true);
        yield return Row("docs/SPECS.md", "[the folder](" + "design" + "/)", true);
        yield return Row("docs/SPECS.md", "[the register](specs/README.md)", false);
        yield return Row("docs/SPECS.md", "the design system is docs/DESIGN-SYSTEM.md", false);
        yield return Row("README.md", "[a design](https://example.org/" + "design" + "/x.md)", false);
    }

    [Fact]
    public void NoTrackedTextCitesTheDesignDocs()
    {
        var kinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var found = new List<string>();
        foreach (var file in SourceTree.Files().Where(IsText).Where(f => !IsExempt(f)))
        {
            kinds.Add(Path.GetExtension(file));
            var lines = SourceTree.ReadAllText(file).Split('\n');
            for (var i = 0; i < lines.Length; i++)
                if (Cites(file, lines[i]))
                    found.Add($"{file}:{i + 1}");
        }

        foreach (var kind in new[] { ".cs", ".razor", ".cshtml", ".css", ".js", ".py", ".json", ".md", ".yml" })
            Assert.True(kinds.Contains(kind), $"The scan read no {kind} file, so it is not reading the tree.");
        Assert.True(found.Count == 0,
            "These lines cite the retired design docs, which point at nothing now; cite the requirement that holds " +
            "the rule instead (docs/SPECS.md):" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Theory]
    [MemberData(nameof(Lines))]
    public void TheCheckFindsACitationOfTheRetiredFolder(string file, string line, bool cites)
    {
        Assert.Equal(cites, Cites(file, line));
    }

    [Fact]
    public void EveryRelativeMarkdownLinkInsideDocsResolves()
    {
        var linked = 0;
        var broken = new List<string>();
        foreach (var file in SourceTree.Files()
                     .Where(f => f.StartsWith("docs/", StringComparison.Ordinal)
                                 && f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)))
        {
            var folder = Path.GetDirectoryName(SourceTree.FullPath(file))!;
            foreach (var target in RelativeMarkdownLinks(SourceTree.ReadAllText(file)))
            {
                linked++;
                if (!File.Exists(Path.GetFullPath(Path.Combine(folder, target)))) broken.Add($"{file}: {target}");
            }
        }

        Assert.True(linked > 0, "The scan found no relative markdown links in docs/, so it is reading nothing.");
        Assert.True(broken.Count == 0,
            "These links inside docs/ land on no file:" +
            Environment.NewLine + string.Join(Environment.NewLine, broken.Distinct().OrderBy(b => b, StringComparer.Ordinal)));
    }

    [Theory]
    [InlineData("[ARCHITECTURE.md](../ARCHITECTURE.md)", "../ARCHITECTURE.md")]
    [InlineData("[§4](guide.md#4-a-section)", "guide.md")]
    [InlineData("[PR](https://example.org/a.md)", null)]
    [InlineData("[home](/docs/README.md)", null)]
    [InlineData("[code](../ScoreTracker/Program.cs)", null)]
    public void TheLinkPatternFindsRelativeMarkdownLinks(string text, string? expected)
    {
        Assert.Equal(expected, RelativeMarkdownLinks(text).SingleOrDefault());
    }

    [Fact]
    public void TheWalkFindsAKnownFileAndSkipsBuildOutput()
    {
        var files = SourceTree.Files().ToHashSet(StringComparer.Ordinal);

        Assert.Contains("docs/SPECS.md", files);
        Assert.Contains("ScoreTracker/ScoreTracker.Tests/ArchitectureTests/SourceTree.cs", files);
        Assert.DoesNotContain(files, f => SourceTree.IsSkipped(f));
    }

    [Theory]
    [InlineData("ScoreTracker/ScoreTracker.Tests/bin/Debug/x.dll", true)]
    [InlineData("ScoreTracker/ScoreTracker.Data/obj/project.assets.json", true)]
    [InlineData(".claude/worktrees/other/docs/x.md", true)]
    [InlineData(".git/HEAD", true)]
    [InlineData("docs/specs/README.md", false)]
    [InlineData("ScoreTracker/ScoreTracker.Tests/ArchitectureTests/SourceTree.cs", false)]
    public void TheWalkJudgesFoldersOnTheRepoRelativePath(string relativePath, bool skipped)
    {
        Assert.Equal(skipped, SourceTree.IsSkipped(relativePath));
    }

    private static bool IsText(string file)
    {
        return TextExtensions.Any(e => file.EndsWith(e, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsExempt(string file)
    {
        return Exempt.Any(e => file.StartsWith(e, StringComparison.Ordinal));
    }

    private static bool Cites(string file, string line)
    {
        if (line.Contains(Folder, StringComparison.Ordinal)
            || line.Contains(Folder.Replace('/', '\\'), StringComparison.Ordinal))
            return true;
        if (!file.StartsWith("docs/", StringComparison.Ordinal)
            || !file.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            return false;
        var from = file.Contains('/') ? file[..file.LastIndexOf('/')] : "";
        return AnyLink.Matches(line)
            .Select(m => m.Groups[1].Value.Split('#')[0])
            .Where(t => t.Length > 0 && !Scheme.IsMatch(t) && !t.StartsWith('/'))
            .Any(t => Normalize(from + "/" + t).StartsWith(Folder, StringComparison.Ordinal));
    }

    private static string Normalize(string path)
    {
        var parts = new List<string>();
        foreach (var part in path.Replace('\\', '/').Split('/'))
            if (part == "..")
            {
                if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
            }
            else if (part.Length > 0 && part != ".")
            {
                parts.Add(part);
            }

        return string.Join('/', parts) + (path.EndsWith('/') ? "/" : "");
    }

    private static IEnumerable<string> RelativeMarkdownLinks(string text)
    {
        return MarkdownLink.Matches(text)
            .Select(m => m.Groups[1].Value)
            .Where(t => !Scheme.IsMatch(t) && !t.StartsWith('/'));
    }
}
