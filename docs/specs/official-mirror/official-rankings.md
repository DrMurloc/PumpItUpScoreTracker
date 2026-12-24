---
prefix: RANKINGS
claims:
  routes: [/OfficialLeaderboards/Rankings, /PlayerRankings, /OfficialLeaderboards/WhatItTakes]
  api: [GET api/v2/official/rankings, GET api/v2/official/what-it-takes]
---
# Rankings and What It Takes - the official PUMBILITY boards and their cutlines

## Purpose

The official PIU site publishes a PUMBILITY ranking for Phoenix and for Phoenix 2 - one board on Phoenix, and All,
Singles and Doubles boards on Phoenix 2 - and a board of the top scores on each chart. The weekly import copies them
into weekly snapshots, Phoenix 2's every Sunday and Phoenix's when the maintainer runs it (see SWEEP-001), and every
rule here reads the last sealed one (see SWEEP-011); the weekly import's own spec says how a week is copied and
sealed. Two pages of the Official Leaderboards section read those boards: Rankings lists a PUMBILITY board as the site
publishes it, beside a CO-OP board PIU Scores computes because the site publishes none, and What It Takes reads the
cutlines of each ranking tier as the level of charts it takes. Co-op charts count toward no PUMBILITY board: the CO-OP
board ranks an estimate of the CO-OP Rating, a separate number (see RATING-006). Partner tools read both through the
API. Anyone can read them without signing in. This spec also owns three rules other features rely on: what one
mirrored chart-board row is worth in PUMBILITY, who a board player is and what their PUMBILITY pool is, and where any
pool would place on an official PUMBILITY board. The section's header, tabs and Supplemented switch, the Players page
and a chart's official board have their own specs. The official PIU site's behavior is not described here.

## Requirements

### Requirement: RANKINGS-001 Rankings has two addresses, and reads the last sealed week
Rankings MUST answer at `/OfficialLeaderboards/Rankings` and at `/PlayerRankings`, for anyone, signed in or not, and MUST
show the boards of the mix the Official Leaderboards pages show (see CURMIX-007). Every ranking MUST be read from the
mix's last sealed weekly snapshot; before a mix has one, and whenever the chosen board has no rows, the page MUST say
"No rankings yet - they appear after the first weekly import."

#### Scenario: the old address
- **GIVEN** a visitor's mix in view is Phoenix 2
- **WHEN** they open `/PlayerRankings`
- **THEN** they see the Rankings page for Phoenix 2's boards

### Requirement: RANKINGS-002 The Board picker offers the boards the mix has
The `Board` picker MUST offer the choices the table gives for the mix the page shows, starting on the first. Picking a
board MUST load it from its first page with every row folded.

| Mix | `Board` offers |
|---|---|
| Phoenix 2 | `All`, `Singles`, `Doubles`, `CoOp` |
| Phoenix | `PUMBILITY`, `CoOp` |

#### Scenario: a Phoenix visitor
- **GIVEN** a visitor's mix in view is Phoenix
- **WHEN** they open the `Board` picker on Rankings
- **THEN** it offers `PUMBILITY` and `CoOp` and nothing else

### Requirement: RANKINGS-003 A PUMBILITY board is the official ranking, as mirrored
On every board but `CoOp`, Rankings MUST list the rows of the matching official PUMBILITY board in the last sealed week,
in the places the mirrored board gives them, each row's rating being the PUMBILITY the board publishes for that player,
and once the mix has a sealed week MUST say "Ranked by the official PUMBILITY board, mirrored weekly." PIU Scores MUST NOT compute a stand-in: a board
the last sealed week does not hold MUST list no one.

| Board | The mirrored board it lists |
|---|---|
| `All`, or `PUMBILITY` on Phoenix | the combined PUMBILITY board |
| `Singles` | the Singles PUMBILITY board |
| `Doubles` | the Doubles PUMBILITY board |

