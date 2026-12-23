---
prefix: OPLAYER
claims:
  routes: [/OfficialLeaderboards/Players]
  api: ["GET api/v2/official/players/{gameTag}", "GET api/v2/official/charts/{chartId:guid}/board"]
---
# Official players and chart boards - a board player's standing and a chart's board

## Purpose

PIU Scores keeps a weekly mirror of the official PIU site's boards for the mixes that have them, Phoenix and Phoenix 2.
A **board player** is a player those boards list, named by their **board tag** (`TAG#1234`); a board tag is linked to
a PIU Scores account when that account's official import or the supplemented roll-up links it (see IMPMAP-005). The
Official Leaderboards' `Players` page opens any board player's week: their PUMBILITY and its rank, the chart boards
they are on, their Top 50 and every chart board placement. A chart's own mirrored board is read by the chart
leaderboard's Official board, and both reads are open to tools through the v2 API. This spec also holds the rules
other features read from the mirror: how a board tag is spelled and shown, which board players a search finds, where
a score would place on a chart's board, and an account's standing on the boards. Anyone may read all of it without
signing in. The official site's own behavior is not described here; which week the mirror holds (see SWEEP-011), the
section's header and tabs (see OFFICIAL-001), the PIU Scores Supplemented reading (see SUPPL-002), a board player's
Top 50 (see RANKINGS-008) and the price the mirror puts on a board row (see RANKINGS-010) have their own specs.

## Requirements

### Requirement: OPLAYER-001 Every read here answers from the latest sealed week
Every read this spec describes MUST answer from the mix's latest sealed week of the official boards (see SWEEP-011),
and a chart's official board and a score's estimated place MUST carry the time that week was sealed. A mix with no
sealed week MUST answer as the table says.

| Read | With no sealed week |
|---|---|
| a chart's official board (see OPLAYER-005) | none: 404 on v2 (see OPLAYER-018) |
| a board player's profile (see OPLAYER-008) | none: "No board history for that tag." on the page, 404 on v2 |
| the names `Players` offers (see OPLAYER-009), and the board players a search finds (see OPLAYER-004) | none |
| a score's estimated place (see OPLAYER-006) | none |
| an account's standing (see OPLAYER-007) | none |

#### Scenario: a week still running
- **GIVEN** the Phoenix 2 boards' week sealed on 2026-11-22, and the run of 2026-11-29 is still reading the boards
- **WHEN** a tool reads the official board of an S21 on Phoenix 2
- **THEN** the rows are the ones sealed on 2026-11-22, dated by that seal

### Requirement: OPLAYER-002 A board tag is kept without its spaces and shown by its name
A board tag MUST be kept with every space removed, and MUST be read the same way wherever a board player is looked up
by tag - a `Players` link, the v2 profile, naming a rival - so that `TAG #1234` and `TAG#1234` name the same board
player; a search (see OPLAYER-004, OPLAYER-009) matches the typed text as it stands. The surfaces in the table MUST
show a board player as the table says, the name being the part of the tag before its first `#`; a tag with no `#`,
or one that starts with `#`, MUST be printed whole.

| Where | Shows |
|---|---|
| a player chip on This Week, Rankings and the Hardmode board | the name, with the full tag as the name's tooltip |
| This Week's debuts, the player a new number one dethroned, and the weekly Discord digest | the name alone |
| the board player's own header on `Players` (see OPLAYER-010), the names `Players` offers, the board tag picker on `/Rivals` (see RIVAL-006) and a chart's Official board (see CHARTLB-011) | the full tag |
| site search's `Board players` rows | the name, with the `#` and digits beside it (see SEARCH-009) |

#### Scenario: a spaced tag in a link
- **GIVEN** the board player BOARDONE#1234 is on the Phoenix 2 boards
- **WHEN** a visitor opens `/OfficialLeaderboards/Players?player=BOARDONE%20%231234` with Phoenix 2 in view
- **THEN** the page shows BOARDONE#1234's profile

