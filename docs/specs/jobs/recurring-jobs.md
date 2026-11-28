---
prefix: JOBS
claims:
  api: [GET hangfire]
---
# Recurring jobs - how they are scheduled, parked and run by hand

## Purpose

PIU Scores keeps much of its data current with recurring jobs: tier lists rebuilt overnight, the weekly and Daily
Step boards rotated, official boards read, old data pruned, the Discord bot checked. This spec holds what every job
shares: which jobs exist and which spec states each one's schedule and work, how schedules are read, how jobs are
parked so that they wait for the first of January instead of their own schedule, the job ids that were retired, what
a restart does to the jobs themselves, and the ways the maintainer runs a job by hand: from the job dashboard at
`/hangfire`, or with the buttons some pages carry for one job's work. When each job runs, what it does, the mixes it
covers and what happens when its work fails belong to its own feature's spec, as does each button; the admin home's
own actions are indexed with the admin home (see NAV-019). The pass that recovers imports a restart cut short is not
a recurring job; import history describes it.

## Requirements

### Requirement: JOBS-001 The recurring jobs, and the spec that states each one
PIU Scores' recurring jobs MUST be exactly those in the table, and no others; each job's schedule, the mixes it
covers and its work MUST be as the spec named beside it states.

| Job | What it keeps current | Stated in |
|---|---|---|
| `process-scores-tier-list` | the Score Difficulty tier lists, and each folder's pass counts among similar players | Community tier lists |
| `process-pass-tier-list` | the Pass Difficulty and PG tier lists | Community tier lists |
| `calculate-scoring-difficulty` | each chart's scoring level | Scoring levels and Difficulty By Letter |
| `calculate-chart-letter-difficulties` | each chart's Difficulty By Letter | Scoring levels and Difficulty By Letter |
| `process-pumbility-tier-list` | the PUMBILITY tier lists, and the average pool the PUMBILITY Calculator shows | PUMBILITY tier lists |
| `recalculate-chart-similarity` | each chart's similar charts | Similar charts |
| `rebuild-chart-pumbility-presence` | where each chart sits in the PUMBILITY top 50s by title | PUMBILITY top 50s by title |
| `rebuild-hardmode-charts` | the week's Hardmode charts, and every Hardmode pool priced against them | Hardmode charts |
| `update-weekly-charts` | the weekly boards | Weekly Charts (see WEEKLY-002) |
| `rotate-daily-step` | the Daily Step boards | Daily Step (see DAILY-002) |
| `start-phoenix2-leaderboard-import` | the weekly snapshot of the Phoenix 2 official boards | Weekly import |
| `reset-deep-scans` | each account's deep scans for the month | Score check |
| `try-schedule-mom` | the next March of Murlocs season | March of Murlocs |
| `roll-season` | which Phoenix 2 season is open and which are sealed | Phoenix 2 seasons |
| `rollup-season-stats` | each player's ratings in every season not yet sealed | Phoenix 2 seasons |
| `process-account-purges` | the purge of merged-away and deleted accounts | Account purge |
| `crawl-piucenter` | the banked PIU Center analysis | PIU Center analysis |
| `purge-player-highlights` | how long big wins are kept | Big wins |
| `retry-webhook-deliveries` | webhook deliveries waiting for another try | Webhook deliveries |
| `prune-webhook-deliveries` | how long delivery records are kept; tool activity tallies are never pruned | Webhook deliveries |
| `flush-overdue-score-batches` | saved scores whose announcement never came: overdue score batches and sittings, and imports that failed after saving | Score batches |
| `check-discord-gateway` | the bot's connection to Discord | The PIU Scores bot |
| `sweep-discord-roles` | every community's Discord title roles | Discord title roles |
| `submit-translation-batches` | the night's translation batches | Translation pipeline |
| `collect-translation-batches` | finished translation batches | Translation pipeline |

#### Scenario: the jobs the dashboard lists
- **GIVEN** the site has started
- **WHEN** the maintainer opens the recurring jobs on `/hangfire`
- **THEN** the dashboard lists the 25 jobs in the table
- **AND** no other recurring job

