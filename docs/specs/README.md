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

### chart-comments

- [Chart comments](chart-comments/chart-comments.md) (COMMENT): public and community threads on a chart
- [Links in comments](chart-comments/comment-links.md) (CLINK): what links, which sites are trusted, and the warning
- [Comment moderation](chart-comments/comment-moderation.md) (CMOD): reports, removal, mutes and Reported comments
- [Comment translation](chart-comments/comment-translation.md) (CXLATE): reading comments in your language
- [Personal notes](chart-comments/personal-notes.md) (NOTE): notes on a chart only you can read
- [Step chart comments](chart-comments/step-chart-comments.md) (STEPCMT): comments on a second of the step chart

### chart-intelligence

- [Chart Stats](chart-intelligence/chart-stats.md) (CSTATS): a chart's difficulty, passes, scores, letters, plates and history
- [Community tier lists](chart-intelligence/community-tier-lists.md) (CTIER): Pass Difficulty, Score Difficulty, PG and Chabala
- [Download image](chart-intelligence/download-image.md) (DLIMG): a picture of the list you are looking at
- [Folder Stats](chart-intelligence/folder-stats.md) (FSTATS): where you stand in a tier list folder
- [Hardmode charts](chart-intelligence/hardmode-charts.md) (HMLIST): the week's rarest charts and the difficulty glow
- [Personalized Breakdown](chart-intelligence/personalized-breakdown.md) (PERSBRK): how your personalized list was built
- [Personalized](chart-intelligence/personalized-tier-list.md) (PERSTL): a folder ranked against players like you
- [PUMBILITY top 50s by title](chart-intelligence/pumbility-presence.md) (PRESENCE): where a chart sits on the PUMBILITY ladder
- [PUMBILITY tier lists](chart-intelligence/pumbility-tier-list.md) (PMBTL): which charts players keep in their top 50
- [Scoring levels and Difficulty By Letter](chart-intelligence/scoring-levels.md) (SCLVL): how hard a chart is to score
- [Similar charts](chart-intelligence/similar-charts.md) (SIMILAR): the charts that play like this one
- [Speed](chart-intelligence/speed-tier-list.md) (SPEED): a folder banded by notes per second
- [Tier Lists](chart-intelligence/tier-lists.md) (TIERS): a folder's charts in sections by how hard they are

### communities

- [Communities](communities/communities.md) (CMTY): the directory, joining, leaving, invites, World and regions
- [Community leaderboard](communities/community-leaderboard.md) (CBOARD): a community's rankings
- [Community members](communities/community-members.md) (MEMBERS): roles, permissions, bans and the creator's settings
- [The PIU Scores bot](communities/discord-bot.md) (BOT): /piu commands, how posts render, and the gateway watchdog
- [Discord feeds](communities/discord-feeds.md) (FEEDS): registering a channel, and the Weekly Charts and Daily Step posts
- [Discord title roles](communities/discord-roles.md) (ROLES): a community's server, its role table and the nightly check
- [Discord session cards](communities/session-cards.md) (CARD): a community channel's card per session, and the titles card

### community-tools

- [Developers](community-tools/developer-console.md) (CONSOLE): registering a tool and running its console
- [Community Tools](community-tools/directory.md) (TOOLDIR): the directory of tools and the invite page
- [PIUGame session (Session mode)](community-tools/piugame-session.md) (PGSESS): handing a player's piugame session to a trusted tool
- [Sharing](community-tools/sharing.md) (SHARE): which players a tool can read, and how players share with it
- [Insights](community-tools/tool-insights.md) (INSIGHT): what a tool's keys, deliveries and listing are doing
- [Tool Review](community-tools/tool-review.md) (REVIEW): listing approvals, every tool and maker bans
- [Webhook deliveries](community-tools/webhook-deliveries.md) (DELIVERY): what a tool's server receives and how retries work
- [Webhooks](community-tools/webhooks.md) (HOOKS): setting up how a tool hears about new scores

### event-competition

