---
prefix: NUMBERS
claims:
  jobs: [rebuild-leaderboards]
---
# Player numbers - what PIU Scores counts about how someone plays

## Purpose

Beside a player's ratings, PIU Scores counts how they play on Phoenix, Phoenix 2, Rise and Rise Arcade: arrows
pressed, hours and days played, how many tries a chart took, the longest run of top grades. Most of it is counted from
the plays an import or a tool brings in, and a few numbers from the player's records. No number counts toward
PUMBILITY. Plays are missed when an import comes too late to see them, so most numbers are at least what the player
really did, never more. This spec states what a play is here, what each number counts on each mix, and when a player's
numbers are worked out. Which plays are kept at all is the score history's spec (see HISTORY-001), and the official
PIU site's behavior is not described here.

## Requirements

### Requirement: NUMBERS-001 What counts as a play
A play MUST be a kept play (see HISTORY-001) that the table lets count, on a chart that isn't a ghost chart on its mix
(see GHOST-002), played on or after 2026-07-30; a number counted from judgments MUST also take the plays from
2026-07-17 on. A play made on a Limbo Day (see DAILY-004) MUST count like any other.

| A kept play that came from | Counts as a play |
|---|---|
| an official import, from the recent plays | yes |
| an official import, from the best list, kept at its card's date | yes |
| an official import, from the best list, kept at the time it was saved, because its card has no date (see BEST-011) or a different play already holds that time (see HISTORY-002) | no |
| `POST api/v2/players/me/plays` | yes |
| the Record Score form, `POST api/phoenixScores` or a spreadsheet upload | no |

#### Scenario: a first Phoenix import
- **GIVEN** PlayerOne's first Phoenix import saves 1,200 records from cards with no date, and keeps 38 plays from their recent plays
- **WHEN** their Phoenix numbers are worked out
- **THEN** their Plays is 38
- **AND** none of the 1,200 adds a day played

#### Scenario: trying for a low pass
- **GIVEN** today is Limbo Day, and PlayerTwo's import brings six plays of the day's S8
- **WHEN** their numbers are worked out
- **THEN** all six count in Plays, Time Played and Arrows Pressed

### Requirement: NUMBERS-002 What each number counts
A player's numbers MUST be kept for each mix apart, each counting what the table says of that player on that mix.

| Number | What it counts |
|---|---|
| Arrows Pressed | the Perfects, Greats, Goods and Bads of every play with judgments, hold ticks included as the game judges them |
| Perfects, Bads, Misses | that judgment, on the same plays |
| Time Played | the length of the songs played (see NUMBERS-003) |
| Plays | every play: passes, broken runs and stage breaks |
| Days Played | the days with a play, a day running from 05:00 UTC to the next 05:00 UTC |
| Stage Breaks | the plays that are stage breaks |
| Rough Games | the plays that earned a Rough Game (see PSCALC-004) |
| Most Tries | the plays one chart took (see NUMBERS-004) |
| Longest SSS+ Streak | the plays in a row at the top grade (see NUMBERS-005) |
| Perfect Games | the player's records that are passes scoring 1,000,000 |
| Full Combos | the player's records that carry the Full Combo or the Perfect Game mark (see PSCALC-005) |
| Charts Passed | the passes on the player's row of ratings (see RATING-007) |

#### Scenario: a play with no judgments
- **GIVEN** PlayerThree has 40 plays on Phoenix 2, 31 of them with judgments
- **WHEN** their numbers are worked out
- **THEN** their Plays is 40
- **AND** their Arrows Pressed adds up the 31

#### Scenario: a play after midnight
- **GIVEN** PlayerFour's only plays are at 22:00 UTC on 2026-12-04 and at 03:00 UTC on 2026-12-05
- **WHEN** their numbers are worked out
- **THEN** their Days Played is 1

### Requirement: NUMBERS-003 A stage break is timed up to where it ended
Time Played MUST add the whole length of its song for a play that reached the last note, passed or not. For a stage
break it MUST add the share of that length that the play's judged notes are of the chart's note count on the mix,
never more than all of it. A stage break with no judgments or on a chart with no note count, and any play of a song
with no length, MUST add nothing.

#### Scenario: halfway
- **GIVEN** a song lasts two minutes, and its D23 has 1,000 notes on Phoenix 2
- **WHEN** PlayerFive's stage break on it, with 500 notes judged, is counted
- **THEN** it adds one minute to their Time Played

### Requirement: NUMBERS-004 Most Tries counts the plays up to a first pass
Most Tries MUST be the most plays a player made of one chart up to and including their first pass on it, and MUST name
that chart; between charts that took the same number it MUST name the one passed last. A chart MUST NOT count while
the player has never passed it, or while their play history holds a pass on it that isn't a play (see NUMBERS-001),
because that pass may be older than every play of theirs on it.

#### Scenario: the chart that took 41
- **GIVEN** PlayerSix's play history on Paradoxx S26 holds 40 plays without a pass, then a pass
- **WHEN** their numbers are worked out
- **THEN** their Most Tries is 41, on Paradoxx S26

