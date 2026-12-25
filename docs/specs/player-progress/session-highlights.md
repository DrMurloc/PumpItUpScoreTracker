---
prefix: HILITE
claims:
  events: [ScoreHighlightsCapturedEvent]
---
# Session highlights - what a session's scores and milestones are flagged with

## Purpose

Every announcement of saved scores (see BATCH-001) is captured once: each score it names is checked for the highlights
it earned - a chart in the player's PUMBILITY top 50, a top score among peers, a folder debut and the rest - and the
milestones the announcement reached are recorded: a PUMBILITY gain, a raised competitive level, a title completed, a
Folder Lamp, a better estimated place on an official PUMBILITY board (see RANKINGS-018). Both are written when the
announcement is captured and kept as they were, so a session still says what it earned after the player's top 50 has
moved on. The capture then publishes one event that the Sessions page, the Discord session card, the highlight feeds
(see BIGWIN-001), the Phoenix Recap, the recaps (see DECK-021) and the score batches read. This spec says which
highlights and milestones exist, what earns each, what each carries, what a failure costs and what deletes them. How
the Sessions page and the session card (see CARD-006, CARD-012) draw them, what the Hardmode switch hides from them,
and the ratings, titles, folder standings, Hardmode pools and seasons themselves, each have their own spec. The
official PIU site's boards are read only through the official-mirror specs; their behavior is not described here.

## Requirements

### Requirement: HILITE-001 Each announcement is captured in one pass, then announced once
Each `PlayerScoresUpdatedEvent` MUST be captured by the steps below, in this order, each step finished before the next
starts, and only then MUST `ScoreHighlightsCapturedEvent` be published, once, whether or not anything earned a
highlight or a milestone, unless a write fails as HILITE-003's last row says. A quiet announcement (`Announce` false)
MUST be captured the same way, and so MUST a stored session announced again (see BATCH-014): it records its Folder
Lamps a second time, so the Sessions page lists each twice, and keeps its big wins again (see BIGWIN-001).

| Step | What it does | Skipped when |
|---|---|---|
| Highlights and folders | the highlights and details of HILITE-005 to HILITE-011, the player's folder levels, all-time and the running season's, their Folder milestones and Folder Lamps (see FOLDER-008 to FOLDER-011) | the mix uses legacy scoring, or the announcement names no score |
| Ratings | the player's row of ratings (see RATING-002), the Raised competitive level highlight (HILITE-012), the PUMBILITY gains (HILITE-013) and the rating milestones (HILITE-016) | the mix uses legacy scoring |
| Titles | the player's saved titles (see TITLE-013), and the title milestones and title progress of HILITE-021 | the mix has no title list it keeps |
| Hardmode | the player's Hardmode pools (see HARDMODE-004), the Hardmode fifty highlight (HILITE-014) and the Hardmode milestones (HILITE-015) | never |
| Season | the running season's row of ratings (see RATING-013) | the mix has no seasons, or no open season holds the present moment (see SEASON-005) |

#### Scenario: a session with nothing of note
- **GIVEN** PlayerOne's announcement on Phoenix 2 names one Upscore on an S12 far below their level, outside their top 50
- **WHEN** it is captured
- **THEN** `ScoreHighlightsCapturedEvent` is published once for that stored session
- **AND** its S12 carries no highlight

### Requirement: HILITE-002 What the captured event carries
`ScoreHighlightsCapturedEvent` MUST carry every score the announcement named, in its order, with the highlights the
capture gave it and the details the Highlights and folders and Hardmode steps gave it, and every milestone the steps of
HILITE-001 recorded, as the table says. The competitive level a batch opened at (HILITE-012) and a play's PUMBILITY
gain (HILITE-013) MUST be kept on the stored highlights (HILITE-004) and MUST NOT ride the event.

