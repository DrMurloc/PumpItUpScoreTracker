---
prefix: PLAYER
claims:
  routes: [/Player/{UserIdParam:guid}]
---
# Player page - one player's numbers and folders

## Purpose

`/Player/{id}` is the one page for looking at a player: their PUMBILITY, competitive levels and ratings, their
standing on the official boards when their account is linked to a board tag, their places on the PIU Scores
Leaderboards, how they play in numbers, how much of each Singles and Doubles folder they have passed, and links to
their sessions and Phoenix Recap. A signed-in player looking at someone else also gets the You vs comparison against
them. The page shows the mix in view, and hides the numbers a mix does not have rather than printing zeros. Only
viewers allowed to see the player see the page; who that is (see VISIBLE-002), the ratings themselves, the official
standing (see OPLAYER-007), the comparison (see H2H-001) and the Sessions and Phoenix Recap pages have their own
specs.

## Requirements

### Requirement: PLAYER-001 One page per player, on the mix in view
`/Player/{id}` MUST show the player its address names on the mix in view (see CURMIX-007), its sections in the order
of the table, each shown only as the table says. Until the player's numbers are read, the page MUST say
"Compiling this player's page." and the browser tab MUST read "Player"; once they are read, the tab MUST read the
player's name.

| Order | Section | Shown |
|---|---|---|
| 1 | the top card: the player's PUMBILITY, identity, competitive levels and rating tiles | always (see PLAYER-004, PLAYER-005) |
| 2 | `Official Boards` | for an account linked to a board tag, on a mix with official boards (see PLAYER-007) |
| 3 | `PIU Scores Boards` | for a player on one of the mix's boards (see PLAYER-015) |
| 4 | `In Numbers` | for a public player with a play on the mix (see NUMBERS-001), and on your own page on every mix that has numbers (see PLAYER-016) |
| 5 | `Folder Completion` | always (see PLAYER-009) |
| 6 | the You vs comparison | to a signed-in player looking at someone else (see PLAYER-012) |
| 7 | the `Sessions` and `Phoenix Recap` links | for a public player, or your own page (see PLAYER-014) |

#### Scenario: a page loads
- **GIVEN** PlayerOne is public, and a visitor's mix in view is Phoenix 2
- **WHEN** the visitor opens PlayerOne's player page
- **THEN** the page shows PlayerOne's Phoenix 2 numbers and folders
- **AND** the browser tab reads "PlayerOne"

### Requirement: PLAYER-002 Only a viewer who may see the player sees the page
The page MUST show a player only to a viewer allowed to see them (see VISIBLE-002). Any other viewer, and every
viewer of an address naming no player, MUST be sent to the home page `/` without being told which of the
two it was, and MUST NOT be shown any of the player's numbers.

#### Scenario: a private stranger
- **GIVEN** PlayerTwo's profile is private, and PlayerThree shares no community with PlayerTwo and does not hold them as a rival
- **WHEN** PlayerThree opens PlayerTwo's player page
- **THEN** PlayerThree is sent to `/`
- **AND** none of PlayerTwo's numbers are shown

#### Scenario: a private community member
- **GIVEN** PlayerTwo's profile is private, and PlayerThree shares the community Example Crew with them
- **WHEN** PlayerThree opens PlayerTwo's player page
- **THEN** the page shows PlayerTwo

### Requirement: PLAYER-003 The tags under the name say how you know the player
Under the player's name the page MUST show a `Rival` tag when the viewer holds the player as a rival, and one tag per
community the viewer shares with the player that lets them see each other (see VISIBLE-002), bearing that community's
own name; the tags MUST show whether or not the player is public, and a viewer with neither MUST see no tags.

#### Scenario: a rival in a shared community
- **GIVEN** PlayerFour holds PlayerFive as a rival, and both are members of Example Crew
- **WHEN** PlayerFour opens PlayerFive's player page
- **THEN** under PlayerFive's name are a `Rival` tag and an `Example Crew` tag

