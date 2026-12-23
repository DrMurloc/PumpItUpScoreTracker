---
prefix: CBOARD
claims:
  routes: [/Community/Leaderboard]
---
# Community leaderboard - a community's rankings

## Purpose

Every community but World has a leaderboard page, the one its directory card's "Rankings" button opens; World, which
is everyone public, is ranked on the PIU Scores Leaderboards (see BOARDS-001). It ranks the community's members on the
mix in view, from the site's own scores: on a Phoenix-scored mix a Combined, a Singles, a Doubles and, where the mix
has co-ops, a CoOp board, each on the rating the game would rank it by, and on a legacy mix one board on net score,
the way the old arcade boards added scores up. A row opens onto the player's top charts, a player community lists the
members who have no scores on the mix yet, and a country community can show or hide its regional guests. Who may open
a community's rankings is the communities spec's (see CMTY-006); the ratings the boards read are the ratings spec's,
and how a rating is colored the themes spec's.

## Requirements

### Requirement: CBOARD-001 The page names its community in the address
World's address MUST send its viewer to the PIU Scores Leaderboards' Rankings (see BOARDS-004), where everyone public
is ranked. For every other community the page MUST open at `/Community/Leaderboard?CommunityName=<the community's
name>`, with "Communities" as its title, and MUST show a trail of "Communities", which opens `/Communities`, then the
community's name, and under it the name as the heading with "{0} members". A name no community has, and a community
the viewer may not read (see CMTY-006), MUST fail as a failure inside the live connection does (see PAGE-008). The
count MUST be the one the table gives.

| Community | "{0} members" counts |
|---|---|
| every community players create | the members on its member list as the viewer may read it (see CMTY-006), banned members left out |
| a country community | the players its board can rank on the mix in view (see CBOARD-004), whether or not "Show Regional Guests" is on |

#### Scenario: a club with a banned member
- **GIVEN** Example Crew is Public, and its members are PlayerOne and PlayerTwo, both public, and PlayerThree, who is banned
- **WHEN** a visitor opens `/Community/Leaderboard?CommunityName=Example%20Crew`
- **THEN** the heading reads "Example Crew" with "2 members"

#### Scenario: World's old address
- **GIVEN** a visitor follows an old link to `/Community/Leaderboard?CommunityName=World`
- **WHEN** the page opens
- **THEN** they are on `/Leaderboards/Rankings`

### Requirement: CBOARD-002 The creator and admins get Manage
A signed-in player who is the community's creator or one of its admins MUST find a "Manage" button beside the
heading, which opens `/Community/Members?CommunityName=<the community's name>`, and every other viewer MUST NOT.

#### Scenario: a plain member
- **GIVEN** PlayerFour is a member of Example Crew, neither its creator nor an admin
- **WHEN** they open Example Crew's leaderboard
- **THEN** no "Manage" button is shown

### Requirement: CBOARD-003 The boards of each mix, and what each ranks on
The page MUST rank on the mix in view (see CURMIX-005). On a Phoenix-scored mix (Phoenix, Phoenix 2, Rise and Rise
Arcade) it MUST offer the buttons "Combined", "Singles", "Doubles" and, on a mix with co-op charts (Phoenix and
Phoenix 2), "CoOp", open on Combined, and show one board at a time; on a legacy mix (see CATALOG-002) it MUST show one
board and no buttons. Each board MUST rank its players highest first on the figure the table gives, and players who
tie MUST still take consecutive places, in no order the page sets.

| Board | Ranks on (see RATING-001) | Then, on a tie |
|---|---|---|
| Combined | PUMBILITY | - |
| Singles | Singles PUMBILITY | - |
| Doubles | Doubles PUMBILITY | - |
| CoOp | CO-OP Rating (see RATING-006) | - |
| the one board of a legacy mix | net score (see CBOARD-007) | the most SSS passes |

#### Scenario: the Singles board
- **GIVEN** on Phoenix 2, the mix in view, PlayerFive's PUMBILITY is 16,100 and Singles PUMBILITY 14,200, and PlayerSix's are 15,900 and 15,050
- **WHEN** a visitor presses "Singles" on their community's leaderboard
- **THEN** PlayerSix is placed 1 and PlayerFive 2

