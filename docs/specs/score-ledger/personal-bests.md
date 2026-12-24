---
prefix: BEST
claims:
  events: [PlayerScoreDataDeletedEvent]
---
# Personal bests - what becomes a player's record on a chart

## Purpose

A player's record on a chart is their personal best there: one per player, chart and mix. Every way a score reaches
PIU Scores - the Record Score form, the spreadsheet upload, Upload XX Scores, an official import, the plays API and the
v1 record endpoint - goes through the rules here to decide whether it becomes the record. This spec says which run
wins, which ways in may lower a record, what a broken run, a walk-off and a stage break may and may not become, what
"Record broken scores as your best" decides on each surface and what it starts at on each mix, which date a record
carries, and what the broken-best cleanup and the score deletions on Your Data remove. How each surface takes a score
in, what an official import reads from the official PIU site (see IMPMAP-001), a play's history, when saved scores are
announced, an undo's rebuild, the season rows (see SEASON-006, SEASON-011) and the account purge (see PURGE-004) have
their own specs; the official PIU site's behavior is not described here.

## Requirements

### Requirement: BEST-001 One record per player, chart and mix
A player MUST hold at most one record on a chart for each mix, and a record on one mix MUST NOT change another
mix's. On a Phoenix-scored mix (Phoenix, Phoenix 2, Rise and Rise Arcade) a record MUST hold whether it is broken, a
score unless none was given, a plate unless it has none, its date (see BEST-011), the way it came in, and the
judgments of the play behind it where its source carried them (see HISTORY-005); on a legacy mix (XX and older) it
MUST hold a letter grade, whether it is broken, an optional score and its date.

#### Scenario: the same chart on two mixes
- **GIVEN** PlayerOne's Phoenix record on Rush-More D23 is 912,000
- **WHEN** they record 955,000 on Rush-More D23 with Phoenix 2 as the mix
- **THEN** their Phoenix 2 record on that chart is 955,000
- **AND** their Phoenix record on it is still 912,000

### Requirement: BEST-002 A pass outranks a break, then score, then plate
On a Phoenix-scored mix, a run from a way in that keeps the best MUST replace the record only as the table says, the
checks running top to bottom, and anything else MUST leave the record as it was. A run with no score MUST rank below
every score, 0 included. Plates rank Rough Game, Fair Game, Talented Game, Marvelous Game, Superb Game, Extreme Game,
Ultimate Game, Perfect Game, from lowest to highest.

| The record | The run | Result |
|---|---|---|
| none | any run that may be stored | the run becomes the record |
| broken | a pass | the pass replaces it, whatever the scores |
| a pass | a broken run | the record stays, whatever the scores |
| both passes, or both broken | a higher score | the run replaces it, whatever the plates |
| both passes, or both broken | a lower score | the record stays, whatever the plates |
| both passes, or both broken | the same score, both carrying a plate, the run's the higher | the run replaces it |
| both passes, or both broken | the same score, anything else - the same plate, a lower one, or a plate on only one side | the record stays |

#### Scenario: a better plate on a lower score
- **GIVEN** PlayerTwo's record on a D21 is 965,000 with a Superb Game
- **WHEN** an official import brings a 960,000 Ultimate Game on that chart
- **THEN** the record stays 965,000 with a Superb Game

#### Scenario: a pass over a higher break
- **GIVEN** PlayerTwo's record on an S20 is a broken 880,000
- **WHEN** an official import brings a passing 850,000 on that chart
- **THEN** the record is the passing 850,000

### Requirement: BEST-003 Which ways in keep the best and which overwrite
Each way a score comes in MUST either keep the best (see BEST-002 and BEST-010) or overwrite the record, as the table
says. An overwrite MUST replace the record with the score as given, lower or not - a broken score given that way
replacing a passing record - a walk-off aside (see BEST-006). A way in that keeps the best MUST NOT lower a record,
except that a row of Upload XX Scores with no letter grade deletes the record however the file is set.

| Way in | On a Phoenix-scored mix | On a legacy mix |
|---|---|---|
| The Record Score form (see RECORD-005) | overwrites | overwrites |
| `POST api/phoenixScores`, on Phoenix and Phoenix 2 (see RECORD-012) | overwrites; keeps the best when `KeepBestStats=true` | not offered |
| The spreadsheet upload on Import Scores (see SHEET-007, SHEET-008) | a passing row overwrites; a broken row keeps the best | - |
| Upload XX Scores (see XXUP-010) | - | keeps the best; overwrites while "Let this file replace my records" is on; a row with no letter grade deletes the record either way |
| An official import, on Phoenix and Phoenix 2 | keeps the best | not offered |
| `POST api/v2/players/me/plays` (see PLAYAPI-014) | keeps the best | not offered |