### Requirement: PLAYER-004 The top card names the player
The top card MUST show the avatar the player wears (see AVATAR-002), their name, their country under the name when
they have one set, and the tags (see PLAYER-003). The PUMBILITY number and the identity MUST sit on one row, and stack
one above the other on a screen as tall as it is wide or taller.

#### Scenario: a player with no country
- **GIVEN** PlayerSix has no country set
- **WHEN** a viewer opens PlayerSix's player page
- **THEN** the top card shows PlayerSix's avatar and name with no country line

### Requirement: PLAYER-005 What the top card shows on each mix
The top card MUST show, on each mix in view, only what the table marks; on XX and every older mix it MUST show the
player's identity alone, with no PUMBILITY, competitive levels or rating tiles.

| Mix in view | PUMBILITY | PUMBILITY level gem | Competitive levels | Rating tiles |
|---|---|---|---|---|
| Phoenix | yes | no | yes | yes |
| Phoenix 2 | yes | yes | yes | yes |
| Rise | yes | yes | yes | yes |
| Rise Arcade | yes | yes | yes | yes |
| XX and every older mix | no | no | no | no |

#### Scenario: an XX viewer
- **GIVEN** a viewer's mix in view is XX
- **WHEN** they open PlayerSeven's player page
- **THEN** the top card shows no PUMBILITY and no `Total Rating` tile
- **AND** `Folder Completion` is shown

#### Scenario: a Phoenix viewer
- **GIVEN** a viewer's mix in view is Phoenix
- **WHEN** they open PlayerSeven's player page
- **THEN** the top card shows PlayerSeven's PUMBILITY with no level gem beside it

### Requirement: PLAYER-006 How the top card's numbers read
Each number the top card shows MUST be the player's own on the mix in view, worked out as the ratings spec says and
written as the table says (see RATING-015), and the top card MUST NOT show the player's overall competitive level.
The level gem MUST be the PUMBILITY level the player's PUMBILITY reaches (see TITLE-005), and MUST be left out when
its picture cannot be loaded.

| Item | Label | What it is | Written |
|---|---|---|---|
| PUMBILITY | `PUMBILITY` | the player's combined PUMBILITY (see RATING-003) | a whole number with thousands separators |
| PUMBILITY level gem | none | the gem of the PUMBILITY level the PUMBILITY reaches | a picture |
| Singles competitive level | `S`, under `Competitive Level` | the player's Singles competitive level (see RATING-008) | two decimals |
| Doubles competitive level | `D`, or `HD` on Rise, under `Competitive Level` | the player's Doubles competitive level | two decimals |
| `Total Rating` tile | `Total Rating` | the player's Total Rating (see RATING-007) | a whole number with thousands separators |
| `Singles` tile | `Singles` | the player's Singles PUMBILITY | a whole number with thousands separators |
| `Doubles` tile | `Doubles` | the player's Doubles PUMBILITY | a whole number with thousands separators |
| `Highest Clear` tile | `Highest Clear` | the player's highest level (see RATING-007), 1 when there is none | `Lv {level}` |

#### Scenario: a Phoenix 2 top card
- **GIVEN** PlayerEight's Phoenix 2 PUMBILITY is 17,412.6, their Singles competitive level 21.63 and Doubles 22.05
- **WHEN** a viewer with Phoenix 2 in view opens PlayerEight's player page
- **THEN** the top card reads 17,413 PUMBILITY beside its level gem
- **AND** under `Competitive Level` it reads S 21.63 and D 22.05

### Requirement: PLAYER-007 The Official Boards card is for a linked account on a mix with official boards
On every mix but Phoenix and Phoenix 2, and for an account linked to no board tag on the mix in view whose official
standing can be read, the page MUST show no `Official Boards` card and no official numbers; for a public player
linked to such a tag on Phoenix or Phoenix 2, the page MUST show the card (see PLAYER-008). The linking (see
IMPMAP-005) and the standing (see OPLAYER-007) have their own specs.

