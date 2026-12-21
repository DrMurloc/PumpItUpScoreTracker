using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>
///     The specs keep the shape docs/SPECS.md gives them and nothing a public repo must not carry. Specs win
///     (docs/SPECS.md): they are the record of what each feature must do, read by people and by every change
///     that touches the feature, so a spec that drifts from its own grammar stops being checkable, and a spec
///     that names a host, a key or a player's address publishes it.
///     <para>
///         Shape: one title, a Purpose and Requirements; each requirement's statement says MUST or SHALL and
///         never SHOULD or MAY; each scenario has one WHEN and at least one THEN; no Status or Out lines; at most
///         30 requirements. Front matter holds a prefix and, optionally, claims (routes, api, jobs, discord,
///         events), and nothing else. Identity: every ID is unique and takes its spec's prefix; a prefix is two
///         to eight capitals or digits starting with a letter, declared by one spec, never reserved or retired;
///         a removed ID never comes back; a surface is claimed by one spec, and every recurring job is; an ID a
///         spec mentions is live, and so is the ID every <c>Verifies</c> trait names. The README holds the
///         register of removed IDs and lists no spec, because the files are the list. The rules are
///         <c>SpecLint</c>'s.
///     </para>
/// </summary>
public sealed class SpecRatchetTests
{
    private const string JobRegistrations = "ScoreTracker/ScoreTracker/Program.cs";

    private static readonly Regex JobId = new(
        @"^\s*\(""(?<id>[^""]+)"",\s*r => r\.\w+\(\)|AddOrUpdate(?:<\w+>)?\(\s*""(?<id>[^""]+)""",
        RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Lazy<SpecTree> Tree = new(SpecTree.OnDisk);

    [Fact]
    public void EverySpecHasTheShapeSpecsMdGives()
    {
        var tree = Tree.Value;
        Assert.True(tree.Specs.Count > 0, "no spec found under docs/specs - the walk read nothing");
        Assert.True(tree.Specs.Sum(s => s.Requirements.Count) >= tree.Specs.Count,
            "fewer requirements than specs - the reader is missing them");
        AssertNone("shape", "Fix the spec to the shape docs/SPECS.md gives.");
    }

    [Fact]
    public void NoSpecCarriesWhatAPublicRepoMustNot()
    {
        AssertNone("safety",
            "This repo is public: use example.com addresses and invented players, and never a host, key, id or pull request number.");
    }

    [Fact]
    public void EveryRequirementIdIsUniqueAndTakesItsSpecsPrefix()
    {
        AssertNone("ids", "An ID is <PREFIX>-<NNN> on its spec's prefix, and never changes once committed.");
    }

    [Fact]
    public void EveryPrefixIsDeclaredOnce()
    {
        AssertNone("prefixes", "Each spec declares its own prefix: two to eight capitals or digits, not reserved.");
    }

    [Fact]
    public void NoRemovedIdentifierIsUsedAgain()
    {
        AssertNone("removed", "The README's Removed register holds IDs and prefixes that never come back.");
    }

    [Fact]
    public void EverySurfaceIsClaimedOnce()
    {
        AssertNone("claims", "A route, endpoint, job, Discord surface or event belongs to one spec.");
    }

    [Fact]
    [Trait("Verifies", "JOBS-001")]
    public void EveryRecurringJobIsClaimedByASpecAndEveryClaimedJobExists()
    {
        var registered = JobId.Matches(SourceTree.ReadAllText(JobRegistrations)).Select(m => m.Groups["id"].Value)
            .ToHashSet();
        Assert.True(registered.Count > 0, $"no recurring job found in {JobRegistrations} - the scan read nothing");
        var claims = Tree.Value.Specs
            .SelectMany(s => s.Claims.GetValueOrDefault("jobs", Array.Empty<string>()).Select(id => (Spec: s, Id: id)))
            .ToArray();
        var claimed = claims.Select(c => c.Id).ToHashSet();
        var problems = registered.Except(claimed).Select(id => $"{id}: no spec claims it")
            .Concat(claimed.Except(registered).Select(id => $"{id}: a spec claims it, and the site doesn't register it"))
            .Concat(claims.Where(c => !c.Spec.Requirements.Any(r => r.Lines.Any(l => l.Text.Contains($"`{c.Id}`"))))
                .Select(c => $"{c.Id}: {c.Spec.Path} claims it, and none of its requirements names it"))
            .ToList();
        Assert.True(problems.Count == 0,
            "A recurring job is claimed, under jobs in its front matter, by the spec whose requirements state when it runs and what it does:\n" +
            string.Join("\n", problems));
    }

    [Fact]
    public void EveryIdASpecMentionsIsALiveRequirement()
    {
        AssertNone("mentions", "Cite a requirement that exists, or drop the citation.");
    }

    [Fact]
    public void EveryVerifiesTraitNamesALiveRequirement()
    {
        var files = VerifiesTraits.TestFiles();
        Assert.True(files.Count > 0, "no test file found - the walk read nothing");
        var (named, malformed) = VerifiesTraits.Scan(files.Select(f => (f, SourceTree.ReadAllText(f))));
        Assert.True(named.Count > 0, "no Verifies trait found in the test suites - the scan read nothing");
        var live = Tree.Value.LiveIds;
        var dead = named.Where(n => !live.Contains(n.Id)).Select(n => $"{n.File}: {n.Id} names no live requirement");
        var problems = malformed.Concat(dead).ToList();
        Assert.True(problems.Count == 0,
            "A Verifies trait names a requirement in docs/specs as a plain \"<PREFIX>-<NNN>\" literal:\n" +
            string.Join("\n", problems));
    }

    [Fact]
    public void TheReadmeKeepsTheRemovedRegisterAndListsNoSpec()
    {
        AssertNone("readme", "docs/specs/README.md keeps the ## Removed register, and no list of specs: git grep \"^# \" docs/specs prints one.");
    }

    [Fact]
    public void OnlySpecsAndTheReadmeSitUnderDocsSpecs()
    {
        AssertNone("layout", "docs/specs holds the README and <context>/<feature>.md specs only.");
    }

    private static void AssertNone(string rule, string advice)
    {
        var found = Tree.Value.Violations().Where(v => v.Rule == rule).ToList();
        Assert.True(found.Count == 0, advice + "\n" + string.Join("\n", found));
    }
}