#### Scenario: a spreadsheet row below the record
- **GIVEN** PlayerThree's record on a D22 is a passing 900,000
- **WHEN** they upload a spreadsheet with a passing row of 880,000 on that chart
- **THEN** their record on it is 880,000

#### Scenario: a typed break over a pass
- **GIVEN** PlayerThree's record on an S18 is a passing 940,000
- **WHEN** they record a broken 610,000 on that chart in the Record Score form
- **THEN** their record on it is the broken 610,000

### Requirement: BEST-004 A score that changes nothing leaves the record alone
On a Phoenix-scored mix, a score whose result - score, plate and broken - is the same as the record MUST leave the
record and its date untouched, by every way in. On a legacy mix only a way in that keeps the best leaves an unchanged
record alone (see BEST-010): an overwrite - Upload XX Scores with "Let this file replace my records" among them (see XXUP-010) - MUST write the record again, dated the moment it is saved, even when its
grade, broken and score already match. The spreadsheet upload MUST save only the rows that would change a record - a
passing row that differs from it, or a broken row that would replace it under BEST-002 - and a row left out that way
MUST NOT be counted among the rows that did not upload.

#### Scenario: an upload of the same file again
- **GIVEN** PlayerFour uploaded a spreadsheet of passing rows yesterday, every row parsed, and every record it set still stands
- **WHEN** they upload the same file again and press Save Scores
- **THEN** no row is saved, and no record's date moves
- **AND** the upload reports no rows that did not upload

#### Scenario: a legacy grade typed again
- **GIVEN** PlayerFour's XX record on an S18 is a passing A with no score, dated 2026-11-01
- **WHEN** they save a passing A with no score on it in the Record Score form on 2026-11-23
- **THEN** their record on it is dated 2026-11-23

### Requirement: BEST-005 A broken record has no plate
On a Phoenix-scored mix, a broken score MUST be stored with no plate, whatever plate it was given, by every way in, in
the record and in the player's play history alike.

#### Scenario: a broken entry typed with a plate
- **GIVEN** PlayerOne has no record on a D19
- **WHEN** a v1 call records a broken 700,000 on it with a Fair Game plate
- **THEN** their record on it is a broken 700,000 with no plate

### Requirement: BEST-006 A walk-off is never stored
On a Phoenix-scored mix, a walk-off - a broken run with no Perfect, Great, Good or Bad judged, or, where no judgments
came with it, a broken run scoring 0 - MUST NOT be stored, by any way in, neither as a record nor in the player's play
history. The Record Score form, `POST api/phoenixScores` and `POST api/v2/players/me/plays` MUST take a walk-off
without refusing it and store nothing, so their answer does not say it was dropped (see RECORD-005, PLAYAPI-007).

#### Scenario: a broken zero typed in
- **GIVEN** PlayerFive has no record on an S17
- **WHEN** they record a broken score of 0 on it in the Record Score form
- **THEN** they still have no record on that chart

### Requirement: BEST-007 A stage break is never a record
A stage break - a run the stage cut short before its last note - MUST NOT become a record, whatever "Record broken
scores as your best" says, and MUST leave the chart's record as it was. An official import that reads a dated
stage break MUST keep it in the player's play history (see HISTORY-001 and HISTORY-004).

#### Scenario: a chart failed out mid-song
- **GIVEN** PlayerSix has no record on a D24, and "Record broken scores as your best" applies to their import
- **WHEN** an official import reads a stage break on that chart from their recent plays, played at 21:40 UTC
- **THEN** they still have no record on it
- **AND** their play history for that chart holds the stage break at 21:40 UTC

### Requirement: BEST-008 Record broken scores as your best decides whether a break may become the record
Where "Record broken scores as your best" applies, a broken run from a way in that keeps the best MUST be ranked
against the record by BEST-002, so it can become the record only on a chart the player has not passed, over no
record or a lower break; where it does not apply, a broken run MUST NOT become or change a record by that way in,
though a broken play posted to the plays API, and a dated play an official import reads from the official site's
recent plays, MUST still be kept in the player's play history (see HISTORY-001). Whether it applies to a way in MUST
come as the table says, where the player's choice is the one BEST-009 keeps.

