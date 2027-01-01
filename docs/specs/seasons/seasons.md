---
prefix: SEASON
claims:
  routes: [/Admin/Seasons]
  jobs: [roll-season, rollup-season-stats]
  events: [SeasonBackfillRequestedEvent]
---
# Phoenix 2 seasons - the quarterly calendar, the daily roll, what each season keeps and the Seasons console

## Purpose

Phoenix 2 scores are tracked twice: once for all time, and once against the calendar quarter they were played in, so
a player who started this quarter is not measured against years of someone else's play. This spec holds the season
calendar: what a season is, which season holds a play, how the daily roll opens the quarter the clock stands in and
seals the ones that ended, which scores count toward a season, what each season keeps for a player, how the backfill
rebuilds every season since Summer 2026 from the play history, and the maintainer's Seasons console at
`/Admin/Seasons`, where Roll now and Backfill seasons run that work by hand. No page or API shows a player what a
season keeps. Which scores count leans on what an official import reads from the official PIU site, whose behavior is
not described here. How a season's row of ratings is worked out, its folder levels, what an undo does to a season and
what the deletions remove are stated with their own features, and cited here.

## Requirements

### Requirement: SEASON-001 A season is a calendar quarter of Phoenix 2
A season MUST be one calendar quarter, named and numbered by the table, and MUST run from midnight UTC-5 on the first
day of its quarter (05:00 UTC) to 23:59:59 UTC-5 on its last day (04:59:59 UTC on the first day of the next quarter),
both moments included. A season's number MUST be its year times ten plus its quarter, so Fall 2026 is 20264. Summer
2026 MUST be the first season; no earlier quarter is a season. Phoenix 2 MUST be the only mix with seasons: no score
on Phoenix, Rise, Rise Arcade or any other mix counts toward one.

| Quarter | Name | Starts (UTC) | Ends (UTC) | Number in 2027 |
|---|---|---|---|---|
| 1 | Winter {year} | 1 January, 05:00:00 | 1 April, 04:59:59 | 20271 |
| 2 | Spring {year} | 1 April, 05:00:00 | 1 July, 04:59:59 | 20272 |
| 3 | Summer {year} | 1 July, 05:00:00 | 1 October, 04:59:59 | 20273 |
| 4 | Fall {year} | 1 October, 05:00:00 | 1 January of the next year, 04:59:59 | 20274 |

#### Scenario: the last evening of the year
- **GIVEN** the Fall 2026 season exists
- **WHEN** a Phoenix 2 play is dated 23:30 UTC-5 on 2026-12-31, 04:30 UTC on 2027-01-01
- **THEN** it falls inside Fall 2026, season 20264

### Requirement: SEASON-002 Which season holds a play
The season that holds a moment MUST be the season, sealed or not, whose window (see SEASON-001) holds it. A moment
whose quarter has no season yet - because no roll or backfill has opened it (see SEASON-003 and SEASON-008) - MUST be
held by no season, and so MUST any moment before Summer 2026.

#### Scenario: the morning a quarter begins
- **GIVEN** Fall 2026 exists, and no roll has yet opened Winter 2027
- **WHEN** a Phoenix 2 play is dated 06:00 UTC on 2027-01-01
- **THEN** no season holds it

### Requirement: SEASON-003 The daily roll opens the quarter the clock stands in
Where recurring jobs are not parked (`PreventRecurringJobs`), `roll-season` MUST run every day at 11:15 UTC. Each roll
MUST first open the season of the quarter the clock stands in when it has none, unsealed, with its name and window
(see SEASON-001), and MUST open no other quarter: a quarter no roll stood in is opened only by the backfill (see
SEASON-008). A quarter that already has its season MUST NOT be opened again, so a roll with nothing to open and no
season that has ended (see SEASON-004) changes nothing.

#### Scenario: the first roll of Winter 2027
- **GIVEN** recurring jobs are not parked, and the newest season is Fall 2026
- **WHEN** `roll-season` runs at 11:15 UTC on 2027-01-01
- **THEN** Winter 2027 is opened, running from 05:00 UTC on 2027-01-01 to 04:59:59 UTC on 2027-04-01

#### Scenario: an empty calendar
- **GIVEN** no season exists, and the clock reads 2026-11-27
- **WHEN** a roll runs
- **THEN** Fall 2026 is opened
- **AND** Summer 2026 is not

