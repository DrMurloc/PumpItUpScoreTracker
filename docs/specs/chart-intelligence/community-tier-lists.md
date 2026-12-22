---
prefix: CTIER
claims:
  api: [GET api/tierlist/officialscores, GET api/tierlist/passcount, GET api/tierlist/popularity, GET api/tierlist/scores, GET api/v2/tier-lists/{listType}]
  jobs: [process-scores-tier-list, process-pass-tier-list]
---
# Community tier lists - Pass Difficulty, Score Difficulty, PG and Chabala

## Purpose

A tier list ranks one folder's charts - one chart type at one level - by how hard each is for its level, from
"1+ Level Easier" to "1+ Level Harder". The community lists are the shared answers, the same for every viewer, signed
in or not: Pass Difficulty asks how many players pass a chart and who, Score Difficulty how well players score on it
against their other charts, PG how many players reach a perfect score on it, and Chabala is a fixed list kept from the
past. They are worked out from real scores: the records players keep on PIU Scores, and the official chart boards the
weekly import reads. Most are rebuilt every night by `process-scores-tier-list` and `process-pass-tier-list`; the
Official Scores list changes with each weekly import; Chabala never changes. Players read them on `/TierLists` under
Ranked by, and partner tools read them through both APIs. This spec owns a chart's place on these lists, how a list
built from several stored lists is combined, and the Official Scores list. The tier list page itself and the tier
scale's names and colors are the Tier Lists spec's (see TIERS-005, TIERS-006), and so is what a mix with legacy
scoring shows (see TIERS-021); the PUMBILITY tier lists (see PMBTL-003), the Personalized view (see PERSTL-001) and the
Popularity list (see POPULAR-006) have specs of their own. The official PIU site's own behavior is not described here.

## Requirements

### Requirement: CTIER-001 Each community list, and what it is built from
On a mix with Phoenix scoring, each community list MUST be built from the stored lists the table names, with the
weights it gives, combined as CTIER-002 says, and MUST read the same for every viewer, signed in or not. A mix that
none of a list's stored lists is built for MUST hold every chart Not Rated on that list. The Popularity list is not
one of the Ranked by choices; it is served by v1 alone (see CTIER-017).

| Ranked by | Stored lists, and weight | Rebuilt by | Built for |
|---|---|---|---|
| Pass Difficulty | the Pass list (see CTIER-014, CTIER-015), weight 2 | `process-pass-tier-list`, nightly (see CTIER-012) | Phoenix, Phoenix 2, Rise, Rise Arcade |
| Score Difficulty | the Official Scores list (see CTIER-011), weight 1, and the Scores list (see CTIER-010), weight 2 | Official Scores: each weekly import of the official boards; Scores: `process-scores-tier-list`, nightly (see CTIER-008) | Official Scores: the mixes the weekly import reads (see SWEEP-001); Scores: Phoenix, Phoenix 2, Rise |
| PG | the PG list (see CTIER-016), weight 1 | `process-pass-tier-list`, nightly | Phoenix, Phoenix 2, Rise, Rise Arcade |
| Chabala | the Chabala list, weight 1 | nothing (see CTIER-004) | Phoenix |

#### Scenario: Score Difficulty on Rise
- **GIVEN** Rise's Scores list holds an S18 as Hard, and Rise has no Official Scores list
- **WHEN** a visitor opens `/TierLists/Single/18` on Rise ranked by Score Difficulty
- **THEN** the chart is Hard

#### Scenario: Score Difficulty on Rise Arcade
- **GIVEN** a visitor's mix in view is Rise Arcade
- **WHEN** they open `/TierLists/Single/18` ranked by Score Difficulty
- **THEN** every chart in the folder is Not Rated

#### Scenario: the same list signed in or out
- **GIVEN** PlayerOne is signed in, and a visitor who is not signed in opens the same folder
- **WHEN** both open `/TierLists/Double/22` on Phoenix 2 ranked by Pass Difficulty in the Community view
- **THEN** both see every chart in the same tier