#### Scenario: a name in a list
- **GIVEN** the board player BOARDONE#1234 is on the Phoenix 2 PUMBILITY board
- **WHEN** a visitor reads the Official Leaderboards' rankings on Phoenix 2
- **THEN** the row reads BOARDONE, with BOARDONE#1234 as its tooltip

### Requirement: OPLAYER-003 A known tag stays known after it leaves the boards
A board tag MUST be known on a mix from the first time the weekly import reads it (see SWEEP-010), an official import
links it (see IMPMAP-005) or a roll-up gives it a board tag (see SUPPL-006), and MUST stay known after it drops off
every board, until a merge of a renamed tag removes it (see RENAME-008). A known tag MUST be read as the table says,
and a tag the mix does not know MUST read as no board player.

| Read | Takes |
|---|---|
| a `Players` link and the v2 profile (see OPLAYER-008, OPLAYER-017) | any known tag |
| an account's standing (see OPLAYER-007) | the account's linked tag |
| naming a rival by board tag (see RIVAL-007) | any known tag, with whether it holds a row on the latest sealed week's boards |
| a search (see OPLAYER-004) and the names `Players` offers (see OPLAYER-009) | only tags with a row on the latest sealed week's boards |

#### Scenario: a tag that left the boards
- **GIVEN** the board player GHOSTTWO#77 was on the Phoenix 2 boards in October and is on none of them this week
- **WHEN** a visitor opens `/OfficialLeaderboards/Players?player=GHOSTTWO%2377` with Phoenix 2 in view
- **THEN** the page shows GHOSTTWO#77's header with 0 chart boards and no placements

### Requirement: OPLAYER-004 Which board players a search finds
A search for board players - site search's `Board players` section and the board tag picker on `/Rivals` - MUST find
the board tags of the mix in view that hold a row on any board of the latest sealed week, a PIU Scores Supplemented
row included, whose tag contains the typed text anywhere. It MUST list them exact tag first, then tags that start with
the text, then the rest, alphabetically within each, up to the number the searching page asks for. A blank search
MUST find nobody.

#### Scenario: an exact tag comes first
- **GIVEN** the latest sealed Phoenix 2 week holds the tags ABE#1, BOB#2 and B
- **WHEN** a visitor's search for board players with Phoenix 2 in view is "B"
- **THEN** the board players found are B, BOB#2 and ABE#1, in that order

#### Scenario: a departed tag is not found
- **GIVEN** the tag ALISTAIR#5 was on the Phoenix 2 boards last month and is on none this week
- **WHEN** a visitor searches for "ALI" with Phoenix 2 in view
- **THEN** ALISTAIR#5 is not found

### Requirement: OPLAYER-005 A chart's official board
A chart's official board on a mix MUST be the mirror's board of that chart on that mix in the latest sealed week, its
rows in place order and each row as the table says. A chart the mirror holds no board for on the mix MUST have no
official board, and a chart whose board holds no rows that week MUST have an empty one. In the PIU Scores Supplemented
reading the board MUST carry the rows that reading adds, each marked as one and ranked among the board's rows (see
SUPPL-007); in the official reading it MUST carry the official rows alone.

| A mirrored row's | Read as |
|---|---|
| place | its place |
| board tag | the row's board player, with the avatar the mirror holds for them |
| score | the row's score |
| linked account | a board player linked to a public account is shown as that account (see CHARTLB-010); never answered on v2 (see OPLAYER-019) |

#### Scenario: a chart's board in place order
- **GIVEN** the latest sealed Phoenix 2 week holds three rows on a D24's board: BOARDTWO#5678 at 998,000 in 1st, BOARDONE#1234 at 995,000 in 2nd and BOARDSIX#2 at 991,000 in 3rd
- **WHEN** a tool reads that chart's official board on Phoenix 2
- **THEN** it holds BOARDTWO#5678, BOARDONE#1234 and BOARDSIX#2 in that order, dated by that week

### Requirement: OPLAYER-006 Where a score would place on a chart's official board
Given a player's scores on charts of a mix, the estimate of where each would place MUST be worked out against the
chart's official board in the official reading (see OPLAYER-005): one more than the number of the board's rows scoring
higher, leaving out the board player linked to that player's account (the one IMPMAP-005 shows as the account's). A
chart with no official board, or with an empty one, MUST get no estimate, and so MUST a score whose place would fall
below the board's last row. An estimate MUST carry the place, the board's depth (its number of rows) and the time the
week it was measured against was sealed; the session highlights read it (see HILITE-010),
and the session card prints it (see CARD-012).

