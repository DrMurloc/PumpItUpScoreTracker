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

### catalog

- [Bulk Add Charts](catalog/bulk-add-charts.md) (BULKADD): adding a patch's new songs and charts
- [The chart catalog](catalog/chart-catalog.md) (CATALOG): songs, charts and mixes, and the catalog API
- [Chart Details](catalog/chart-details.md) (DETAILS): a chart's dialog on any list
- [The chart page](catalog/chart-page.md) (CPAGE): one chart's own address and record
- [Chart skills](catalog/chart-skills.md) (SKILLS): Core Skills and Features read against the folder
- [Versions](catalog/chart-versions.md) (VERSION): which patch of each mix a chart arrived in
- [Chart videos](catalog/chart-videos.md) (VIDEO): a chart's video and which side it plays
- [Export CSV](catalog/charts-export.md) (EXPORT): the chart list as a spreadsheet
- [Charts](catalog/charts.md) (CHARTS): search and filter a mix's charts, and your Favorites and To Do lists
- [Mix Changes](catalog/mix-changes.md) (MIXDIFF): what moved, arrived and left between two mixes
- [PIU Center analysis](catalog/piucenter-analysis.md) (PIUC): the weekly crawl, the snapshot upload and the chart skills API
- [Channels](catalog/song-channels.md) (CHANNEL): the folder a song sits in on each mix
- [Step chart](catalog/step-chart.md) (STEPS): a chart's arrows, sections and where runs ended

### jobs

*The rules every recurring job shares: the schedule, parking and recovery.*

- [Recurring jobs](jobs/recurring-jobs.md) (JOBS): how they are scheduled, parked and run by hand

### score-ledger

- [Chart leaderboard](score-ledger/chart-leaderboard.md) (CHARTLB): a chart's board from World to your rivals
- [Lifebar Calculator](score-ledger/life-calculator.md) (LIFECALC): what a miss costs and how combo earns it back
- [Personal bests](score-ledger/personal-bests.md) (BEST): what becomes a player's record on a chart
- [Phoenix Score Calculator](score-ledger/phoenix-score-calculator.md) (PSCALC): the score formula, grades and awards, and what real scores look like
- [Plays API](score-ledger/plays-api.md) (PLAYAPI): plays a tool posts for a player, gathered into sittings
- [Recording a score](score-ledger/recording-scores.md) (RECORD): the Record Score form and the v1 record API
- [Score batches](score-ledger/score-batches.md) (BATCH): when saved scores are announced
- [Score history](score-ledger/score-history.md) (HISTORY): every play recorded on a player's charts
- [Scores API](score-ledger/scores-api.md) (SCOREAPI): a player's bests, plays and sessions for tools
- [Spreadsheet upload](score-ledger/spreadsheet-upload.md) (SHEET): a CSV of scores on the Import Scores page
- [Undo](score-ledger/undo.md) (UNDO): what a session is, and taking one import or play session back
- [Upload XX Scores](score-ledger/xx-score-upload.md) (XXUP): a spreadsheet of letter grades for older mixes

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