### Requirement: CTIER-002 A chart's place is the weighted average of its lists' votes
Each stored list a community list is built from MUST cast one vote for each chart of the folder it holds in a tier,
as the first table says, and a list that holds no place for the chart, or holds it Not Rated, MUST cast none. The
chart's place MUST be the average of its votes, weighted as CTIER-001 says, read as the second table says; every chart
of the folder MUST have a place, and a chart with no vote MUST be Not Rated.

| A list's tier | Its vote |
|---|---|
| 1+ Level Easier | -3 |
| Very Easy | -2 |
| Easy | -1 |
| Medium | 0 |
| Hard | +1 |
| Very Hard | +2 |
| 1+ Level Harder | +3 |
| Not Rated, or no place | no vote |

| Weighted average | Place |
|---|---|
| below -2.5 | 1+ Level Easier |
| -2.5 to below -1.5 | Very Easy |
| -1.5 to below -0.5 | Easy |
| -0.5 to 0.5 | Medium |
| above 0.5 to 1.5 | Hard |
| above 1.5 to 2.5 | Very Hard |
| above 2.5 | 1+ Level Harder |
| no vote | Not Rated |

#### Scenario: two lists that disagree
- **GIVEN** the Official Scores list holds a Phoenix 2 D22 as Easy, and the Scores list holds it as Hard
- **WHEN** a visitor opens `/TierLists/Double/22` on Phoenix 2 ranked by Score Difficulty
- **THEN** the chart is Medium, its weighted average being (1 x -1 + 2 x 1) / 3

#### Scenario: one list has no opinion
- **GIVEN** the Scores list holds no place for a Phoenix 2 S23, and the Official Scores list holds it as Very Hard
- **WHEN** a visitor opens `/TierLists/Single/23` on Phoenix 2 ranked by Score Difficulty
- **THEN** the chart is Very Hard

### Requirement: CTIER-003 Which community lists Ranked by offers
Of the community lists, Pass Difficulty, Score Difficulty and PG MUST be offered on every folder of a mix with Phoenix
scoring, and Chabala only on Phoenix's Singles 19 to 26 and Doubles 19 to 28 folders, under the Community view's Ranked
by and under Shown Difficulty (see TIERS-005); a mix with legacy scoring offers none of them (see TIERS-021). Moving to
a folder that does not offer Chabala while it is in view MUST switch it to Pass Difficulty.

#### Scenario: Chabala is offered on S20
- **GIVEN** a visitor's mix in view is Phoenix
- **WHEN** they open `/TierLists/Single/20`
- **THEN** Ranked by offers PUMBILITY, Pass Difficulty, Score Difficulty, Chabala and PG

#### Scenario: leaving the Chabala folders
- **GIVEN** a visitor is reading `/TierLists/Single/20` on Phoenix ranked by Chabala
- **WHEN** they move to the S18 folder
- **THEN** the folder is ranked by Pass Difficulty

### Requirement: CTIER-004 Chabala is a fixed list
The Chabala list MUST NOT be rebuilt or changed by anything PIU Scores runs: its places are the ones it was stored
with. What its section of unrated charts is called is TIERS-006's, and its link to the original list and what the
cards show while it is in view are TIERS-018's.

#### Scenario: a night of rebuilds
- **GIVEN** the Chabala list holds a Phoenix D24 as Hard, and the D24's players have recorded new passes since
- **WHEN** `process-pass-tier-list` runs
- **THEN** the D24 is still Hard on the Chabala list

### Requirement: CTIER-005 Phoenix 2 reads Phoenix's list while its own is empty
Where Phoenix 2 holds no place at all, on any chart, on one of the stored lists, the community lists on Phoenix 2
MUST read Phoenix's stored list of that name in its place, and the tier list page MUST then show "Provisional — based
on Phoenix data". Any other mix's lists MUST NOT be read from another mix, and the APIs MUST NOT serve Phoenix's
list for Phoenix 2 (see CTIER-017, CTIER-018).

#### Scenario: a Phoenix 2 list not yet built
- **GIVEN** Phoenix 2 holds no place on the Scores list, and Phoenix's Scores list holds a chart as Hard
- **WHEN** a visitor opens that chart's folder on Phoenix 2 ranked by Score Difficulty
- **THEN** the chart's Scores vote is Phoenix's Hard
- **AND** the page shows "Provisional — based on Phoenix data"

