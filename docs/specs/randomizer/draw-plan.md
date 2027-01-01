---
prefix: DRAWPLAN
---
# Draw plan - what a draw deals, and how

## Purpose

A draw is a set of charts that lie as cards in the order they're played. Its plan says which cards it deals: one or
more buckets, each a number of cards and a filter for the charts they come from, and three rules for the draw as a
whole. A player's own draw (see RAND-004) and their presets (see PRESET-001) each hold a plan. This spec says what a
plan holds, how its cards are dealt, which of them stay when it's drawn again, and how settings that were saved before
there were plans are read. What a filter finds is the filter language's own spec (see PQL-001). The API's random
charts and `/piu random`'s own options know no plans: they pick by the draw settings (see DRAWSET-001).

## Requirements

### Requirement: DRAWPLAN-001 A plan is its buckets and three rules
A draw's plan MUST hold 1 to 30 buckets and the three rules at the foot of the table. A bucket MUST NOT have both 1
each and Odds, and MUST have neither when its filter names fewer than two levels (see PQL-014), nor 1 each when it
names more than 30.

| Part | What it says | When nobody has said |
|---|---|---|
| a bucket's number | how many cards it deals, 1 to 30 | |
| a bucket's filter | which charts they come from; an empty one is every chart of the mix | |
| a bucket's 1 each | one card from every level its filter names (see DRAWPLAN-003) | off |
| a bucket's Odds | how likely each of these levels is, in parts from 1 to 99 (see DRAWPLAN-004) | off |
| Order | Shuffled, Easiest first or Hardest first (see DRAWPLAN-008) | Shuffled |
| One chart per song | see DRAWPLAN-005 | on |
| The same chart can come twice | see DRAWPLAN-006 | off |

#### Scenario: a bracket's draw
- **GIVEN** a plan deals 2 cards from `level between D20-D22` and 4 from `level between S18-S22`
- **WHEN** PlayerOne draws it on Phoenix 2
- **THEN** the draw holds six cards: two Doubles from D20 to D22 and four Singles from S18 to S22

### Requirement: DRAWPLAN-002 A bucket's cards come from the charts its filter finds
Every card a bucket deals MUST be one of the charts its filter finds on the mix the draw is on (see PQL-001), each as
likely as any other unless DRAWPLAN-004 or DRAWPLAN-005 says otherwise. A filter that asks about a player (see
PQL-009) MUST ask about whoever draws. A plan with a filter that can't be read (see PQL-011), or that asks about a
player when nobody is signed in, MUST deal nothing at all.

#### Scenario: whose scores count
- **GIVEN** a plan deals from `level = S26 and passed = false`, and PlayerOne, who made it, has passed every S26
- **WHEN** PlayerTwo, who has passed none, draws it
- **THEN** its cards are S26s

### Requirement: DRAWPLAN-003 1 each deals one card from every level
With 1 each, a bucket MUST deal one card from every level its filter names (see PQL-014), S20 and D20 being two, so
its number is the number of these levels and changes with them. A level with no chart left to deal MUST give no card,
and no other level a second one for it.

#### Scenario: one of each
- **GIVEN** a bucket deals 1 each from `level between S20-S22`
- **WHEN** PlayerOne draws
- **THEN** the draw holds one S20, one S21 and one S22

### Requirement: DRAWPLAN-004 Odds pick the level first
With Odds, every card MUST first be given a level and then one of that level's charts, each of these as likely as the
others. The level MUST be picked among those that still have a chart to deal, each as likely as its parts say, however
many charts it has. A level that joins the filter later MUST have one part.

#### Scenario: three times as likely
- **GIVEN** a bucket deals one card from S20 and S21, at one part for S20 and three for S21, and there are four times as many S20s as S21s
- **WHEN** PlayerOne draws
- **THEN** the card is three times as likely to be an S21 as an S20

### Requirement: DRAWPLAN-005 No chart twice, and rather new songs and new charts
A draw MUST NOT hold a chart twice, whichever of its buckets find it, unless DRAWPLAN-006 lets it. Each card MUST be
dealt among the charts that fulfil both wishes of the table; where none does, among those that fulfil the first; and
where none does that either, among all that are left.