| Way in | Whether it applies |
|---|---|
| An import from Import Scores, and Import and check or a deep scan from its Score check | the player's choice, else the mix's default |
| The Import Scores widget on the home page | the player's choice, else the mix's default, read when Import is pressed (see QUICKREC-009) |
| The spreadsheet upload on Import Scores | the player's choice, else the mix's default; a broken row is skipped while it does not apply (see SHEET-008) |
| `POST api/v2/players/me/plays` | the request's `recordBrokenAsBest` (see PLAYAPI-001), else the mix's default; the player's choice is not read |
| `POST api/phoenixScores/import` | the request's `IncludeBroken`, else off; the player's choice is not read |
| The Record Score form and `POST api/phoenixScores` | not asked: a broken score is taken as given (see BEST-003) |

#### Scenario: a tool that leaves the choice out
- **GIVEN** PlayerSeven picked Never for "Record broken scores as your best", and has no record on a Phoenix 2 S21
- **WHEN** a tool posts a broken 845,000 on that chart to `POST api/v2/players/me/plays` with no `recordBrokenAsBest`
- **THEN** PlayerSeven's record on that chart is the broken 845,000, Phoenix 2's default
- **AND** the play is in their play history

#### Scenario: a pass is never displaced
- **GIVEN** PlayerSeven's record on a D23 is a passing 790,000, and the choice applies
- **WHEN** an official import brings a broken 870,000 on that chart
- **THEN** the record stays the passing 790,000

### Requirement: BEST-009 One choice for the account, and following the mix
A player's choice for "Record broken scores as your best" MUST be one value for the whole account (see ACCOUNT-014),
read the same on every mix and by every surface in BEST-008 that reads it, and a player who has never chosen - or who
picked Follow current mix - MUST follow the mix: on for Phoenix 2, off for every other mix. The controls and the help
beside them MUST be as the tables say; the box on Import Scores MUST show only on a mix with an official site, and
MUST be disabled while an import runs.

| Control | What it offers | What it writes |
|---|---|---|
| The box on Import Scores, "Record broken scores as your best" | ticked or not, starting from the choice, else the mix's default | the ticked state, as the player's choice, the moment it changes |
| The Import Scores widget's settings (see QUICKREC-013), "Record broken scores as your best" | Follow current mix, Always, Never | on save: no choice, on, or off |

| The help under the box | When it shows |
|---|---|
| "Phoenix 2 keeps a personal best for broken scores, so this defaults to on. …" | no choice made, the mix in view is Phoenix 2 |
| "Phoenix keeps no personal best for broken scores, so this defaults to off. …" | no choice made, any other mix |
| "On charts you've never passed, your best break becomes your record — a pass always wins. Following the mix means on for Phoenix 2, off for Phoenix. …" | a choice made, on any mix |

#### Scenario: unticking on Phoenix 2 holds for the widget
- **GIVEN** PlayerEight has never chosen, and the box on Import Scores reads ticked with Phoenix 2 in view
- **WHEN** they untick it
- **THEN** the box reads unticked the next time they open Import Scores with Phoenix 2 in view
- **AND** an import they start from the home page widget on Phoenix 2 does not record broken scores as their best

### Requirement: BEST-010 On a legacy mix, the score and the grade rise apart
On a legacy mix, a way in that keeps the best MUST raise the grade and the score separately, as the table says, so a
record's grade and score can come from different runs; a run that raises neither MUST leave the record and its date
untouched. Letter grades rank F, D, C, B, A, S, SS, SSS, from lowest to highest.

| Part | It rises when |
|---|---|
| Grade, with whether it is broken | the run passes over a broken record, or both pass or both break and its letter grade is higher; a broken run never displaces a passing grade |
| Score | the run carries a score and the record has none, or the run's score is higher; a run with no score never clears the record's |

#### Scenario: a better grade on a lower score
- **GIVEN** PlayerNine's XX record on a D18 is a passing A with a score of 1,250,000
- **WHEN** they upload an XX spreadsheet row of a passing S with a score of 1,190,000 on it, the file not set to replace their records
- **THEN** their record on it is an S with a score of 1,250,000

### Requirement: BEST-011 A score's date is when it was played, where the source says so
A record MUST carry the date the table gives for the way it came in, MUST take a new date only when the record is
written (see BEST-004 and BEST-010), and MUST NOT move when the same score arrives again later by a way in that keeps
the best. A date that is the time a score was saved is the server's clock at that moment. A tool that reads a
player's scores by date reads these dates (see SCOREAPI-004).