#### Scenario: a board the week does not hold
- **GIVEN** the last sealed Phoenix week holds the combined PUMBILITY board and no Singles board
- **WHEN** a tool asks for Phoenix's Singles ranking
- **THEN** the ranking holds no rows

### Requirement: RANKINGS-004 How far each player moved since last week
Each ranking row MUST carry the player's place on the same board in the sealed week before the last one, as the table
says, and the row MUST show the change beside its place: `▲` and the places gained, `▼` and the places lost, and
nothing when the place did not change or there is no earlier place.

| The player, in the week before | Their earlier place |
|---|---|
| on the same board | their place on it |
| not on it, and now placed above one below its last row | one below its last row |
| not on it, and now placed there or lower | none |
| no earlier sealed week, or a board with no rows that week | none |

#### Scenario: arriving on the board
- **GIVEN** last week's Phoenix 2 combined board held 7,000 rows and BoardPlayerOne was not among them
- **WHEN** this week's board places BoardPlayerOne 42nd
- **THEN** their row reads 42 with ▲6959

#### Scenario: arriving below where the board ended
- **GIVEN** last week's Phoenix 2 combined board held 1,000 rows and BoardPlayerEight was not among them
- **WHEN** this week's board holds 7,000 rows and places BoardPlayerEight 4,412th
- **THEN** their row reads 4412 with no arrow
- **AND** `previousRank` is null for them in the API

### Requirement: RANKINGS-005 The CO-OP board is computed from the co-op chart boards
The `CoOp` board MUST rank the players of the mirrored co-op chart boards in the last sealed week by the sum, over every
co-op chart row they hold, never a top fifty, of that row priced by the mix's CO-OP Rating formula (see RATING-006) at
the grade its score earns and the plate the table infers. A player whose sum is above zero MUST be ranked, highest
first, each with a place of their own numbered from 1, and the earlier place MUST be worked out the same way over the
week before (see RANKINGS-004). The page MUST say "PIUGAME publishes no CO-OP ranking - this board prices the mirrored
co-op leaderboards with the CO-OP Rating formula, plates inferred from score (SG, UG from 995,000, PG at 1,000,000); a
chart board lists only its top 300, so a real rating can run higher." in place of the official caption.

| A co-op row's score | Its inferred plate |
|---|---|
| under 995,000 | Superb Game |
| 995,000 to 999,999 | Ultimate Game |
| 1,000,000 | Perfect Game |

#### Scenario: three co-op rows on Phoenix 2
- **GIVEN** BoardPlayerTwo's co-op rows in the last sealed Phoenix 2 week are 1,000,000, 996,000 and 980,000
- **WHEN** a visitor picks `CoOp` on Rankings
- **THEN** BoardPlayerTwo's CO-OP board rating is 121.60 + 121.28 + 118.24 = 361.12, shown as 361

### Requirement: RANKINGS-006 What a ranking row shows
Each row MUST show its place and movement, the player, their playstyle archetype when they have one (see RATING-014),
worked out from the scores of their fifty best-valued singles and doubles rows whichever board is shown, and the
rating - two decimals on a PUMBILITY board, a whole number on the CO-OP board - and a `Top 50` button that unfolds the
player's Top 50 (see RANKINGS-008), one row unfolded at a time. The player MUST link, titled "See their boards", to
`/OfficialLeaderboards/Players?player=` and their tag, the tag URL-escaped, and MUST be named as the board player spec
shows a board tag (see OPLAYER-002). Rows MUST come 50 to a page, with page buttons when there is more than one page,
and `Find a player` MUST keep only the rows whose tag contains its text in any letter case. A signed-in player's own
row - the board player their account is linked to - their rivals' rows, matched by account or by a rival's board tag
in any letter case, and their communities' members' rows MUST be marked as every board marks them (see VISIBLE-005).

#### Scenario: finding a player
- **GIVEN** the combined board holds BoardPlayerThree's tag `PLAYERTHREE#1234` on its third page
- **WHEN** a visitor types `playerthree` into `Find a player`
- **THEN** the page lists BoardPlayerThree's row among the matching rows

