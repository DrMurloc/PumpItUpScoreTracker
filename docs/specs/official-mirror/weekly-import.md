---
prefix: SWEEP
claims:
  routes: [/Admin/OfficialLeaderboards]
  jobs: [start-phoenix2-leaderboard-import]
  events: [OfficialSnapshotSealedEvent]
---
# Weekly import - the official boards, read into weekly snapshots

## Purpose

Once a week PIU Scores copies the official PIU site's boards for Phoenix 2 - its PUMBILITY rankings and every chart
board it lists - into a snapshot of that week, and every official read on the site shows the latest week that
finished. Phoenix's boards are copied only when the maintainer runs the import by hand. Only a finished run, once it
is sealed, replaces what players see; a run that fails is kept for the maintainer and changes nothing for anyone
else. The maintainer watches the runs, runs or finishes one, and resolves the charts the official site lists that
the catalog does not hold, on `/Admin/OfficialLeaderboards`. A run also feeds the Official Scores and Popularity tier
lists and the week's highlights, which their own specs describe, as do the Discord digest and the PIU Scores
Supplemented reading that follow a seal. The official PIU site's own behavior is not described here.

## Requirements

### Requirement: SWEEP-001 Phoenix 2's boards are read every Sunday, Phoenix's only by hand
Where recurring jobs are not parked (`PreventRecurringJobs`), `start-phoenix2-leaderboard-import` MUST start a run for
Phoenix 2 every Sunday at 16:30 UTC. A Phoenix run MUST start only from Run import now (see SWEEP-018), and a run MUST
NOT start for any other mix.

| Mix | Read | How the official site is read |
|---|---|---|
| Phoenix 2 | every Sunday at 16:30 UTC, and by hand | signed in to the official site with the service account (see SWEEP-009) |
| Phoenix | by hand only | without signing in |
| any other mix | never | - |

#### Scenario: a Sunday run
- **GIVEN** recurring jobs are not parked
- **WHEN** the clock reaches 16:30 UTC on Sunday 2026-11-22
- **THEN** a Phoenix 2 run starts
- **AND** no Phoenix run starts

### Requirement: SWEEP-002 One run at a time per mix
A run MUST NOT start for a mix while another run for that mix is unsealed and recorded progress in the last 15
minutes; that trigger MUST be dropped with no run recorded and no notice, while Run import now still confirms as
SWEEP-017 says. An unsealed run that has recorded no progress for 15 minutes MUST NOT hold a mix back. A failed run
counts until 15 minutes after its last progress.

#### Scenario: a second press while a run works
- **GIVEN** a Phoenix 2 run started at 16:30 UTC and recorded its last progress at 16:52 UTC
- **WHEN** the maintainer chooses Run import now for Phoenix 2 at 16:55 UTC
- **THEN** no second run starts
- **AND** the runs table lists no new run

#### Scenario: a run the site lost on a deploy
- **GIVEN** a Phoenix 2 run recorded its last progress at 16:40 UTC and the site was then redeployed
- **WHEN** the maintainer chooses Run import now for Phoenix 2 at 17:00 UTC
- **THEN** a new run starts

### Requirement: SWEEP-003 A run reads, then works out its week, then seals it
A run MUST pass through the stages in the table, in order, recording each stage as it reaches it; the runs table's
Stage column shows the stage by the name in the table. A run MUST reach Highlights only once every read before it is
complete, and MUST be sealed only once Highlights completes.

| Stage | What the run does |
|---|---|
| `Created` | records the run, as a baseline when the mix has no sealed week yet (see SWEEP-013) |
| `RatingBoards` | reads the mix's PUMBILITY rankings (see SWEEP-004) |
| `ChartBoards` | reads every chart board the official site lists (see SWEEP-005) |
| `Popularity` | reads the official play ranking into the Popularity tier list and the week's popularity places (see POPULAR-001) |
| `TierLists` | writes the Official Scores tier list from the week's chart boards (see CTIER-011) |
| `Highlights` | settles the tags that left the boards (see RENAME-007), then works out the week's highlights against the previous sealed week (see OFFICIAL-005) |
| `Sealed` | the week is sealed (see SWEEP-012) |

#### Scenario: a run that completes
- **GIVEN** a Phoenix 2 run has read its rankings, its chart boards and the play ranking
- **WHEN** its highlights are written
- **THEN** the run is sealed
- **AND** its Stage reads `Sealed`

### Requirement: SWEEP-004 The PUMBILITY rankings a run reads
A run MUST read the rating boards in the first table for its mix - each PUMBILITY ranking page by page until the
official site shows no further page or a page adds no player not already read, and each per-level list as one page -
and MUST map each row as the second table says.