| `ScoreHighlightsCapturedEvent` field | Value |
|---|---|
| `EventId` | a new id |
| `OccurredAt`, `UserId`, `Mix`, `SessionId` | as on the announcement |
| `Changes` | one per score the announcement named: `ChartId`, `IsNewPass`, `OldScore`, `NewScore`, `Plate`, `IsBroken` as announced; `Flags`, the highlights it earned (none when it earned none); `Detail`, the details of HILITE-005 to HILITE-011 and HILITE-014 it carries |
| `Milestones` | the Folder Lamps and Folder milestones, then the rating milestones, then the title milestones, then the Hardmode milestones; never a weekly placement (HILITE-017) |
| `TitleProgress` | the titles the batch moved (HILITE-021), each from its percent before to its percent after |
| `Announce` | as on the announcement |

#### Scenario: a crown on the event
- **GIVEN** PlayerTwo's D22 sits 12th in their PUMBILITY top 50 on Phoenix
- **WHEN** their announcement naming a New Pass on that D22 is captured
- **THEN** the event's D22 change carries the PUMBILITY top 50 highlight with rank 12

### Requirement: HILITE-003 A failed step costs only its own part
A failure inside capture MUST cost what the table gives, and, but for the last row, the event of HILITE-001 MUST still
be published with everything the other steps produced. What a failure costs the folder levels themselves is
FOLDER-012's.

| What fails | What the published event and the stored highlights go without |
|---|---|
| working out the Highlights and folders step: reading what it reads, or weighing the scores | every highlight and detail of that step, its Folder milestones and Folder Lamps, and the Hardmode fifty highlight; the scores are published with only the Raised competitive level highlight |
| reading the official boards | the Official board placement highlight |
| reading the attempts before a clear | the attempt counts |
| the Ratings step | the rating milestones, the Raised competitive level highlight and the PUMBILITY gains |
| the Titles step | the title milestones and the title progress |
| the Hardmode step | the Hardmode milestones and the Hardmode fifty highlight |
| the Season step | the running season's new figures; its row keeps its last ones |
| writing the Highlights and folders step's highlights or its Folder Lamps and Folder milestones | the rest of the capture: no later step runs and no `ScoreHighlightsCapturedEvent` is published |

#### Scenario: the ratings step fails
- **GIVEN** PlayerThree's announcement completes the title Advanced Lv. 2, and working out their stats fails
- **WHEN** it is captured
- **THEN** the event carries the Advanced Lv. 2 completion
- **AND** it carries no PUMBILITY milestone

### Requirement: HILITE-004 A highlight belongs to one score in one stored session
Highlights MUST be kept per player, mix, chart and stored session: one row for a chart in a session, holding the
highlights it earned and the details they carry, written when the announcement is captured and never worked out again
afterwards. A row MUST be written only when the chart earned a highlight or carries a detail. A later write for the
same chart and session MUST add its highlights to the row and fill only the details the row does not hold yet. The
capture MUST look only at the scores whose chart is in the mix's catalog and no ghost chart (see GHOST-006), and on
which the player holds a record.

| Highlight | Earned by | Details it carries |
|---|---|---|
| PUMBILITY top 50 | HILITE-005 | the chart's rank in the top 50 |
| Top scores among peers | HILITE-007 | (the peer standing of HILITE-006) |
| Nearly complete folder | HILITE-008 | none |
| Folder debut | HILITE-009 | which of the first three passes it was |
| Official board placement | HILITE-010 | the estimated place, the board's depth and the date of the board it was measured against |
| Raised competitive level | HILITE-012 | the competitive level the batch opened at |
| Hardmode fifty | HILITE-014 | its slot in the Hardmode fifty, and what this play added to the Hardmode pool |
| (no highlight) | HILITE-006, HILITE-011, HILITE-013 | the peer standing, the attempts before the clear, and the PUMBILITY gain, on any score they apply to |

#### Scenario: a pass and its later Upscore in one session
- **GIVEN** PlayerFour's stored session already holds a row for their S20 with the Folder debut highlight
- **WHEN** a later announcement in the same stored session names an Upscore on that S20 that sits in their PUMBILITY top 50
- **THEN** the S20's row holds both Folder debut and PUMBILITY top 50
- **AND** it keeps the debut's place among the first three passes