### Requirement: RANKINGS-007 The Supplemented reading of a ranking
Where the section's `PIU Scores Supplemented` switch is on, Rankings and `GET api/v2/official/rankings?supplemented=true`
MUST list the supplemented reading of the same week's board, with PIU Scores players folded in as the Supplemented spec
says (see SUPPL-007, SUPPL-008), and a row whose player is on the board only because PIU Scores knows their scores MUST
carry the supplemented edge (see SUPPL-004) on the page and `player.isSupplemented` in the API. On a PUMBILITY board
that MUST be the mark of the player's row on that board; on the CO-OP board, a player every one of whose co-op rows is
supplemented, whatever their other rows are. With the switch off every row MUST read as official.

#### Scenario: a player with official singles and supplemented co-op rows
- **GIVEN** PlayerFour's singles rows in the last sealed week are official and their co-op rows are all supplemented
- **WHEN** a visitor picks `CoOp` with the switch on
- **THEN** PlayerFour's CO-OP row carries the supplemented edge
- **AND** their row on `All` does not

### Requirement: RANKINGS-008 A board player's Top 50
A board player's Top 50 - unfolded under a ranking row, and on the Players page - MUST be built from their chart rows in
the last sealed week in the board's pool, as the table says, on charts the mix's catalog holds: one card per chart at
its highest value, a chart worth nothing left out, the fifty most valuable, most valuable first. A PUMBILITY board's
Top 50 MUST be grouped into the PUMBILITY Breakdown's value bands (see PMBBRK-017), each band named and listed open,
with no way to fold it; the CO-OP board's MUST be one grid. Each card MUST be compact, its letter grade at the bottom
left, its value as a whole number at the bottom right, its value and score in its tooltip, and MUST open the chart's
details on its Official board (see DETAILS-010).

| Board | The pool | Each card's value | The caption |
|---|---|---|---|
| `All`, `PUMBILITY` | singles and doubles rows | the row's worth (see RANKINGS-010) | "Top charts by computed rating - board totals are official; each chart's value is estimated from its score, with the plate inferred." |
| `Singles` | singles rows | the row's worth | as for `All` |
| `Doubles` | doubles rows | the row's worth | as for `All` |
| `CoOp` | co-op rows | the row's CO-OP board price (see RANKINGS-005) | "Top co-op charts by estimated rating - plates inferred from score." |

#### Scenario: a Doubles Top 50
- **GIVEN** BoardPlayerFive holds 30 singles rows and 60 doubles rows in the last sealed Phoenix 2 week
- **WHEN** a visitor unfolds their row on the `Doubles` board
- **THEN** the Top 50 shows their fifty most valuable doubles rows and none of their singles

### Requirement: RANKINGS-009 A Top 50 says when it may be missing charts
Under a PUMBILITY board's Top 50, the page MUST say "Only {0} of this player's charts are on the chart boards, so this
list may be missing some of their best.", {0} being the number of the player's chart rows in the pool, whenever they hold
at least one and the pool is not whole as the table says; a CO-OP Top 50 MUST never say it, nor a Singles or Doubles
Top 50 when the week holds no board of that type.

| The player, for the pool | The pool is whole when |
|---|---|
| on the pool's PUMBILITY board | the fifty best of their rows, priced as RANKINGS-010 says, add up to no more than 270 below the PUMBILITY the board publishes for them |
| not on it | they hold 50 or more rows in the pool |

#### Scenario: a short pool
- **GIVEN** the combined board publishes 17,000.00 for BoardPlayerSix and their 41 singles and doubles rows add up to 15,900.00
- **WHEN** a visitor unfolds their row
- **THEN** the Top 50 says "Only 41 of this player's charts are on the chart boards, so this list may be missing some of their best."

