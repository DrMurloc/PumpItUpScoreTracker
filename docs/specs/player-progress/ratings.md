---
prefix: RATING
claims:
  api: [GET api/v2/players/stats, GET api/v2/players/{playerId}/stats]
  events: [PlayerRatingsImprovedEvent]
---
# Ratings - a player's PUMBILITY, CO-OP Rating and competitive level

## Purpose

On each Phoenix-scored mix - Phoenix, Phoenix 2, Rise and Rise Arcade - PIU Scores keeps one row of ratings per player:
the three PUMBILITY pools, the CO-OP Rating, the Total Rating, the competitive levels, the highest level passed, the
number of passes, and an estimate of where the player would place on the official PUMBILITY boards. The row is worked
out again from the player's records after every announced score batch, and the maintainer can re-price a whole mix at
once. Pages across the site read it, partner tools read it through two v2 endpoints, and it decides who a player's
competitive peers are and which playstyle archetype they wear. How each chart is priced is the PUMBILITY Calculator
spec's (see PMBCALC-001), where a pool would rank on an official board is the official rankings' (see RANKINGS-018), and
what a season keeps is the seasons' (see SEASON-011). The official PIU site publishes the boards the estimate is made
against; its behavior is not described here.

## Requirements

### Requirement: RATING-001 One row of ratings per player on each Phoenix-scored mix
PIU Scores MUST keep at most one all-time row of ratings per player on each of Phoenix, Phoenix 2, Rise and Rise
Arcade, holding the figures in the table, and MUST keep none on a legacy mix (see CATALOG-002). A new account MUST
start with a Phoenix row at zero, its highest level 1 and its competitive levels 1; a row on another mix MUST appear
the first time that mix's ratings are worked out for the player. A page that reads a player with no row on the mix
MUST read zeros, the highest level and the competitive levels as 1.

| Figure | What it is |
|---|---|
| PUMBILITY | the combined pool (see RATING-003) |
| Singles and Doubles PUMBILITY | the two pools of one chart type (see RATING-003) |
| the average score and average level of each pool | over the charts that pool holds |
| CO-OP Rating | see RATING-006 |
| Total Rating, highest level, passes | see RATING-007 |
| competitive level, Singles and Doubles competitive level | see RATING-008 |
| estimated official places and their as-of date | see RATING-010 |

#### Scenario: a new account
- **GIVEN** PlayerOne has just made an account and holds no records
- **WHEN** a page reads PlayerOne's Phoenix ratings
- **THEN** their PUMBILITY is 0, their highest level 1 and their competitive levels 1

### Requirement: RATING-002 Ratings are worked out again after every announced batch
When a score batch is announced for a player on a Phoenix-scored mix (see BATCH-001), PIU Scores MUST work the player's
row out again from all of their records on that mix, as they stand, and MUST store each changed chart's PUMBILITY and
PUMBILITY+ value (see MOM-008) beside its record. A batch on a legacy mix MUST leave ratings alone. If working the row
out fails, the rest of the batch's capture MUST still go on (see HILITE-003). A page that reads the row after it is
saved MUST see the new figures.

#### Scenario: a session raises PUMBILITY
- **GIVEN** PlayerTwo's Phoenix 2 PUMBILITY is 15,000.00
- **WHEN** a batch with their new S SG on a D24 is announced
- **THEN** their Phoenix 2 row is worked out again with the D24 in it

### Requirement: RATING-003 Which charts make up the PUMBILITY pools
Each pool MUST be the sum of the PUMBILITY values (see PMBCALC-001) of the player's fifty most valuable records of the
kind the table gives, taken from records that are passes, never broken (see RATING-005); a co-op chart MUST NOT enter
any pool. The combined pool MUST be one top fifty across both chart types,
never the Singles and Doubles pools added together. The sums MUST be kept unrounded (see RATING-015). A chart worth
nothing MUST add nothing: the list of a pool's charts that the PUMBILITY pages show leaves such charts out, while the
row's pool, and so its average score and level, MUST count them when the player holds fewer than fifty charts worth
something.

