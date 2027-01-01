---
prefix: ADMIN
claims:
  routes: [/Admin, "/Admin/{Part}", "/Admin/{Part}/{Job}"]
---
# The admin home - the parts of the site, what they do by themselves and what the maintainer does by hand

## Purpose

`/Admin` shows the maintainer the site as nine parts and the ground they stand on: what comes in, what's made of it and
who gets it. Each part has a page with everything that belongs to it: the jobs that run by themselves, the buttons that
are pressed by hand, each with what it does and what became of it, and the pages behind it. The pages are the
maintainer's alone (see NAV-017), and the way to them is stated with the menu (see NAV-030). What a button or a job
changes is stated by its own feature; how a run ended comes from the run log (see RUNLOG-002).

## Requirements

### Requirement: ADMIN-001 The first line says whether anything is broken
`/Admin` MUST open with one sentence, as the first row of the table that fits says, over the day and the time. Under it
MUST stand, one line each, every other thing that is broken and every press that is running or ended since the
maintainer last hid it, each with "See it", which leads to its place. When nothing is broken and some transient issues are
new or more than usual, it MUST say how many, leading to them (see ISSUES-003).

| What the site knows | The sentence | Beside it |
|---|---|---|
| something is broken now: the first red row of HEALTH-004 that fits | that row's words; for a job or a press "{Its name} crashed", or "{Its name} was cut off by a restart" | why and since when, what to do where HEALTH-004 gives it, and a button to its place |
| the telemetry doesn't answer (see HEALTH-002) | "Azure isn't answering" | what isn't known, and "Ask Azure again" |
| only a yellow row of HEALTH-004 fits, or the maintainer put one away (see HEALTH-011) | "Nothing is broken" | how many things wait |
| nothing of that, and something waits (see ADMIN-005) | "Everything is fine" | the day of the last crash, and how many things wait |
| nothing at all | "Everything is fine" | "Nothing waits for you." |

#### Scenario: the season ratings crashed this morning
- **GIVEN** the latest run of `rollup-season-stats` crashed at 10:45 UTC on 2026-12-24 because it met a chart it didn't know
- **WHEN** the maintainer opens `/Admin` at 15:00 UTC
- **THEN** it says "Season ratings crashed", with that reason and "5:45 AM"
- **AND** "See the job" leads to `/Admin/Ratings/rollup-season-stats`

#### Scenario: it has worked since
- **GIVEN** `process-pass-tier-list` crashed on 2026-12-12 and has finished every day since
- **WHEN** the maintainer opens `/Admin` on 2026-12-14
- **THEN** it says "Everything is fine", and that no job has crashed since 12 December

### Requirement: ADMIN-002 The parts, and what each holds
`/Admin` MUST show the parts of the table in its three columns, with The site under all of them, each leading to its page
at `/Admin/` and its address, with "What comes in", "What's made of it" and "Who gets it" above the columns. An address
under `/Admin/` that names no part, no job of the part and no other page MUST answer as an address no page has (see
PAGE-009).

| Part | Address | Column | Holds | Its jobs |
|---|---|---|---|---|
| Imports | `Imports` | What comes in | Scores coming in, deep scans | `flush-overdue-score-batches`, `count-scores`, `reset-deep-scans` |
| Official boards | `Boards` | What comes in | Sunday's read, tags, missing charts | `start-phoenix2-leaderboard-import`, `finish-supplemented-roll-up` |
| Charts | `Charts` | What comes in | New songs, videos, PIU Center | `crawl-piucenter`, `load-step-chart-release` |
| Ratings | `Ratings` | What's made of it | PUMBILITY, seasons, leaderboards | `rollup-season-stats`, `roll-season`, `rebuild-leaderboards`, `measure-calculator-scores` |
| Tier lists | `TierLists` | What's made of it | Every list, chart levels, Hardmode | `process-pass-tier-list`, `process-scores-tier-list`, `process-pumbility-tier-list`, `calculate-scoring-difficulty`, `calculate-chart-letter-difficulties`, `rebuild-chart-pumbility-presence`, `recalculate-chart-similarity`, `rebuild-hardmode-charts` |
| Events | `Events` | What's made of it | Weekly, Daily Step, the quarter's MoM | `update-weekly-charts`, `rotate-daily-step`, `try-schedule-mom` |
| Tools | `Tools` | Who gets it | Approvals, deliveries, the API | `retry-webhook-deliveries`, `prune-webhook-deliveries` |
| Discord | `Discord` | Who gets it | The bot, title roles, session cards | `sweep-discord-roles`, `check-discord-gateway` |
| Players | `Players` | Who gets it | Locks, comments, translations | `process-account-purges`, `submit-translation-batches`, `collect-translation-batches`, `purge-player-highlights` |
| The site | `Site` | under the columns | Every job, the server, the database, toggles | none |