| Mix | Rating boards read, under these names |
|---|---|
| Phoenix 2 | `PUMBILITY`, `PUMBILITY Singles` and `PUMBILITY Doubles`, from the site's All, Single and Double tabs |
| Phoenix | `PUMBILITY`, and each per-level rating list the site offers, under the name the site gives it |

| The official site's row | What the run keeps |
|---|---|
| the player's tag | the board player (see SWEEP-010); on the PUMBILITY rankings HTML-decoded and trimmed, and a tag already read on that board earlier in the run is kept once |
| the PUMBILITY value | the row's value, with its decimals |
| a per-level list's rating | the row's value, a whole number |
| the avatar, on the PUMBILITY rankings | the board player's avatar (see SWEEP-010) |
| the title | dropped |
| the viewer's own ranking block | dropped: it is never read as a row |
| a PUMBILITY row that cannot be read | dropped, and the board is read on |
| a per-level list, or a row of one, that cannot be read | the run fails (see SWEEP-014) |

#### Scenario: a Phoenix 2 value with cents
- **GIVEN** the official PUMBILITY ranking shows ROXY#4471 at 17,418.45
- **WHEN** a Phoenix 2 run reads its rating boards
- **THEN** the week's `PUMBILITY` board holds ROXY#4471 at 17,418.45

### Requirement: SWEEP-005 The chart boards a run reads
A run MUST read the official site's chart board list page by page, then every board on it in list order, each board
page by page until the site shows no further page or a page adds no tag not already read on that board, and MUST map
them as the table says. A board MUST be matched to the catalog chart of the run's mix with the same song name, letter
case aside, the same chart type and the same level; a board with no such chart MUST be skipped (see SWEEP-007).

| The official site's field | What the run keeps |
|---|---|
| the list's song name | HTML-decoded and trimmed, `Unknown` when the list gives none; a name containing "End of a Dream" reads as `Re:End of a Dream`, one containing "CROSS RAY" as `Cross Ray`, one containing "Kasou Shinja" but not "SHORT" (any case) as `Kasou Shinja`, and one containing "Yoropiku Pikuyoro" as `Yoropiku Pikuyoro !` |
| the list's chart type art | one-letter art: `c` CoOp, `s` Single, `d` Double, and any other letter fails the run (see SWEEP-014); art in any other form, two-letter art included, reads as SinglePerformance |
| the list's level digits | the level they spell; digits that spell nothing read as 29; a level past 29 is unreadable (see SWEEP-007) |
| a board row's tag | the board player (see SWEEP-010), as the row spells it; a tag already read on that board, letter case aside, is kept once |
| a board row's score | the row's score |
| a board row's avatar | the board player's avatar (see SWEEP-010); a row with no avatar in the official site's picture form is dropped |
| a board row that cannot be read | dropped, and the board is read on |

#### Scenario: a renamed song
- **GIVEN** the official chart board list names a Phoenix 2 D24 "Re：End of a Dream", and the catalog holds a D24 of "Re:End of a Dream"
- **WHEN** a Phoenix 2 run reads its chart boards
- **THEN** that board is written as the catalog's D24 of "Re:End of a Dream"

### Requirement: SWEEP-006 Places are worked out again on every board
A run MUST NOT keep the official site's own places: on every board it writes, it MUST place the rows by value, highest
first, rows with the same value sharing a place and the next place skipping the rows that share it.

#### Scenario: a tie on a chart board
- **GIVEN** a chart board lists ROXY#4471 at 998,000, KIT#2210 at 998,000 and PLAYERONE#1234 at 990,000
- **WHEN** a run writes that board
- **THEN** ROXY#4471 and KIT#2210 are both first
- **AND** PLAYERONE#1234 is third

### Requirement: SWEEP-007 A board that cannot be read is skipped, never fatal
A chart board MUST be skipped, writing no rows for that week, when the table says; a skipped board MUST be counted
among the run's skipped boards (see SWEEP-019) and MUST NOT stop the run. Anything else a run cannot read - the service sign-in, the chart
board list, the rating boards, the play ranking - MUST fail the run (see SWEEP-014).

| The board | Skipped | Listed under Missing charts |
|---|---|---|
| its level is unreadable | yes | yes, with the level as read |
| no catalog chart of the mix matches it | yes | yes |
| a page of it cannot be fetched, after the retries in SWEEP-008 | yes | no |