| Wish | Which charts fulfil it |
|---|---|
| 1. One chart per song, while that rule is on | those of a song that no other card of the draw has |
| 2. Something new | those that didn't lie in the draw when Draw was pressed |

#### Scenario: a song with two charts
- **GIVEN** a filter finds two charts of Good Night and one of Paradoxx, and the plan deals 2 cards from it
- **WHEN** PlayerOne draws
- **THEN** one card is Good Night's and the other Paradoxx's

#### Scenario: more cards than songs
- **GIVEN** the same filter, and a plan that deals 3 cards from it
- **WHEN** PlayerOne draws
- **THEN** all three charts are in the draw

### Requirement: DRAWPLAN-006 The same chart can come twice
With "The same chart can come twice" on, a chart that lies in the draw MUST be dealt again like any other, and of the
wishes of DRAWPLAN-005 only the second MUST count. A plan MUST NOT have it on together with One chart per song: the
one that's turned on turns the other off.

#### Scenario: more cards than charts
- **GIVEN** a filter finds two charts, the plan deals 5 cards from it, and the same chart can come twice
- **WHEN** PlayerOne draws
- **THEN** the draw holds five cards

### Requirement: DRAWPLAN-007 Fewer charts than cards
A bucket with fewer charts than cards MUST deal all it can, and MUST NOT get more cards from another bucket. The
bucket whose filter finds the fewest charts MUST be dealt first, so that one that finds more never takes them away
from it.

#### Scenario: a narrow bucket beside a wide one
- **GIVEN** one bucket deals 2 cards from a filter that finds two charts, and another 5 cards from a filter that finds those two and fifty more
- **WHEN** PlayerOne draws
- **THEN** the draw holds seven cards, and the first bucket's two charts are its own

### Requirement: DRAWPLAN-008 The cards lie in one line, in the order they're played
The cards of all buckets MUST lie in one line, in the order the rule says. A picked chart (see DRAWPLAN-009) MUST keep
its place in the line, and the others are put in order around it.

| Order | How the line is laid |
|---|---|
| Shuffled | every order is as likely as any other, whichever buckets the cards came from |
| Easiest first | the lowest level first, cards of one level in random order; a co-op chart by its scoring level (see SCLVL-007), and before all others when it has none |
| Hardest first | the same the other way round |

#### Scenario: a draw from two buckets
- **GIVEN** a plan deals 2 Doubles and 4 Singles, Shuffled
- **WHEN** PlayerOne draws
- **THEN** each of the six places is as likely as any other to hold a Double

#### Scenario: easiest first
- **GIVEN** a plan with Easiest first deals an S22, an S18 and a D20
- **WHEN** PlayerOne draws
- **THEN** the line is S18, D20, S22

### Requirement: DRAWPLAN-009 Kept cards and picked charts stay when it's drawn again
Whenever cards are dealt anew, the cards in the table MUST stay, each in the place where it lies; with Easiest first
or Hardest first a kept one MUST take its place in that order (see DRAWPLAN-008).

| Card | Its bucket |
|---|---|
| a kept one: dealt, and then kept by somebody | it counts toward its bucket's number as long as there's room in it and, with 1 each, no other kept card has its level; its filter also has to find the chart once the bucket asks for something else or holds more cards than its number, and whenever everything is dealt anew; when it doesn't count, it's one card more than the number |
| a picked one: a chart somebody added by name | it belongs to no bucket, and is one card more than all their numbers |

#### Scenario: one that stays
- **GIVEN** a plan deals 3 cards from S20 to S22, and PlayerThree has kept Good Night S20, the first in the line
- **WHEN** they draw again
- **THEN** Good Night S20 is still the first card
- **AND** the two behind it are new

#### Scenario: a chart that was passed meanwhile
- **GIVEN** a plan deals 3 cards from `level = S20 and passed = false`, and PlayerThree has kept one of them and passed it since
- **WHEN** they open the draw again
- **THEN** the kept card still counts, and no card is missing