#### Scenario: from the map to a part
- **GIVEN** the maintainer is on `/Admin`
- **WHEN** they press Ratings
- **THEN** `/Admin/Ratings` opens with its four jobs

### Requirement: ADMIN-003 Every job and every admin page is in exactly one part
Every recurring job the site registers (see JOBS-001), every page under `/Admin` (see NAV-017) and the job dashboard MUST
be in exactly one part, so that none can be forgotten when one is added.

#### Scenario: a job nobody put anywhere
- **GIVEN** a new recurring job is registered and no part names it
- **WHEN** the site's tests run
- **THEN** they fail and name the job

### Requirement: ADMIN-004 A part says what's wrong with it and what waits in it
On `/Admin` each part MUST show at most three lines, in the order of the table, and one without any only its name and
what it holds.

| Line | When | Reads |
|---|---|---|
| broken | a trouble takes it along (see HEALTH-005), or one of its jobs or presses crashed last time | what that means for it, or "{Its name} crashed {when}", with how often when more than once in a row |
| waits | something in ADMIN-005 waits in it | the words of ADMIN-005 |

#### Scenario: reported comments
- **GIVEN** one comment was reported and nobody answered it, and nothing in Players is broken
- **WHEN** the maintainer looks at Players on `/Admin`
- **THEN** its one line says "1 reported comment"

### Requirement: ADMIN-005 What waits for the maintainer
What the table names MUST count as waiting, in the part and at the button given, worked out when an admin page opens.

| Waits | Counted | Part | Where it's done |
|---|---|---|---|
| "{n} players may have a new tag" | tags that left the boards with somebody they may have become (see RENAME-011), on both mixes; one that only dropped off the boards isn't counted | Official boards | Settle who changed their tag |
| "{n} charts the import couldn't find" | rows under Missing charts (see SWEEP-020) | Official boards | Tick off charts the import couldn't find |
| "A week failed at its last step" | a run Finish run is offered for (see SWEEP-015) | Official boards | Finish a week that failed at the end |
| "{version} is out: {n} songs" | an update that was found and not brought in, until it's in or the site restarts (see PATCH-001) | Charts | New patch |
| "{n} songs of {version} wait for you" | songs of an update that aren't in, those a press was cut off before among them, but not while that update comes in (see PATCH-010) | Charts | New patch |
| "{n} names without a chart" | Unmatched PIU Center Keys (see PIUC-019) | Charts | Match PIU Center names to charts |
| "Count what the new season missed" | from two days before a season ends, said as coming after the next run of `roll-season`; from the day a season opened, until a press of its button that began after that has finished | Ratings | Count what a new season missed |
| "{n} tools to approve" | tools awaiting review (see REVIEW-001) | Tools | Approve or turn down a tool |
| "{n} reported comments" | open reports that reach the maintainer (see CMOD-009) | Players | Answer reported comments |
| "{n} failed translations" | texts that failed (see XLATE-015) | Players | Try failed translations again |

#### Scenario: tags that only dropped off
- **GIVEN** three tags left the Phoenix 2 boards, and only one has somebody it may have become
- **WHEN** the maintainer opens `/Admin`
- **THEN** Official boards says "1 player may have a new tag"

#### Scenario: the first morning of a season
- **GIVEN** `roll-season` opened Winter 2027 at 11:15 UTC on 2027-01-01, and Count what a new season missed was last pressed in October
- **WHEN** the maintainer opens `/Admin` at noon
- **THEN** Ratings says that it waits, until that button's next run has finished

### Requirement: ADMIN-006 What hangs on what
`/Admin` MUST show beside the parts the servers of others that the site lives on - PIUGAME, PIUGAME for Phoenix, AM.PASS
and PIU Center on the left, the tools' servers, Discord and the translator on the right - each with how it answers (see
HEALTH-006), and what hangs on what, as the table says. Pressing one of those servers MUST open `/Admin` at `?see=` and its name, which says "If {it} stops", what
the site gets from it, and marks every part it would take with it, on through the parts that hang on those.