| Way in | The record's date |
|---|---|
| An official import | the time of the recent play that produced the best, when the official site's recent plays still hold it (see IMPMAP-011); else the date the best list gives the chart's card, which need not be when that score was played; else, where the list gives no date, the time it was saved |
| `POST api/v2/players/me/plays` | the play's `playedAt` |
| The Record Score form, `POST api/phoenixScores`, the spreadsheet upload, Upload XX Scores | the time it was saved |
| A record an undo rebuilds | the time of the play that wins the rebuild (see UNDO-010) |

#### Scenario: a weekend play imported on Monday
- **GIVEN** PlayerTen played an S22 on Saturday 2026-11-21, the play is still among their recent plays on the official site, and a tool last read their scores on Sunday 2026-11-22
- **WHEN** their official import runs on Monday 2026-11-23 and the play becomes their record
- **THEN** the record is dated Saturday 2026-11-21
- **AND** reading their scores with `recordedAfter` set to Sunday 2026-11-22 does not return it

### Requirement: BEST-012 Broken personal bests can be withdrawn on Your Data
The Your Data: Delete page's "Broken personal bests" card (see DELDATA-002) MUST be usable without ticking the page's
box (see DELDATA-003) and MUST list every Phoenix-scored mix with how many of the player's records on it are broken
and came from an official import, zero included, each season's broken seasonal personal bests counting as records of
their own so that one broken run can count twice, and its remove action MUST delete exactly those records, on every
season, with the per-score stats of the charts whose record went, leaving the play history, every other record and
every other player's records as they were. After a removal, an announcement with no score changes MUST be published
for each mix that lost records (see BATCH-001), so the player's stats, PUMBILITY and titles there are worked out again
from the records left, and the card MUST read its counts again.

| Case | The card |
|---|---|
| None to remove | "None of your records are failed runs. Nothing to clean up here.", and Remove broken records is off |
| Some to remove | the explainer "On these charts your record is a run that failed the stage, because "Record broken scores as your best" was on when you imported. …", "Turning the setting back on and importing again will bring them back — piugame still lists them.", and Remove {0} broken records for the total |
| More than one mix has some | also a "{0} only" button per such mix, removing that mix's alone |
| After removing | "Removed {0} broken records" |
| A broken record typed in, uploaded in a spreadsheet, posted by a tool, or saved before PIU Scores kept a record's source | not counted and never removed |

#### Scenario: withdrawing imported breaks after unticking the box
- **GIVEN** PlayerEleven holds 12 broken Phoenix 2 records from official imports, none on any other mix, and one broken Phoenix 2 record they typed in
- **WHEN** they press Remove 12 broken records
- **THEN** the 12 imported broken records are gone and the typed one remains
- **AND** the runs behind them are still in their play history

### Requirement: BEST-013 Deleting best scores and play history
A delete on Your Data: Delete (see DELDATA-009) MUST remove, for each mix the player chose and nothing else, what the
table gives for each item they ticked, and with no mix or no item chosen MUST remove nothing. On a mix with PUMBILITY,
deleting "Best scores" MUST also clear the player's stats and highest title there and publish an announcement with no
score changes (see BATCH-001), so they are worked out again from what is left. Whichever item is ticked,
`PlayerScoreDataDeletedEvent` MUST be published once for each chosen mix, as the second table says.

| Item | What goes, on each chosen mix |
|---|---|
| "Best scores" | every record, on every season, and its per-score stats; on a legacy mix, the legacy records; and a recap, as DECK-009 says |
| "Play history" | every play in the player's history; and a recap, as DECK-009 says |
| "Rating history", "Session roundups & highlights", "Milestones" | told through the event below (see RATING-018, HILITE-020) |

| `PlayerScoreDataDeletedEvent` field | Value |
|---|---|
| `UserId` | the player |
| `Mix` | the chosen mix |
| `BestScores`, `PlayHistory`, `RatingHistory`, `Highlights`, `Milestones` | whether that item was ticked |

#### Scenario: best scores without play history
- **GIVEN** PlayerTwelve holds Phoenix and Phoenix 2 records and plays
- **WHEN** they delete "Best scores" alone with Phoenix 2 chosen
- **THEN** their Phoenix 2 records are gone, and their Phoenix 2 plays remain in their play history
- **AND** their Phoenix records are untouched
- **AND** one `PlayerScoreDataDeletedEvent` goes out, for Phoenix 2, with `BestScores` alone