### Requirement: CTIER-006 A rebuilt list reaches the APIs at once and the page within six hours
A rebuilt stored list MUST be served by the v1 and v2 tier list reads (see CTIER-017, CTIER-018) from the next time
they are read after it is saved, and MUST reach the tier list page once the page's hold on the folder's list ends,
within six hours (see TIERS-026).

#### Scenario: a tool reads after the rebuild
- **GIVEN** a tool read `GET api/tierlist/passcount?ChartType=Double&Level=20&Mix=Phoenix2` at 09:00 UTC, and `process-pass-tier-list` saved the rebuilt Phoenix 2 D20 Pass list at 09:40 UTC
- **WHEN** the tool reads it again at 09:45 UTC
- **THEN** the answer holds the rebuilt places

### Requirement: CTIER-007 A rebuild places the charts it reaches and keeps every other place
A rebuild MUST write a place for each chart the table says it reaches, and MUST leave every other chart's place on
that list as it was; a place once written MUST NOT be removed from a stored list by anything PIU Scores runs. A
rebuild MUST write folder by folder, so one that stops partway MUST keep the folders it wrote, and the folders it did
not reach MUST keep their earlier places.

| Stored list | The charts a rebuild reaches |
|---|---|
| Scores | each chart of the folder that a player with ratings on the mix has a record with a score on (see CTIER-008); a chart only a player without ratings has scored keeps its earlier place |
| Official Scores | each chart a board of the run was read for |
| Pass, on a Singles or Doubles folder | every chart of the folder; a chart nobody's pass counts for is Not Rated |
| Pass, on a CoOp folder | each chart with at least one counted pass |
| PG | each chart with at least one counted PG (see CTIER-016) |

#### Scenario: a PG that falls away
- **GIVEN** a Phoenix S19 is on the PG list as Hard, and its only PG is deleted with its player's scores
- **WHEN** `process-pass-tier-list` runs
- **THEN** the S19 is still Hard on the PG list

### Requirement: CTIER-008 `process-scores-tier-list` rebuilds the Scores lists every night
Where recurring jobs are not parked (`PreventRecurringJobs`), `process-scores-tier-list` MUST run every day at 07:00
UTC, for Phoenix, for Phoenix 2 and for Rise. A run MUST rebuild the mix's Scores list (see CTIER-009, CTIER-010) for
each folder of the mix's Singles and Doubles chart types from level 1 to 29, and for no CoOp folder. For each of those
folders it MUST also write how many charts each player with a record there has passed, grouped by competitive level in
half-level steps, which Folder Stats reads (see FSTATS-004). A player the mix has no ratings for (see RATING-002) MUST
be left out of both, and MUST NOT keep any folder from being rebuilt.

#### Scenario: the nightly run
- **GIVEN** recurring jobs are not parked
- **WHEN** the clock reaches 07:00 UTC on 2026-11-25
- **THEN** the Phoenix, Phoenix 2 and Rise Scores lists are rebuilt for every Singles and Doubles folder from 1 to 29

#### Scenario: a player the mix has no ratings for
- **GIVEN** PlayerFour holds a Phoenix S3 record, and Phoenix has no ratings for PlayerFour
- **WHEN** `process-scores-tier-list` runs for Phoenix
- **THEN** the S3 Scores list is rebuilt from the other players' records
- **AND** so is every folder after it

### Requirement: CTIER-009 How a list built from scores votes
On the Scores and Official Scores lists, each voter MUST be judged against their own scores in the folder: a voter
with fewer than five scores in the folder MUST be left out, and each other voter MUST cast a vote on each chart of the
folder they scored, by where that score sits against the mean and the sample standard deviation (SD) of their scores
in the folder, as the table says. A chart's value MUST be the average of its votes, weighted as CTIER-010 and
CTIER-011 say, and its place MUST be read off that value as CTIER-002's second table reads a weighted average.

| The voter's score on the chart | Vote |
|---|---|
| below mean - 1.5 SD | +3 |
| mean - 1.5 SD to below mean - 1 SD | +2 |
| mean - 1 SD to below mean - 0.5 SD | +1 |
| mean - 0.5 SD to below mean + 0.5 SD | 0 |
| mean + 0.5 SD to below mean + 1 SD | -1 |
| mean + 1 SD to below mean + 1.5 SD | -2 |
| mean + 1.5 SD or more | -3 |