#### Scenario: an unlinked account
- **GIVEN** PlayerNine has never linked a board tag on Phoenix 2
- **WHEN** a viewer with Phoenix 2 in view opens PlayerNine's player page
- **THEN** there is no `Official Boards` card

#### Scenario: a linked account on Rise
- **GIVEN** public PlayerTen's account is linked to a Phoenix 2 board tag, and a viewer's mix in view is Rise
- **WHEN** the viewer opens PlayerTen's player page
- **THEN** there is no `Official Boards` card

### Requirement: PLAYER-008 What the Official Boards card shows
The card MUST carry a chip reading "{count} Official Top {depth}s", the count being how many charts' official boards
the player's board tag is on, the depth 300 on Phoenix 2 and 100 on Phoenix, linking to the Official Leaderboards'
`Players` page for that tag; and the tiles in the table,
each only when the table says. The numbers MUST be the account's standing on the official boards (see
OPLAYER-007).

| Tile | Shows | Shown when |
|---|---|---|
| `PUMBILITY` | `#{place}` on the official PUMBILITY board | the tag is on that board |
| `Singles` | `#{place}` on the Singles board | the tag is on that board |
| `Doubles` | `#{place}` on the Doubles board | the tag is on that board |
| `CoOp` | `#{place}` on the CO-OP board | the tag is on that board |
| `Chart #1s` | how many charts the tag holds first place on | at least one |
| `Best chart placement` | `#{place}`, the tag's best place on any chart's board | the tag has a place on some chart |

#### Scenario: a linked Phoenix 2 account
- **GIVEN** public PlayerEleven's account is linked to the tag EXAMPLE, which is on 61 charts' official boards, 88th on the PUMBILITY board and on no CO-OP board
- **WHEN** a viewer with Phoenix 2 in view opens PlayerEleven's player page
- **THEN** the chip reads "61 Official Top 300s" and opens the `Players` page for EXAMPLE
- **AND** the `PUMBILITY` tile shows place 88, and there is no `CoOp` tile

### Requirement: PLAYER-009 Folder Completion draws a Singles graph and a Doubles graph
`Folder Completion` MUST draw two graphs, `Singles` then `Doubles`, each one column per Singles or Doubles folder (see
CATALOG-008) of the mix in view, in level order from lowest, labelled with its level, so a Doubles column holds the
mix's double, double performance and half-double charts at its level. Co-op folders and folders below level 6 MUST
NOT be drawn, and a level the mix holds no chart of that kind at MUST have no column.

#### Scenario: Rise's half-doubles
- **GIVEN** Rise holds half-double charts at level 18 and no other double type
- **WHEN** a viewer with Rise in view opens a player's page
- **THEN** the `Doubles` graph has a level 18 column holding those half-doubles

#### Scenario: a tablet held upright
- **GIVEN** the mix in view holds singles at levels 6 to 26 and doubles at levels 6 to 28
- **WHEN** a viewer opens a player's page on a screen 820 pixels wide
- **THEN** both graphs fit it whole, `Doubles` under `Singles`

#### Scenario: low folders
- **GIVEN** the mix in view holds singles at levels 1 to 26
- **WHEN** a viewer opens a player's page
- **THEN** the `Singles` graph's columns run from 6 to 26

### Requirement: PLAYER-010 What counts as a passed chart in a folder
A chart MUST count as passed in its folder when the player's record on it on the mix in view (see BEST-001) is not
broken, and MUST count at the letter grade the table says; any other chart in the folder MUST count as not passed.

| Mix in view | Passed when | At the grade |
|---|---|---|
| Phoenix, Phoenix 2, Rise and Rise Arcade | the record has a score and is not broken | the mix's letter for that score (see PSCALC-002) |
| XX and every older mix | the record is not broken | the letter recorded with it (see PSCALC-003) |