- [March of Murlocs session breakdown](event-competition/march-of-murlocs-breakdown.md) (MOMBRK): one session in full
- [March of Murlocs Planner](event-competition/march-of-murlocs-planner.md) (MOMPLAN): a set built from your record book
- [March of Murlocs recording](event-competition/march-of-murlocs-recording.md) (MOMREC): drafting, importing and publishing a session
- [March of Murlocs](event-competition/march-of-murlocs.md) (MOM): the quarterly stamina ladder, its boards and scoring
- [Qualifiers](event-competition/qualifiers.md) (QUAL): a tournament's qualifier board, submissions and organizer screen
- [Tournaments](event-competition/tournaments.md) (TOURN): listed tournaments, running one, and its staff

### home-page

- [By-Level Breakdown](home-page/by-level-breakdown.md) (BYLEVEL): one graph of your scores by level
- [Compete widgets](home-page/compete-widgets.md) (COMPWID): Weekly Charts, Daily Step and the highlights feeds
- [Home page](home-page/home-page.md) (HOME): your own pages of widgets
- [Progress widgets](home-page/progress-widgets.md) (PROGWID): Account Stats, Competitive Level and Folder Levels
- [Quick Record and Import Scores](home-page/quick-record-and-import-scores.md) (QUICKREC): the two widgets that bring scores in
- [Suggested Charts](home-page/suggested-charts.md) (SUGGEST): charts picked for you, by goal

### identity

- [Account purge](identity/account-purge.md) (PURGE): permanently deleting merged-away and deleted accounts
- [Account](identity/account.md) (ACCOUNT): your profile, preferences, Your Data downloads and personal API token
- [Avatar](identity/avatar.md) (AVATAR): wearing your PIUGAME avatar or one you choose
- [Your Data: Delete](identity/delete-my-data.md) (DELDATA): deleting chosen data now, or your account after seven days
- [Merge Accounts](identity/merge-accounts.md) (MERGE): keeping one account when you have two
- [Set up your account](identity/setup.md) (SETUP): between first sign-in and your home page
- [Sign-in methods](identity/sign-in-methods.md) (SIGNMETH): connecting and disconnecting the ways you sign in
- [Sign-in](identity/sign-in.md) (SIGNIN): signing in with Discord, Google or PIUGAME, and signing out
- [Welcome, About and Privacy](identity/welcome-page.md) (WELCOME): what visitors read before they sign in

### jobs

*The rules every recurring job shares: the schedule, parking and recovery.*

- [Recurring jobs](jobs/recurring-jobs.md) (JOBS): how they are scheduled, parked and run by hand

### official-mirror

- [Import history](official-mirror/import-history.md) (IMPHIST): Recent imports, the Last import line and imports a restart cut short
- [Imported scores](official-mirror/imported-scores.md) (IMPMAP): what an official import reads and keeps
- [Import Scores](official-mirror/official-import.md) (IMPORT): importing from your PIUGAME account, and how each mix's scores arrive
- [Official Leaderboards](official-mirror/official-leaderboards.md) (OFFICIAL): the section, This Week and the weekly digest
- [Official players and chart boards](official-mirror/official-players.md) (OPLAYER): a board player's standing and a chart's board
- [Popularity](official-mirror/official-popularity.md) (POPULAR): the official play ranking, week by week
- [Rankings and What It Takes](official-mirror/official-rankings.md) (RANKINGS): the official PUMBILITY boards and their cutlines
- [Score check](official-mirror/score-check.md) (CHECK): Import and check, and the deep scan
- [PIU Scores Supplemented](official-mirror/supplemented-leaderboards.md) (SUPPL): the official boards with PIU Scores players folded in
- [Tags that left the boards](official-mirror/tag-renames.md) (RENAME): renamed official players and the history merge
- [Weekly import](official-mirror/weekly-import.md) (SWEEP): the official boards, read into weekly snapshots

### player-progress

- [Big wins](player-progress/big-wins.md) (BIGWIN): what reaches the highlight feeds, and for how long
- [Folder levels](player-progress/folder-levels.md) (FOLDER): how much of a folder you passed, and at what grade
- [Hardmode](player-progress/hardmode.md) (HARDMODE): PUMBILITY over the charts almost nobody holds
- [Phoenix Recap](player-progress/phoenix-recap.md) (RECAP): a player's Phoenix story, slide by slide
- [Player page](player-progress/player-page.md) (PLAYER): one player's numbers and folders
- [PUMBILITY Breakdown](player-progress/pumbility-breakdown.md) (PMBBRK): what your number is worth and what it is made of
- [PUMBILITY Calculator](player-progress/pumbility-calculator.md) (PMBCALC): the formula behind the number and what scoring buys
- [PUMBILITY Phoenix 1](player-progress/pumbility-phoenix1.md) (PMBP1): your Phoenix 1 record priced under Phoenix 2's rules
- [PUMBILITY Play](player-progress/pumbility-play.md) (PMBPLAY): your peers, what they hold, and what to play next
- [Ratings](player-progress/ratings.md) (RATING): a player's PUMBILITY, CO-OP Rating and competitive level
- [Session highlights](player-progress/session-highlights.md) (HILITE): what a session's scores and milestones are flagged with
- [Sessions](player-progress/sessions.md) (SESSION): a player's latest session in full, and every one before it
- [Titles](player-progress/titles.md) (TITLE): every title a mix awards, how it is earned and who holds it

