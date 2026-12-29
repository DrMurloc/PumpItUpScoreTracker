---
prefix: CBOARD
claims:
  routes: [/Community/Leaderboard]
---
# Community leaderboard - a community's rankings

## Purpose

Every community and place but World has a page, the one its card on `/Communities` opens; World, which is everyone
public, is ranked on the PIU Scores Leaderboards (see BOARDS-001). It ranks the community's members on the mix in
view, from the site's own scores: on a Phoenix-scored mix a Combined, a Singles, a Doubles and, where the mix has
co-ops, a CoOp board, each on the rating the game would rank it by, and on a legacy mix one board on net score, the
way the old arcade boards added scores up. Over the board it says who played lately and what they reached. A row opens
onto the player's top charts, a player community lists the members who have no scores on the mix yet, and a place can
show or hide its guests. Who may open a community's rankings is the communities spec's (see CMTY-006); the ratings the
boards read are the ratings spec's.

## Requirements

### Requirement: CBOARD-001 The page names its community in the address
World's address MUST send its viewer to the PIU Scores Leaderboards' Rankings (see BOARDS-004), where everyone public is
ranked. For every other community and place the page MUST open at `/Community/Leaderboard?CommunityName=<the community's
name>`, and MUST show a trail of "Communities", which opens `/Communities` where the place lies, then the big region or
the country it lies in when there is one, and the name as the heading. Under it MUST stand "{0} members", counting every
member but the banned ones, and for a place the players who live there and its guests (see PLACE-006), then its privacy
and the viewer's role, or for a place "Your country", "Your state", "Your region" or "Guest". An address MUST open the
page as it says: on the tab "Latest" with `Tab=Latest`, and on the board, the page of it and with the guests that
`Board`, `Page` and `Guests=true` name, as the pager's links carry them. A name no community has, and a community the
viewer may not read (see CMTY-006), MUST say "Community was not found."

#### Scenario: a banned member
- **GIVEN** Example Crew is Public, and its members are PlayerOne, public, PlayerTwo, private, and PlayerThree, who is banned
- **WHEN** a visitor opens `/Community/Leaderboard?CommunityName=Example%20Crew`
- **THEN** the heading reads "Example Crew" with "2 members"

#### Scenario: World's old address
- **GIVEN** a visitor follows an old link to `/Community/Leaderboard?CommunityName=World`
- **WHEN** the page opens
- **THEN** they are on `/Leaderboards/Rankings`

#### Scenario: a state
- **GIVEN** PlayerFour is a guest of Oregon
- **WHEN** they open Oregon's page
- **THEN** the trail reads "Communities", "United States", and the heading "Oregon" with "Guest"

#### Scenario: the United States
- **GIVEN** a visitor came from Oregon's page by "United States" in the trail
- **WHEN** the page opens
- **THEN** its heading is "United States of America"

#### Scenario: a link to the third page
- **GIVEN** 120 players of Spain are on its Singles board
- **WHEN** a visitor opens `/Community/Leaderboard?CommunityName=Spain&Board=Singles&Page=3`
- **THEN** the Singles board shows places 101 to 120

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
legacy mix, at least one record on it, leaving out the members CBOARD-009 lists and, on a place, the guests CBOARD-010
hides. The board MUST read the ratings as they stand when the page loads, so a score shows there once the ratings have
been worked out again (see RATING-002) and the page is loaded again. Where players live in the place, or are members of
the community, and the viewer may see none of them, the board MUST say "Only members see who plays here."

#### Scenario: a country of private players
- **GIVEN** one player lives in Greece, and their profile is private
- **WHEN** a visitor opens Greece's leaderboard
- **THEN** the page says "1 member", and the board "Only members see who plays here."

#### Scenario: a member who never played the mix
- **GIVEN** PlayerSeven, a public member of Example Crew, holds Phoenix ratings and no record on Phoenix 2
- **WHEN** a visitor whose mix in view is Phoenix 2 opens Example Crew's leaderboard
- **THEN** PlayerSeven has no row on the board

### Requirement: CBOARD-005 What a row shows
Each row MUST show, in columns under a header row the board shows only when it has a row, the figures the table gives
for its board; the PUMBILITY and the CO-OP Rating MUST be written as RATING-015 says for a community's leaderboard,
and a figure the page holds nothing for MUST read "—". The page MUST NOT wait for "Charts": where the count takes
longer than everything else, the column MUST fill in once it's there.