### Requirement: JOBS-002 Every schedule is read in UTC
Where recurring jobs are not parked (`PreventRecurringJobs`), every recurring job MUST fire on its own schedule read
in UTC, whatever time zone the server keeps.

#### Scenario: a server on US Eastern time
- **GIVEN** recurring jobs are not parked, and the server keeps US Eastern time
- **AND** `update-weekly-charts` is scheduled for 05:00 every day
- **WHEN** the clock reaches 05:00 UTC on Monday 2026-11-23, midnight on the server's clock
- **THEN** `update-weekly-charts` fires

### Requirement: JOBS-003 Parked jobs wait for the first of January
Where recurring jobs are parked (`PreventRecurringJobs`), every recurring job MUST be scheduled for 00:00 UTC on
1 January, every year, instead of its own schedule, and MUST still be listed on the job dashboard and runnable by
hand (see JOBS-007). The setting MUST park the jobs only when its value is exactly `true`; any other value, or none,
MUST leave every job on its own schedule.

| `PreventRecurringJobs` | Each job's schedule |
|---|---|
| `true` | 00:00 UTC on 1 January, every year |
| absent, empty, `false`, `True` or anything else | its own schedule (see JOBS-001) |

#### Scenario: a parked Monday
- **GIVEN** recurring jobs are parked
- **WHEN** the clock reaches 05:00 UTC on Monday 2026-11-23
- **THEN** `update-weekly-charts` does not fire
- **AND** its next run on the job dashboard is 00:00 UTC on 2027-01-01

#### Scenario: the first of January
- **GIVEN** recurring jobs are parked, and the site is running
- **WHEN** the clock reaches 00:00 UTC on 2027-01-01
- **THEN** every recurring job fires once

#### Scenario: a value that does not park
- **GIVEN** `PreventRecurringJobs` is set to `True`
- **WHEN** the site starts
- **THEN** every recurring job keeps its own schedule

### Requirement: JOBS-004 Every startup sets the schedules again
Each time the site starts, it MUST register every job in JOBS-001 again, on its own schedule or, where recurring jobs
are parked (`PreventRecurringJobs`), on the parked one (see JOBS-003). A change to a job's schedule or to
`PreventRecurringJobs` MUST take effect from the next startup and not before, and a recurring job deleted from the
job dashboard MUST be back, on its schedule, from the next startup.

#### Scenario: unparking takes a restart
- **GIVEN** the site started with recurring jobs parked, and the setting has since been removed
- **WHEN** the site next starts
- **THEN** every recurring job is back on its own schedule

#### Scenario: a job deleted by hand
- **GIVEN** recurring jobs are not parked, and the maintainer deleted `crawl-piucenter` from the job dashboard
- **WHEN** the site next starts
- **THEN** `crawl-piucenter` is listed again, on its own schedule

### Requirement: JOBS-005 Retired jobs are removed at startup
Each time the site starts, it MUST remove the retired recurring jobs in the table, so none of them is listed on the
job dashboard or runs again.

| Retired job |
|---|
| `refresh-folder-share-cards` |
| `purge-community-highlights` |
| `process-pumbility-census` |
| `start-leaderboard-import` |

#### Scenario: a retired job left in storage
- **GIVEN** the site's database still holds `start-leaderboard-import` from an earlier release
- **WHEN** the site starts
- **THEN** `start-leaderboard-import` is removed and never fires again

### Requirement: JOBS-006 The job dashboard is the maintainer's alone
The job dashboard at `/hangfire` MUST be served only to the signed-in maintainer, the account the admin pages are for
(see NAV-017); a visitor who is not signed in and every other signed-in player MUST be refused, with no page of the
site served in its place.