### randomizer

- [Chart Randomizer](randomizer/chart-randomizer.md) (RAND): draw charts, then protect and veto them
- [Draw settings](randomizer/draw-settings.md) (DRAWSET): what a draw can pick and how it picks
- [Live Draw](randomizer/live-draw.md) (SPECTATE): following a draw from its spectate link
- [Random charts](randomizer/random-charts.md) (RANDAPI): the API's random draws and /piu random
- [Saved settings](randomizer/saved-settings.md) (PRESET): a player's randomizer presets and their share links
- [Tournament draws](randomizer/tournament-draws.md) (TDRAW): matches, presets, Full screen and Push to Discord

### rivals

- [You vs](rivals/head-to-head.md) (H2H): comparing your scores with another player's on the charts you share
- [Peers and score colors](rivals/peers-and-score-colors.md) (PEERS): who your scores are measured against and how they are painted
- [Public and private profiles](rivals/player-visibility.md) (VISIBLE): who can see a player
- [Rivals](rivals/rivals.md) (RIVAL): the players you measure yourself against, blocks and invite codes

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

### seasons

- [Phoenix 2 seasons](seasons/seasons.md) (SEASON): the quarterly calendar, the daily roll, what each season keeps and the Seasons console

### shell

*The rules every page shares: the frame, navigation, themes, language and the error pages.*

- [Current mix](shell/current-mix.md) (CURMIX): the mix pill and the mix every page shows
- [Feature toggles](shell/feature-toggles.md) (TOGGLE): unfinished features only the maintainer sees, and how they go live
- [Languages](shell/languages.md) (LANG): which of the nine languages a page is written in
- [Navigation](shell/navigation.md) (NAV): the app bar, the menus, the bottom nav and the admin home
- [Page loading](shell/page-loading.md) (PAGE): the first response, the live connection, reconnecting and error pages
- [SEO](shell/seo.md) (SEO): the head every page serves, the sitemap and robots.txt
- [Site search](shell/site-search.md) (SEARCH): finding a chart or a player from the app bar
- [Themes](shell/themes.md) (THEME): each mix's look, Site Theme, and the colors that carry meaning

### translations

- [Translation pipeline](translations/translation-pipeline.md) (XLATE): nightly batches, the spend ceiling and the Translations page

### weekly-challenge

- [Daily Step](weekly-challenge/daily-step.md) (DAILY): one chart a day, its board and the weekly Limbo Day
- [Weekly Charts](weekly-challenge/weekly-charts.md) (WEEKLY): this week's charts, their leaderboards and the monthly standings

<!-- END SPEC LIST -->

## Removed

The append-only register of identifiers that are never used again: each requirement ID removed from a
spec gets `- <ID> <former name> (removed <YYYY-MM-DD>): <reason>`, ending `. Replaced by <ID>.` where a
new requirement replaces it, and each retired prefix gets `- <PREFIX> (retired <YYYY-MM-DD>): <reason>`.

- COMMENT-005 The maintainer is told the tab is a preview (removed 2026-12-20): chart comments have no switch any more.
- CPAGE-016 Where chart comments are off, only the maintainer sees them (removed 2026-12-20): chart comments have no switch any more.
- DETAILS-009 Comments for the maintainer alone when comments are switched off (removed 2026-12-20): chart comments have no switch any more.
- RAND-015 Most of the Chart Randomizer reads in English in every locale (removed 2026-12-20): its words are translated. Replaced by RAND-017.
- SPECTATE-009 The page's words are in English in every language (removed 2026-12-20): they are translated. Replaced by SPECTATE-010.
