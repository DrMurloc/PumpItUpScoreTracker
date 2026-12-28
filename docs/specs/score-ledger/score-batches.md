---
prefix: BATCH
claims:
  api: [GET api/admin/scoreBatches]
  jobs: [flush-overdue-score-batches]
  events: [PlayerScoresUpdatedEvent, TitlesDetectedEvent, OverdueScoreBatchesFlushedEvent]
---
# Score batches - when saved scores are announced

## Purpose

A score is saved the moment it comes in, but everything that reacts to it waits for its announcement: the session's
highlights and folder lamps, the player's ratings and titles, the session card in their communities' Discord channels,
and a delivery to each tool that receives their scores. This spec says when saved scores are announced, by each way
they come in: typed scores, the v1 record API and the spreadsheet upload wait in a short score batch; an official
import announces once, when its last score is saved; a sitting of plays from the Plays API announces when it closes.
It also says what an announcement carries, what a restart costs a batch still waiting, how a session is replayed
without being announced twice, the five-minute job and the maintainer's Flush Stuck Score Batches and Rebuild Latest
Sessions that recover announcements that never came, and the maintainer's view of the batches still waiting. What
becomes a record, what a session is, the sittings themselves, imports a restart cut short (see IMPHIST-008), the
session card (see CARD-001), the titles card (see CARD-019) and the tool deliveries (see DELIVERY-001) each have their
own spec.

## Requirements

### Requirement: BATCH-001 How each way in is announced
Saved scores MUST reach the highlights, folder lamps, ratings, titles, session cards and tool deliveries only by an
announcement, and each way a score comes in MUST be announced as the table says. Only scores on a Phoenix-scored mix
are announced; a letter grade on an older mix MUST NOT be announced, whichever way it came in.

| Way in | Announced |
|---|---|
| The Record Score form, wherever it is offered | in the player's score batch for the mix (see BATCH-003) |
| `POST api/phoenixScores` | in the player's score batch for the mix (see BATCH-003) |
| The spreadsheet upload, in Import options or on Rise's Import Scores page | in the player's score batch for the mix, made due when the upload ends (see BATCH-006) |
| An official import, of any depth | once, when its last score is saved (see BATCH-007) |
| `POST api/v2/players/me/plays` | once per sitting, when the sitting closes (see PLAYAPI-019) |
| Upload XX Scores, and a letter grade typed in the Record Score form | never |
| Undoing a session, deleting best scores, withdrawing broken personal bests | an announcement with no score changes, so ratings and titles are worked out again from what is left (see UNDO-013, BEST-012, BEST-013) |
| Rebuild Latest Sessions | each player's latest stored session again (see BATCH-014) |

#### Scenario: an XX letter grade
- **GIVEN** PlayerOne's record on an S16 in The Prex 3 is a B
- **WHEN** they upload an XX spreadsheet that raises it to an A
- **THEN** the record is an A
- **AND** nothing is announced

### Requirement: BATCH-002 Only a New Pass or an Upscore is announced
A saved score MUST be announced as a New Pass or an Upscore as the table says, from the record it replaced; a save
the table announces as nothing MUST still be saved, and MUST NOT be announced or move a score batch's deadline.

| Record before | Saved score | Announced as |
|---|---|---|
| none, or broken | passing | New Pass |
| none | broken | nothing |
| broken | broken, higher score | Upscore, from the broken score |
| passing | passing, higher score | Upscore |
| passing | broken, higher score (a way in that overwrites, see BEST-003) | Upscore |
| a pass with no score | passing, with a score | nothing |
| any | a lower or equal score: a lower score, or the same score with another plate | nothing |

#### Scenario: a plate-only improvement
- **GIVEN** PlayerTwo's record on a D21 is a passing 960,000 with a Fair Game
- **WHEN** they record a passing 960,000 with a Talented Game on it
- **THEN** the record carries the Talented Game
- **AND** nothing is announced

#### Scenario: passing a broken record
- **GIVEN** PlayerTwo's record on an S20 is a broken 720,000
- **WHEN** they record a passing 700,000 on it
- **THEN** the chart is announced as a New Pass