| From | To | When it stops | The part |
|---|---|---|---|
| PIUGAME | Imports | Nobody can import, or sign in with PIUGAME | stops |
| PIUGAME | Official boards | Reads the boards, and the time of the next run | has to be up at the right hour |
| PIUGAME, Phoenix | Imports | No Phoenix imports. The other mixes go on | goes on |
| AM.PASS | Imports | Nobody can sign in to import | stops |
| PIU Center | Charts | No new chart analysis. What's here stays | goes on |
| Imports | Ratings | Only typed scores move a rating | goes on |
| Imports | Tier lists | Built from the scores already here | goes on |
| Imports | Events | Weekly boards get no imported scores | goes on |
| Imports | Tools | Nothing to send them | goes on |
| Imports | Discord | No session cards to post | goes on |
| Official boards | Tier lists | Hardmode keeps last week's picks | goes on |
| Charts | Tier lists | A chart it doesn't know crashes a list | stops |
| Charts | Events | Draws only from the charts it has | goes on |
| Events | Discord | No draw to announce | goes on |
| the tools' servers | Tools | A tool that's down misses what it's sent | has to be up at the right hour |
| Discord's server | Discord | No cards, no roles, no Discord sign-in | stops |
| the translator | Players | New comments stay untranslated | goes on |

#### Scenario: what if PIUGAME stopped
- **GIVEN** the maintainer is on `/Admin`
- **WHEN** they press PIUGAME
- **THEN** it says "If PIUGAME stops"
- **AND** Imports, Official boards and what hangs on Imports say what it means for them, and Charts and Players are dimmed

### Requirement: ADMIN-007 A part's page
A part's page MUST open with its name and what it holds, and with "Fine" when nothing in it is broken, "Can't tell" when
that hangs on telemetry that doesn't answer (see HEALTH-002), or a line for each thing that is broken. It MUST then hold
what the table names, in order, leaving out what a part doesn't have. At its side every part but The site MUST show what
it hangs on and what stops with it (see ADMIN-006), and the pages behind it.

| Section | Holds |
|---|---|
| The wall of jobs and the hours, on The site | see ADMIN-019 and HEALTH-007 |
| Every tool, on Tools | see HEALTH-009 |
| New patch, on Charts | the newest update, and looking for the next one (see PATCH-001) |
| Its step charts, on Charts | the newest update's step charts (see STEPREL-001) |
| By hand | its buttons (see ADMIN-010), the ones something waits for first |
| By itself | its jobs (see ADMIN-017), a broken one first |
| The API, on Tools | see HEALTH-010 |
| Transient issues | the ones that belong to it (see ISSUES-001) |

#### Scenario: a part with nothing to press
- **GIVEN** nothing in Discord is broken
- **WHEN** the maintainer opens `/Admin/Discord`
- **THEN** it says "Fine" and "There's nothing to press by hand here."
- **AND** its two jobs stand under By itself

### Requirement: ADMIN-008 A button says what it does before it's pressed
Every button under By hand MUST stand with its name, what it does, when it's needed, how long it takes, whether it posts
anything and where, and whether it can be undone, is safe to press again or costs money; Bring in MUST say the same
above its button, and the other buttons at the top of Charts what PATCH-001 and STEPREL-001 say. An address with `?do=`
and a button's id MUST bring the page to that button and mark it for a moment, on Charts once the songs above it have
come.

#### Scenario: a rare button
- **GIVEN** the maintainer has never used Work the weekly highlights out again
- **WHEN** they read its line on `/Admin/Boards`
- **THEN** it says that it works out every week's highlights and records again, when their rules change, in minutes, tells nobody and can't be undone

### Requirement: ADMIN-009 What can't be undone or tells somebody asks first
A button or a job that can't be undone, that posts anything or that costs money MUST ask where it was pressed, saying
which of these it does, with "Keep" to leave it and a second button that does it. Any other MUST start at once. The jobs
that ask are in the table.

Bring in, whose line says so before, and Add the song beside a song that waits start at once, though they can't be
undone (see PATCH-009, PATCH-010).

| Job | Says |
|---|---|
| `flush-overdue-score-batches` | posts what was missed, to Discord and to tools |
| `update-weekly-charts`, `rotate-daily-step`, `start-phoenix2-leaderboard-import` | posts to Discord, and can't be undone |
| `retry-webhook-deliveries` | sends to tools' servers |
| `roll-season` | a season that is sealed stays sealed |
| `process-account-purges` | deletes the accounts whose waiting time is over, which can't be undone |
| `reset-deep-scans` | gives everybody this month's deep scans again, which can't be undone |
| `submit-translation-batches`, `collect-translation-batches` | costs money, under the ceiling |