### Requirement: RANKINGS-010 What a mirrored chart-board row is worth
A mirrored chart-board row carries a score and no plate, so its PUMBILITY MUST be the mix's per-chart formula (see
PMBCALC-001) applied at the chart type and level the board names and at the plate the table expects for its score: a Phoenix
2 single prices one level up, and a performance or half-double row is worth nothing (see PMBCALC-004). A row whose chart
type PIU Scores does not know MUST be worth nothing and MUST enter no pool, and only singles and doubles rows MUST enter a
PUMBILITY pool. A co-op row MUST be priced only for the CO-OP board (see RANKINGS-005).

| A row's score | The plate it is priced at |
|---|---|
| 1,000,000 | Perfect Game |
| 996,000 to 999,999 | Ultimate Game |
| 972,000 to 995,999 | Marvelous Game |
| 964,000 to 971,999 | Talented Game |
| under 964,000 | Fair Game |

#### Scenario: one score, two chart types
- **GIVEN** BoardPlayerSeven holds 985,000 on a Phoenix 2 D24 board and 985,000 on a Phoenix 2 S24 board
- **WHEN** their rows are priced
- **THEN** the D24 row is worth 250 × (1.48 + 0.006) = 371.50
- **AND** the S24 row is worth 260 × (1.48 + 0.006) = 386.36

### Requirement: RANKINGS-011 `GET api/v2/official/rankings`
The endpoint MUST take a required `mix` (see APICONV-003), a `type` read as the table says, and `supplemented` (see
RANKINGS-007), `false` when not sent, and MUST answer with `snapshotAt`, the time the last sealed week was sealed,
`ratingIsOfficial`, and `data`, every row of the ranking in place order, with no paging, and never a PIU Scores account
id (see OPLAYER-019).

| `type` | Reads |
|---|---|
| not sent, `All`, or any value not named below | the combined board |
| `Singles` | the Singles board |
| `Doubles` | the Doubles board |
| `CoOp` | the CO-OP board |
| `singles`, `coop` or any other letter case | the combined board: letter case counts |

| Field | Value |
|---|---|
| `snapshotAt` | null before the mix has a sealed week |
| `ratingIsOfficial` | `false` on the CO-OP board and before the mix has a sealed week; `true` otherwise, an empty board included |
| `data[].rank`, `data[].previousRank` | the place and the earlier place (see RANKINGS-004) |
| `data[].player` | `playerId`, PIU Scores' own number for the board player; `gameTag`, the board tag; `avatarUrl`, the board player's avatar as PIU Scores keeps it, or null; `isSupplemented` |
| `data[].rating` | the row's rating, unrounded |
| `data[].boardsInTop` | how many chart boards the player is on that week: co-op boards on the CO-OP board, every other chart board otherwise |
| `data[].playerType` | `PassPusher`, `PassRefiner`, `BalancedPlayer`, `Competitive` or `Perfectionist`; null when the player has none |

#### Scenario: a type the endpoint does not know
- **GIVEN** the last sealed Phoenix 2 week holds the combined and the Singles boards
- **WHEN** a tool calls `GET api/v2/official/rankings?mix=Phoenix2&type=Single`
- **THEN** the answer lists the combined board

### Requirement: RANKINGS-012 What It Takes reads the official boards alone
What It Takes MUST answer at `/OfficialLeaderboards/WhatItTakes`, for anyone, signed in or not, show the boards of the
mix the Official Leaderboards pages show (see CURMIX-007), and read the official rows of the last sealed week alone,
whatever the `PIU Scores Supplemented` switch says. Before a mix has a sealed week the page MUST say "No snapshot yet -
thresholds appear after the first weekly import." The `Board` picker MUST offer `All`, `Singles` and `Doubles`, in that
order, only the boards the last sealed week holds, and only when it holds more than one; the page starts on `All`.

#### Scenario: Phoenix's one board
- **GIVEN** the last sealed Phoenix week holds only the combined PUMBILITY board
- **WHEN** a visitor opens What It Takes on Phoenix
- **THEN** the page shows no `Board` picker