#### Scenario: a score between two rows
- **GIVEN** a D24's official board on Phoenix 2 holds 300 rows, 86 of them above 991,000, and PlayerTen's account is linked to none of them
- **WHEN** PlayerTen's 991,000 on it is estimated
- **THEN** the estimate is 87th of 300, dated by that week

#### Scenario: a score below the last row
- **GIVEN** a D24's official board on Phoenix 2 holds 300 rows, every one above 950,000
- **WHEN** PlayerTen's 950,000 on it is estimated
- **THEN** there is no estimate for that chart

#### Scenario: the player's own row is not competition
- **GIVEN** PlayerTen's account is linked to BOARDTEN#10, whose row on a D24's board is 1st at 999,000, and the board's 2nd row is 990,000
- **WHEN** PlayerTen's 995,000 on it is estimated
- **THEN** the estimate is 1st

### Requirement: OPLAYER-007 An account's standing on the official boards
An account's standing on a mix MUST be read for the board tag linked to it on that mix (the one IMPMAP-005 shows as
the account's), in the official reading, and MUST hold what the table gives; the Player page's Official Boards card
reads it (see PLAYER-008). An account with no linked tag on the mix MUST have no standing.

| Part | Is |
|---|---|
| tag | the linked board tag |
| PUMBILITY place | the tag's place on the combined PUMBILITY board, none when it is not on it |
| Singles and Doubles places | the tag's place on that board, none when the week holds no such board or the tag is not on it |
| CO-OP place | the tag's place on the CO-OP board the mirror works out from the co-op chart boards (see RANKINGS-005), none when it is not on it |
| chart boards | how many chart boards the tag is on |
| chart #1s | how many chart boards the tag holds first place on |
| best chart place | the tag's best place on any chart board, none when it is on none |

#### Scenario: a linked account on no chart board
- **GIVEN** PlayerEleven's account is linked to EXAMPLE#11, which is 412th on the combined Phoenix 2 PUMBILITY board and on no chart board this week
- **WHEN** PlayerEleven's standing on Phoenix 2 is read
- **THEN** its PUMBILITY place is 412, its chart boards 0 and it has no best chart place

### Requirement: OPLAYER-008 A board player's profile
A board player's profile on a mix MUST be read for any known tag (see OPLAYER-003), in the reading the caller asks for,
and MUST hold what the table gives; a tag not known on the mix MUST have no profile. In the PIU Scores Supplemented
reading every part MUST count the rows that reading adds (see SUPPL-002).

