# How PIU Scores keeps its specs

A **spec** is numbered rules saying what one feature does today, each with a worked example. A feature is a page, a family of
endpoints, a recurring job or a Discord post.

- **Spec-first.** A change to what a feature does is written as a spec change before any code.
- **The spec wins.** Where the code and a spec disagree, the code is wrong. Found outside your own task: report it and change
  neither.

## Where they live

**`docs/specs/<bounded-context>/<feature>.md`,** the folder named for its vertical. `shell/` holds the rules every page shares,
`api/` every caller of the API, and `jobs/` every recurring job.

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

- **`claims`** are optional: `routes`, `api` (as `GET api/v2/...`), `jobs`, `discord` and `events`.
- **Write rules at the level people talk about the feature,** not where the code branches.
- **A spec never mentions its feature's toggle:** it describes the feature as if it were Live.
- **Players and communities in examples are invented.**

## Tests name what they verify

A test that proves a requirement names it: `[Trait("Verifies", "WEEKLY-001")]`, one trait for each it proves.

- **Every new or changed requirement brings its test in the same pull request.**
- **A new spec joins the list** in `RequirementCoverageTests`.

## Changing or removing a requirement

- **Reworded,** or with other values or examples: it keeps its ID.
- **Replaced,** because its subject, trigger or outcome changed: the new rule takes a new ID.
- **Removed:** it leaves the spec, and the [Removed register](specs/README.md) gets a line.