### Requirement: DRAWPLAN-010 Drawing again deals only what was changed
When buckets were changed since their cards were dealt, Draw MUST deal only what the table says, and leave every other
card as it lies. A new card MUST lie where one of its bucket's cards lay that goes, or where one of them lay face down
(see RAND-022), and at a random place once there's none left; with Easiest first or Hardest first the line is then put
in order (see DRAWPLAN-008). When no bucket was changed, or none that was has a chart left to deal, Draw MUST deal
every card anew that doesn't stay (see DRAWPLAN-009), and MUST shuffle them over all their places, whichever buckets
they come from.

| What was changed | What goes | What comes |
|---|---|---|
| a bucket's filter or its Odds | all of its cards, also those the new filter would find | as many as its number says |
| a bucket's number, upward | nothing | the cards that are missing |
| 1 each, turned on | every second card of a level | one for each level without a card |

#### Scenario: other levels for two of seven cards
- **GIVEN** a draw holds 2 cards from D20 to D22, the third and the sixth in the line, and 5 from S18 to S22, and PlayerFour has changed the first bucket to D21 to D23
- **WHEN** they press Draw
- **THEN** the third and the sixth card are new, from D21 to D23
- **AND** the other five lie as they did

### Requirement: DRAWPLAN-011 One card at a time
What the table names MUST happen at once, without Draw, and MUST leave every other card as it lies. A bucket's number
MUST change along with its cards, and 1 each goes off when it does.

| What somebody does | What becomes of the draw |
|---|---|
| One more, for a bucket | one card more from it, the last in the line whatever the order; a bucket with 30 cards gets none |
| Swap, for a dealt card | another chart of its bucket in its place, never the one that goes; with 1 each one of the same level, and the number stays; for a kept card that was one more than the number (see DRAWPLAN-009), the number is one higher from then on |
| Take out, for a card | it goes; a bucket without a card goes with it |
| a lower number for a bucket | its last cards go, and come back when the number is raised again right after |
| a new bucket | its first card comes, at a random place in the line |
| a bucket is taken out | its cards go; its kept ones that were more than its number stay, as picked charts |
| a chart is added by name | it's a picked chart, the last in the line; one that's in the draw already can't be added |

#### Scenario: one more
- **GIVEN** a draw holds 3 cards from S20 to S22, with Easiest first
- **WHEN** PlayerFour takes one more, and it's an S20
- **THEN** the S20 is the fourth and last card
- **AND** the bucket deals 4 cards from now on

#### Scenario: a swap with 1 each
- **GIVEN** a draw holds one S20, one S21 and one S22, dealt with 1 each
- **WHEN** PlayerFour swaps the S21
- **THEN** another S21 lies in its place

### Requirement: DRAWPLAN-012 Settings from before there were plans are read as one
Settings that were saved before there were plans - a player's remembered ones (see RAND-005), their presets (see
PRESET-001) and a tournament's - MUST be read as the plan the table gives each time they're asked for, and MUST stay
saved as they were. Every bucket's filter (see DRAWPLAN-013) MUST be the conditions of the table, joined by `and`.

| Saved | In the plan | Where that isn't quite the same |
|---|---|---|
| Singles, Doubles and Co-Op (`LevelWeights`, `DoubleLevelWeights`, `PlayerCountWeights`) | the levels above 0: `level between S20-S22`, or `level in (S20-S22, D21, CoOp2)` | with none picked, S15 to S18, as the page read them |
| their weights, where they aren't all alike | Odds with the same parts, 99 at most | a weight counted for each chart, so a level with more charts came more often; Odds count for the level |
| Song Types (`SongTypeWeights`) | the ones above 0: one alone `songType = 'Arcade'`, all but one `songType <> 'Remix'`, two `songType in ('Arcade', 'Remix')`, all or none nothing | their weights are left out |
| Channels (`Channels`) | `channel in ('Original', 'K-Pop')`, or `=` for one | |
| Added in (`Versions`) | `version in ('1.00.0', '1.01.0')`, or `=` for one: exactly those that were picked | |
| `Debut` | `debut = true` or `debut = false` | |
| Not Passed, Passed (`ClearStatus`) | `passed = false`, `passed = true` | |
| Letter grades (`LetterGrades`) | `grade in ('S', 'S+')`, or `=` for one | the letter of a broken best counted too, and in a filter only a pass has a grade (see PQL-009) |
| Use Scoring Level (`UseScoringLevels`) | the picked levels as scoring levels: `level = S and scoringLevel between 20-22.9` | a filter goes by the level with one decimal, so 21.96 is 22 there; there are no Odds |
| Cards per draw (`Count`), and Minimum Counts | the buckets' numbers (see DRAWPLAN-013) | 30 at most |
| Results Order (`Ordering`) | Shuffled, Easiest first or Hardest first | |
| Allow Repeat Charts (`AllowRepeats`) | on: the same chart can come twice; off: One chart per song | a song could come twice in a draw |
| `ChartIds`; Min and Max CoOp Scoring Level | nothing | no page ever set the first, and the other two were never saved |