| Case | Place |
|---|---|
| a chart scored only by voters with fewer than five scores in the folder | 1+ Level Harder |
| a voter whose scores in the folder are all the same | each of their votes is -3 |

#### Scenario: a chart players score well on
- **GIVEN** five Phoenix players each have six records in the S21 folder, and each scores the same S21 more than 1.5 SD above their own S21 mean
- **WHEN** the Scores list is rebuilt
- **THEN** that S21 is 1+ Level Easier

#### Scenario: a chart only newcomers have played
- **GIVEN** a new Phoenix 2 S22 is scored by two players, each with three records in the S22 folder
- **WHEN** the Scores list is rebuilt
- **THEN** the new S22 is 1+ Level Harder

### Requirement: CTIER-010 The Scores list weighs each player by their competitive level
The Scores list's voters MUST be the players with both records and ratings on the mix (see RATING-002), each record
that has a score counting, broken or not. Each player's vote MUST weigh 0.5 raised to the distance between the
folder's level plus 0.5 and the player's competitive level for the folder's type (see RATING-008) - Singles on a
Singles folder, Doubles on a Doubles folder.

| Player's competitive level, against an S21 folder | Weight |
|---|---|
| 21.5 | 1 |
| 20.5 or 22.5 | 0.5 |
| 19.5 or 23.5 | 0.25 |

#### Scenario: a strong player's vote counts for less
- **GIVEN** PlayerTwo's Singles competitive level is 21.5 and PlayerThree's is 23.5, and both have six S21 records
- **WHEN** the Scores list is rebuilt
- **THEN** each of PlayerThree's S21 votes weighs a quarter of each of PlayerTwo's

### Requirement: CTIER-011 The Official Scores list is read from the official chart boards
Each run of the weekly import, at its `TierLists` stage (see SWEEP-003), MUST rebuild the mix's Official Scores list
from the chart boards it read, as the table says, every vote weighing 1 and voting as CTIER-009 says; the list MUST
stay written if the run fails later (see SWEEP-011).

| From the chart boards (see SWEEP-005) | On the Official Scores list |
|---|---|
| a board's chart | the chart, in its folder by chart type and level, co-op boards included |
| a board row's tag | the voter; rows with the same tag, spelled exactly the same, on boards of one folder are one voter |
| a board row's score | that voter's score on the chart |
| a board row's place and avatar | not used |
| a board the run skipped (see SWEEP-007) | not used; its chart keeps its earlier place |

#### Scenario: a Sunday import
- **GIVEN** the Phoenix 2 run reads the boards of the D24 folder, and the tag PLAYERSIX is on six of them
- **WHEN** the run reaches `TierLists`
- **THEN** PLAYERSIX's six scores vote on those D24 charts in the Official Scores list

### Requirement: CTIER-012 `process-pass-tier-list` rebuilds the Pass and PG lists every night
Where recurring jobs are not parked (`PreventRecurringJobs`), `process-pass-tier-list` MUST run every day at 09:30
UTC, for Phoenix, Phoenix 2, Rise and Rise Arcade. A run MUST rebuild the PG list and then the Pass list for each
folder of the mix's chart types other than co-op from level 10 to 29, and then both for each CoOp folder from 2 to 6
players, where it MUST also write each co-op chart's scoring level (see SCLVL-007). A Singles or Doubles folder below
level 10 MUST NOT be rebuilt.

#### Scenario: a low folder is left alone
- **GIVEN** recurring jobs are not parked
- **WHEN** `process-pass-tier-list` runs at 09:30 UTC on 2026-11-25
- **THEN** the Phoenix 2 S10 to S29 and D10 to D29 folders are rebuilt
- **AND** the S9 folder's Pass and PG places are unchanged

### Requirement: CTIER-013 A list built from counts bands each folder on its own spread
On the Pass and PG lists, a chart's total MUST be cut into tiers as TIERS-007 cuts a spread of values, a larger total
reading easier, over the totals the table names, so a total of 0 is Not Rated and a lone total above 0, or totals
above 0 that are all the same, read 1+ Level Easier.