#### Scenario: an XX board
- **GIVEN** XX is the mix in view
- **WHEN** a visitor opens Example Crew's leaderboard
- **THEN** no "Combined", "Singles", "Doubles" or "CoOp" button is shown
- **AND** the members are ranked on net score

#### Scenario: a Rise board
- **GIVEN** Rise is the mix in view
- **WHEN** a visitor opens Example Crew's leaderboard
- **THEN** "Combined", "Singles" and "Doubles" are shown, and no "CoOp"

### Requirement: CBOARD-004 Who a board ranks
A board MUST rank the community's members who hold a row of ratings on the mix in view (see RATING-001), or, on a
legacy mix, at least one record on it, leaving out the members CBOARD-009 lists and, on a country community, the
regional guests CBOARD-010 hides. The board MUST read the ratings as they stand when the page loads,
so a score shows there once the ratings have been worked out again (see RATING-002) and the page is loaded again.

#### Scenario: a member who never played the mix
- **GIVEN** PlayerSeven, a public member of Example Crew, holds Phoenix ratings and no record on Phoenix 2
- **WHEN** a visitor whose mix in view is Phoenix 2 opens Example Crew's leaderboard
- **THEN** PlayerSeven has no row on the board

### Requirement: CBOARD-005 What a row shows
Each row MUST show, in columns under a header row the board shows only when it has a row, the figures the table
gives for its board; the PUMBILITY and the CO-OP Rating MUST be written as RATING-015 says for a community's
leaderboard and colored as THEME-008 says, and a figure the page holds nothing for MUST read "—".

| Header | On Combined, Singles and Doubles | On CoOp | On a legacy mix |
|---|---|---|---|
| "#" | the place | the place | the place |
| "Player" | the avatar and name, which open `/Player/{id}`, and the "Phoenix Recap" button as RECAP-022 says | the same | the same |
| "Playstyle" | the playstyle archetype, as RATING-014 says | the same | the same |
| "Charts" | how many different charts the player's play history holds on the mix | the same | the same |
| "Comp Lv", on CoOp "Completion" | the board's competitive level (see RATING-008), to two decimals: the competitive level on Combined, the Singles competitive level on Singles, the Doubles competitive level on Doubles | the co-op completion (see CBOARD-006) | the passes at SSS, SS, S and A, as "SSS / SS / S / A", under the heading "Comp Lv" |
| "PUMBILITY", "CO-OP Rating" or "Net Score" | the PUMBILITY of the board | the CO-OP Rating | the net score (see CBOARD-007) |

#### Scenario: a Combined row
- **GIVEN** on Phoenix, PlayerEight's PUMBILITY is 12,867.40, their competitive level 20.6, and their play history holds 42 charts
- **WHEN** a visitor opens their community's leaderboard
- **THEN** PlayerEight's row reads 42, 20.60 and 12,867

### Requirement: CBOARD-006 Co-op completion pools every player count
A player's co-op completion MUST be the share of the mix's co-op charts, for 2 to 5 players together, on which they
hold a record that has a score and is a pass, written as a whole percent; a player with no such record MUST read "—".

#### Scenario: half the co-ops
- **GIVEN** a mix holds 40 co-op charts, and PlayerNine holds passes on 12 of the 2-player ones and 8 of the 3-player ones
- **WHEN** a visitor presses "CoOp" on PlayerNine's community's leaderboard
- **THEN** PlayerNine's "Completion" reads "50%"

### Requirement: CBOARD-007 Net score adds up every score recorded on the mix
On a legacy mix, a player's net score MUST be the sum of the scores on every one of their records on the mix, broken
ones included, written as a whole number with digit grouping, and MUST read "no scores" when none of their records
carries a score. The SSS, SS, S and A tallies beside it MUST count only records that are passes.

#### Scenario: grades without numbers
- **GIVEN** on XX, PlayerTen holds 30 records, all passes with a letter grade and none with a score, 4 of them SSS
- **WHEN** a visitor opens PlayerTen's community's leaderboard
- **THEN** PlayerTen's net score reads "no scores"
- **AND** their tallies begin "4 /"