### Requirement: BATCH-003 Typed scores wait two minutes after the latest one
Each player MUST have at most one score batch per mix, and a score batch on one mix MUST NOT hold another mix's
scores. A score from a way in that rides the batch (see BATCH-001) and that BATCH-002 announces MUST join the
player's batch for its mix, opening one when none is waiting, and MUST set the batch's deadline to two minutes after
that score was saved. The batch MUST be announced once its deadline has passed: a drain MUST be tried five seconds
after the deadline, and a drain that finds the deadline moved later MUST try again five seconds after the new one.
Scores saved while a batch waits MUST be announced with it, in one announcement.

#### Scenario: three scores typed in a row
- **GIVEN** PlayerThree types a New Pass at 20:00:00 UTC, an Upscore at 20:01:00 and another New Pass at 20:02:30 on Phoenix 2
- **WHEN** the clock reaches 20:04:35 UTC
- **THEN** one announcement carries all three charts
- **AND** nothing was announced at 20:02:05

#### Scenario: two mixes at once
- **GIVEN** PlayerThree types a Phoenix score and a Phoenix 2 score within the same minute
- **WHEN** both batches are announced
- **THEN** there are two announcements, one for each mix

### Requirement: BATCH-004 An announcement names each chart once
An announcement MUST name each chart at most once, folded by the rule in the table, both for a score batch and for an
official import's saves.

| What happened to the chart before the announcement | Named as |
|---|---|
| it became a pass, with or without an Upscore before or after | New Pass |
| it went up more than once, and never became a pass | Upscore, from the score it had before the first raise |

#### Scenario: a chart raised twice
- **GIVEN** PlayerFour's record on an S22 is a passing 900,000
- **WHEN** they type 930,000 and then 950,000 on it inside one score batch
- **THEN** the announcement names the S22 once, as an Upscore from 900,000

### Requirement: BATCH-005 What an announcement carries
An announcement MUST carry the player, the mix, the stored session it belongs to, and for each chart whether it is a
New Pass or an Upscore, the score it was raised from for an Upscore, and the chart's record - score, plate and broken -
as it stands when the announcement is made. A score batch's announcement MUST belong to the stored session of the
latest score in it, and an official import's to the import's own. `PlayerScoresUpdatedEvent` MUST carry it as the
table says.