#### Scenario: a broken record
- **GIVEN** PlayerTwelve's only D20 record on Phoenix is 912,000, broken, in a folder of two charts
- **WHEN** a viewer opens PlayerTwelve's player page with Phoenix in view
- **THEN** the D20 column shows 0 of 2 charts passed

#### Scenario: an XX record
- **GIVEN** PlayerTwelve's XX record on an S18 is an S, not broken, and it is the only chart in the folder
- **WHEN** a viewer opens PlayerTwelve's player page with XX in view
- **THEN** the S18 column shows 1 of 1 charts passed, at S

### Requirement: PLAYER-011 How a folder's column is drawn
A column's height MUST be in proportion to its folder's chart count, on one scale shared by both graphs, with a
smallest height that keeps a one-chart folder visible. Its fill MUST be the folder bar (see FOLDER-006) standing
upright, with no tier ticks: one share per passed chart rising from the base, best grade lowest, each grade in its
color, the rest of the column grey, and a folder whose every chart is passed glowing in the color of its lowest
grade. Hovering a column MUST say "{passed} of {total} charts ({percent}%)", the percent rounded down to a whole
number.

#### Scenario: a folder's tooltip
- **GIVEN** PlayerThirteen has passed 25 of the 50 charts in a Phoenix 2 S20 folder, all at AA
- **WHEN** a viewer hovers the S20 column
- **THEN** it says "25 of 50 charts (50%)"
- **AND** the lower half of the column is copper and the upper half grey

#### Scenario: a rounded-down percent
- **GIVEN** PlayerThirteen has passed 2 of the 3 charts in a folder
- **WHEN** a viewer hovers that column
- **THEN** it says "2 of 3 charts (66%)"

### Requirement: PLAYER-012 A signed-in player sees You vs on someone else's page
The page MUST show the You vs comparison of the viewer's scores against the player's on the mix in view to a signed-in
player looking at someone else's page, and MUST NOT show it on a player's own page or to a visitor who is not signed in;
what the comparison holds is You vs's own (see H2H-001). Choosing a chart in it MUST open the chart details dialog (see
DETAILS-001).

#### Scenario: your own page
- **GIVEN** PlayerFourteen is signed in
- **WHEN** they open their own player page
- **THEN** there is no You vs comparison

#### Scenario: someone else's page
- **GIVEN** PlayerFourteen is signed in, and PlayerFifteen is public
- **WHEN** PlayerFourteen opens PlayerFifteen's player page
- **THEN** the You vs comparison of PlayerFourteen against PlayerFifteen is shown

### Requirement: PLAYER-013 You vs opens on the folder between your two levels
On Phoenix, Phoenix 2, Rise and Rise Arcade, the You vs comparison MUST open on one folder: Singles when the viewer's
and the player's Singles competitive levels are no further apart than their Doubles levels, Doubles otherwise, at the
level halfway between the two players' levels of that kind, rounded to the nearest whole level with a half going to
the even level, and kept between 1 and 29. On XX and every older mix it MUST open on `All Folders`. The viewer MUST be
able to step to another folder from there (see H2H-011).

| Viewer's level | Player's level | Opens on |
|---|---|---|
| 19.80 | 22.20 | 21 |
| 20.25 | 20.75 | 20 |
| 21.25 | 21.75 | 22 |
| 0 | 0 | 1 |

#### Scenario: the closer kind wins
- **GIVEN** PlayerSixteen's levels are S 19.8 and D 23.0, and PlayerSeventeen's are S 22.2 and D 18.0
- **WHEN** PlayerSixteen opens PlayerSeventeen's player page with Phoenix 2 in view
- **THEN** the comparison opens on the Singles 21 folder

### Requirement: PLAYER-014 Sessions and Phoenix Recap are linked for a public player or your own page
The page MUST link to the player's `Sessions` page when the player is public or the page is the viewer's own, and to
their `Phoenix Recap` too when, in addition, the mix in view is Phoenix, whether or not they hold a recap; a private
player seen through a rival or a shared community MUST get neither link, the two pages opening only for a public
player or their owner (see SESSION-001, RECAP-004).