#### Scenario: a Daily Step drawn by hand
- **GIVEN** the maintainer presses Run now beside Daily Step on `/Admin/Events`
- **WHEN** it asks "Run Daily Step now?"
- **THEN** it says that it posts to Discord and can't be undone, and nothing has started

### Requirement: ADMIN-010 The buttons
Besides the buttons of New patch and Its step charts (see PATCH-001, STEPREL-001), the parts MUST offer the buttons
below. What each changes is stated by the requirement beside it. "Open" leads to the page where it is done; every other
button does its work from the part's page, and MUST announce nothing.

| Part | Button | Pressed | Stated by |
|---|---|---|---|
| Imports | Scores waiting to be announced | Open, `GET api/admin/scoreBatches` | BATCH-016 |
| Official boards | Settle who changed their tag | Open, `/Admin/OfficialLeaderboards` | RENAME-011 |
| Official boards | Tick off charts the import couldn't find | Open, `/Admin/OfficialLeaderboards` | SWEEP-021 |
| Official boards | Finish a week that failed at the end | Open, `/Admin/OfficialLeaderboards` | SWEEP-019 |
| Official boards | Work the weekly highlights out again | Work out, for the mix picked beside it, Phoenix 2 or Phoenix | OFFICIAL-018 |
| Charts | Add songs from a file | Open, `/Admin/BulkAddCharts` | BULKADD-001 |
| Charts | Clear the chart cache | Clear | CATALOG-013 |
| Charts | Change a chart's video | Open, on the spot (see ADMIN-015) | VIDEO-011 |
| Charts | Load step charts from a file | Open, `/Admin/PiuCenter` | PIUC-017 |
| Charts | Match PIU Center names to charts | Open, `/Admin/PiuCenter` | PIUC-020 |
| Ratings | Re-price ratings | Re-price {mix} (see ADMIN-012) | RATING-012 |
| Ratings | Count what a new season missed | Count | SEASON-008 |
| Tools | Approve or turn down a tool | Open, `/Admin/CommunityTools` | REVIEW-005, REVIEW-006 |
| Tools | Ban a maker | Open, `/Admin/CommunityTools` | REVIEW-011 |
| Players | Answer reported comments | Open, `/Admin/Comments` | CMOD-009 |
| Players | Lock or unlock a player | Open, on the spot (see ADMIN-016) | ACCOUNT-016, ACCOUNT-017 |
| Players | Try failed translations again | Open, `/Admin/Translations` | XLATE-017 |
| Players | Translate everything again | Open, `/Admin/Translations` | XLATE-018 |
| Players | Make every saved PIUGAME password useless | Wipe them (see ADMIN-014) | IMPORT-017 |
| The site | Turn a feature on or off | Open, `/Admin/Toggles` | TOGGLE-004 |
| The site | Job dashboard | Open, `/hangfire` | JOBS-006 |

#### Scenario: after a script that changed charts
- **GIVEN** a script corrected twenty charts' levels
- **WHEN** the maintainer presses Clear on Clear the chart cache, on `/Admin/Charts`
- **THEN** its line says "Finished" with the time
- **AND** the next read of a chart list shows the corrected levels

### Requirement: ADMIN-011 A press says what became of it
From the press on, a button's or a job's line MUST say how long it has been running, beside how long it usually takes
where that is known, and that the page can be left; when it ends, that it finished or crashed, when and after how long,
and for a crash its reason and the raw error, with a button to press it again, or one that leads to the page where it is
pressed. A press that was for one mix MUST be written down with that mix, and pressed again on it, with a question that
names it where ADMIN-009 has one. While it runs, a button that does its work from the part's page MUST be off.

The line MUST be there on every later visit, on the part's page and on `/Admin`: a finished one until the maintainer
hides it, a crashed one until the work has run well since, pressed or by its own schedule. Work them out, cut short by a
restart, MUST be gone once `load-step-chart-release` has run well since. On Charts, New patch and Its step charts MUST
say what became of a press with their steps instead (see PATCH-002, STEPREL-003). A press that ends while the maintainer
is on another admin page MUST say so there.

#### Scenario: leaving while it runs
- **GIVEN** the maintainer pressed Re-price Rise on `/Admin/Ratings` and went to `/Admin/Events`
- **WHEN** it finishes
- **THEN** a message on `/Admin/Events` says that Re-price Rise ratings finished
- **AND** `/Admin` says so too, until they hide it