#### Scenario: a weighted pool
- **GIVEN** PlayerFive saved "Finals": 3 cards from S23 at weight 45, S24 at 35 and S25 at 20, with Arcade alone on
- **WHEN** they ask for "Finals"
- **THEN** its plan deals 3 cards from `level between S23-S25 and songType = 'Arcade'`
- **AND** its Odds are 45 parts for S23, 35 for S24 and 20 for S25

#### Scenario: gaps between the levels
- **GIVEN** remembered settings with S13, S15 and D19 picked, each at weight 1, and every song type on
- **WHEN** their plan is asked for
- **THEN** its filter is `level in (S13, S15, D19)`

### Requirement: DRAWPLAN-013 Minimum Counts become buckets
Each minimum of settings from before there were plans MUST be read as a bucket with its count, as the table says, and
what the minimums leave of Cards per draw as one more bucket behind them; settings without a minimum MUST be read as
one bucket. A minimum of 0, or one whose levels weren't picked where the table asks for picked ones, MUST be left out.
Minimums of one card each, every one from a single level of its own, MUST be one bucket with 1 each, and buckets that
would ask for the same MUST be one bucket with both numbers.

| Minimum | The levels its bucket deals from |
|---|---|
| Chart Type (`ChartTypeMinimums`) | the picked levels of that folder, with their Odds |
| Level (`LevelMinimums`) | the picked levels with that number, and the picked co-op charts for that many players; no Odds |
| Type + Level (`ChartTypeLevelMinimums`) | that one level, picked or not |
| Buckets (`CustomMinimums`) | the levels it names, picked or not; no Odds |
| what's left of Cards per draw | every picked level, with their Odds |

#### Scenario: three and three, and one from either
- **GIVEN** settings for 7 cards from S20 to S21 and D20 to D21, with a Chart Type minimum of 3 Single and 3 Double
- **WHEN** their plan is asked for
- **THEN** it has three buckets: 3 cards from `level between S20-S21`, 3 from `level between D20-D21`, and 1 from `level in (S20-S21, D20-D21)`

#### Scenario: one from each of five levels
- **GIVEN** settings for 5 cards from S16 to S20, with a Level minimum of 1 at each of these levels
- **WHEN** their plan is asked for
- **THEN** it has one bucket, which deals 1 each from `level between S16-S20`

#### Scenario: a folder nobody picked
- **GIVEN** settings for 7 cards from S16 to S18, with a Chart Type minimum of 3 Single and 3 Double and no Doubles level picked
- **WHEN** their plan is asked for
- **THEN** it has one bucket, of 7 cards from `level between S16-S18`

### Requirement: DRAWPLAN-014 A draw from before there were plans gets one
A player's own draw that was kept before draws had plans MUST open with the settings they remembered last on its mix,
read as its plan, or with 3 cards from S15 to S18 where there are none. Each of its cards MUST belong to the first
bucket that has room for it and whose filter finds it, the bucket with the fewest charts first, and MUST be a picked
chart where there's no such bucket. Every card MUST keep its place and its mark.

#### Scenario: a chart that was added by hand
- **GIVEN** PlayerSix remembered settings for 3 cards from S20 to S22, and their draw holds Good Night S20, Paradoxx S21, Murdoch vs Otada S22 and, added by hand, Gargoyle D23
- **WHEN** they open the Chart Randomizer
- **THEN** the first three cards belong to the bucket of 3 from S20 to S22
- **AND** Gargoyle D23 is the fourth card, a picked chart