#### Scenario: an anonymous visitor
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/hangfire`
- **THEN** the request is refused
- **AND** no page of the site is shown

#### Scenario: a signed-in player
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** they open `/hangfire`
- **THEN** the request is refused
- **AND** no page of the site is shown

### Requirement: JOBS-007 The maintainer runs any job by hand
On the job dashboard the maintainer MUST be able to run any recurring job in JOBS-001 at once, parked or not, and a
run by hand MUST do exactly what that job's scheduled run does, for the same mixes and with the same announcements.

#### Scenario: a first run after a deploy
- **GIVEN** recurring jobs are parked, and the Phoenix 2 Hardmode charts have never been built
- **WHEN** the maintainer runs `rebuild-hardmode-charts` from the job dashboard
- **THEN** the Phoenix 2 Hardmode charts are built at once, as a scheduled run would build them

#### Scenario: a Daily Step rotation by hand
- **GIVEN** recurring jobs are parked, and the Phoenix 2 Daily Step board expired at 05:00 UTC on 2026-11-24
- **WHEN** the maintainer runs `rotate-daily-step` from the job dashboard at 09:00 UTC that day
- **THEN** the Phoenix 2 board rotates as a scheduled run would rotate it (see DAILY-002)
- **AND** `DailyStepRotatedEvent` is published for Phoenix 2 (see DAILY-013)

### Requirement: JOBS-008 The buttons that start a job's work outside the dashboard
Besides the job dashboard, each button in the table MUST start a recurring job's work by hand from the page named
beside it, parked or not; when the page offers the button, and what it runs for which mixes, MUST be as the spec
named beside it states. Who each page is for is stated with the page (see NAV-017 and WEEKLY-018).

| Button | Page | Runs the work of | Stated in |
|---|---|---|---|
| Flush Stuck Score Batches | `/Admin` (see NAV-019) | `flush-overdue-score-batches` | Score batches |
| Rebuild {mix} PUMBILITY tier lists | `/Admin` (see NAV-019) | `process-pumbility-tier-list`, for that one mix | PUMBILITY tier lists |
| Rebuild Hardmode charts | `/Admin` (see NAV-019) | `rebuild-hardmode-charts` | Hardmode charts |
| Process Weekly Charts | `/WeeklyCharts` | `update-weekly-charts`, for the viewed mix | Weekly Charts (see WEEKLY-018) |
| Run PIU Center Crawl | `/Admin/PiuCenter` | `crawl-piucenter` | PIU Center analysis |
| Roll now | `/Admin/Seasons` | `roll-season` | Phoenix 2 seasons |
| Drain now | `/Admin/Translations` | `submit-translation-batches` and `collect-translation-batches`, both at once | Translation pipeline |
| Run import now | `/Admin/OfficialLeaderboards` | `start-phoenix2-leaderboard-import`, when Phoenix 2 is the page's mix | Weekly import |

#### Scenario: rolling the season by hand
- **GIVEN** recurring jobs are parked, and the maintainer is on `/Admin/Seasons`
- **WHEN** they choose Roll now
- **THEN** the season roll runs as a scheduled run of `roll-season` would run it

### Requirement: JOBS-009 A run hands its work to the feature
A run of a recurring job MUST hand its work to the job's feature and end there: the work MUST then run in that
feature, apart from the run, and the job dashboard's record of the run MUST say only whether the work was handed
over, never whether it succeeded.

#### Scenario: work that fails after the hand-over
- **GIVEN** `process-pass-tier-list` ran, and the Phoenix 2 rebuild it handed over failed partway through
- **WHEN** the maintainer reads that run on the job dashboard
- **THEN** the run reads as succeeded

### Requirement: JOBS-010 What a restart does to the recurring jobs
The recurring jobs MUST run inside the site itself, so no job fires while the site is down. The jobs, their schedules
and the job dashboard's record of their runs MUST be kept in the site's database, so a restart or a deploy MUST NOT
lose them. Work a run handed over that had not finished when the site stopped MUST NOT be picked up again by the job
itself; what becomes of it is stated in that job's feature.

#### Scenario: a deploy mid-morning
- **GIVEN** recurring jobs are not parked, `rotate-daily-step` ran at 05:00 UTC, and the site is deployed at 06:00 UTC
- **WHEN** the new site starts
- **THEN** the job dashboard still shows the 05:00 UTC run
- **AND** `rotate-daily-step` next runs at 05:00 UTC the next day

#### Scenario: a rotation cut short
- **GIVEN** recurring jobs are not parked, and the site stopped before the rotation `update-weekly-charts` handed over at 05:00 UTC had finished
- **WHEN** the site next starts, at 05:10 UTC
- **THEN** `update-weekly-charts` does not run again before 05:00 UTC the next day