### Requirement: SEASON-004 The roll seals every season that has ended
After opening (see SEASON-003), each roll MUST seal every unsealed season whose window ended before the roll, stamping
it with the moment of that roll. There is no grace period: where recurring jobs are not parked
(`PreventRecurringJobs`), an ended season is sealed by the 11:15 UTC roll on the first day of the next quarter, or
before it by Roll now (see SEASON-013). A season MUST be sealed once and keep its first stamp. Each roll MUST work
from the calendar as it stands when the roll runs, so a roll cut short by a restart is finished by the next one.
Sealing itself MUST move and delete nothing: a sealed season's rows stay where they are, the work in the table leaves
them as they are from the seal on, and only the deletions in SEASON-011 still reach them.

| Work | On a sealed season |
|---|---|
| An official import (see SEASON-005) | writes nothing |
| An undo (see UNDO-011) | changes nothing |
| The season step after an announced batch (see RATING-013 and FOLDER-011) | does not run |
| The nightly rollup (see SEASON-009) | does not run |
| The backfill (see SEASON-008) | replays nothing into it |

#### Scenario: the roll after Fall 2026 ends
- **GIVEN** recurring jobs are not parked, and Fall 2026 is unsealed
- **WHEN** `roll-season` runs at 11:15 UTC on 2027-01-01
- **THEN** Fall 2026 is sealed, stamped 11:15 UTC on 2027-01-01
- **AND** Winter 2027 is opened and unsealed

#### Scenario: the last half hour of a season
- **GIVEN** Fall 2026 is unsealed, and the clock reads 04:30 UTC on 2027-01-01, 23:30 on 2026-12-31 at UTC-5
- **WHEN** a roll runs
- **THEN** Fall 2026 stays unsealed

### Requirement: SEASON-005 Only the running season takes new scores
A score MUST count toward a season only while that season holds the moment the score is saved (see SEASON-002) and is
not sealed - the running season - and MUST NOT count toward a season once its window has ended, even before the roll
seals it. While the quarter the clock stands in has no season, a score MUST NOT count toward any season. Which scores
count toward the running season is stated by SEASON-007.

#### Scenario: a play imported after its season ended
- **GIVEN** PlayerOne played an S21 at 20:00 UTC on 2026-12-31, inside Fall 2026, below their record on it, and had not imported it
- **AND** Winter 2027 was opened at 11:15 UTC on 2027-01-01
- **WHEN** their official import reads that play from their recent plays at 12:00 UTC on 2027-01-01
- **THEN** it counts toward neither Fall 2026 nor Winter 2027

#### Scenario: an import before the quarter's first roll
- **GIVEN** Fall 2026 has ended, and no roll has opened Winter 2027
- **WHEN** PlayerTwo's official import at 07:00 UTC on 2027-01-01 reads a play dated 06:30 UTC that day
- **THEN** it counts toward no season

### Requirement: SEASON-006 A seasonal personal best is a second record, started from nothing
For each Phoenix 2 chart on which a score has counted toward a season, the season MUST keep one seasonal personal best
for the player beside their all-time record: the best of the scores that counted (see SEASON-007), ranked as a record
is ranked (see BEST-002), carrying that score's own date. A season MUST start with no seasonal personal bests, so a
score below the player's all-time record MUST still become the seasonal personal best on a chart that has none yet. A counted
score MUST replace a seasonal personal best only when it beats it, and a stage break or a run with no score MUST NOT
become one (see BEST-007). A seasonal personal best MUST NOT change the all-time record.

#### Scenario: a run below the all-time record
- **GIVEN** Fall 2026 is running, and PlayerThree's all-time record on a D22 is 960,000 with no Fall 2026 best on it
- **WHEN** their official import reads a 910,000 on that D22 from their recent plays, played inside Fall 2026
- **THEN** their Fall 2026 best on that D22 is 910,000
- **AND** their all-time record on it stays 960,000

### Requirement: SEASON-007 Which scores count toward the running season
A score MUST count toward the running season (see SEASON-005) only when an official import brought it and the table
allows it. A score typed on the Record Score form, uploaded in a spreadsheet, sent to `POST api/phoenixScores` or
posted to `POST api/v2/players/me/plays` MUST NOT count, whatever its date. A best-list card MUST be weighed only when
the import makes it the player's all-time record; a card that leaves the record as it was MUST NOT count. A broken
score MUST count only when "Record broken scores as your best" applies to the import (see BEST-008).

| What the official import read | Counts toward the running season when |
|---|---|
| a play from the player's recent plays | it is dated inside the running season |
| a best-list card that raised the record on a chart the player already held one on | always, whatever its date |
| a best-list card that became the player's first record on the chart | it is dated inside the running season |