| Pool | Its records, on each mix |
|---|---|
| PUMBILITY (combined) | every chart type but co-op |
| Singles PUMBILITY | Single charts |
| Doubles PUMBILITY | the type that fills the mix's Doubles folder (see CATALOG-008): Double on Phoenix, Phoenix 2 and Rise Arcade, Half-Double on Rise |

#### Scenario: the combined pool is one fifty
- **GIVEN** PlayerThree's fifty best Phoenix 2 singles are each worth 300.00 and their fifty best doubles each 320.00
- **WHEN** their row is worked out
- **THEN** their PUMBILITY is 16,000.00, the fifty doubles
- **AND** their Singles PUMBILITY is 15,000.00 and their Doubles PUMBILITY 16,000.00

### Requirement: RATING-004 What a new score has to beat to raise a pool
A new or improved record MUST raise a pool exactly when its value moves the pool's fifty: while the pool holds fewer
than fifty charts, any chart worth more than zero raises it by its whole value; once it holds fifty, a chart outside
the pool raises it only when it is worth more than the pool's fiftieth chart, by the difference, and a chart inside
the pool raises it by its own gain.

| Pool before | The new value | The pool |
|---|---|---|
| 49 charts | worth more than zero | rises by the whole value |
| 50 charts, the fiftieth worth 300.00 | a chart outside the pool worth 310.00 | rises by 10.00 |
| 50 charts, the fiftieth worth 300.00 | a chart outside the pool worth 295.00 | does not change |
| 50 charts | a chart in the pool rising from 340.00 to 350.00 | rises by 10.00 |

#### Scenario: a pass below the fiftieth
- **GIVEN** PlayerFour's Phoenix 2 PUMBILITY pool is full, its fiftieth chart worth 300.00
- **WHEN** they pass a chart they had never passed, worth 295.00
- **THEN** their PUMBILITY does not change

### Requirement: RATING-005 A broken record never counts
A record that is broken - one "Record broken scores as your best" let become the record (see BEST-008) - MUST NOT count
toward any pool, the CO-OP Rating, the Total Rating, the highest level, the passes or any competitive level.

#### Scenario: a broken best
- **GIVEN** PlayerFive's only record on a D26 is a broken 870,000
- **WHEN** their row is worked out
- **THEN** the D26 adds nothing to their PUMBILITY
- **AND** their highest level is not 26 on its account

### Requirement: RATING-006 The CO-OP Rating is every co-op chart summed
The CO-OP Rating MUST be the sum over every co-op record that is a pass, never a top fifty, each priced by the mix's
PUMBILITY formula on a flat base in place of a level's: 2,000 on Phoenix, where a plate adds nothing, and 80 on
Phoenix 2, Rise and Rise Arcade. It MUST NOT count toward PUMBILITY, and the co-op difficulty votes players leave on
charts MUST NOT change it.

#### Scenario: two Phoenix 2 co-ops
- **GIVEN** PlayerSix's Phoenix 2 co-op records are a 972,000 Rough Game and a 1,000,000 Perfect Game
- **WHEN** their row is worked out
- **THEN** their CO-OP Rating is 237.60, 116.00 and 121.60
- **AND** their PUMBILITY is unchanged by either

### Requirement: RATING-007 Total Rating, highest level and passes
The Total Rating MUST be the sum of the values of every record that is a pass, co-ops at their CO-OP Rating price,
cut to a whole number; the highest level MUST be the highest level among those records, 1 when there is none; and the
passes MUST be how many there are.

#### Scenario: a short record book
- **GIVEN** PlayerSeven's Phoenix records are an S19 and a D21 that are passes, worth 800.40 and 1,000.70, and a broken D23
- **WHEN** their row is worked out
- **THEN** their Total Rating is 1,801, their highest level 21 and their passes 2

### Requirement: RATING-008 A player's competitive level
Each record that is a pass and has a score MUST have a competitive value of its level plus (score − 965,000) /
17,500, a Single at level 20 or above multiplied by 1.008 for each level above 19. The three competitive levels MUST
be read as the table says, and with no record to read MUST be 0.

| Level | The records it reads | Averaged |
|---|---|---|
| competitive level | the 100 with the highest competitive values, of every chart type | their competitive values |
| Singles competitive level | the 50 Single records with the highest competitive values | their values without the Single multiplier |
| Doubles competitive level | the 50 records of the mix's Doubles type (see RATING-003) with the highest competitive values | their competitive values |