### Requirement: RANKINGS-013 A tier's cutline, and the level of charts it takes
A tier MUST be a rank on the ladder in the table, its cutline the PUMBILITY of the board's row at that position, rows
counted in place order so tied places still fill one position each. A tier MUST exist only where the board reaches its
rank, except the first, the mix's last place: it MUST exist where the board is full, with the entry bar as its cutline
(see RANKINGS-014). For each of the grades AAA, S, SS and SSS the tier MUST give the lowest level at which fifty charts,
each scored at the lowest score of that grade on the mix (see PSCALC-002) with a Superb Game, are worth the cutline
between them, priced as singles on the `All` and `Singles` boards and as doubles on `Doubles`; where no level reaches
it, the tier MUST give none. A tier's week change MUST be its cutline less the same rank's cutline in the sealed week
before, and none when that week had no such tier.

| Ranks on the ladder |
|---|
| 7000, 6000, 5000, 4000, 3000, 2000 |
| 1000, 900, 800, 700, 600, 500, 400, 300, 200, 100 |
| 90, 80, 70, 60, 50, 40, 30, 20, 10 |
| 9, 8, 7, 6, 5, 4, 3, 2, 1 |

#### Scenario: the hundredth place on Doubles
- **GIVEN** the 100th row of the last sealed Phoenix 2 Doubles board holds 18,000.00
- **WHEN** a visitor reads tier #100 on the `Doubles` board
- **THEN** it takes D25 at AAA, D24 at S, D23 at SS and D23 at SSS

### Requirement: RANKINGS-014 The entry bar
A board MUST be full when it holds every place its mix's ranking goes down to, 7,000 on Phoenix 2 and 1,000 on Phoenix,
or is at most ten rows short of them, because the ranking moves while the weekly import reads it and a name or two can
be missed. Its entry bar MUST be the PUMBILITY of the row in the last of those places, or of the board's last row when
it is short of it. With the board full, the page MUST lead with "To get on the board · #7000", #1000 on Phoenix, the
entry bar to two decimals, its week change when it rose (see RATING-015), the caption "50 charts at, SG plates assumed"
and the level the bar takes at each of AAA, S, SS and SSS; with the board not full it MUST say "The board isn't full -
any top 50 gets you on it." and the board's row count out of its mix's 7000 or 1000. Beside the `Board` picker the page
MUST list the "entry cutlines" of every board the week holds - All, Singles, Doubles - each as its entry bar to two
decimals, or "not full", and its week change when it rose.

#### Scenario: a board short of its last place
- **GIVEN** the last sealed Phoenix 2 Singles board holds 5,480 rows
- **WHEN** a visitor picks `Singles` on What It Takes
- **THEN** the page says "The board isn't full - any top 50 gets you on it. (5480 / 7000)"
- **AND** the entry cutlines read Singles "not full"

#### Scenario: a full ranking with two names missing
- **GIVEN** the last sealed Phoenix 2 combined board holds 6,998 rows, the last of them at 13,002.00
- **WHEN** a visitor opens What It Takes with Phoenix 2 in view
- **THEN** the page leads with "To get on the board · #7000" and 13,002.00
- **AND** the entry cutlines read All 13,002.00

#### Scenario: Phoenix's shorter ranking
- **GIVEN** the last sealed Phoenix combined board holds 1,000 rows
- **WHEN** a visitor opens What It Takes with Phoenix in view
- **THEN** the page leads with "To get on the board · #1000"

### Requirement: RANKINGS-015 The ladder's two charts and its table
What It Takes MUST draw "Level required, by ranking tier", one line per grade across the tiers the board reaches, down
to #1, and "The entry bar over time", one line per grade across the sealed weeks in which the board was full, each
week's bar its entry bar (see RANKINGS-014), oldest first; a chart MUST be drawn only when one of its lines has two
points. On a screen under 700 pixels wide the tiers named under the first chart MUST be the first, the last and, between
them, #1000, #500, #100 and #10 alone. "The exact numbers" MUST list the tiers #7000, #1000, #500, #100, #10 and #1 the
board reaches, and every tier with `Full ladder` on, each as its rank, its cutline to two decimals, `▲` and its week
change when it rose (see RATING-015), and its level at AAA, S, SS and SSS, written with an `S` in front on the Singles
board, a `D` on the Doubles board, nothing on `All`, and "—" where no level reaches it, under "All equivalents assume SG
plates on all 50 - a dash means no single level clears it at that grade."

