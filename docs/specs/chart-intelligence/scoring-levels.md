---
prefix: SCLVL
claims:
  jobs: [calculate-scoring-difficulty, calculate-chart-letter-difficulties]
---
# Scoring levels and Difficulty By Letter - how hard a chart is to score

## Purpose

A chart's listed level says how hard it claims to be. Its scoring level is a decimal level worked out from players'
scores: a D21 that scores like an average D22 reads about 22.5. Its Difficulty By Letter says, for each letter grade
from AA up to PG, how readily the chart's players reach that grade compared with the other charts of its folder. Both
are worked out overnight from the scores players hold on PIU Scores, for Phoenix and Phoenix 2. The scoring level
feeds many features - the chart list's sort and filters, the tier lists, the Chart Randomizer, Similar charts,
Hardmode, March of Murlocs, Suggested Charts, session highlights and the Discord bot - and each of those features'
own specs say what they do with it. This spec owns what the scoring level and the Difficulty By Letter are, when they
are worked out, and where an unmeasured chart stands. The Difficulty By Letter is shown on the chart page's Chart
Stats, as its "Letter grades on this board" card (see CSTATS-006).

## Requirements

### Requirement: SCLVL-001 Which charts have a measured scoring level
A chart's scoring level MUST be kept per chart and per mix, and MUST be measured only as the table says; every other
chart on every mix MUST have no measured scoring level.

| Charts | Measured by | Mixes |
|---|---|---|
| Singles at levels 1 to 26, Doubles at levels 1 to 27 | `calculate-scoring-difficulty` (see SCLVL-002) | Phoenix, Phoenix 2 |
| Co-op charts | the CoOp folders' rebuild in `process-pass-tier-list` (see SCLVL-007) | Phoenix, Phoenix 2 |
| Singles above 26, Doubles above 27 | never | - |
| Every chart on any other mix | never | - |

#### Scenario: a Rise chart
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** a feature reads a Rise chart's scoring level
- **THEN** the chart has no measured scoring level
- **AND** a feature that lets the listed level stand in reads its listed level (see SCLVL-008)

### Requirement: SCLVL-002 The nightly scoring level run
Where recurring jobs are not parked (`PreventRecurringJobs`), `calculate-scoring-difficulty` MUST run every day at
08:00 UTC, once for Phoenix and once for Phoenix 2. A run MUST measure each folder of Singles and of Doubles, level 1
up, against a window of its scores: the mix's charts of the same chart type from three levels below to three levels
above, never below level 1, and never above level 26 for Singles or 27 for Doubles. Co-op charts MUST NOT be measured
by this run.

#### Scenario: the window of a D25
- **GIVEN** recurring jobs are not parked
- **WHEN** `calculate-scoring-difficulty` measures the Phoenix 2 D25 folder
- **THEN** it reads the players' scores on the Phoenix 2 Doubles charts from D22 to D27

#### Scenario: an S27 is never measured
- **GIVEN** the Phoenix S27 folder holds two charts with scores
- **WHEN** `calculate-scoring-difficulty` runs for Phoenix
- **THEN** neither S27 chart gets a measured scoring level, because the Singles window stops at level 26

### Requirement: SCLVL-003 Whose scores count, and how much
A run MUST read every player's all-time best on each chart of the window that carries a score, broken ones included,
and MUST weigh each player, for the folder being measured at level L, as 0.5 raised to the distance between L + 0.5
and the player's competitive level: their Singles competitive level on Singles, their Doubles competitive level on
Doubles (see RATING-008), a player with no row of ratings on the mix weighing as a level of 1. The same weight MUST
apply to that player's scores on every chart of the window.

| Player's competitive level, folder D20 | Distance to 20.5 | Weight |
|---|---|---|
| 20.5 | 0 | 1 |
| 21.5 | 1 | 0.5 |
| 18.5 | 2 | 0.25 |
| 23.5 | 3 | 0.125 |