#### Scenario: one double
- **GIVEN** PlayerEight's only Phoenix doubles record is a D20 pass at 982,500
- **WHEN** their row is worked out
- **THEN** their Doubles competitive level is 21

### Requirement: RATING-009 Who a player's competitive peers are
A player's competitive peers for a chart type MUST be the players with a row of ratings on the mix whose competitive
level for that type - Singles for the mix's singles type, Doubles for its doubles type (see RATING-003) - lies within
0.5 either way, inclusive, of the player's own level for that type rounded to the nearest half, a quarter rounding up;
the player is among them. For a co-op chart the group MUST be every player with a row of ratings on the mix. The
player is the one a page names, or else the signed-in viewer; a visitor who is not signed in, with no player named,
has none. The Competitive Peers board of a chart's leaderboard (see CHARTLB-002) and the count of similar players on a
tier list folder (see FSTATS-004) read this group, which MUST be up to an hour old.

#### Scenario: a singles band
- **GIVEN** PlayerNine's Phoenix 2 Singles competitive level is 21.3, PlayerTen's 21.9 and PlayerEleven's 22.1
- **WHEN** PlayerNine opens the Competitive Peers board on an S22's leaderboard
- **THEN** PlayerNine and PlayerTen are among their peers, and PlayerEleven is not

### Requirement: RATING-010 The estimated places on the official PUMBILITY boards
On a mix with official boards (Phoenix and Phoenix 2), working a row out MUST also estimate where its pools would place
on the official PUMBILITY boards the official import mirrors, as the table says, each pool placed on the latest sealed
week (see SWEEP-011) by the official rankings' rule (see RANKINGS-018). A pool the board does not rank MUST have no
place. When there is no combined board, or any of the boards cannot be read, the row MUST be saved with no places and no
as-of date. Rise and Rise Arcade rows MUST carry no estimate.

| From the mirrored board | On the row |
|---|---|
| the combined PUMBILITY board's values | the estimated place of PUMBILITY |
| the Singles board's values, Phoenix 2 only | the estimated place of Singles PUMBILITY |
| the Doubles board's values, Phoenix 2 only | the estimated place of Doubles PUMBILITY |
| the combined board's as-of date | the date the estimates were made against |

#### Scenario: a pool that ranks
- **GIVEN** the mirrored Phoenix 2 combined board holds 2,000 rows, 811 of them above 17,195.42
- **WHEN** PlayerTwelve's row is worked out with a PUMBILITY of 17,195.42
- **THEN** their estimated place on the combined board is 812

### Requirement: RATING-011 Rising ratings are written into the rating history
When working a row out after an announced batch raises the PUMBILITY, the Singles or Doubles PUMBILITY, the passes or
the CO-OP Rating, `PlayerRatingsImprovedEvent` MUST be published, as the table says, and a row MUST be added to the
player's rating history on that mix, which the Competitive Level graph plots (see PROGWID-010), with the time, the three new competitive levels, the CO-OP Rating, the passes and
the new PUMBILITY. A competitive level rising alone MUST NOT publish it.

| `PlayerRatingsImprovedEvent` field | Value |
|---|---|
| `UserId`, `Mix` | the player and the mix |
| `OldTop50`, `NewTop50` | PUMBILITY before and after |
| `OldSinglesTop50`, `NewSinglesTop50`, `OldDoublesTop50`, `NewDoublesTop50` | Singles and Doubles PUMBILITY before and after |
| `OldCompetitive`, `NewCompetitive` and the Singles and Doubles pairs | the competitive levels before and after |
| `CoOpRating`, `PassCount` | the new CO-OP Rating and passes |
| `SessionId` | the batch's session, when it has one |

#### Scenario: a new pass
- **GIVEN** PlayerThirteen holds 400 Phoenix passes
- **WHEN** a batch with one new pass is announced and their row is worked out
- **THEN** `PlayerRatingsImprovedEvent` is published with `PassCount` 401
- **AND** their rating history gains a row