#### Scenario: the landmark rows
- **GIVEN** the last sealed Phoenix 2 combined board holds 7,000 rows
- **WHEN** a visitor reads "The exact numbers" with `Full ladder` off
- **THEN** it lists the tiers #7000, #1000, #500, #100, #10 and #1

#### Scenario: the ladder on a phone
- **GIVEN** the last sealed Phoenix 2 combined board holds 7,000 rows
- **WHEN** a visitor opens What It Takes on a screen 390 pixels wide
- **THEN** the tiers named under "Level required, by ranking tier" are #7000, #1000, #500, #100, #10 and #1

#### Scenario: the weeks before the ranking got deeper
- **GIVEN** the Phoenix 2 combined board was sealed with 1,000 rows one week and with 7,000 in each of the two after it
- **WHEN** a visitor reads "The entry bar over time"
- **THEN** it draws those two weeks, each from the value in 7,000th place
- **AND** the week of 1,000 rows is not on it

### Requirement: RANKINGS-016 `GET api/v2/official/what-it-takes`
The endpoint MUST take a required `mix` (see APICONV-003) and a `type` - `Singles` or `Doubles` read as that board, and
anything else, `CoOp` included, or none, as the combined board - and MUST answer from the official rows alone, as the
table says.

| Field | Value |
|---|---|
| `snapshotAt` | when the last sealed week was sealed; null, with `boardFull` false, `boardCount` 0 and every list empty, before the mix has one |
| `boardFull`, `boardCount` | whether the board is full, and its row count |
| `entry` | the tier of the mix's last place (see RANKINGS-014), null until the board is full |
| `tiers` | every tier the board reaches, down to #1, each `rank`, `value`, `weekDelta` and `levelForAAA`, `levelForS`, `levelForSS`, `levelForSSS` |
| `boards` | each board the week holds, in the order All, Singles, Doubles: `type`, `entryValue` (null until full), `weekDelta`, `boardFull` |
| `history` | the entry bar of every sealed week in which the board was full, oldest first: `at`, `value` and the four levels |

#### Scenario: an unfull board
- **GIVEN** the last sealed Phoenix 2 combined board holds 640 rows
- **WHEN** a tool calls `GET api/v2/official/what-it-takes?mix=Phoenix2`
- **THEN** `boardFull` is false, `boardCount` is 640 and `entry` is null
- **AND** `tiers` runs from #600 down to #1

### Requirement: RANKINGS-017 A new sealed week is read from the next request
Rankings, What It Takes and both endpoints MUST answer from a newly sealed week from the first request after it is
sealed.

#### Scenario: the week rolls over
- **GIVEN** a visitor read Phoenix 2's rankings before this week's import sealed
- **WHEN** they reload Rankings after the seal
- **THEN** the rankings are this week's, with last week's places as the earlier places

### Requirement: RANKINGS-018 Where a pool would place on an official PUMBILITY board
A PUMBILITY pool MUST be placed on an official PUMBILITY board by the official rows of that board in the mix's last
sealed week: its place MUST be one more than the number of those rows whose PUMBILITY is strictly higher, so a pool equal
to a row shares that row's better place, and a pool whose place falls past the board's last row MUST NOT be ranked on
it. A mix with no sealed week, or a week without that board or with no rows on it, MUST have no board to place a pool
on, and every placement MUST carry the time that week was sealed.

#### Scenario: a tie and a pool below the board
- **GIVEN** the last sealed combined board's rows hold 20,000.00, 19,500.00, 19,500.00 and 19,000.00
- **WHEN** pools of 19,500.00 and 18,000.00 are placed on it
- **THEN** the 19,500.00 pool places 2nd
- **AND** the 18,000.00 pool is not ranked