#### Scenario: a far player counts for little
- **GIVEN** PlayerOne's Doubles competitive level is 17.5 and PlayerTwo's is 20.5
- **WHEN** the D20 folder is measured
- **THEN** PlayerTwo's best on each chart in the window weighs 8 times as much as PlayerOne's

### Requirement: SCLVL-004 A chart's weighted score
A run MUST work out each chart of the window as a weighted score: the average of its scores, then only the scores
within 1.5 standard deviations of that average kept, then the weighted average of those kept scores using the weights
of SCLVL-003. A chart below level 23 MUST get no weighted score when no player with a score on it has a weight of 0.5
or more for the folder being measured, that is a competitive level from L - 0.5 to L + 1.5 for a folder at level L.

#### Scenario: an outlier is left out
- **GIVEN** a D22 in the window holds ten scores near 950,000 and one of 610,000
- **WHEN** its weighted score is worked out
- **THEN** the 610,000 is more than 1.5 standard deviations below the average and is not counted

#### Scenario: nobody near the level
- **GIVEN** every player with a score on a Phoenix S14 has a Singles competitive level of 20 or more
- **WHEN** the S14 folder is measured
- **THEN** that S14 has no weighted score

### Requirement: SCLVL-005 From weighted score to scoring level
For the folder at level L, a run MUST take a level average for each level of the window that has a chart with a
weighted score, as the table says, and MUST then give each chart of the folder at level L that has a weighted score v
a scoring level as the second table says. The scoring level MUST NOT be rounded or bounded where it is kept.

| Level of the window | Its level average |
|---|---|
| L itself | the average of its charts' weighted scores |
| below L | that average plus half their standard deviation |
| above L | that average minus half their standard deviation |

| The chart's weighted score v | Its scoring level |
|---|---|
| above the lowest level's average A(low) | low + 0.5 - (v - A(low)) / (8 x the standard deviation at that level); low + 0.5 when that deviation is 0 |
| at or below the highest level's average A(high) | high + 0.5 + (A(high) - v) / (8 x the standard deviation at that level); high + 0.5 when that deviation is 0 |
| at or below A(n) and above A(n + 1), for neighboring levels n and n + 1 | n + 0.5 + (v - A(n)) / (A(n + 1) - A(n)) |
| none of the above | not worked out this run |

#### Scenario: a chart that scores like the folder average
- **GIVEN** the D20 folder's level average is 930,000 and the D21 level average is 905,000
- **WHEN** a D20 whose weighted score is 930,000 is measured
- **THEN** its scoring level is 20.5

#### Scenario: a chart that scores like a harder level
- **GIVEN** the D20 folder's level average is 930,000 and the D21 level average is 905,000
- **WHEN** a D20 whose weighted score is 915,000 is measured
- **THEN** its scoring level is 21.1

#### Scenario: easier than anything in the window
- **GIVEN** the lowest level of the S20 window with an average is S17, at 970,000 with a standard deviation of 8,000
- **WHEN** an S20 whose weighted score is 978,000 is measured
- **THEN** its scoring level is 17.375

### Requirement: SCLVL-006 What a run keeps, replaces and clears
A run MUST save a chart's scoring level as the table says, one chart at a time, so that a run that stops partway
keeps every level it saved before it stopped.

| A chart of the folder being measured | Its kept scoring level |
|---|---|
| has a scoring level worked out this run (see SCLVL-005) | replaced by it, or added |
| has scores, but no weighted score (see SCLVL-004) | cleared |
| has no score | left as it was |
| has a weighted score, but its scoring level is not worked out this run | left as it was |

#### Scenario: a chart whose players have moved on
- **GIVEN** an earlier run gave a Phoenix 2 S17 a scoring level of 17.4, and every player with a score on it now has a Singles competitive level of 19 or more
- **AND** the folder's other charts have scores from players near level 17
- **WHEN** `calculate-scoring-difficulty` runs for Phoenix 2
- **THEN** that S17 has no kept scoring level
- **AND** the S17 tier list grouped by Scoring level shows it in the 17.0 section (see SCLVL-008)