| List | The totals a folder is cut over |
|---|---|
| Pass, on a Singles or Doubles folder | every chart of the folder, the totals of 0 among them |
| Pass, on a CoOp folder | the charts with at least one counted pass |
| PG | the charts with a total above 0 |

#### Scenario: a folder with one rated chart
- **GIVEN** a Rise H. DOUBLE 21 folder where one chart has a counted PG and no other chart has one
- **WHEN** the PG list is rebuilt
- **THEN** that chart is 1+ Level Easier on the PG list

### Requirement: CTIER-014 Pass Difficulty weighs each pass by who passed it
On a Singles or Doubles folder, each pass - a record that is not broken - MUST add to its chart's total the weight
the table gives for where its player stands against the folder's level, and a player who stands nowhere in the table
MUST add nothing. On Phoenix a player MUST stand at the level of their highest difficulty title (see TITLE-015), and
a player with none recorded MUST add nothing. On every other mix a player MUST stand at their competitive level for
the folder's type (see RATING-008) - Singles on a Singles folder, Doubles on a Doubles or H. DOUBLE folder - rounded
down to a whole level, and a player with no ratings row MUST add nothing. A player counts as active with a record on
the mix dated within the last 120 days.

| Where the player stands | Weight while active | Weight while not active |
|---|---|---|
| 3 levels below the folder | 7 | 0 |
| 2 levels below | 6 | 0 |
| 1 level below | 5 | 0 |
| the folder's level | 4 | 0 |
| 1 level above | 1 | 1 |
| 2 levels above | 2 | 2 |
| 3 levels above | 3 | 3 |
| any other level | 0 | 0 |

#### Scenario: two passes on a Phoenix 2 S20
- **GIVEN** PlayerFour's Singles competitive level is 18.7 and they recorded a best last week, and PlayerFive's is 23.2 and their last record is a year old
- **WHEN** both have passed a Phoenix 2 S20 and the Pass list is rebuilt
- **THEN** the S20's total is 9, 6 from PlayerFour and 3 from PlayerFive

#### Scenario: passed only by much stronger players
- **GIVEN** a Phoenix 2 S12 is passed only by players whose Singles competitive level is 16 or more
- **WHEN** the Pass list is rebuilt
- **THEN** the S12 is Not Rated on Pass Difficulty

### Requirement: CTIER-015 Co-op Pass Difficulty weighs each pass by the passer's doubles level
On a CoOp folder, each pass that has a score MUST add to its chart's total the natural logarithm of 28 minus the
passer's Doubles competitive level (see RATING-008), so a pass by a weaker doubles player counts for more.

#### Scenario: two co-op passes
- **GIVEN** PlayerSeven's Doubles competitive level is 18 and PlayerEight's is 25, and both passed the same 2-player co-op chart
- **WHEN** the Pass list is rebuilt
- **THEN** PlayerSeven's pass adds ln 10 and PlayerEight's adds ln 3

### Requirement: CTIER-016 PG Difficulty weighs each PG by the holder's competitive level
Each record of 1,000,000 in the folder MUST add to its chart's total 1.25 raised to the folder's level plus 0.5 minus
the holder's competitive level for the folder (see RATING-008) - Singles on a Singles folder, Doubles on every other
folder, CoOp included. A holder whose competitive level for the folder is below 5, or who has no ratings row, MUST
add nothing.

#### Scenario: two PGs on a Phoenix S20
- **GIVEN** PlayerNine's Singles competitive level is 20.5 and PlayerTen's is 21.5, and both have a 1,000,000 on the same S20
- **WHEN** the PG list is rebuilt
- **THEN** PlayerNine's PG adds 1 and PlayerTen's adds 0.8

### Requirement: CTIER-017 The v1 tier list reads
Each v1 read in the first table MUST answer with the stored list it names, for the folder its `ChartType` and `Level`
name, on the mix read as APICONV-001 says; it MUST be called with a personal token (see APIAUTH-001). The checks MUST
run in the order `ChartType`, `Level`, `Mix`, each refusal a 400 whose body is the second table's sentence. The answer
MUST hold one row for each chart of the folder the list holds a place for, in no set order, with the fields the third
table gives; for Phoenix 2 it MUST hold only Phoenix 2's own list, and an empty one while Phoenix 2 has none.