### Requirement: HILITE-005 PUMBILITY top 50
On a mix with PUMBILITY, a score MUST earn the PUMBILITY top 50 highlight when the player's record on the chart is a
pass with a score and the chart is in their PUMBILITY top 50 as it stands after the announcement, carrying its rank
there, 1 the highest. A broken record MUST NOT earn it.

#### Scenario: a chart outside the fifty
- **GIVEN** PlayerFive's top 50 on Phoenix 2 is full of charts priced above their new S18 pass
- **WHEN** the announcement naming that S18 is captured
- **THEN** the S18 earns no PUMBILITY top 50 highlight

### Requirement: HILITE-006 Every score that can be measured records where it stands among peers
A score MUST record its standing among peers when its chart is of the mix's singles or doubles type, its level is no
more than five below the player's competitive level for that type, the player's record on it is a pass with a score,
and a peer holds a passing best on it. Here a player's peers for a type MUST be every player with a row of ratings on
the mix whose competitive level for that type (see RATING-008) lies within 0.5 either way, inclusive, of the player's
own, unrounded, the player among them. The standing MUST carry how many peer scores there are, how many are higher, how
many are a Perfect Game, and the share of them at or below the player's score. Any other score MUST carry no standing.
The peers and their passing bests on a folder MUST be read once and kept for up to an hour for that player, type and
level, so a score the player set after that read is not yet among them.

| Case | Standing recorded |
|---|---|
| a co-op chart | none |
| a level more than five below the competitive level for its type | none |
| a level exactly five below | yes |
| no peer holds a score on the chart | none |
| a broken record | none |

#### Scenario: an ordinary score still stands somewhere
- **GIVEN** PlayerSix's Singles competitive level is 21.0, and their peers hold 10 scores on an S21, their own 905,000 among them, 4 of them at or below it
- **WHEN** their New Pass on that S21 is captured
- **THEN** the S21 records 10 peer scores, 6 higher, and a share of 0.4
- **AND** it earns no Top scores among peers highlight

### Requirement: HILITE-007 Top scores among peers
A score with a standing among peers (HILITE-006) MUST earn the Top scores among peers highlight when at least 90% of
the peer scores are at or below it, except a Perfect Game when more than half of the peer scores are also a Perfect
Game.

#### Scenario: a Perfect Game most peers hold
- **GIVEN** 6 of the 10 peer scores on PlayerSeven's D18 are a Perfect Game, their own among them
- **WHEN** their Perfect Game on that D18 is captured
- **THEN** it earns no Top scores among peers highlight

### Requirement: HILITE-008 Nearly complete folder
Each New Pass whose record is a pass MUST earn the Nearly complete folder highlight when, after the announcement, the
player passes at least 90% of the charts the mix holds of that chart's type and level, whatever their competitive
level, co-op folders included.

#### Scenario: the ninth of ten
- **GIVEN** a Phoenix D23 folder of 10 charts, 8 of them passed by PlayerEight
- **WHEN** their New Pass on a ninth D23 is captured
- **THEN** that D23 earns the Nearly complete folder highlight

### Requirement: HILITE-009 Folder debut
A New Pass whose record is a pass MUST earn the Folder debut highlight when it is one of the player's first three passes
ever of that chart type and level and the level is at or above their competitive level for that type as it stood before
the announcement, rounded down - singles and doubles reading their own levels, every other type the overall level, so a
co-op chart, whose level is its player count, debuts only for a player whose overall level is below its count plus one.
When one announcement holds more new passes than first-three places are left, the places MUST go to the charts with the
highest scoring level (see SCLVL-001, SCLVL-008), then the highest score. Each MUST carry which of the first three it
was, counting the passes the player held there before.

#### Scenario: three new passes, two places left
- **GIVEN** PlayerNine, Doubles competitive level 22.6, holds one D22 pass
- **WHEN** an announcement naming three new D22 passes is captured
- **THEN** the two of them with the highest scoring level earn Folder debut, as the 2nd and the 3rd
- **AND** the third new pass earns none