#### Scenario: an upscore wearing an old date
- **GIVEN** PlayerFour has held a record of 930,000 on an S20 since 2025, and Fall 2026 is running
- **WHEN** their official import reads that chart's best-list card at 945,000, still dated on its first play in 2025
- **THEN** 945,000 is their Fall 2026 best on that S20

#### Scenario: a first-ever import
- **GIVEN** PlayerFive holds no record on an S18, and Fall 2026 is running
- **WHEN** their first official import reads that chart's best-list card, dated in 2025
- **THEN** it does not count toward Fall 2026

#### Scenario: a typed score
- **GIVEN** Fall 2026 is running
- **WHEN** PlayerSix types a 990,000 on a D21 on the Record Score form
- **THEN** it does not count toward Fall 2026

### Requirement: SEASON-008 The backfill rebuilds every season since Summer 2026
A backfill, which only Backfill seasons (see SEASON-013) and Count what a new season missed on the admin home (see
ADMIN-010) start, and no recurring job runs, MUST open, unsealed, every quarter from Summer 2026 to the one the clock
stands in that has no season, and MUST leave every season that exists as it is. For each of those quarters whose season
is not sealed, it MUST publish `SeasonBackfillRequestedEvent` carrying the season's number and window, and MUST then
replay into the season every Phoenix 2 play an official import kept in each player's play history dated inside its
window, by SEASON-006's ranking, whether or not the season has ended. The replay MUST pass over stage breaks and runs
with no score, but MUST include broken plays whatever the player's choice for "Record broken scores as your best". It
MUST only raise a seasonal personal best, never lower or remove one, so a second backfill opens nothing again and
replays the same plays to the same bests, and a backfill a restart cut short is finished by running it again. When a
player's replay fails, the backfill MUST go on with the next player. Once a season's players are replayed, its rollup
MUST run for that season alone (see SEASON-009). The backfill MUST seal nothing: an ended season it opens stays unsealed
until the next roll (see SEASON-004).

| `SeasonBackfillRequestedEvent` field | Value |
|---|---|
| `Season` | the season's number |
| `StartsAt` | the season's first moment (see SEASON-001) |
| `EndsAt` | the season's last moment (see SEASON-001) |

#### Scenario: a first backfill in Fall 2026
- **GIVEN** no season exists, and the clock reads 2026-11-27
- **WHEN** the maintainer chooses Backfill seasons
- **THEN** Summer 2026 and Fall 2026 are opened, both unsealed
- **AND** each is replayed from the play history

#### Scenario: a sealed season is not replayed
- **GIVEN** Summer 2026 is sealed and Fall 2026 is running
- **WHEN** a backfill runs
- **THEN** only Fall 2026 is replayed

#### Scenario: a broken play for a player who keeps no broken bests
- **GIVEN** PlayerTen picked Never for "Record broken scores as your best", and their play history holds a broken 812,000 on an S22, played in Fall 2026 and kept by an official import, with no Fall 2026 pass of it
- **WHEN** a backfill replays Fall 2026
- **THEN** their Fall 2026 best on that S22 is the broken 812,000

### Requirement: SEASON-009 The nightly rollup works out every open season's ratings again
Where recurring jobs are not parked (`PreventRecurringJobs`), `rollup-season-stats` MUST run every day at 10:45 UTC.
Each run MUST work out again the season's row of ratings (see RATING-013) for every Phoenix 2 player holding a
seasonal personal best in every unsealed season - the running one, and an ended one until the roll seals it - from
those bests as they then stand, announcing nothing, and MUST NOT touch a sealed season. A rollup the backfill asks for
MUST do the same for that one season, and nothing when that season is sealed. When one player's rollup fails, the run
MUST go on with the next player.

#### Scenario: an ended season's last rollup
- **GIVEN** recurring jobs are not parked, Fall 2026 has ended and is not yet sealed, and PlayerSeven holds Fall 2026 bests
- **WHEN** `rollup-season-stats` runs at 10:45 UTC on 2027-01-01
- **THEN** PlayerSeven's Fall 2026 row of ratings is worked out again from those bests

#### Scenario: a sealed season
- **GIVEN** Summer 2026 is sealed, and PlayerSeven holds Summer 2026 bests
- **WHEN** `rollup-season-stats` runs
- **THEN** their Summer 2026 row of ratings is left as it is

