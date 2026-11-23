# Specs - the index of PIU Scores' feature specs

PIU Scores is spec-first, and the spec wins. How to write and change a spec: [SPECS.md](../SPECS.md).

## Specs

Each spec states how one feature of one bounded context behaves. One line each, grouped by
bounded-context folder: the spec, its prefix, and what it covers.

<!-- BEGIN SPEC LIST: generated from each spec's prefix and title; edit the specs, not these lines. -->

### weekly-challenge

- [Daily Step](weekly-challenge/daily-step.md) (DAILY): one chart a day, its board and the weekly Limbo Day
- [Weekly Charts](weekly-challenge/weekly-charts.md) (WEEKLY): this week's charts, their leaderboards and the monthly standings

<!-- END SPEC LIST -->

## Removed

The append-only register of identifiers that are never used again: each requirement ID removed from a
spec gets `- <ID> <former name> (removed <YYYY-MM-DD>): <reason>`, ending `. Replaced by <ID>.` where a
new requirement replaces it, and each retired prefix gets `- <PREFIX> (retired <YYYY-MM-DD>): <reason>`.

Nothing removed yet.