#### Scenario: a folder with nobody near it
- **GIVEN** the Phoenix S3 folder's charts and every chart in their window have only scores from players far above level 4
- **WHEN** `calculate-scoring-difficulty` runs for Phoenix
- **THEN** the S3 charts with scores have their scoring levels cleared

#### Scenario: a chart nobody has played
- **GIVEN** a Phoenix 2 D18 was given a scoring level of 18.9 by an earlier run, and no player now holds a score on it
- **WHEN** `calculate-scoring-difficulty` runs for Phoenix 2
- **THEN** that D18 keeps 18.9

### Requirement: SCLVL-007 A co-op chart's scoring level is its lowest passer's level
Each time `process-pass-tier-list` rebuilds a mix's CoOp folders for 2 to 6 players (see CTIER-012), every co-op
chart with at least one pass that carries a score MUST be given the lowest Doubles competitive level among the players
holding such a pass on it as its scoring level, leaving out every player who has none because they have passed no
Doubles chart on the mix (see RATING-008); when that leaves nobody, its scoring level MUST be cleared. A co-op chart
with no such pass MUST keep the scoring level it had.

#### Scenario: three passers
- **GIVEN** a Phoenix 3-player co-op chart is passed by players with Doubles competitive levels 14.2, 16.8 and 19.0
- **WHEN** the Phoenix co-op pass tier lists are rebuilt
- **THEN** the chart's scoring level is 14.2

#### Scenario: a passer who has passed no double
- **GIVEN** a Phoenix 2 3-player co-op chart is passed by players with Doubles competitive levels 14.2 and 16.8, and by one who has passed no Doubles chart
- **WHEN** the Phoenix 2 co-op pass tier lists are rebuilt
- **THEN** the chart's scoring level is 14.2

### Requirement: SCLVL-008 An unmeasured chart reads as its listed level
Where a feature reads a mix's scoring levels with the listed level standing in, every chart of that mix MUST read as
its kept scoring level, or, when it has none, its listed level; where a feature reads the kept levels only, a chart
with none MUST have no scoring level there. Both reads MUST take the kept levels as they stand, holding no copy of
their own, so a feature sees a new measurement from its next read. The features in the table MUST read the scoring
level as the table says; what each does with it, and any copy it keeps, is stated in its own spec.

| Feature | Reads, for the mix it serves |
|---|---|
| The v2 chart API (`GET api/v2/charts`, `GET api/v2/charts/{chartId}`, `GET api/v2/charts/random`) | the kept level, else the listed level |
| Tier Lists, ordering a section and grouped by Scoring level, on a mix with Phoenix scoring | the kept level, else the listed level |
| Session highlights and the Discord session cards | the kept level, else the listed level |
| Suggested Charts, on a scoring level window (see SUGGEST-006) | the kept level, else the listed level |
| PUMBILITY projections on Phoenix | the kept level, else the listed level |
| The Discord bot's chart card | the kept level, else the listed level |
| Similar charts on a chart page | Phoenix's kept level, else Phoenix's listed level, whatever mix is in view; a chart not on Phoenix has none |
| Charts search, sort and filters | the kept level only; on a mix with legacy scoring the community's rating stands in (see CHLIST-006) |
| What a filter finds (see PQL-002) | the kept level only; a mix with legacy scoring has none, and its community's rating stands in |
| Similar charts, as they are worked out | the kept level for the reach; a filtered search's Scoring level range falls back to the listed level where there is no kept one |
| Hardmode charts | the kept level only |
| March of Murlocs boards (see MOM-006) | the kept level only |

#### Scenario: a chart with no measurement
- **GIVEN** a Phoenix S18 has no kept scoring level
- **WHEN** a visitor groups the Phoenix S18 tier list by Scoring level
- **THEN** that chart sits in the 18.0 section

#### Scenario: a measurement wins over the listed level
- **GIVEN** a Phoenix 2 D23 has a kept scoring level of 22.3
- **WHEN** a tool reads the chart from `GET api/v2/charts/{chartId}` for Phoenix 2
- **THEN** its scoring level reads 22.3, not 23