### Requirement: RANKINGS-019 Who a board player is
A row of an official board MUST belong to a PIU Scores account when its tag is linked to that account (see IMPMAP-005),
or otherwise when exactly one account's game tag matches the row's tag, spaces and letter case ignored; a tag two
accounts claim MUST belong to neither. Every row of one account MUST be one board player, carrying all of its board
ids, and every other row its own board player. A board player MUST be named by the tag of their row that publishes the highest
PUMBILITY and MUST be reported as their account only when that account is public; a private account's rows MUST read
as a board player with no account. A change to an account's link, game tag or public profile MUST show within five
minutes.

#### Scenario: a private account on the board
- **GIVEN** PlayerEight's private account is linked to the board tag `PLAYEREIGHT#5555`
- **WHEN** the board's players are read
- **THEN** `PLAYEREIGHT#5555` is a board player named by that tag
- **AND** no account is reported for it

### Requirement: RANKINGS-020 A board player's PUMBILITY pool, and the reads built on it
A board player's PUMBILITY pool MUST be read off the official PUMBILITY board the table names in the last sealed week.
A row of that board MUST count only when the mirror can rebuild it: the row's board player's official chart rows of the
board's chart types at level 10 and above, priced by Phoenix 2's formula at the plates RANKINGS-010 expects, a chart
worth nothing left out, their fifty best adding up to no more than 270 below what the row publishes, or to any amount
above it. A board player's pool MUST be the highest PUMBILITY published on their rows that count, and a board player
with none MUST NOT be read at all. The reads other features build on it MUST answer
as the second table says. A mix whose last sealed week lacks the board MUST have no board players for that pool, and a
mix with no sealed week MUST have no answer at all.

| A pool of | Read off |
|---|---|
| singles | the Singles PUMBILITY board |
| doubles | the Doubles PUMBILITY board |
| any other chart type, or singles and doubles together | the combined PUMBILITY board |

| Read | Answers with |
|---|---|
| the board players inside a window of pools, for a viewer | every board player whose pool sits inside the window, both ends included, never one that is the viewer's own account, public or private |
| the board players inside a band of pools | every board player no account claims, public or private, at or above the band's floor and under its ceiling |
| a board player's scores on charts | their highest official score on each chart across every row they own |

#### Scenario: a pool the mirror cannot rebuild
- **GIVEN** the Doubles board publishes 17,000.00 for BoardPlayerNine and their doubles rows rebuild to 16,650.00
- **WHEN** the board players inside a window from 16,500.00 to 17,500.00 are read
- **THEN** BoardPlayerNine is not among them

### Requirement: RANKINGS-021 Board players' priced charts, for Hardmode
The board players' priced charts that the week's Hardmode charts and Hardmode's Official Boards list (see BOARDS-013) read MUST be built from the official chart rows
of the mix's last sealed week as the table says. A board player's three full pools MUST be the fifty most valuable of
their charts, of their singles and of their doubles, each only where they hold fifty.

| From the mirrored chart boards | In the priced charts |
|---|---|
| a board player whose tag is linked to an account (see IMPMAP-005) | left out: the account counts through its own records |
| every other board player | one entry, by board player id |
| a player's rows on one chart | one row, at the highest score among them |
| a row's chart type and level | the chart's type and its level on the mix in the catalog |
| a row's chart type | singles and doubles kept; every other type dropped |
| a row's score | its value, as RANKINGS-010 prices it with the mix's own formula; a row worth nothing dropped |
| the order | most valuable first, ties by chart id |
| a supplemented row | never read |

#### Scenario: a linked board player
- **GIVEN** the board tag `PLAYERTEN#1000` is linked to PlayerTen's account and holds 70 singles rows
- **WHEN** the board players' priced charts are built
- **THEN** `PLAYERTEN#1000` is not among them