#### Scenario: a private rival
- **GIVEN** PlayerEighteen's profile is private, and PlayerNineteen holds them as a rival
- **WHEN** PlayerNineteen opens PlayerEighteen's player page
- **THEN** there is no `Sessions` link and no `Phoenix Recap` link

#### Scenario: a public player on Phoenix 2
- **GIVEN** PlayerTwenty is public, and a visitor's mix in view is Phoenix 2
- **WHEN** the visitor opens PlayerTwenty's player page
- **THEN** there is a `Sessions` link and no `Phoenix Recap` link

### Requirement: PLAYER-015 PIU Scores Boards says where the player stands on each board
The card MUST show, for each board the overview lists for the mix in view (see BOARDS-020) that the player is on, a
tile with the board's name, the player's place as the viewer's own board numbers it (see BOARDS-003), and "of {n} ·
{figure}"; a tile MUST open its board. The card MUST carry "All boards →", which opens `/Leaderboards`. A player on no
board, and every mix without PUMBILITY, MUST have no card.

#### Scenario: a player who never passed a co-op
- **GIVEN** PlayerTwentyOne is on every Phoenix 2 board but CO-OP
- **WHEN** a visitor with Phoenix 2 in view opens their player page
- **THEN** the card has a tile for each board but CO-OP

### Requirement: PLAYER-016 In Numbers tells how the player plays
The card MUST show the player's numbers on the mix in view, each with its sign (see NUMBERS-012) and "#{place} of {n}"
on its board, or "Not on it yet" when it is zero, and opening it (see NUMBERS-011), then the charts and the day of
NUMBERS-015: Arrows Pressed, Time Played and Plays first and largest, each over the line the table gives, then the
mix's other numbers but Most Tries, which MUST stand with its chart among the facts. A chart MUST open the chart
details dialog (see DETAILS-001), and the day the player's Sessions page. A signed-in viewer on someone else's page
MUST read their own figure beside each number, as "you {figure}". The card MUST carry "How it's counted →".

| Number | The line under it |
|---|---|
| Arrows Pressed | "≈ {n} of them steps, the rest hold ticks" (see NUMBERS-006) |
| Time Played | "about {time} each day played" |
| Plays | "{n} ended in a stage break" on a mix with an official site, "about {n} each day played" on Rise and Rise Arcade |

#### Scenario: a private rival
- **GIVEN** PlayerTwentyTwo's profile is private, and PlayerTwentyThree holds them as a rival
- **WHEN** PlayerTwentyThree opens PlayerTwentyTwo's player page
- **THEN** there is no `In Numbers` card

#### Scenario: beside your own
- **GIVEN** PlayerTwentyFour is signed in with 1,204 plays, and public PlayerTwentyFive has 2,427
- **WHEN** PlayerTwentyFour opens PlayerTwentyFive's player page
- **THEN** Plays reads "2,427+" with "you 1,204"

### Requirement: PLAYER-017 Your own In Numbers says what fills it
On the viewer's own page the card MUST end with the line the table gives, its {n} and {m} counted as NUMBERS-012
counts them. With no play there, the card MUST show only the numbers that are exact (see NUMBERS-012) and the line.

| Mix | With a play there | With none |
|---|---|---|
| with an official site | "{n} of your {m} plays came with judgments. Import at least every 50 plays so none are missed." | "Import your scores to start counting.", with a link to Import Scores |
| Rise, Rise Arcade | "Counted while the PIU Scores Watcher was open." | "The PIU Scores Watcher fills this in while you play.", with a link to Community Tools |

#### Scenario: a new Rise player
- **GIVEN** PlayerTwentySix has typed scores on Rise and no play there
- **WHEN** they open their own player page with Rise in view
- **THEN** the card reads "The PIU Scores Watcher fills this in while you play."