#### Scenario: a chart the catalog lacks
- **GIVEN** the official chart board list holds a Phoenix 2 D24 of "District 1" and the catalog has no such chart
- **WHEN** a Phoenix 2 run reaches that board
- **THEN** the board is skipped and counted
- **AND** the run reads on to the next board

### Requirement: SWEEP-008 Requests to the official site are paced and retried
Where a pause between requests is set (`PiuGame:SweepRequestDelayMilliseconds`, 250 milliseconds when unset), a run
MUST wait that long after each page of a list, board or ranking it reads before reading the next; a value of zero or
less MUST mean no wait.
Every page request and sign-in request a run makes to the official site MUST be tried up to three more times after a failure, waiting
`PiuGame:RetryBaseDelayMilliseconds` (1,000 milliseconds when unset) before the first retry and twice as long before
each further one; an error answer to a page request MUST count as a failure, never as an empty page.

#### Scenario: a request that fails once
- **GIVEN** neither setting is set, and the official site drops the request for a chart board's first page once
- **WHEN** the run asks for that page
- **THEN** it asks again one second later
- **AND** the board is read from the second answer

### Requirement: SWEEP-009 Phoenix 2 is read with the service sign-in
Where the service sign-in is set (`PiuGame:ServiceUsername`, `PiuGame:ServicePassword`), a Phoenix 2 run MUST sign in
to the official site with it before reading the rankings, the chart board list and the play ranking. When either
setting is empty or unset, a Phoenix 2 run MUST fail at its first read, with an error that names both settings and
never their values. A Phoenix run MUST NOT sign in.

#### Scenario: a Phoenix 2 run with no sign-in set
- **GIVEN** `PiuGame:ServicePassword` is unset
- **WHEN** a Phoenix 2 run starts
- **THEN** the run fails at `RatingBoards`
- **AND** its error names `PiuGame:ServiceUsername` and `PiuGame:ServicePassword`

### Requirement: SWEEP-010 Each tag a run reads is a board player
Every tag a run reads MUST be kept as one board player of the run's mix, spelled as the board player spec states (see
OPLAYER-002), with the time the run started as when the player was last seen. An avatar a row carries MUST be copied
into PIU Scores' own image store. The first row of a run that reads a player MUST replace the player's stored avatar
with the one it carries, and a later row of the same run MUST do so only while the player has none; a row with no
avatar, or one PIU Scores cannot recognize as an avatar (a song picture in its place), MUST leave the stored avatar as
it is.

#### Scenario: a chart board row with a song picture for an avatar
- **GIVEN** KIT#2210's stored avatar came from last week's run, KIT#2210 is on no PUMBILITY ranking this week, and the first chart board row for KIT#2210 shows a song picture where the avatar would be
- **WHEN** the run writes that board
- **THEN** KIT#2210 keeps last week's avatar

### Requirement: SWEEP-011 Every official read shows the latest sealed week
Every read of a mix's official boards, placements, rankings and weekly highlights MUST read sealed weeks only: the
current week MUST be the mix's sealed week with the latest seal time, from the next time it is read after the seal, and
a board player's history MUST be the sealed weeks in seal order. A running or failed run MUST NOT be shown anywhere but
the runs table, and a mix with no sealed week MUST show no official boards. Three things MUST NOT wait for the seal:
the Popularity and Official Scores tier lists MUST be written as the run reaches their stage, and a board player's
avatar as the run reads it (see SWEEP-010), and each MUST stay written if the run later fails. What Refresh popularity
(see POPULAR-004) and the supplemented roll-up (see SUPPL-005) add to the latest sealed week is stated in their specs.

#### Scenario: a failed Sunday
- **GIVEN** the latest sealed Phoenix 2 week was sealed on 2026-11-15, and the run of 2026-11-22 failed at `Highlights`
- **WHEN** a visitor opens the official Phoenix 2 rankings on 2026-11-23
- **THEN** they read the week sealed on 2026-11-15

### Requirement: SWEEP-012 The seal dates the week and is announced
Sealing a run MUST record its seal time - the moment the run completed, or for a run finished later the time its
download ended (see SWEEP-015) - which the Official Leaderboards header shows as Last Updated (see OFFICIAL-001).
Every seal MUST publish `OfficialSnapshotSealedEvent`, naming the mix and whether the week is a baseline; the Discord
digest (see OFFICIAL-019) and the PIU Scores Supplemented reading (see SUPPL-005) that follow it are stated in their
specs.

