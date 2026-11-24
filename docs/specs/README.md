# Specs - the index of PIU Scores' feature specs

PIU Scores is spec-first, and the spec wins. How to write and change a spec: [SPECS.md](../SPECS.md).

## Specs

Each spec states how one feature of one bounded context behaves. One line each, grouped by
bounded-context folder: the spec, its prefix, and what it covers.

<!-- BEGIN SPEC LIST: generated from each spec's prefix and title; edit the specs, not these lines. -->

### api

*The rules every API caller shares: keys, versions, errors and limits.*

- [API conventions](api/conventions.md) (APICONV): versions, the mix parameter, errors, paging and Swagger
- [API credentials and limits](api/credentials-and-limits.md) (APIAUTH): who may call the API and how often

### jobs

*The rules every recurring job shares: the schedule, parking and recovery.*

- [Recurring jobs](jobs/recurring-jobs.md) (JOBS): how they are scheduled, parked and run by hand

### shell

*The rules every page shares: the frame, navigation, themes, language and the error pages.*

- [Current mix](shell/current-mix.md) (CURMIX): the mix pill and the mix every page shows
- [Languages](shell/languages.md) (LANG): which of the nine languages a page is written in
- [Navigation](shell/navigation.md) (NAV): the app bar, the menus, the bottom nav and the admin home
- [Page loading](shell/page-loading.md) (PAGE): the first response, the live connection, reconnecting and error pages
- [SEO](shell/seo.md) (SEO): the head every page serves, the sitemap and robots.txt
- [Site search](shell/site-search.md) (SEARCH): finding a chart or a player from the app bar
- [Themes](shell/themes.md) (THEME): each mix's look, Site Theme, and the colors that carry meaning

### weekly-challenge

- [Daily Step](weekly-challenge/daily-step.md) (DAILY): one chart a day, its board and the weekly Limbo Day
- [Weekly Charts](weekly-challenge/weekly-charts.md) (WEEKLY): this week's charts, their leaderboards and the monthly standings

<!-- END SPEC LIST -->

## Removed

The append-only register of identifiers that are never used again: each requirement ID removed from a
spec gets `- <ID> <former name> (removed <YYYY-MM-DD>): <reason>`, ending `. Replaced by <ID>.` where a
new requirement replaces it, and each retired prefix gets `- <PREFIX> (retired <YYYY-MM-DD>): <reason>`.

Nothing removed yet.