| Part | Is |
|---|---|
| player | the board tag and its avatar |
| PUMBILITY and its rank | the tag's value and place on the combined PUMBILITY board this week, none when it is not on it |
| rank change | the earlier place, worked out as a ranking row's is (see RANKINGS-004), less the place this week; none when either week has no place to read |
| chart boards | how many chart boards the tag is on this week, co-op and performance charts included |
| chart board #1s, top tens, best place | how many of those boards it is 1st on, how many in the top 10, and its best place, 0 when it is on none |
| placements | each chart board row, best place first, a tie in place by higher score; each with its place, its place last week less this week (none when it was not on that chart's board last week), the score and the row's price (see RANKINGS-010; a co-op row's, RANKINGS-005) |
| history | one point per sealed week the tag holds a row in, oldest first: the PUMBILITY value and place that week, none when it was not on the board, and how many chart boards it was on |
| pools | for the combined board, and for the Singles and Doubles boards where the week holds them: the tag's published value, and whether the mirror holds its whole fifty (see RANKINGS-009) |
| playstyle archetype | worked out from the fifty best-priced singles and doubles rows (see RATING-014) |

#### Scenario: a player who climbed
- **GIVEN** BOARDONE#1234 was 120th on the combined Phoenix 2 PUMBILITY board last week and is 105th this week
- **WHEN** their profile on Phoenix 2 is read
- **THEN** the rank change is 15

#### Scenario: a debut on the PUMBILITY board
- **GIVEN** last week's combined Phoenix 2 PUMBILITY board held 7,000 rows without BOARDNEW#3, who is 900th this week
- **WHEN** their profile on Phoenix 2 is read
- **THEN** the rank change is 6101

#### Scenario: a debut below where last week's board ended
- **GIVEN** last week's combined Phoenix 2 PUMBILITY board held 1,000 rows without BOARDDEEP#4, who is 4,473rd this week
- **WHEN** their profile on Phoenix 2 is read
- **THEN** there is no rank change

### Requirement: OPLAYER-009 Who the Players page opens on, and the player search
`/OfficialLeaderboards/Players` MUST open on the tag its `player` parameter names; with none, on the tag linked to a
signed-in viewer's account on the mix, and otherwise on the 1st player of the combined PUMBILITY ranking in the reading
the switch names (see SUPPL-001). A player picked MUST be written into the address's `player` parameter without
reloading the page, and a newly picked player MUST open on the `All` Top 50 (see OPLAYER-012). The search box, "Search
any board player", MUST offer the tags with a row on the latest sealed week's boards in the reading the switch names,
alphabetically, matching the typed text anywhere in the tag in any letter case, and showing up to 15.

| State | The page reads |
|---|---|
| nobody picked | "Pick a player to see their boards, history, and PUMBILITY over time - departed tags stay searchable." |
| a picked tag with no profile (see OPLAYER-008) | "No board history for that tag." |
| a picked tag with a profile | the profile (see OPLAYER-010 to OPLAYER-015) |

#### Scenario: a signed-in player with a linked tag
- **GIVEN** PlayerOne's account is linked to the Phoenix 2 tag PLAYERONE#1
- **WHEN** PlayerOne opens `/OfficialLeaderboards/Players` with Phoenix 2 in view and no `player` parameter
- **THEN** the page shows PLAYERONE#1's profile

#### Scenario: a visitor with no link
- **GIVEN** a visitor who is not signed in, and BOARDTOP#9 is 1st on the combined Phoenix 2 PUMBILITY ranking
- **WHEN** they open `/OfficialLeaderboards/Players` with Phoenix 2 in view and no `player` parameter
- **THEN** the page shows BOARDTOP#9's profile
- **AND** the address reads `?player=BOARDTOP%239`

### Requirement: OPLAYER-010 The profile's header and tiles
A profile MUST open with the board player's avatar (the site's default avatar where the mirror holds none) and full
board tag, the mark "Linked to a site account" where the tag is linked to a public account, the `PIU Scores` chip
where SUPPL-004 gives one, the playstyle archetype where there is one, and the four tiles below.

| Tile | Shows |
|---|---|
| `PUMBILITY` | the PUMBILITY value to two decimals, or "—"; where it has a place, "rank #{place}" under it, with the rank change as ▲ and the places gained or ▼ and the places lost, nothing when the change is none or 0 |
| `chart boards` | the number of chart boards |
| `Chart Board #1s` | the number of chart boards held at 1st |
| `Best place` | "#{place}", or "—" when on no chart board, with "{n} in the top ten" under it |

#### Scenario: a climber's tile
- **GIVEN** BOARDONE#1234's Phoenix 2 PUMBILITY is 17,903.4, 8th, up 3 places on last week
- **WHEN** a visitor opens their profile on `Players`
- **THEN** the `PUMBILITY` tile reads 17,903.40 with "rank #8" and ▲3

### Requirement: OPLAYER-011 PUMBILITY over time
Where a profile's history holds a PUMBILITY value in more than one week, the page MUST show two line charts, "PUMBILITY
over time" and "PUMBILITY rank - lower is better", one point per such week labelled by its month and day, the rank
chart with its scale turned over so a better place sits higher; with one such week or none it MUST show neither.

#### Scenario: a first week on the board
- **GIVEN** BOARDNEW#3 has been on the combined Phoenix 2 PUMBILITY board in one sealed week only
- **WHEN** a visitor opens their profile on `Players`
- **THEN** neither chart is shown

### Requirement: OPLAYER-012 The Top 50 on Players
A profile MUST show the board player's `Top 50` (see RANKINGS-008), always open, only for a board player with a
singles or doubles chart board row on a chart the mix's catalog holds. A `Board` select of `All`, `Singles` and
`Doubles` MUST be offered only where the week holds a Singles or Doubles PUMBILITY board in the reading shown, `All`
holding singles and doubles together, and a board the player holds no catalog chart on MUST be offered greyed out.

#### Scenario: a mix with one PUMBILITY board
- **GIVEN** the latest sealed Phoenix week holds only the combined PUMBILITY board, and BOARDOLD#4 holds an S24 board row
- **WHEN** a visitor opens their profile on `Players` with Phoenix in view
- **THEN** the Top 50 shows that chart and there is no `Board` select

#### Scenario: only co-op rows
- **GIVEN** BOARDCOOP#8's only board rows on Phoenix 2 are on co-op charts
- **WHEN** a visitor opens their profile on `Players`
- **THEN** there is no Top 50, and their co-op placements still list

### Requirement: OPLAYER-013 The Top 50 says which pool it may be missing charts from
Under the Top 50, `Players` MUST say whether the list may be missing charts as RANKINGS-009 says, judged for the pool of
the board the `Board` select names: the combined pool on `All`, and the Singles or Doubles pool on those.

#### Scenario: a short Singles pool
- **GIVEN** BOARDONE#1234's published Phoenix 2 Singles value is 9,400.00, the fifty rebuilt from their 31 mirrored singles rows comes to 8,800, and their combined pool is held whole
- **WHEN** a visitor picks `Singles` in the `Board` select
- **THEN** under the cards it reads "Only 31 of this player's charts are on the chart boards, so this list may be missing some of their best."

### Requirement: OPLAYER-014 The chart board placements
A profile MUST list its placements under "Chart board placements · {chart boards}", 25 to a page, each row with the
columns the table gives, and MUST let a reader sort by any column. A chart the catalog does not hold MUST keep its row
with an empty `Chart` cell. Choosing a chart in the list or the Top 50 MUST open its Chart Details on the Official
board (see DETAILS-010).

| Column | Shows | Sorts by |
|---|---|---|
| `Place` | "#{place}" | place |
| `Δ` | ▲ and the places gained, ▼ and the places lost, "—" when unchanged, nothing when not on that chart's board last week | the change |
| `Chart` | the difficulty bubble, the song's jacket and the song's name | song name |
| `Score` | the score | score |
| `Letter Grade` | the letter grade the score earns on the mix (see PSCALC-002) | score |

#### Scenario: a chart that held its place
- **GIVEN** BOARDONE#1234 is 4th on a D24's board this week and was 4th last week
- **WHEN** a visitor reads their placements
- **THEN** the D24's row reads "#4" with "—" under `Δ`

### Requirement: OPLAYER-015 Narrowing the placements to a song or a folder
The placements MUST narrow to the rows whose song name contains the text in "Find a song", in any letter case, and to
one folder picked from the folder picker, which MUST grey out every folder below level 20 but no co-op folder, since no
lower chart has an official board; a row whose chart the catalog does not hold MUST drop out while either narrows the
list. Clearing the folder MUST show every folder again.

#### Scenario: both of a song's charts
- **GIVEN** BOARDONE#1234 holds placements on an S22 and a D23 of the same song
- **WHEN** a visitor types part of the song's name in any letter case into "Find a song"
- **THEN** both rows remain

### Requirement: OPLAYER-016 The Supplemented switch re-reads the same player
Where the viewer turns the `PIU Scores Supplemented` switch (see SUPPL-001), `Players` MUST read the names it offers
and the open profile again in the reading the switch names and MUST stay on the same player, and a `Board` choice that
the new reading leaves without charts MUST return to `All`. How the reading's rows are marked is SUPPL-004's.

#### Scenario: turning the switch on
- **GIVEN** a visitor has BOARDONE#1234's profile open with PIU Scores Supplemented off
- **WHEN** they turn PIU Scores Supplemented on
- **THEN** BOARDONE#1234's profile is shown again in the supplemented reading

#### Scenario: a board the official reading leaves empty
- **GIVEN** BOARDONE#1234 holds official doubles rows and only supplemented singles rows on Phoenix 2, and a visitor has their profile open with the switch on and `Singles` picked
- **WHEN** they turn PIU Scores Supplemented off
- **THEN** the `Board` select reads `All`

### Requirement: OPLAYER-017 `GET api/v2/official/players/{gameTag}`
`GET api/v2/official/players/{gameTag}` MUST answer with the profile (see OPLAYER-008) of the tag in its path on the
`mix` it names (see APICONV-003), in the reading `supplemented` names (see SUPPL-012), to either credential (see
APIAUTH-001) within the v2 rate limit (see APIAUTH-008). It MUST check the `mix` before the tag, and a tag with no
profile on the mix MUST be refused 404 with the detail "No official player with that tag in this mix.". The answer
MUST hold the fields in the table, and no pools.

| Field | Holds |
|---|---|
| `player` | `playerId`, PIU Scores' own number for that board player on the mix, which a merge of a renamed tag retires (see RENAME-008); `gameTag`, the full board tag; `avatarUrl`, or null; `isSupplemented` |
| `playerType` | the playstyle archetype, or null |
| `pumbility`, `pumbilityRank`, `pumbilityRankDelta` | the PUMBILITY value, place and rank change, each null when none |
| `pumbilityIsSupplemented` | whether the value comes from a PIU Scores row; false when there is no value |
| `boardsInTop`, `numberOnes`, `bestPlace`, `topTens` | the counts and best place, `bestPlace` 0 when on no chart board |
| `history` | `at`, `pumbility`, `pumbilityRank` and `boardsInTop` per week, oldest first |
| `placements` | `chartId`, `place`, `placeDelta`, `score`, `computedRating` and `isSupplemented` per row, best place first |

#### Scenario: an unknown tag
- **GIVEN** the mirror knows no tag NOBODY#0 on Phoenix 2
- **WHEN** a tool calls `GET api/v2/official/players/NOBODY%230?mix=Phoenix2`
- **THEN** the answer is 404 with the detail "No official player with that tag in this mix."

#### Scenario: the mix is checked first
- **GIVEN** the mirror knows no tag NOBODY#0 on any mix
- **WHEN** a tool calls `GET api/v2/official/players/NOBODY%230` with no `mix`
- **THEN** the answer is 400, `mix-required`

### Requirement: OPLAYER-018 `GET api/v2/official/charts/{chartId}/board`
`GET api/v2/official/charts/{chartId}/board` MUST answer with the chart's official board (see OPLAYER-005) on the `mix`
it names, in the reading `supplemented` names (see SUPPL-012), to the same callers as OPLAYER-017, as `asOf`, the time
the week was sealed, and `data`, one entry per row with its `place`, `player` (as OPLAYER-017 gives it) and `score`. It
MUST check the `mix` first, and a chart with no official board on the mix MUST be refused 404 with the detail "No
official board is mirrored for that chart.". A chart whose board holds no rows that week MUST answer with an empty
`data`.

#### Scenario: a chart with no board
- **GIVEN** the mirror holds no official board for an S8 on Phoenix 2
- **WHEN** a tool calls `GET api/v2/official/charts/{chartId}/board?mix=Phoenix2` for it
- **THEN** the answer is 404 with the detail "No official board is mirrored for that chart."

### Requirement: OPLAYER-019 The official reads never name a PIU Scores account
No answer from `api/v2/official/*` MUST carry a PIU Scores account's id: a board player is named by its board tag and
PIU Scores' own number for that board player alone, linked or not.

#### Scenario: a linked board player on v2
- **GIVEN** PlayerOne's account is linked to the Phoenix 2 tag PLAYERONE#1
- **WHEN** a tool reads PLAYERONE#1's profile through `GET api/v2/official/players/{gameTag}`
- **THEN** the answer names PLAYERONE#1 by `playerId` and `gameTag` and carries no PIU Scores account id