### Requirement: HILITE-010 Official board placement
On Phoenix and Phoenix 2, the mixes with official boards, a score whose record is a pass with a score MUST earn the
Official board placement highlight when its estimated place on the chart's mirrored official board falls inside that
board's depth, as it is estimated (see OPLAYER-006), and MUST carry what the table gives.

| From the official placement estimate | On the highlight |
|---|---|
| a place inside the board's depth | the highlight, with that place |
| the board's depth | the board's depth |
| the date of the sealed board it was measured against | the board's date |
| no mirrored board for the chart, or a place outside its depth | no highlight |
| a failed read | no highlight on any score of the announcement (HILITE-003) |

#### Scenario: a top-300 score on Phoenix 2
- **GIVEN** PlayerTen's new 991,000 on a Phoenix 2 D24 is estimated at 87th on its board of 300 sealed on 2026-11-22
- **WHEN** it is captured
- **THEN** the D24 earns Official board placement carrying 87, 300 and 2026-11-22

### Requirement: HILITE-011 Attempts before the clear
A New Pass whose record is a pass, in an announcement with a stored session, MUST carry how many times the chart was
played in that stored session before its first passing play there; a chart passed on its first play there MUST carry
nothing.

#### Scenario: the fourth try
- **GIVEN** PlayerEleven broke an S22 three times in tonight's import before passing it
- **WHEN** the import's announcement is captured
- **THEN** the S22 carries 3 attempts before the clear

### Requirement: HILITE-012 Raised competitive level
When an announcement with a stored session raises the player's Singles competitive level, every chart it names of the
mix's singles type whose record is a pass with a score and has a competitive value (see RATING-008) at or above the
Singles level before the announcement MUST earn the Raised competitive level highlight, carrying that level; Doubles
MUST work the same way. The overall competitive level MUST NOT earn it.

#### Scenario: the score that pulled the level up
- **GIVEN** PlayerTwelve's Singles competitive level is 20.4
- **WHEN** an announcement raising it to 20.6 is captured, naming an S21 rated 21.2 and an S17 rated 17.0
- **THEN** the S21 earns Raised competitive level, carrying 20.4
- **AND** the S17 earns none

### Requirement: HILITE-013 What a play added to PUMBILITY
On a mix with PUMBILITY, in an announcement with a stored session, each chart that raised the player's combined
PUMBILITY pool MUST carry what it added, whether or not it earned a highlight: a chart that kept its place in the top 50
adds its whole rise; a chart that entered the top 50 adds what it is worth less the chart it pushed out, the strongest
entrant against the weakest leaver; an entrant into a top 50 that was not full adds its whole worth. Broken records and
co-op charts MUST NOT count, and a chart that added nothing MUST carry nothing.

#### Scenario: an entrant that pushed a chart out
- **GIVEN** PlayerThirteen's full top 50 on Phoenix ends with a chart worth 1,200
- **WHEN** an announcement naming a New Pass worth 1,450 is captured
- **THEN** the new pass carries a PUMBILITY gain of 250

### Requirement: HILITE-014 Hardmode fifty
A score MUST earn the Hardmode fifty highlight when the Hardmode step places the chart in the player's Hardmode fifty
and their record on it is a pass with a score, carrying its slot there and, when it raised the Hardmode pool, what it
added. A broken record MUST NOT earn it.

#### Scenario: a qualifying chart in a pool under fifty
- **GIVEN** PlayerFourteen holds 12 of the week's Hardmode charts on Phoenix 2
- **WHEN** an announcement naming a New Pass on another of them is captured
- **THEN** that chart earns the Hardmode fifty highlight with its slot

### Requirement: HILITE-015 The milestones
A milestone MUST record one thing a player reached, as the table says; one recorded by capturing an announcement MUST
belong to the announcement's stored session, or to none when it has none. A milestone MUST NOT be changed once
recorded.