### Requirement: SCLVL-009 The nightly Difficulty By Letter run
Where recurring jobs are not parked (`PreventRecurringJobs`), `calculate-chart-letter-difficulties` MUST run every day
at 10:00 UTC, once for Phoenix and once for Phoenix 2. A run MUST work out each folder of the mix, every level from 1
up and every chart type the mix has, co-op included, from the players' all-time bests on its charts that are passes
and carry a score. A folder with no charts, or with no such pass, MUST be skipped and keep what it had.

#### Scenario: a folder nobody has passed
- **GIVEN** no player holds a pass on any Phoenix 2 S2
- **WHEN** `calculate-chart-letter-difficulties` runs for Phoenix 2
- **THEN** the S2 charts' Difficulty By Letter is left as it was

#### Scenario: a chart's first night on both mixes
- **GIVEN** a chart is on Phoenix and on Phoenix 2, and neither mix has worked out its Difficulty By Letter yet
- **WHEN** `calculate-chart-letter-difficulties` runs for both mixes side by side
- **THEN** both runs finish
- **AND** the chart has Phoenix's percentiles on Phoenix and Phoenix 2's on Phoenix 2

### Requirement: SCLVL-010 Each grade's weight on a chart
For each grade from AA to PG - AA, AA+, AAA, AAA+, S, S+, SS, SS+, SSS, SSS+ and PG - a chart's weight MUST be the
sum, over the players whose pass on it scores at least that grade's lowest score on the mix (1,000,000 for PG), of
1.25 raised to (L + 0.5 - the player's competitive level) for a folder at level L. The competitive level MUST be the
player's Singles competitive level on Singles and their Doubles competitive level on every other chart type, co-op
included (see RATING-008); a player whose competitive level is below 5 MUST NOT count. A grade nobody counted for
MUST weigh 0.

#### Scenario: a player below the folder counts for more
- **GIVEN** PlayerThree, Doubles competitive level 20.5, holds an SS pass on a Phoenix D22, and PlayerFour, Doubles competitive level 4.0, holds one too
- **WHEN** the D22 folder is worked out
- **THEN** PlayerThree adds 1.5625 to that chart's SS weight
- **AND** PlayerFour adds nothing

### Requirement: SCLVL-011 Each grade's percentile in its folder
For each grade, a chart's Difficulty By Letter MUST be its percentile in its folder: 100 times the number of the
folder's charts with a lower weight for that grade, divided by the number of charts in the folder. Charts whose weights
differ by less than 0.001 MUST share the lower percentile. A higher percentile MUST mean a higher weight, so the
grade is reached more readily on that chart than on the folder's other charts; the lowest weight MUST read 0, and the
highest MUST read below 100.

#### Scenario: four charts
- **GIVEN** a folder holds four charts whose AAA+ weights are 0, 2.1, 2.1 and 5.0
- **WHEN** the folder is worked out
- **THEN** their AAA+ percentiles are 0, 25, 25 and 75

### Requirement: SCLVL-013 Each mix keeps its own Difficulty By Letter
A chart's Difficulty By Letter MUST be kept per chart, mix and grade: each run MUST replace the chart's percentile and
weight on its own mix for every grade it works out, and MUST leave every other mix's as they are. On a mix without a
run (see SCLVL-009) a chart MUST have none. Chart Stats (see CSTATS-006) MUST show what was last written for the mix
the chart is shown on, from the next time the chart page is opened.

#### Scenario: a chart on both mixes
- **GIVEN** a chart sits on Phoenix and Phoenix 2, and the Phoenix 2 run wrote its Difficulty By Letter after the Phoenix run
- **WHEN** a visitor opens its Chart Stats on Phoenix
- **THEN** the curve shown is the one the Phoenix run wrote

#### Scenario: a chart's page on an older mix
- **GIVEN** a chart sits on XX and Phoenix, and the Phoenix run has worked out its Difficulty By Letter
- **WHEN** a visitor opens its XX page
- **THEN** Chart Stats has no "Letter grades on this board"