### Requirement: CBOARD-008 A narrow screen drops whole columns
On a screen at most 600 pixels wide the "Charts" column MUST be left out, and on one at most 500 pixels wide the
"Playstyle" column too, the header row losing the same columns; the remaining figures MUST keep a column each and
never stack.

#### Scenario: a phone
- **GIVEN** a visitor's screen is 390 pixels wide
- **WHEN** they open a community's leaderboard
- **THEN** each row shows the place, the player, the fourth figure and the rating, with no "Charts" or "Playstyle" column

### Requirement: CBOARD-009 Members with no scores yet are named below the board
On every community players create, a member on the member list as the viewer may read it (see CMTY-006), banned
members left out, MUST be left off the board and named under "No scores in this mix yet", below the board, when they
hold no row on the mix in view or their row has no pass, a PUMBILITY below 1 and a Total Rating below 1 (see
RATING-007). The names MUST be in alphabetical order, letter case aside, and MUST NOT open anything. A country
community MUST NOT show the list.

#### Scenario: a newcomer
- **GIVEN** PlayerEleven, a public member of Example Crew, has recorded nothing on the mix in view
- **WHEN** a visitor opens Example Crew's leaderboard
- **THEN** PlayerEleven has no row on the board
- **AND** "PlayerEleven" is named under "No scores in this mix yet"

### Requirement: CBOARD-010 A country community hides its regional guests until asked
A country community's leaderboard MUST offer the switch "Show Regional Guests", off when the page opens. While it is
off the board MUST rank only the members whose account's country is the community's country, letter case aside, and
while it is on every member it can rank (see CBOARD-004). Every other community MUST NOT offer the switch.

#### Scenario: a player who moved
- **GIVEN** PlayerTwelve, a public player, is a member of the Peru community and their account's country is now Chile
- **WHEN** a visitor turns "Show Regional Guests" on, on Peru's leaderboard
- **THEN** PlayerTwelve's row is on the board

### Requirement: CBOARD-011 Fifty rows a page
A board MUST show 50 rows a page, with a pager under it only when it has more than 50, and pressing a board's button
or the "Show Regional Guests" switch MUST return the board to its first page and close an open row (see CBOARD-012).

#### Scenario: a big community
- **GIVEN** a community's Combined board ranks 120 players
- **WHEN** a visitor opens its leaderboard
- **THEN** the board shows places 1 to 50, with a pager of three pages

### Requirement: CBOARD-012 A row opens onto the player's top charts
On every board but CoOp each row MUST carry a "View top charts" button that opens the charts the table gives beneath
the row as chart cards, one row open at a time, and a second press MUST close it. Only charts the mix in view holds
MUST be shown.

| Board | The charts, most valuable first | Each card shows |
|---|---|---|
| Combined | the player's 50 most valuable records that are passes and worth something, of every chart type but co-op (see RATING-003) | the chart, the score and plate, and the chart's PUMBILITY value (see PMBCALC-001), a record with no plate priced as an Extreme Game, as a whole number |
| Singles | the same, Single charts only | the same |
| Doubles | the same, Double charts only, on every mix | the same |
| the one board of a legacy mix | the player's 50 records with the highest scores, those with no score last and the better letter grade first among equals | the chart, the letter grade and the score |

#### Scenario: a Singles top fifty
- **GIVEN** PlayerThirteen holds 80 Phoenix single passes
- **WHEN** a visitor presses "View top charts" on PlayerThirteen's row of the Singles board
- **THEN** 50 single charts open beneath the row, the most valuable first

### Requirement: CBOARD-013 The viewer's own row is marked
A signed-in viewer's own row MUST be marked blue (see VISIBLE-005), and the board MUST NOT mark any other row.

#### Scenario: a rival in the club
- **GIVEN** PlayerFourteen holds PlayerFifteen as a rival, and both are members of Example Crew
- **WHEN** PlayerFourteen opens Example Crew's leaderboard
- **THEN** PlayerFourteen's row is marked blue and PlayerFifteen's carries no mark