#### Scenario: the other mix
- **GIVEN** Work the weekly highlights out again crashed for Phoenix, and the maintainer comes back later
- **WHEN** they press "Press it again" on its line, where Phoenix 2 is picked
- **THEN** it asks "Work Phoenix's weekly highlights out again?", and works out Phoenix's alone

### Requirement: ADMIN-012 Re-pricing picks its mix
Re-price ratings MUST offer the mixes with PUMBILITY (see NAV-004), one picked, Phoenix 2 at first, name the picked one
on its button, and start RATING-012's work for that mix alone.

#### Scenario: after a change to Rise's formula
- **GIVEN** the maintainer picked Rise beside Re-price ratings
- **WHEN** they press Re-price Rise
- **THEN** every Rise rating is worked out again, and no other mix's

### Requirement: ADMIN-014 Wiping the saved passwords asks first
Make every saved PIUGAME password useless MUST stand in Players in the look of a dangerous button, say that everybody
types their password again at their next import and that it's for when passwords may have leaked, and ask as ADMIN-009
says; the keys MUST be cycled only on the second press.

#### Scenario: the maintainer keeps them
- **GIVEN** the maintainer pressed Wipe them
- **WHEN** they choose Keep
- **THEN** no saved import password is deleted

### Requirement: ADMIN-015 A chart's video is changed on the spot
Change a chart's video MUST open on Charts' page and let the maintainer find a chart of the mix in view by its song's
name and its level, then show the video and the channel name it has now, for editing; saving MUST set both and say so. A
YouTube address MUST be accepted as well as the video's id. What a chart's video is, and where it plays, is stated by the
chart videos spec (see VIDEO-002).

#### Scenario: saving a chart's video
- **GIVEN** the maintainer has picked Iolite Sky D21
- **WHEN** they save a video's address and a channel name for it
- **THEN** the page says that the video shows now, and the chart plays it

### Requirement: ADMIN-016 A player is locked or unlocked on the spot
Lock or unlock a player MUST open on Players' page, on the line it stands on, and find, show, lock and unlock an account
as ACCOUNT-016 says; what a lock does is stated by ACCOUNT-017.

#### Scenario: a name out of line
- **GIVEN** PlayerNine has the game tag PLAYER9 and a name that breaks the rules
- **WHEN** the maintainer finds them, presses Lock and confirms it
- **THEN** their name is PLAYER9, and the page says that they are locked

### Requirement: ADMIN-017 A job says when it last worked, and runs on a press
Each job MUST stand in its part with its name, what it does, when it runs, how its latest run ended and after how long,
its last thirty runs as small bars, and "Run now", which does what JOBS-007 says as a press (see RUNLOG-001). A job that
was never written down MUST say "Hasn't run yet". For a job that keeps one line a day (see RUNLOG-005) the bars MUST be its
last thirty days, and the time it took the longest of its latest day.

#### Scenario: after a repair
- **GIVEN** `process-scores-tier-list` crashed this morning and what was wrong has been put right
- **WHEN** the maintainer presses Run now beside Score tier lists and it finishes
- **THEN** its line says "Finished" with the time and how long it took
- **AND** `/Admin` no longer names it as broken

### Requirement: ADMIN-018 One job's page
`/Admin/{Part}/{Job}`, with the job's id, MUST say how its latest run ended, after a crash what that means for players
and what to do about it, and offer "Run now". The reason of a crash MUST be "The database took longer than 30 s" for a
database timeout, "A chart it didn't know" when what it missed is a chart of the catalog, "A restart cut it off" for a
run that was cut short, and the error's own first line for anything else. Under that it MUST show its last thirty runs;
its crashes by their reason with the latest first, twenty reasons at most, each with its days and times, five at most
with how many more there are, and the raw error of its latest; when it runs, ran and runs next, how long it takes and
whom it tells; and lead to the job on the job dashboard. Of more than 500 crashes the latest 500 MUST count, and a
number of them MUST then be said as "At least {n}".

#### Scenario: one job, five crashes, two reasons
- **GIVEN** `process-pass-tier-list` crashed on four days on a chart it didn't know, and on one because the database took too long
- **WHEN** the maintainer opens `/Admin/TierLists/process-pass-tier-list`
- **THEN** it shows two reasons, with one day under one of them and four under the other