| Endpoint | Stored list |
|---|---|
| `GET api/tierlist/passcount` | Pass |
| `GET api/tierlist/scores` | Scores |
| `GET api/tierlist/officialscores` | Official Scores |
| `GET api/tierlist/popularity` | Popularity (see POPULAR-006) |

| Parameter | Accepted | Refused with |
|---|---|---|
| `ChartType` | `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp`, `HalfDouble` in exactly that letter case; also a whole number, or names joined by commas, which are not refused and read as one chart type or none | "Invalid Chart Type. Options are: Single,Double,SinglePerformance,DoublePerformance,CoOp,HalfDouble" |
| `Level` | a whole number from 1 to 29 | "Difficulty Level must be between 1 and 29", for a missing or unreadable value too |

| Field | Holds |
|---|---|
| `category` | `Overrated`, `VeryEasy`, `Easy`, `Medium`, `Hard`, `VeryHard`, `Underrated` or `Unrecorded`, the tiers from 1+ Level Easier to Not Rated |
| `order` | the chart's position on the list |
| `chart` | the chart, as `GET api/charts` writes one |

#### Scenario: a folder's Pass list
- **GIVEN** a tool holding PlayerOne's personal token
- **WHEN** it calls `GET api/tierlist/passcount?ChartType=Double&Level=22&Mix=Phoenix2`
- **THEN** the answer holds a row for each Phoenix 2 D22 the Pass list holds a place for, and no other chart

#### Scenario: a chart type in the wrong case
- **GIVEN** a tool holding a personal token
- **WHEN** it calls `GET api/tierlist/scores?ChartType=double&Level=22`
- **THEN** the answer is 400 with the body "Invalid Chart Type. Options are: Single,Double,SinglePerformance,DoublePerformance,CoOp,HalfDouble"

### Requirement: CTIER-018 `GET api/v2/tier-lists/{listType}` serves a mix's list to tools
`GET api/v2/tier-lists/{listType}` MUST answer with the stored list the table names for the mix's scoring, over every
folder of the mix, as one page (see APICONV-006) that a caller may read conditionally (see APICONV-011); `listType`
MUST be read in any letter case. An unknown `listType` MUST be refused first, with a 404 problem (see APICONV-004)
whose detail is "Unknown tier list. Valid values: score-difficulty, pass-difficulty, pg-difficulty"; then `mix` (see
APICONV-003); then a list the mix has none of MUST be a 404 problem whose detail is "{listType} isn't published for
{mix}. Available for this mix: pass-difficulty", `listType` as the caller wrote it. Each row MUST be one chart the list
holds a place for, with `chartId`, `category` and `order` as CTIER-017's third table gives them, the rows ordered by
tier from `Overrated` to `Unrecorded` and then by `order`. For Phoenix 2 it MUST hold only Phoenix 2's own list, and
none while Phoenix 2 has none. The Score Difficulty it serves is the Scores list alone, never combined with the
Official Scores list.

| `listType` | A mix with Phoenix scoring | A mix with legacy scoring |
|---|---|---|
| `score-difficulty` | the Scores list | 404 |
| `pass-difficulty` | the Pass list | the Difficulty placements kept from the community's votes (see TIERS-023) |
| `pg-difficulty` | the PG list | 404 |
| anything else, `popularity`, `chabala` and `speed` among them | 404 | 404 |

#### Scenario: PG before Phoenix
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/tier-lists/PG-Difficulty?mix=XX`
- **THEN** the answer is 404 with the detail "PG-Difficulty isn't published for XX. Available for this mix: pass-difficulty"

#### Scenario: Phoenix 2 before its list is built
- **GIVEN** Phoenix 2 holds no place on the PG list, and Phoenix's PG list holds a hundred charts
- **WHEN** a tool calls `GET api/v2/tier-lists/pg-difficulty?mix=Phoenix2`
- **THEN** the answer is 200 with no rows