#### Scenario: a Sunday seal
- **GIVEN** Phoenix 2 already has sealed weeks, and a Phoenix 2 run started at 16:30 UTC on 2026-11-22
- **WHEN** it completes at 17:12 UTC
- **THEN** its week is sealed at 17:12 UTC
- **AND** `OfficialSnapshotSealedEvent` is published for Phoenix 2, not a baseline

### Requirement: SWEEP-013 A mix's first week is its baseline
A run MUST be a baseline when it starts while its mix has no sealed week; every later run MUST NOT be. A baseline
week MUST settle no tags that left the boards (see RENAME-001); what it means for the week's highlights is stated
with the weekly highlights (see OFFICIAL-005).

#### Scenario: the first Phoenix run
- **GIVEN** Phoenix has never had a sealed week
- **WHEN** the maintainer chooses Run import now for Phoenix
- **THEN** the run is recorded as a baseline

### Requirement: SWEEP-014 A failed run is kept, and changes nothing players see
A run that fails at any stage MUST stay unsealed with the stage it reached, its counts and its error, and MUST NOT be
deleted by anything. Its error MUST hold each failure's type and message, outermost first, then only the lines of the
failure's trace that name PIU Scores' own code, cut at 2,000 characters. Every official read MUST go on showing the
latest sealed week (see SWEEP-011), and a failed run MUST NOT publish `OfficialSnapshotSealedEvent`.

#### Scenario: the official site is down
- **GIVEN** the official site answers every request with an error
- **WHEN** a Phoenix 2 run reads its rating boards
- **THEN** the run fails at `RatingBoards`
- **AND** it stays in the runs table as Failed, with its error

### Requirement: SWEEP-015 A failed run whose download completed can be finished
The runs table MUST offer Finish run on at most one run of the mix: the earliest that meets every condition in the
table. Finishing it MUST remove whatever highlights its failed attempt wrote, then work out its week and seal it as
`Highlights` and `Sealed` do (see SWEEP-003), with the time its download ended as its seal time, and publish
`OfficialSnapshotSealedEvent`; nothing MUST be read from the official site again.

| Condition | |
|---|---|
| unsealed | it has no seal time |
| its download completed | it reached `Highlights` |
| nothing is working on it | it has an error, or has recorded no progress for 15 minutes |
| it can be a week of its own | the mix has no sealed week, or it started at least six days after the latest sealed week started |

#### Scenario: a Sunday and its re-trigger both failed
- **GIVEN** the latest sealed Phoenix 2 week started on 2026-11-08, and the runs of 2026-11-15 and 2026-11-17 both failed at `Highlights`
- **WHEN** the maintainer opens the runs table
- **THEN** only the run of 2026-11-15 offers Finish run

#### Scenario: once the Sunday is finished
- **GIVEN** the run of 2026-11-15 was finished, and the run of 2026-11-17 failed at `Highlights`
- **WHEN** the maintainer opens the runs table
- **THEN** no run offers Finish run

### Requirement: SWEEP-016 Finishing is one at a time
Only one finish MUST work at a time across the site; a request to finish MUST wait for the one before it, then do
nothing unless its run is still the one SWEEP-015 offers. A finish that fails MUST leave the run unsealed, recording
the new error in place of the old one.

#### Scenario: two presses on one run
- **GIVEN** the maintainer chose Finish run on the run of 2026-11-15 in two windows at once
- **WHEN** the first finish seals the run
- **THEN** the second finds the run sealed and does nothing

### Requirement: SWEEP-017 The Official Leaderboards Admin page
`/Admin/OfficialLeaderboards`, titled "Official Leaderboards Admin", MUST be for the maintainer, as NAV-017 states. It
MUST show one mix at a time, chosen with its Mix select - Phoenix 2 when the page opens, or Phoenix - and MUST offer
the buttons and sections in the table for that mix. Run import now, the three buttons after it and each run's Finish
run MUST start their work in the background, confirm at once with the message the table gives, and stay disabled until
the maintainer chooses another mix or opens the page again. The page MUST read its sections when it opens, when its
mix changes and after a Resolve, an Accept or a Dismiss, and MUST NOT refresh them on its own, so a run started from
it shows in Import runs only once the page reads them again.

| Button or section | Confirmed with | Stated by |
|---|---|---|
| Run import now | "Import queued - watch the runs table" | this spec (see SWEEP-018) |
| Rebuild weekly highlights | "Highlight rebuild queued" | the weekly highlights (see OFFICIAL-018) |
| Refresh popularity | "Popularity refresh queued - re-attaches to the latest snapshot" | the Popularity spec (see POPULAR-004) |
| Roll up supplemented leaderboards | "Supplemented roll-up queued - re-attaches to the latest snapshot" | the PIU Scores Supplemented spec (see SUPPL-005) |
| Tags that left the boards | - | the Tags that left the boards spec (see RENAME-011) |
| Missing charts | - | this spec (see SWEEP-020) |
| Import runs, and its Finish run | "Finish queued - watch the runs table" | this spec (see SWEEP-019) |

