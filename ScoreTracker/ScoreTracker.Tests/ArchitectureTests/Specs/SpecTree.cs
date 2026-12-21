using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>Every spec under <c>docs/specs/</c>, the README, and every file that sits there, read once.</summary>
internal sealed class SpecTree
{
    private SpecTree(IReadOnlyList<SpecFile> specs, string? readme, IReadOnlyList<string> files)
    {
        Specs = specs;
        Readme = readme;
        Files = files;
    }

    public IReadOnlyList<SpecFile> Specs { get; }

    public string? Readme { get; }

    public IReadOnlyList<string> Files { get; }

    public IReadOnlySet<string> LiveIds => Specs.SelectMany(s => s.Requirements).Select(r => r.Id).ToHashSet();

    public static SpecTree OnDisk()
    {
        var files = SourceTree.Files().Where(f => f.StartsWith("docs/specs/", StringComparison.Ordinal))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
        var texts = files.Where(IsSpecPath).ToDictionary(f => f, f => SpecReader.ReadText(SourceTree.FullPath(f)));
        var readme = files.Contains("docs/specs/README.md")
            ? SpecReader.ReadText(SourceTree.FullPath("docs/specs/README.md"))
            : null;
        return Of(texts, readme, files);
    }

    public static SpecTree Of(IReadOnlyDictionary<string, string> specs, string? readme,
        IReadOnlyList<string>? files = null)
    {
        var read = specs.OrderBy(s => s.Key.Split('/')[2], StringComparer.Ordinal)
            .ThenBy(s => s.Key.Split('/')[^1], StringComparer.Ordinal)
            .Select(s => SpecReader.Read(s.Key, s.Value)).ToList();
        var all = files ?? specs.Keys.Concat(readme == null ? Array.Empty<string>() : new[] { "docs/specs/README.md" })
            .ToList();
        return new SpecTree(read, readme, all);
    }

    public IReadOnlyList<SpecViolation> Violations()
    {
        return Specs.SelectMany(SpecLint.Shape)
            .Concat(Specs.SelectMany(SpecLint.Safety))
            .Concat(SpecLint.Tree(Specs, Readme))
            .Concat(SpecLint.Readme(Readme))
            .Concat(SpecLint.Layout(Files))
            .ToList();
    }

    private static bool IsSpecPath(string path)
    {
        var parts = path.Split('/');
        return parts.Length == 4 && parts[3].EndsWith(".md", StringComparison.Ordinal);
    }
}

/// <summary>
///     The <c>[Trait("Verifies", "&lt;ID&gt;")]</c> attributes in the suites CI runs: <c>ScoreTracker.Tests</c> and
///     every <c>ScoreTracker.Tests.*</c> project, never the exploration workbench. Only the attribute form counts
///     and comments are never read, so prose that mentions an ID never bites.
/// </summary>
internal static class VerifiesTraits
{
    private static readonly Regex Attribute = new(
        @"(?<=[\[,]\s*)(?:Xunit\.)?Trait\s*\(\s*""(?<key>[Vv]erifies)""\s*,\s*(?<value>[^)]*)\)", RegexOptions.Compiled);

    private static readonly Regex PlainId = new(@"^\s*""(?<id>[A-Z][A-Z0-9]{1,7}-\d{3})""\s*$", RegexOptions.Compiled);

    public static IReadOnlyList<string> TestFiles()
    {
        return SourceTree.Files()
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) && !CommentLexer.IsExcluded(f))
            .Where(f => f.StartsWith("ScoreTracker/ScoreTracker.Tests/", StringComparison.Ordinal) ||
                        f.StartsWith("ScoreTracker/ScoreTracker.Tests.", StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>Each trait's file and ID, and each one that is not a plain <c>"PREFIX-NNN"</c> literal.</summary>
    public static (IReadOnlyList<(string File, string Id)> Named, IReadOnlyList<string> Malformed) Scan(
        IEnumerable<(string File, string Text)> files)
    {
        var named = new List<(string, string)>();
        var malformed = new List<string>();
        foreach (var (file, text) in files)
        foreach (Match m in Attribute.Matches(CommentLexer.WithoutComments(file, text)))
        {
            var id = PlainId.Match(m.Groups["value"].Value);
            if (m.Groups["key"].Value != "Verifies" || !id.Success)
                malformed.Add($"{file}: {m.Value} - a Verifies trait is written Trait(\"Verifies\", \"<PREFIX>-<NNN>\")");
            else
                named.Add((file, id.Groups["id"].Value));
        }

        return (named, malformed);
    }
}