### Requirement: RATING-012 Re-price {mix} ratings works every row out again and announces nothing
The maintainer's Re-price {mix} ratings action (see NAV-019) MUST work out again, with the formula now shipping, the
row of every player who holds one on that mix, and every one of their records' stored PUMBILITY and PUMBILITY+ values.
It MUST announce nothing: no `PlayerRatingsImprovedEvent`, no rating history row, no milestone and no highlight (see
HILITE-012, HILITE-016). One player's failure MUST NOT stop the rest.

#### Scenario: one bad account
- **GIVEN** 300 players hold a Rise row, and PlayerFourteen's records cannot be priced
- **WHEN** the maintainer chooses "Re-price Rise ratings"
- **THEN** the other 299 rows are worked out again
- **AND** no rating history row is written

### Requirement: RATING-013 A Phoenix 2 season keeps its own row, quietly
On Phoenix 2, every row worked out after an announced batch MUST also be worked out the same way over the player's
records in the running season (see SEASON-005), at that season's chart levels (see SEASON-010), into that season's own
row (see SEASON-011), which MUST carry no estimated official place and MUST announce nothing; a failure there MUST leave
the all-time row as it is and the rest of the capture going on (see HILITE-003).

#### Scenario: a season row
- **GIVEN** a Phoenix 2 season is running, and PlayerFifteen's batch raises a D24 record in it
- **WHEN** their row is worked out
- **THEN** their row for that season is worked out over their records of the season
- **AND** it carries no estimated place

### Requirement: RATING-014 A player's playstyle archetype
A player's playstyle archetype MUST be banded from the average score of their PUMBILITY pool on the mix, by the table;
Phoenix 2 bands on its own floors, every other mix on Phoenix's. The archetype MUST be shown only where the surface's
guard holds, as its name, shortened to its initials at widths of 500 pixels or less, except that the season recap always prints the name and a
community's leaderboard drops its Playstyle column at those widths. The archetypes are ways to play, not a ladder: no
surface MUST call one better than another, or put one above another.

| Archetype | Initials | Phoenix 2, from an average of | Every other mix, from |
|---|---|---|---|
| Pass Pusher | PP | below 970,000 | below 950,000 |
| Pass Refiner | PR | 970,000 | 950,000 |
| Balanced Player | BP | 975,000 | 970,000 |
| Competitive | CP | 980,000 | 980,000 |
| Perfectionist | PF | 985,000 | 995,000 |

| Surface | The average | Shown when |
|---|---|---|
| a community's leaderboard (see CBOARD-005) | the row's PUMBILITY average score | the player holds 10 or more passes and a PUMBILITY of at least 1 |
| the PIU Scores Leaderboards (see BOARDS-005) | the average score of the row's PUMBILITY | the player holds 10 or more passes and a PUMBILITY of at least 1 |
| the Hardmode leaderboard (see HARDMODE-005) | the row's PUMBILITY average score | the player holds 10 or more passes and an average above zero |
| the season recap (see RECAP-011), a board player on the official rankings (see RANKINGS-006) | the scores of the pool's charts that are worth something | the pool holds 10 or more such charts |

#### Scenario: an S+ fifty on Phoenix 2
- **GIVEN** PlayerSixteen holds 600 Phoenix 2 passes and their PUMBILITY pool averages 977,000
- **WHEN** a visitor opens their community's leaderboard on Phoenix 2
- **THEN** PlayerSixteen wears Balanced Player

### Requirement: RATING-015 PUMBILITY is rounded only where it is shown
A PUMBILITY total, the CO-OP Rating and a gain MUST be kept unrounded until a page or answer shows them, and MUST then
be written as the table says; a gain's sign is the surface's own, and a loss MUST be cut on its size, so it is never
written larger than it was.

| Figure | Where | Written as |
|---|---|---|
| a pool total, and each chart's value in a pool list | the PUMBILITY section's pages | two decimals |
| a pool total, and the CO-OP Rating on a community's leaderboard | the player page, the home page's Account Stats widget (see PROGWID-004), a community's leaderboard, the PIU Scores Leaderboards (see BOARDS-005) and the Communities directory's World card | rounded to a whole number |
| a gain of 10 or more | wherever a gain is shown but the Discord session card (see CARD-005) | whole, cut, never rounded up |
| a gain from 1 to under 10 | wherever a gain is shown but the Discord session card and Suggested Charts' Pumbility Push stamp, which writes every gain whole and cut (see SUGGEST-013) | one decimal, cut |
| a gain under 1 | wherever a gain is shown but the Discord session card and the Pumbility Push stamp | two decimals, cut |
| a pool, the CO-OP Rating, a competitive level | the v2 stats answers | to the nearest hundredth |
| a record's PUMBILITY value | the `Pumbility` column of the /Charts CSV export (see EXPORT-009) | two decimals |