### Requirement: ADMIN-019 The site's page has the wall of jobs
`/Admin/Site` MUST open with every recurring job on a wall of the last thirty days (see STATLIB-004), in the order of the
parts, under a row with the restarts of each day (see RUNLOG-006) and one with its database timeouts (see HEALTH-007),
each job leading to its page. Days are days in UTC. A
day before the first run was written down MUST be empty, and while the wall shows such a day it MUST say "Runs are
written down since" and that day. At its side the page MUST show the features that are not Live, with the state of each
and since when, and the searches of the last 30 days (see SEARCH-028).

#### Scenario: ten days after the first run
- **GIVEN** the first run was written down on 2027-01-10
- **WHEN** the maintainer opens `/Admin/Site` on 2027-01-20
- **THEN** the wall's first twenty days are empty
- **AND** it says "Runs are written down since 10 January"

### Requirement: ADMIN-020 A box finds any button or job
`/Admin` MUST have a box, "Find a button or a job", that finds buttons, jobs, admin pages, tools, features, transient
issues (see ISSUES-002) and the servers of others by every typed word, in the name, in the name a button had before, in
what it does, in when it's needed and in its part, whatever the letter case. What has the words in its name MUST come
first, then in its old name, then anywhere, seven at most with how many more there are, each with its part and leading
there. While it's in use, the map MUST show how many of the finds each part has and dim the others (see STATLIB-003).
Enter MUST open the first that leads somewhere.

#### Scenario: by the old name
- **GIVEN** the maintainer remembers a button called "Cycle all credential keys"
- **WHEN** they type "credential"
- **THEN** Make every saved PIUGAME password useless is found, with its old name, and Players is lit on the map

### Requirement: ADMIN-021 A button that went says so
The box MUST also find, by their old names, the buttons the table names, each saying that it's gone and why, and
leading nowhere.

| Gone | Says |
|---|---|
| Rebuild Latest Sessions | Announced every player's last session again. New scores announce themselves |
| Backfill Highlights | Copied big wins from a table that's empty now |
| Backfill max combos | It did what it was for. New scores do this by themselves |
| Backfill stage break causes | It did what it was for. New scores do this by themselves |
| Rebuild {mix} Speed tier list | Every PIU Center run rebuilds it |
| Reprocess step files | Loading a PIU Center release does the same |
| Refresh popularity | Sunday's read does it, and this one deleted the old ranking first |

#### Scenario: looking for a button that went
- **GIVEN** the maintainer types "popularity"
- **WHEN** the finds are shown
- **THEN** Refresh popularity is among them, as gone

### Requirement: ADMIN-022 Every admin page leads back
Every page under `/Admin` MUST lead back to `/Admin` and to its part, at its top.

#### Scenario: from a page behind a part
- **GIVEN** the maintainer opened `/Admin/Translations` by its address
- **WHEN** they look at the top of the page
- **THEN** it leads to Admin and to Players

### Requirement: ADMIN-023 Each part shows its own numbers
The parts below MUST show, at their side, what the table says, from the site's own records.

| Part | Shows |
|---|---|
| Imports | the imports of the last fourteen days, a bar a day: finished, failed on PIUGAME, wrong password, failed on the site; and today's four numbers |
| Official boards | when the weekly read last ran and how it ended, and when it runs next; one that didn't finish and hasn't got on for 15 minutes counts as failed |
| Ratings | every season with its first and last day, and whether it's running, sealed, or ended and not sealed |
| Players | what translations cost in the last 30 days of what they may (see XLATE-015), when the last were sent, how many wait and how many failed |

#### Scenario: a morning PIUGAME was down
- **GIVEN** 31 imports finished today, 6 failed on PIUGAME and 1 had a wrong password
- **WHEN** the maintainer opens `/Admin/Imports`
- **THEN** it says "31 finished today", "6 failed on PIUGAME" and "1 wrong password"

### Requirement: ADMIN-024 Times are US Eastern, and the words are English
Times on the admin home, the parts' and the jobs' pages MUST be given in US Eastern time, whatever the device's time
zone, with UTC beside the times a job runs, ran and runs next on its own page, and at the foot of `/Admin`. Their own
words MUST be in English in every language.

#### Scenario: a schedule in summer and winter
- **GIVEN** `process-pass-tier-list` runs at 09:30 UTC every day
- **WHEN** the maintainer looks at it on 1 July and on 1 January
- **THEN** it says 5:30 AM in July and 4:30 AM in January, and 09:30 UTC both times