### Requirement: SEASON-010 A season prices each chart at its Phoenix 2 level
A season's row of ratings MUST price each chart at the chart's level on Phoenix 2, the level the all-time row prices it
at, and MUST pick up a change to that level within an hour of the all-time ratings doing so; nothing on the site gives
a chart a level of its own for a season.

#### Scenario: a chart's level in a season
- **GIVEN** a chart is an S21 on Phoenix 2, and PlayerEight holds a Fall 2026 best on it
- **WHEN** PlayerEight's Fall 2026 row of ratings is worked out
- **THEN** that best is priced as an S21

### Requirement: SEASON-011 What each season keeps for a player
Each season MUST keep for a Phoenix 2 player exactly what the table names, apart from their all-time data, written and
removed as the table says. Every page and API MUST show a player's all-time data only, never what a season keeps,
save that the "Broken personal bests" card counts each season's broken seasonal personal bests among the records it
removes (see BEST-012).

| What a season keeps | Written by | Removed by |
|---|---|---|
| a seasonal personal best on each chart (see SEASON-006) | an official import (see SEASON-007), the backfill (see SEASON-008), an undo's rebuild (see UNDO-011) | an undo (see UNDO-011), withdrawing broken bests (see BEST-012), deleting "Best scores" (see BEST-013), the account purge (see PURGE-004) |
| a row of ratings (see RATING-013) | the season step after an announced batch (see RATING-013), the rollup (see SEASON-009) | deleting "Best scores" (see RATING-018), the account purge (see PURGE-004) |
| a folder level per folder the season's batches touched (see FOLDER-011) | the season step after an announced batch (see FOLDER-011) | the account purge (see PURGE-004) |

#### Scenario: deleting best scores crosses every season
- **GIVEN** PlayerNine holds Phoenix 2 records, seasonal personal bests in Summer 2026, which is sealed, and in Fall 2026
- **WHEN** they delete "Best scores" with Phoenix 2 chosen on Your Data: Delete
- **THEN** their seasonal personal bests in both seasons are gone with their all-time records

### Requirement: SEASON-012 The Seasons console lists every season
`/Admin/Seasons`, headed "Seasons", MUST be for the maintainer alone (see NAV-017). It MUST list every season, newest
first, with the columns in the table, and with no season MUST instead say "No season has been opened yet. Roll now
creates the quarter we are standing in; Backfill seasons creates every quarter since Summer 2026 and rebuilds their
pools from the score journal." A season the roll or the backfill opens or seals MUST show on the console within five
minutes.

| Column | Shows |
|---|---|
| Season | the season's name, with its number beside it |
| Starts | the first day of its quarter, as `yyyy-MM-dd` |
| Ends | the last day of its quarter, as `yyyy-MM-dd` |
| Status | "Sealed {date}" for a sealed season, with the day of its seal as `yyyy-MM-dd`; "Running" for the unsealed season that holds the present moment; "Ended, not yet sealed" for any other unsealed season |

#### Scenario: the morning after a quarter ends
- **GIVEN** the clock reads 06:00 UTC on 2027-01-01, Summer 2026 was sealed on 2026-10-01, and Fall 2026 is unsealed
- **WHEN** the maintainer opens `/Admin/Seasons`
- **THEN** Fall 2026 reads "Ended, not yet sealed"
- **AND** Summer 2026 reads "Sealed 2026-10-01"

### Requirement: SEASON-013 Roll now and Backfill seasons run the work by hand
Once its list has loaded, the Seasons console MUST offer Roll now and Backfill seasons, whatever the list holds and
whether or not recurring jobs are parked (`PreventRecurringJobs`). Roll now MUST run exactly the work a run of
`roll-season` does (see SEASON-003 and SEASON-004), and Backfill seasons MUST start a backfill (see SEASON-008). While
either is being sent, both buttons MUST be disabled. Once it is sent, the console MUST say what was started, by the
table, and read its list again at once, which may be before the work has finished.

| Button | Then says |
|---|---|
| Roll now | "Rolling the season." |
| Backfill seasons | "Backfilling seasons. The pools rebuild in the background; reload in a few minutes." |

#### Scenario: Roll now on a parked site
- **GIVEN** recurring jobs are parked, the clock reads 08:00 UTC on 2027-01-01, and Fall 2026 is unsealed
- **WHEN** the maintainer chooses Roll now
- **THEN** the console says "Rolling the season."
- **AND** Fall 2026 is sealed and Winter 2027 opened, as a run of `roll-season` would