| Header | On Combined, Singles and Doubles | On CoOp | On a legacy mix |
|---|---|---|---|
| "#" | the place | the place | the place |
| "Player" | the avatar and name, which open `/Player/{id}` | the same | the same |
| "Last 7 days" | the days of the last 7 the player played on, and how much their PUMBILITY of the board rose | - | - |
| "Title", on a mix that plays by Phoenix 2's PUMBILITY rules (see TITLE-004) | the gem of the player's PUMBILITY level (see TITLE-005) with, on Combined, the level's name, and on Singles and Doubles the highest [S] or [D] title | the gem with the highest [CO-OP] title | - |
| "Charts" | how many different charts the player's play history holds on the mix | the same | the same |
| "Comp Lv", on CoOp "Completion" | the board's competitive level (see RATING-008), to two decimals: the competitive level on Combined, the Singles competitive level on Singles, the Doubles competitive level on Doubles | the co-op completion (see CBOARD-006) | the passes at SSS, SS, S and A, as "SSS / SS / S / A", under the heading "Comp Lv" |
| "PUMBILITY", "CO-OP Rating" or "Net Score" | the PUMBILITY of the board | the CO-OP Rating | the net score (see CBOARD-007) |

#### Scenario: a Combined row
- **GIVEN** on Phoenix, PlayerEight's PUMBILITY is 12,867.40, their competitive level 20.6, and their play history holds 42 charts
- **WHEN** a visitor opens their community's leaderboard
- **THEN** PlayerEight's row reads 42, 20.60 and 12,867

#### Scenario: a count that takes long
- **GIVEN** counting the charts of PlayerEight's community takes nine seconds, and everything else one
- **WHEN** a visitor opens its leaderboard
- **THEN** PlayerEight's row stands there after one second with 20.60 and 12,867
- **AND** the 42 comes in eight seconds later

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
On a board less than 768 pixels wide the "Last 7 days" and "Title" columns MUST be left out: the days and the rise MUST
stand under the player's name, and the gem beside the rating. "Charts" MUST be left out too on one no wider than 560
pixels, and "Comp Lv" on one no wider than 416. What was left out MUST be in the opened row. The remaining figures MUST
keep a column each and never stack.

#### Scenario: a phone
- **GIVEN** a visitor's screen is 390 pixels wide
- **WHEN** they open a community's leaderboard on Phoenix 2
- **THEN** each row shows the place, the player with their days under the name, and the gem beside the rating

### Requirement: CBOARD-009 Members with no scores yet are named below the board
On every community players create, a member on the member list as the viewer may read it (see CMTY-006), banned members
left out, MUST be left off the board and named under "No scores in this mix yet", below the board, when they hold no row
on the mix in view or their row has no pass, a PUMBILITY below 1 and a Total Rating below 1 (see RATING-007). The names
MUST be in alphabetical order, letter case aside, and MUST NOT open anything. No place MUST show the list.

#### Scenario: a newcomer
- **GIVEN** PlayerEleven, a public member of Example Crew, has recorded nothing on the mix in view
- **WHEN** a visitor opens Example Crew's leaderboard
- **THEN** PlayerEleven has no row on the board
- **AND** "PlayerEleven" is named under "No scores in this mix yet"

### Requirement: CBOARD-010 A place hides its guests until asked
The leaderboard of a country, a big region and a state that has guests (see PLACE-005) MUST offer the switch "Show
Regional Guests", off when the page opens and turned on when the viewer joins there on the page. While it is off the
board MUST rank only the players who live there, and while it is on its guests among them, each marked "Guest". A place
without guests and every community players made MUST NOT offer the switch. Wherever else the page says which number a
player is, it MUST be the board's as it stands.

#### Scenario: a guest from next door
- **GIVEN** PlayerTwelve, a public player, lives in Virginia and is a guest of Maryland
- **WHEN** a visitor turns "Show Regional Guests" on, on Maryland's leaderboard
- **THEN** PlayerTwelve's row is on the board, marked "Guest"

#### Scenario: a place with guests in front
- **GIVEN** PlayerFive is #2 of the players who live in Peru, and #4 with its guests among them
- **WHEN** a visitor turns "Show Regional Guests" on, on Peru's leaderboard
- **THEN** their row, their line of days and the card of their latest session all say "#4"

#### Scenario: joining turns it on
- **GIVEN** PlayerThirteen, public, lives in Spain and opens Portugal's leaderboard
- **WHEN** they press "Join as guest"
- **THEN** the switch is on and their own row is on the board

### Requirement: CBOARD-011 Fifty rows a page
A board MUST show 50 rows a page, with a pager under it only when it has more than 50, and pressing a board's button
or the "Show Regional Guests" switch MUST return the board to its first page and close an open row (see CBOARD-012).

#### Scenario: a big community
- **GIVEN** a community's Combined board ranks 120 players
- **WHEN** a visitor opens its leaderboard
- **THEN** the board shows places 1 to 50, with a pager of three pages

