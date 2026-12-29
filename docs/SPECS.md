# How PIU Scores keeps its specs

A **spec** is a short list of numbered rules saying what one feature does today, each with a worked example. A feature is a
page, a family of endpoints, a recurring job or a Discord post. People read a spec to learn what a feature does without
reading its code, and agents build and review code against it.

- **Spec-first.** A change to what a feature does is written as a spec change before any code is built, and the owner reads
  it with the tickets. The pull request that builds the change carries it in, so the specs on `main` describe the code on
  `main`.
- **The spec wins.** Where the code and a spec disagree, the code is wrong. Whoever finds that outside their own task
  reports it to the owner and changes neither. The owner has the code fixed, has the spec changed, or leaves it.
- **While an epic is being built, its mocks and tickets outrank its specs.** A builder follows the mock, then the ticket,
  then the spec. Some drift is expected, and the epic's final review brings the specs back in line with what was built.
- **A change to no behavior,** such as a refactor, has no spec change. A bug fix usually adds the example that would have
  caught the bug, and corrects the rule when the rule described the bug too.

## Where they live

- **`docs/specs/<bounded-context>/<feature>.md`:** one folder per bounded context, named for its vertical in kebab case
  (`ScoreTracker.ScoreLedger` is `score-ledger/`), and one file per feature. `shell/` holds the rules every page shares,
  `api/` every caller of the API, and `jobs/` every recurring job.
- **To find one,** run `git grep "^# " docs/specs`, or search for the page, endpoint or job it claims.
- **[docs/specs/README.md](specs/README.md)** keeps the Removed register. Nothing else goes in `docs/specs/`.

## What one looks like

```markdown
---
prefix: WEEKLY
claims:
  routes: [/WeeklyCharts]
  jobs: [update-weekly-charts]
---
# Weekly charts - the charts everyone plays this week

## Purpose

What the feature does and for whom, in a few sentences.

## Requirements

### Requirement: WEEKLY-001 The board rotates when its week ends
Each mix's weekly board MUST be rotated by the first daily run after its week expires, at 05:00 UTC
on a Monday.

#### Scenario: the Monday rotation
- **GIVEN** the Phoenix 2 board's week expires at 05:00 UTC on 2026-11-23
- **WHEN** `update-weekly-charts` runs at 05:00 UTC on 2026-11-23
- **THEN** the finishing placements are written to the placement history
- **AND** fresh charts are drawn, leaving out recently used ones
```

(An illustration of the shape, not the real spec.)

- **Front matter** holds the spec's `prefix` and, optionally, the `claims` it makes: `routes` (as the page writes them),
  `api` (as `GET api/v2/...`), `jobs`, `discord` (posts and commands) and `events` (bus messages it publishes). One spec at
  most claims a surface.
- **One title, then `## Purpose`, then `## Requirements`.**
- **A requirement** is a `### Requirement: <PREFIX>-<NNN> <name>` heading and one statement with MUST, MUST NOT, SHALL or
  SHALL NOT, never SHOULD or MAY. It has at least one `#### Scenario:`, with exactly one WHEN and at least one THEN. A
  scenario's table of examples, when it has one, comes last.
- **Write rules at the level people talk about the feature,** not where the code branches. Rules that always change
  together are one rule with a table. A spec holds 10 to 25 of them, and past 30 the feature is split.
- **A rule that a setting switches** opens by naming it, the way every other spec does: *Where recurring jobs are parked
  (`PreventRecurringJobs`)*. A spec never says whether a setting is on.
- **A feature toggle is not a setting.** A spec describes its feature as if it were Live and never mentions the toggle
  ([feature-toggles.md](specs/shell/feature-toggles.md)), so taking one out changes no spec.
- **Another system is named only where the feature works with it,** in one sentence saying its behavior isn't described.
- **Examples are made up:** invented players, communities and scores, and `example.com` addresses. Songs and charts may be
  real.
- **No history:** no pull request, issue or ticket numbers, and no status.
- **Safe to publish:** no key, token or connection string, nobody's email, real name or login, and no internal address.
  Say who may do what, never how to get around it. A limit that would help someone abuse a feature is said only to exist.

## Tests name what they verify

A test that proves a requirement names it: `[Trait("Verifies", "WEEKLY-001")]`, one trait for each it proves.

- Any suite CI runs counts. A journey through the whole site proves how the parts fit together, so it names none.
- `dotnet test --filter "Verifies=WEEKLY-001"` runs one requirement's tests.
- The traits are the only map from rules to tests. Code carries no comment naming a rule ([CLAUDE.md](../CLAUDE.md#comments)).
- **Every new or changed requirement brings its test in the same pull request.** `RequirementCoverageTests` holds the specs
  whose every rule has one. A new spec joins that list when it's added, and the list only grows.

## Changing or removing a requirement

- **Reworded,** or with other values or examples: it keeps its ID.
- **Replaced,** because its subject, trigger or outcome changed: the new rule takes a new ID, and the old one is removed.
- **Removed:** it leaves the spec, every trait naming it goes, and the Removed register gets a line. Retiring a whole
  feature records each of its IDs and its prefix.
- **IDs are never reused or renumbered once merged.** A new rule takes its spec's next free number, and when two branches
  take the same one, the second to merge moves on.
- **An ID named in a spec is a live one.**
- **A new spec** takes a prefix no spec has used or retired: two to eight capitals or digits, starting with a letter, and
  not a word that already means something here, such as ADR, SHA or UTF.

`SpecRatchetTests` checks the shape, the IDs, the claims and the traits. It can't see a rule that was removed or replaced
without its line in the register: that's on whoever takes it out.