#### Scenario: gains on a session row
- **GIVEN** three charts' PUMBILITY gains are 137.9, 9.47 and 0.429
- **WHEN** they are shown
- **THEN** they read 137, 9.4 and 0.42

### Requirement: RATING-016 `GET api/v2/players/{playerId}/stats`
`GET api/v2/players/{playerId}/stats` MUST answer with one player's row on one mix, its fields as the table says. It
MUST check, in order: the player (see APIAUTH-006); `mix` (see APICONV-003); that the mix has PUMBILITY, else `404`
with the detail "PUMBILITY is a Phoenix-era number; {mix} has no formula for it. Ask for a Phoenix mix.", the mix
written by its API name; and that the player holds a row on the mix, else `404` with the detail "No record for that
player in this mix." (see APICONV-004).

| Field | Value |
|---|---|
| `userId`, `username`, `gameTag` | the player, their username, and their game tag or null |
| `pumbility`, `singlesPumbility`, `doublesPumbility` | the three pools (see RATING-003) |
| `coOpPumbility` | the CO-OP Rating (see RATING-006) |
| `competitiveLevel`, `singlesCompetitiveLevel`, `doublesCompetitiveLevel` | see RATING-008 |
| `highestLevel`, `clearCount` | the highest level and the passes (see RATING-007) |
| `estimatedPumbilityRank`, `estimatedSinglesPumbilityRank`, `estimatedDoublesPumbilityRank` | the estimated places, or null (see RATING-010) |
| `estimatedRankAsOf` | the date they were made against, or null |

#### Scenario: a legacy mix
- **GIVEN** PlayerOne's personal token
- **WHEN** a script calls `GET api/v2/players/me/stats?mix=XX`
- **THEN** the answer is `404` with the detail "PUMBILITY is a Phoenix-era number; XX has no formula for it. Ask for a Phoenix mix."

### Requirement: RATING-017 `GET api/v2/players/stats` ranks the readable players by PUMBILITY
`GET api/v2/players/stats` MUST answer a page of rows shaped as RATING-016's, one per player the credential may read
who holds a row on the mix (see APIAUTH-007), highest PUMBILITY first and the player id breaking ties, with `total`
counting them (see APICONV-006). It MUST check `mix` first (see APICONV-003), then that the mix has PUMBILITY, with
RATING-016's `404`, then the `community` filter, then the cursor (see APICONV-008), and page by `limit` (see
APICONV-007). A readable player with no row on the mix MUST be left out, never written as zeros.

#### Scenario: one player without a row
- **GIVEN** "Example Tracker" may read PlayerOne, PlayerTwo and PlayerThree, and PlayerThree holds no Phoenix 2 row
- **WHEN** the tool calls `GET api/v2/players/stats?mix=Phoenix2`
- **THEN** the page holds PlayerOne and PlayerTwo, the higher PUMBILITY first, and `total` is 2

### Requirement: RATING-018 Deleting rating history, highlights and milestones
When a player deletes data on Your Data: Delete (see BEST-013), each of "Rating history", "Session roundups &
highlights" and "Milestones" they ticked MUST delete every row of that store on each chosen mix - the whole rating
history, every session's highlights, every milestone, weekly placements included - and MUST leave the ones they did
not tick. The rows of ratings that deleting "Best scores" clears on a mix with PUMBILITY (see BEST-013) MUST include
every season's row there, and the all-time row MUST then be worked out again at once from the records that are left
(see RATING-002).

#### Scenario: highlights alone
- **GIVEN** PlayerSeventeen holds Phoenix rating history, highlights and milestones
- **WHEN** they delete "Session roundups & highlights" alone with Phoenix chosen
- **THEN** their Phoenix highlights are gone
- **AND** their Phoenix rating history and milestones remain