### Requirement: CBOARD-012 A row opens onto the player's top charts
On every board but CoOp each row MUST carry a "More about {name}" button that opens the charts the table gives beneath
the row as chart cards, one row open at a time, and a second press MUST close it. The first twelve MUST show, and "All
{n}" the rest of them when there are more. Only charts the mix in view holds MUST be shown.

| Board | The charts, most valuable first | Each card shows |
|---|---|---|
| Combined | the player's 50 most valuable records that are passes and worth something, of every chart type but co-op (see RATING-003) | the chart, the score and plate, and the chart's PUMBILITY value (see PMBCALC-001), a record with no plate priced as an Extreme Game, as a whole number |
| Singles | the same, Single charts only | the same |
| Doubles | the same, Double charts only, on every mix | the same |
| the one board of a legacy mix | the player's 50 records with the highest scores, those with no score last and the better letter grade first among equals | the chart, the letter grade and the score |

#### Scenario: a Singles top fifty
- **GIVEN** PlayerThirteen holds 80 Phoenix single passes
- **WHEN** a visitor presses "More about PlayerThirteen" on the Singles board, and then "All 50"
- **THEN** 50 single charts are beneath the row, the most valuable first

### Requirement: CBOARD-013 The viewer's own row is marked
A signed-in viewer's own row MUST be marked blue (see VISIBLE-005), and the board MUST NOT mark any other row.

#### Scenario: a rival in the club
- **GIVEN** PlayerFourteen holds PlayerFifteen as a rival, and both are members of Example Crew
- **WHEN** PlayerFourteen opens Example Crew's leaderboard
- **THEN** PlayerFourteen's row is marked blue and PlayerFifteen's carries no mark

### Requirement: CBOARD-015 Who played lately stands over the ranking
Over the ranking MUST stand the stats of the last 7 days (see ACTIVITY-003) and the faces of the members the viewer
may see, the last to play in the middle, with whoever played last named beside them, how long ago, their place, and
what the session brought. Where the viewer may see eight members or fewer, each MUST stand on a line of their own with
their last 28 days instead (see GAMELIB-029). Picking a face MUST show that player's latest session, and picking a stat
MUST light only those who earned it. A community where nobody played for 28 days MUST say what it has instead: its
players on the board, their passes, and the highest PUMBILITY. On a legacy mix it MUST say its players and their passes,
with no stats and no faces.

#### Scenario: a quiet community
- **GIVEN** nobody in Sample Crew has played for 30 days, and 9 of its members are on the board
- **WHEN** a visitor opens its page
- **THEN** it reads "9 on the board", and no stat of the last 7 days is offered

### Requirement: CBOARD-016 A row says what changed in a week
On Combined, Singles and Doubles each row MUST show how many places the player went up or down since a week ago (see
ACTIVITY-008), and "–" when their place is the same.

#### Scenario: up two places
- **GIVEN** PlayerEighteen was #5 a week ago and is #3 now
- **WHEN** a visitor opens the board
- **THEN** their row shows that they went up 2 places

### Requirement: CBOARD-017 An opened row
An opened row MUST show the player's last session, their top charts as CBOARD-012 says, the way to their page and, for
a public player, "2026 Recap" (see DECK-023).

#### Scenario: from the board to the player
- **GIVEN** PlayerNineteen, public, is on the board
- **WHEN** a visitor opens their row
- **THEN** it shows their last session, their top charts, and links to their page and their 2026 recap

### Requirement: CBOARD-018 Where a community plays from
Under the ranking a community MUST list the places most of its members live in, and a place the communities with the
most of its players, each leading to its page. A big region MUST list all its countries, and the United States of
America its states. Each MUST count only players the viewer may see (see CMTY-006): a country and a state in such a list
those of its own page, and a community's places and a place's communities those of that community.

#### Scenario: Europe
- **GIVEN** a visitor is on Europe's page
- **WHEN** they look under the ranking
- **THEN** its countries with players are listed, the one with the most first

### Requirement: CBOARD-019 The latest sessions
The tab "Latest" MUST list the sessions of the last 28 days of the members the viewer may see, the latest first and by
day, each with the player, how long ago, what it brought and its big wins as ACTIVITY-007 says, twelve at a time. A
stat or a day picked MUST narrow it to the sessions that have it. On a legacy mix the page MUST NOT have the tab.

#### Scenario: titles only
- **GIVEN** Example Crew's members recorded 30 sessions in the last 28 days, and 4 of them earned a title
- **WHEN** a member picks titles on the tab Latest
- **THEN** 4 sessions are listed

#### Scenario: nobody that day
- **GIVEN** nobody in Example Crew played on 2026-12-09
- **WHEN** a member picks that day
- **THEN** the tab says "Nobody played that day."