#### Scenario: switching to Phoenix
- **GIVEN** the maintainer chose Run import now for Phoenix 2, and the button is disabled
- **WHEN** they choose Phoenix in the Mix select
- **THEN** the page shows Phoenix's runs and Missing charts
- **AND** Run import now is enabled again

### Requirement: SWEEP-018 Run import now runs the weekly import for the page's mix
Run import now MUST start a run for the mix the page shows, parked or not: for Phoenix 2 it MUST do exactly what a run
of `start-phoenix2-leaderboard-import` does, and for Phoenix the same for Phoenix (see SWEEP-001). It MUST start no run
when SWEEP-002 holds the mix back.

#### Scenario: a Phoenix 2 run by hand
- **GIVEN** recurring jobs are parked, and no Phoenix 2 run is working
- **WHEN** the maintainer chooses Run import now with Phoenix 2 on the page
- **THEN** a Phoenix 2 run starts, as the Sunday job would start it

### Requirement: SWEEP-019 The Import runs table
The Import runs table MUST list the mix's ten most recently started runs, newest first, with the columns below; its
times MUST be shown in the server's time zone.

| Column | Shows |
|---|---|
| Started | when the run started, date and time |
| Status | Baseline or Completed for a sealed run; Failed for an unsealed run with an error, whose tooltip shows the error (see SWEEP-014); Running for any other run |
| Stage | the stage it reached (see SWEEP-003) |
| Boards | the counts the run last recorded: while it is in `ChartBoards`, the chart boards written, then `/` and the boards the list held, then `(+N Skipped)` when any were skipped; every other stage records 0, so a run past `ChartBoards`, sealed ones included, reads 0 |
| Duration | minutes from start to seal, rounded, or "—" for an unsealed run |
| (last) | Finish run, on the one run SWEEP-015 offers |

#### Scenario: a failed run's error
- **GIVEN** the Phoenix 2 run of 2026-11-22 failed at `ChartBoards`
- **WHEN** the maintainer points at its Failed chip
- **THEN** the tooltip shows the run's error

### Requirement: SWEEP-020 Missing charts lists what the official site holds and the catalog does not
A run MUST list under Missing charts every chart board SWEEP-007 marks for it, a run and Refresh popularity MUST
list every entry of the official play ranking that matches no catalog chart of the mix, and an official import MUST
list every card it matches to no chart (see IMPMAP-018), each by the song name, chart type and level as read, a
card's song name as IMPMAP-018 gives it. The list MUST hold
one row per song name, chart type and level per mix: a chart seen again MUST update the row's Last seen and leave its
First seen. The rows MUST be listed by Last seen, newest first, then by song name, with the columns Song, Chart (the
type and the level, `?` for none), First seen (the date) and Last seen (date and time), and the heading MUST count
them; with none, the section MUST say "No missing charts - every scraped board mapped to the catalog."

#### Scenario: a chart seen two Sundays running
- **GIVEN** Missing charts lists a Phoenix 2 D24 of "District 1" first seen on 2026-11-15
- **WHEN** the run of 2026-11-22 again finds no catalog chart for it
- **THEN** the row's Last seen is 2026-11-22
- **AND** its First seen stays 2026-11-15

### Requirement: SWEEP-021 A missing chart leaves the list only by Resolve
Resolve MUST remove its row from Missing charts and confirm with the song, chart type and level; a run or an official
import MUST NOT remove a row, even when the chart now matches the catalog. A resolved chart still missing MUST be
listed again by the next run or official import that meets it, first seen that day.

#### Scenario: resolving after a bulk add
- **GIVEN** the maintainer chose Resolve on the row for a Phoenix 2 D24 of "District 1", and the catalog now holds that chart
- **WHEN** the next Phoenix 2 run matches that board to the catalog chart
- **THEN** Missing charts does not list it

#### Scenario: resolving too early
- **GIVEN** the maintainer chose Resolve on the row for a Phoenix 2 D24 of "District 1" while the catalog still lacks it
- **WHEN** the Phoenix 2 run of 2026-11-29 finds no catalog chart for it
- **THEN** Missing charts lists it again, first seen on 2026-11-29