| `PlayerScoresUpdatedEvent` field | Value |
|---|---|
| `EventId` | a new id for each announcement |
| `OccurredAt` | when the announcement was made, by the server's clock |
| `SchemaVersion` | 1 |
| `UserId`, `Mix` | the player and the mix |
| `Changes` | one entry per chart: `ChartId`; `IsNewPass`; `OldScore`, the score an Upscore was raised from, else none; `NewScore`, `Plate` (the plate's name, such as `SuperbGame`) and `IsBroken`, the record as it stands |
| `SessionId` | the stored session, or none for an announcement with no score changes and for what an undo leaves in a batch (see BATCH-015) |
| `Announce` | false only for a sitting whose card is skipped (see PLAYAPI-019); true otherwise |
| `TitlesFound` | the titles the official site showed on the account, on an official import's announcement (see BATCH-007); none on every other |

#### Scenario: a record that moved again while the batch waited
- **GIVEN** PlayerFive's batch holds a New Pass on a D18 at 880,000
- **AND** a minute later they type 910,000 on it
- **WHEN** the batch is announced
- **THEN** the D18 is a New Pass whose record is 910,000

### Requirement: BATCH-006 A spreadsheet upload is announced when it ends
When a spreadsheet upload in Import options, or on Rise's Import Scores page, ends (see SHEET-009) - every row saved,
cancelled, or stopped by a row that failed to save - its score batch MUST be made due at once and drained, so its
saved scores are announced without waiting out the two minutes. Making it due MUST NOT move a deadline later. When the
page cannot make it due, the batch MUST still be announced on its own deadline (see BATCH-003).

#### Scenario: a cancelled upload
- **GIVEN** PlayerSix's upload has saved 30 of 120 rows, 12 of them New Passes
- **WHEN** they press Cancel
- **THEN** the 12 New Passes are announced at once, without waiting two minutes

### Requirement: BATCH-007 An official import announces once, when its last score is saved
An official import's saves MUST NOT join a score batch. Once its last score is saved - both passes of an Import and
check or a deep scan included - the import MUST send one announcement of everything it changed, carrying the titles
the official site showed on the account (see IMPMAP-003), and MUST send it before it reports that its charts finished
saving. A score batch the player had waiting on the mix when the import began, and any opened on the mix while it ran
(see IMPORT-013), MUST be announced inside the import's announcement and not on their own.

#### Scenario: a score typed just before an import
- **GIVEN** PlayerSeven typed a New Pass on Phoenix 2 at 19:59 UTC, and its batch is waiting
- **WHEN** their Phoenix 2 import begins at 20:00 and saves two Upscores
- **THEN** one announcement carries the New Pass and the two Upscores
- **AND** the batch is never announced on its own

### Requirement: BATCH-008 An import that changed no score
An official import that saved no New Pass and no Upscore MUST NOT send a score announcement and MUST NOT be replayed;
when the official site showed titles on the account, those titles MUST be announced on their own, for the import's
stored session.

| The import changed | It announces |
|---|---|
| at least one score | one score announcement, carrying the titles |
| no score, and the site showed titles | the titles on their own |
| no score, and the site showed no titles | nothing |

#### Scenario: nothing new, a title shown
- **GIVEN** every score on PlayerEight's account is already their record, and the site shows a title on it
- **WHEN** their import finishes
- **THEN** no score announcement is sent
- **AND** the title is announced on its own

### Requirement: BATCH-009 An import that fails after saving still announces what it saved
An official import that fails after saving at least one score MUST announce what it saved, once, before it ends as
failed, and an import that fails after its announcement MUST NOT announce again. An import that fails before saving
any score MUST announce nothing, its titles included. An import whose work was cancelled because the site was shutting
down MUST announce nothing then; what happens to it next is the import history's (see IMPHIST-008).

#### Scenario: the official site fails part way
- **GIVEN** PlayerNine's import has saved five New Passes
- **WHEN** the next page it reads from the official site fails
- **THEN** the five New Passes are announced once
- **AND** the import ends as failed

### Requirement: BATCH-010 A restart loses a score batch still waiting
Score batches and their drains MUST be kept in memory only. When the site restarts, every score batch still waiting
MUST be lost: its scores MUST stay saved, and they MUST NOT be announced, by the next drain, by
`flush-overdue-score-batches` or by the next startup. A sitting MUST still be announced after a restart (see
PLAYAPI-020), and an import a restart cut short is recovered (see IMPHIST-008).

#### Scenario: a deploy inside the two minutes
- **GIVEN** PlayerTen typed three New Passes on Phoenix and their batch is waiting
- **WHEN** the site restarts before the batch's deadline
- **THEN** the three records stay saved
- **AND** no announcement is ever sent for them

### Requirement: BATCH-011 A replayed session is announced at most once
A stored session replayed from its play history - a sitting when it closes (see PLAYAPI-019), or an import being
recovered - MUST be
announced only when it has never been announced and its announcement's work has not finished. A stored session MUST
count as announced once an announcement under it named a New Pass or an Upscore, and its work MUST count as finished
once its highlights are captured. A replay MUST announce each chart the session raised, by the rules of BATCH-002 and
BATCH-004 read against the chart's play history on that mix before the session, with the record as it stands when
the replay runs; a stored session with nothing to announce MUST count as finished, so a later offer announces nothing.

#### Scenario: a session offered twice
- **GIVEN** PlayerEleven's import was replayed and announced, and its highlights are captured
- **WHEN** the same stored session is offered for replay again
- **THEN** nothing is announced

### Requirement: BATCH-012 Every five minutes, what never announced is announced
Where recurring jobs are not parked (`PreventRecurringJobs`), `flush-overdue-score-batches` MUST run every five
minutes, on the minutes 00, 05, 10 and so on of every hour in UTC (see JOBS-002). Each run MUST first announce every
score batch whose deadline passed at least five seconds before it ran, leaving every other batch waiting, and only
once that is done MUST close the sittings whose own close was lost (see PLAYAPI-020), and replay the imports that
failed after saving (see IMPHIST-009). A run that finds nothing MUST change nothing.

#### Scenario: a drain that never arrived
- **GIVEN** PlayerTwelve's Phoenix 2 batch was due at 20:01:00 UTC, and its drain never ran
- **WHEN** `flush-overdue-score-batches` runs at 20:05 UTC
- **THEN** the batch is announced

#### Scenario: a batch still inside its two minutes
- **GIVEN** PlayerTwelve typed a New Pass at 20:04:00 UTC, so their batch is due at 20:06:00
- **WHEN** `flush-overdue-score-batches` runs at 20:05 UTC
- **THEN** the batch keeps waiting

### Requirement: BATCH-013 Flush Stuck Score Batches runs the same sweep now
Flush Stuck Score Batches, on the admin home (see NAV-019), MUST start the same sweep as one run of
`flush-overdue-score-batches` (see BATCH-012) at once, whether or not recurring jobs are parked, and MUST announce
exactly what that run would.

#### Scenario: a player reports a silent import
- **GIVEN** PlayerThirteen's import failed after saving earlier today, and its announcement failed too
- **WHEN** the maintainer chooses Flush Stuck Score Batches
- **THEN** the import's saved scores are announced once

### Requirement: BATCH-014 Rebuild Latest Sessions announces every player's latest session again
Rebuild Latest Sessions, on the admin home (see NAV-019), MUST announce again each player's one latest stored session,
across every mix, by its latest activity, whether or not it was announced before. Each chart the session left a
record on MUST be named, each with its highest earlier best score on the session's mix as the score it was raised
from: as a New Pass when the chart held no passing best there before the session, otherwise as an Upscore, with the
record the session left, from its play history, whatever the record holds now; a chart the session gave only a broken
first record or only a new plate MUST be named too. A session that left no record MUST be skipped, and one player's
session failing MUST NOT stop the others. The rebuilt announcement MUST reach every consumer a live one reaches,
session cards and tool deliveries included.

#### Scenario: a session card posted again
- **GIVEN** PlayerFourteen's latest stored session raised three scores on Phoenix 2, and their community Example Crew has a channel that receives session cards
- **WHEN** the maintainer chooses Rebuild Latest Sessions
- **THEN** one announcement names those three charts
- **AND** the channel receives PlayerFourteen's session card for them again

### Requirement: BATCH-015 Undoing a session takes its charts out of a waiting batch
When a stored session is undone (see UNDO-012) while a score batch for the same player and mix waits under it, the
charts the undone session's plays were on MUST be taken out of the batch and never announced from it; whatever else the batch holds MUST still be
announced, under no stored session. A batch the player's next score already moved to another stored session MUST be
left as it is.

#### Scenario: undo inside the two minutes
- **GIVEN** PlayerFifteen's batch holds New Passes on an S19 and a D20 from one stored session
- **WHEN** they undo that session before the batch's deadline
- **THEN** the S19 and the D20 are never announced from the batch

### Requirement: BATCH-016 `GET api/admin/scoreBatches` lists the batches still waiting
`GET api/admin/scoreBatches` MUST answer the signed-in maintainer with the pending score batches, and MUST answer 404
to anyone else. The answer MUST hold a count of the batches and one entry per batch with the player's id, the mix, the
batch's deadline in UTC, the charts it holds as New Passes, and the charts it holds as Upscores with the score each
was raised from; with nothing waiting the count MUST be 0 and the list empty.

#### Scenario: a signed-in player
- **GIVEN** PlayerSixteen is signed in and is not the maintainer
- **WHEN** they call `GET api/admin/scoreBatches`
- **THEN** the answer is 404

#### Scenario: one batch waiting
- **GIVEN** PlayerSixteen's Phoenix batch holds one New Pass and is due at 20:02:00 UTC
- **WHEN** the signed-in maintainer calls `GET api/admin/scoreBatches`
- **THEN** the count is 1, and the entry names PlayerSixteen, Phoenix, 20:02:00 UTC and the one chart