| Milestone (its Sessions page chip) | Recorded when | Carries |
|---|---|---|
| PUMBILITY ("PUMBILITY") | the combined PUMBILITY pool rose (HILITE-016) | the pool before and after |
| Singles PUMBILITY, Doubles PUMBILITY ("PUMBILITY") | that pool rose, on a mix playing Phoenix 2's PUMBILITY rules | the pool before and after |
| Official PUMBILITY board ("Official board") | the estimated place on an official PUMBILITY board improved (HILITE-016) | the place before (none for a first place) and after, and the board's name |
| Singles competitive, Doubles competitive ("Competitive") | that level rose (HILITE-016) | the level before and after |
| Title completed ("Title") | a batch completed a title (HILITE-021), or an official import that changed no score reported a title with no requirement the player did not hold (see TITLE-014) | the title |
| Title progress (no chip; drawn as a progress bar) | HILITE-021 | the title, its percent before and after, and its level or pool with the current and required amounts |
| the three Folder Lamps, every chart passed, at a grade, at a plate ("Folder Lamp"); Folder milestone ("Folder") | as FOLDER-009 and FOLDER-010 say | the folder, and the grade, plate or folder level reached |
| Hardmode, Hardmode Singles, Hardmode Doubles ("Hardmode") | that Hardmode pool rose and was stored (see HARDMODE-004) | the pool before and after, and, when the pool ranks, its place among the public players' and the player's own, and how many those are |
| Weekly placement (no session shows it, HILITE-018) | HILITE-017 | the place, the song and the chart's difficulty |

#### Scenario: an import's milestones
- **GIVEN** PlayerFifteen's import on Phoenix 2 raises their combined PUMBILITY from 18,100 to 18,240 and passes the last chart of their D21 folder
- **WHEN** it is captured
- **THEN** a PUMBILITY milestone from 18,100 to 18,240 and the every-chart-passed Folder Lamp for D21 are recorded under the import's stored session

### Requirement: HILITE-016 What a rating has to move to be a milestone
The rating milestones MUST be recorded as the table says, so an announcement that only lowers a number, such as an
undo's, records none.

| Milestone | Threshold |
|---|---|
| PUMBILITY, Singles PUMBILITY, Doubles PUMBILITY | any rise; on a mix with PUMBILITY and no official site, the player's first PUMBILITY milestone there reads from 0, with its Singles and Doubles |
| Official PUMBILITY board | a better place than before, or a first place; the combined board, and on Phoenix 2 the Singles and Doubles boards too |
| Singles competitive, Doubles competitive | a rise of at least 0.01 |
| (the overall competitive level) | never a milestone |

#### Scenario: a competitive level that barely moved
- **GIVEN** PlayerSixteen's Doubles competitive level is 22.004
- **WHEN** an announcement raising it to 22.009 is captured
- **THEN** no Doubles competitive milestone is recorded

#### Scenario: a first RISE PUMBILITY
- **GIVEN** PlayerSeventeen's stored Rise PUMBILITY is 9,800 and they hold no PUMBILITY milestone on Rise
- **WHEN** an announcement raising it to 9,950 is captured
- **THEN** a PUMBILITY milestone from 0 to 9,950 is recorded

### Requirement: HILITE-017 A new weekly place is a milestone of its own
Each `UserWeeklyChartsProgressedEvent` (see WEEKLY-019) on a chart in the mix's catalog MUST record a Weekly placement
milestone carrying the new place, the song's name and the chart's difficulty, under no stored session; it MUST NOT
reach `ScoreHighlightsCapturedEvent`.

#### Scenario: second on the weekly D21
- **GIVEN** PlayerEighteen moves to 2nd on this week's Phoenix D21
- **WHEN** `UserWeeklyChartsProgressedEvent` arrives
- **THEN** a Weekly placement milestone with 2, the song and D21 is recorded with no stored session

### Requirement: HILITE-018 A session shows only what was recorded under it
A stored session's highlights and milestones MUST be read by its id, across every mix the player holds, and a
milestone recorded under no stored session MUST NOT appear in any session.

