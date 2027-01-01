using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests.Specs;

/// <summary>
///     Every requirement of a held spec is named by a test. docs/SPECS.md: every requirement has a test, and a
///     test that proves one names it with <c>[Trait("Verifies", "&lt;ID&gt;")]</c>. The specs were extracted from
///     code that predates them, so many requirements had no naming test on the day they were written;
///     <see cref="HeldSpecs" /> is the check's scope, the specs whose every requirement a test names. It only
///     grows: a spec joins in the pull request that names its last requirement, and a new spec joins in the
///     pull request that adds it. Nothing on it is waiting to be fixed, so it is not a list of offenders.
/// </summary>
public sealed class RequirementCoverageTests
{
    private static readonly HashSet<string> HeldSpecs = new(StringComparer.Ordinal)
    {
        "docs/specs/catalog/artists.md",
        "docs/specs/catalog/chart-list.md",
        "docs/specs/catalog/chart-versions.md",
        "docs/specs/catalog/charts.md",
        "docs/specs/catalog/ghost-charts.md",
        "docs/specs/catalog/mixes.md",
        "docs/specs/catalog/new-patch.md",
        "docs/specs/catalog/pql.md",
        "docs/specs/catalog/songs.md",
        "docs/specs/catalog/step-chart-releases.md",
        "docs/specs/chart-intelligence/pumbility-presence.md",
        "docs/specs/chart-intelligence/similar-charts.md",
        "docs/specs/communities/community-activity.md",
        "docs/specs/communities/community-map.md",
        "docs/specs/communities/places.md",
        "docs/specs/event-competition/march-of-murlocs-breakdown.md",
        "docs/specs/event-competition/tournaments.md",
        "docs/specs/identity/setup.md",
        "docs/specs/leaderboards/leaderboards.md",
        "docs/specs/leaderboards/player-numbers.md",
        "docs/specs/official-mirror/score-check.md",
        "docs/specs/official-mirror/sessions-import.md",
        "docs/specs/official-mirror/tag-renames.md",
        "docs/specs/operations/admin-home.md",
        "docs/specs/operations/run-log.md",
        "docs/specs/operations/site-health.md",
        "docs/specs/operations/transient-issues.md",
        "docs/specs/player-progress/pumbility-calculator.md",
        "docs/specs/player-progress/ratings.md",
        "docs/specs/player-progress/session-story.md",
        "docs/specs/randomizer/chart-randomizer.md",
        "docs/specs/randomizer/draw-plan.md",
        "docs/specs/randomizer/live-draw.md",
        "docs/specs/randomizer/tournament-draws.md",
        "docs/specs/recaps/recap-2026-achievements.md",
        "docs/specs/recaps/recap-2026-badges.md",
        "docs/specs/recaps/recap-2026-everybody-else.md",
        "docs/specs/recaps/recap-2026-flags-and-communities.md",
        "docs/specs/recaps/recap-2026-types-and-years.md",
        "docs/specs/recaps/recap-2026.md",
        "docs/specs/recaps/recaps.md",
        "docs/specs/score-ledger/personal-bests.md",
        "docs/specs/score-ledger/plays-api.md",
        "docs/specs/score-ledger/score-history.md",
        "docs/specs/score-ledger/scores-api.md",
        "docs/specs/shell/chart-components.md",
        "docs/specs/shell/choosing-charts.md",
        "docs/specs/shell/components.md",
        "docs/specs/shell/feature-toggles.md",
        "docs/specs/shell/game-components.md",
        "docs/specs/shell/menu-import.md",
        "docs/specs/shell/mix-parts.md",
        "docs/specs/shell/recent-pages.md",
        "docs/specs/shell/status-components.md",
        "docs/specs/shell/storybook.md",
        "docs/specs/shell/wires.md",
        "docs/specs/weekly-challenge/weekly-page.md",
    };

    [Fact]
    public void EveryRequirementOfAHeldSpecIsNamedByATest()
    {
        var tree = SpecTree.OnDisk();
        var onDisk = tree.Specs.Select(s => s.Path).ToHashSet(StringComparer.Ordinal);
        var missing = HeldSpecs.Where(s => !onDisk.Contains(s)).ToList();
        Assert.True(missing.Count == 0, "HeldSpecs names a spec that is not on disk: " + string.Join(", ", missing));

        var named = VerifiesTraits.Scan(VerifiesTraits.TestFiles().Select(f => (f, SourceTree.ReadAllText(f))))
            .Named.Select(n => n.Id).ToHashSet(StringComparer.Ordinal);
        var unnamed = tree.Specs.Where(s => HeldSpecs.Contains(s.Path))
            .SelectMany(s => s.Requirements.Where(r => !named.Contains(r.Id)).Select(r => $"{s.Path}: {r.Id} {r.Name}"))
            .ToList();
        Assert.True(unnamed.Count == 0,
            "A held spec's requirement has no test naming it. Add the test that proves it, with [Trait(\"Verifies\", \"<ID>\")]:\n" +
            string.Join("\n", unnamed));
    }
}