#### Scenario: a chart passed long ago
- **GIVEN** PlayerSeven passed an S21 before 2026-07-30, and has since broken on it 12 times and passed it again
- **WHEN** their numbers are worked out
- **THEN** that S21 is not among the charts counted

#### Scenario: an old pass with no date
- **GIVEN** PlayerSeven's first Phoenix import brings three breaks and a pass on a D18 from their recent plays, and saves a better pass on it from a card with no date
- **WHEN** their numbers are worked out
- **THEN** that D18 is not among the charts counted

### Requirement: NUMBERS-005 The longest streak at the top grade
The streak MUST be the most plays in a row, by the time they were played, at the mix's highest letter grade (see
PSCALC-002), SSS on Rise and SSS+ on the other mixes, counted over the plays made on or after 2026-07-30, those with
judgments and the stage breaks, on charts of level 10 and above. A play at a lower grade, a broken run and a stage
break MUST end it. A play of a co-op, of a chart below level 10, and of a Limbo Day's chart on that day (see
DAILY-004) MUST neither count nor end it.

#### Scenario: Limbo in the middle
- **GIVEN** PlayerEight makes 12 plays at SSS+ in a row, then on Limbo Day a passing 310,000 on the day's S12, then three more plays at SSS+
- **WHEN** their numbers are worked out
- **THEN** their longest streak is 15

#### Scenario: a stage break ends it
- **GIVEN** PlayerNine makes 7 plays at SSS+ in a row, then a stage break on a D22, then 4 plays at SSS+
- **WHEN** their numbers are worked out
- **THEN** their longest streak is 7

### Requirement: NUMBERS-006 An estimate of the steps among the arrows
With Arrows Pressed, PIU Scores MUST keep an estimate of how many of them were steps and not hold ticks: each play's
arrows, less the share of its chart's notes that are hold ticks by the chart's step file (see STEPS-001). A chart with
no such share MUST take the average share of the charts at its level that have one; a level where fewer than five do,
and a co-op chart, MUST take the average share of every chart that has one.

#### Scenario: a chart of half hold ticks
- **GIVEN** half of a D20's notes are hold ticks by its step file
- **WHEN** PlayerTen's play on it, with 1,200 arrows, is counted
- **THEN** it adds 1,200 to their Arrows Pressed
- **AND** 600 to the estimate of steps

### Requirement: NUMBERS-007 Which numbers each mix has
Each mix MUST have the numbers the table gives, and every other mix MUST have none.

| Number | Phoenix and Phoenix 2 | Rise | Rise Arcade |
|---|---|---|---|
| Arrows Pressed, Time Played, Plays, Days Played, Perfects, Bads, Perfect Games, Most Tries, the longest streak | yes | yes | yes |
| Charts Passed | yes | no | yes |
| Full Combos | no | yes | no |
| Misses | no | yes | yes |
| Rough Games, Stage Breaks | yes | no | no |

#### Scenario: marks on Rise
- **GIVEN** PlayerEleven has records on Rise
- **WHEN** their Rise numbers are worked out
- **THEN** they have Full Combos and no Rough Games

### Requirement: NUMBERS-008 Numbers are worked out again whole, once the player goes quiet
A player's numbers on a mix, their Weekly Charts and Daily Step sums among them (see BOARDS-016, BOARDS-017), MUST
always be worked out again from everything stored for them there, never added to. That MUST happen when 30 seconds
have passed since the last thing in the table for that player and mix, once, however many there were.

| What sets it off | Its rule |
|---|---|
| a play is kept, whether or not it beats the player's record | HISTORY-001 |
| a record is saved, changed or withdrawn | BEST-001, BEST-012 |
| a stored session is undone | UNDO-010 |
| "Best scores" or "Play history" is deleted | BEST-013 |
| a Weekly Charts or Daily Step entry is saved | WEEKLY-008, DAILY-008 |
| "Weekly & Daily Step entries" are deleted | WEEKLY-023 |

#### Scenario: an import that beats nothing
- **GIVEN** PlayerTwelve's official import keeps 12 new plays and changes no record
- **WHEN** 30 seconds have passed
- **THEN** their Plays is 12 higher

#### Scenario: undoing an import
- **GIVEN** PlayerThirteen's numbers include 31 plays from an import they have just undone
- **WHEN** 30 seconds have passed
- **THEN** their numbers are what they were before that import

### Requirement: NUMBERS-009 `rebuild-leaderboards` works everyone out again every night
Where recurring jobs are not parked (`PreventRecurringJobs`), `rebuild-leaderboards` MUST run every day at 05:20 UTC,
after the day's boards have turned (see WEEKLY-002, DAILY-002), and MUST work out again the numbers of every player
with a play or a record on Phoenix, Phoenix 2, Rise or Rise Arcade. A player whose numbers can't be worked out MUST
keep their last ones, and the rest MUST still be done. On a Monday the run MUST then keep every figure a board with
arrows ranks by, in place of the Monday's before (see BOARDS-019).

#### Scenario: a song's length is corrected
- **GIVEN** a song PlayerFourteen has passed ten times has its length corrected from 1:50 to 2:00
- **WHEN** `rebuild-leaderboards` runs
- **THEN** their Time Played is 100 seconds longer