#### Scenario: a weekly place on the Sessions page
- **GIVEN** PlayerNineteen's import tonight also moved them to 1st on a weekly chart
- **WHEN** their Sessions page shows tonight's session
- **THEN** the session holds no Weekly placement milestone

### Requirement: HILITE-019 Capture records Hardmode whatever the switch says
Capture MUST record the Hardmode fifty highlight with its slot and gain (HILITE-014) and the three Hardmode milestones
(HILITE-015) for every player, whatever their Hardmode switch (`Universal__HardmodeOptIn`) says, and MUST NOT read the
switch; it is the surfaces that read a session that leave them out where the switch is off, and when they read it, as
HARDMODE-015 says.

#### Scenario: a pass in the Hardmode fifty with the switch off
- **GIVEN** PlayerTwenty's Hardmode switch is off, and they hold 12 of the week's Hardmode charts on Phoenix 2
- **WHEN** an announcement naming a New Pass on another Hardmode chart is captured
- **THEN** that chart's stored highlights carry Hardmode fifty with its slot
- **AND** a Hardmode milestone is recorded under the announcement's stored session

### Requirement: HILITE-020 What deletes highlights and milestones
Highlights and milestones MUST be deleted as the table says, and MUST NOT be deleted any other way.

| What happens | What is deleted |
|---|---|
| a stored session is undone (see UNDO-012) | that session's highlights and milestones; a weekly placement, recorded under no session, stays |
| Your Data: Delete with "Session roundups & highlights" ticked (see RATING-018) | every highlight on each chosen mix |
| Your Data: Delete with "Milestones" ticked (see RATING-018) | every milestone on each chosen mix, weekly placements included |
| the account purge (see PURGE-004) | every highlight and milestone of the account, on every mix |

#### Scenario: undoing an import
- **GIVEN** PlayerOne's undone import had earned a PUMBILITY top 50 highlight and a Title completed milestone
- **WHEN** `ScoreSessionUndoneEvent` arrives for it
- **THEN** that session's highlight and milestone are gone
- **AND** their highlights from other sessions remain

### Requirement: HILITE-021 What a batch's titles record
When an announcement is captured on a mix with a title list it keeps (see TITLE-001), the Titles step MUST record the
title milestones the table gives under the announcement's stored session, the completions in ladder order - the [P.B],
[S] and [D] rungs, then the folder titles, then Phoenix's skill rungs, then the rest - each lowest requirement first,
then by name, and MUST hand the event the title progress of the table's last row.

| Milestone | Recorded for |
|---|---|
| Title completed, a title with a requirement | each title the player's records now earn (see TITLE-002) that their records did not earn before the announcement, read from each changed chart's old score with a new pass counted as broken before; a title already saved or reported does not stop it |
| Title completed, on Rise and Rise Arcade, the mixes with no official site | also each title the records earn that PIU Scores had not saved for the player before the announcement; when it had saved none, only the highest rung each PUMBILITY ladder earns, and each other title alone |
| Title completed, a title with no requirement | each title the announcement's official import reported that the player did not hold, after the titles with a requirement, in name order ignoring letter case |
| Title progress | each title with a requirement, not yet earned and not tied to one chart, whose progress (see TITLE-006) reached a higher whole percent, nearest to earned first; at most five ride the event, and each of those that is a folder title, read by its level, or a PUMBILITY rung, read by its pool, is kept as a milestone |

#### Scenario: a folder title crossed
- **GIVEN** PlayerOne's Phoenix rating on the 20s is 12,500 and `Advanced Lv. 1` asks 13,000
- **WHEN** an announcement raising it to 13,300 is captured
- **THEN** a Title completed milestone for `Advanced Lv. 1` is recorded under its stored session

#### Scenario: a first title card on Rise
- **GIVEN** PIU Scores has saved no title for PlayerTwo on Rise, and their merged Rise pool now reaches `[P.B] SILVER`
- **WHEN** their announcement is captured
- **THEN** the [P.B] ladder's one Title completed milestone is `[P.B] SILVER`
