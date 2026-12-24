---
prefix: BOARDS
claims:
  routes: [/Leaderboards, /Leaderboards/Rankings, /Leaderboards/Challenges]
---
# PIU Scores Leaderboards - everyone who records scores here, ranked

## Purpose

The PIU Scores Leaderboards rank the players who record scores on PIU Scores against each other, all-time, on the mix
in view: by PUMBILITY, by everything they have passed, and on older mixes by net score. Everyone can read them, and a
signed-in player finds their own place on each board, among everyone or among just their rivals, their country or a
community. A score counts however it was recorded. The ratings a board ranks by are the ratings spec's (see
RATING-001), who may see a private player is the visibility spec's (see VISIBLE-002), and the boards of the official
PIU site are a section of their own (see OFFICIAL-001).

## Requirements

### Requirement: BOARDS-001 Every page of the section wears one header
Every page of the section MUST open with the title "PIU Scores Leaderboards", the line "Last Updated · {time} · {n}
players", and one row of the pages below, in this order, the page's own filled and the rest outlined. An older mix
(see CATALOG-002) MUST have Rankings alone, and every other address of the section MUST send its viewer there. The
time MUST be when the boards were last read (see BOARDS-011), and the players those the viewer finds on at least one
board of the mix in view, with "so far" after them while there are fewer than 20. Once the page's live connection is
up, the browser tab MUST read the page's name, then " · PIU Scores Leaderboards".

| Page | Address |
|---|---|
| Overview | `/Leaderboards` |
| Rankings | `/Leaderboards/Rankings` |
| Weekly & Daily | `/Leaderboards/Challenges` |
| By the Numbers | `/Leaderboards/Numbers` (see NUMBERS-010) |
| How It's Counted | `/Leaderboards/HowItsCounted` (see NUMBERS-013) |

#### Scenario: a young mix
- **GIVEN** 13 public players have a row on some Rise board, and a visitor's mix in view is Rise
- **WHEN** they open `/Leaderboards/Rankings`
- **THEN** the header reads "13 players so far"

### Requirement: BOARDS-002 A board lists everyone the viewer may see
A board MUST list every player whose figure on it is above zero and whom the viewer may see (see VISIBLE-002): the
public players, the viewer, and the private players the viewer holds as rivals or shares a user-created community
with. It MUST count every score of theirs on the mix but those on ghost charts (see GHOST-002), however it was
recorded.

#### Scenario: a private rival
- **GIVEN** PlayerOne's profile is private, PlayerTwo holds them as a rival, and PlayerThree neither holds them nor shares a community with them
- **WHEN** PlayerTwo and PlayerThree each open a board PlayerOne has a figure on
- **THEN** PlayerTwo's board lists PlayerOne
- **AND** PlayerThree's does not

#### Scenario: typed scores
- **GIVEN** every Rise score of public PlayerFour was typed into the Record Score form
- **WHEN** a visitor opens the Rise PUMBILITY board
- **THEN** PlayerFour is listed

### Requirement: BOARDS-003 Places run over the rows listed
Places MUST run over the rows the board lists for its viewer, the highest figure first, compared to six decimals.
Equal figures MUST share a place, the next place skipping one for each player tied, and players sharing one MUST be
listed by name. A place MUST be colored as THEME-007 says, and rows marked as VISIBLE-005 says.

#### Scenario: a tie
- **GIVEN** a board's figures are PlayerFive 900, PlayerSix 800, PlayerSeven 800 and PlayerEight 700
- **WHEN** a visitor opens it
- **THEN** the places read 1, 2, 2 and 4

### Requirement: BOARDS-004 What each board ranks by
Rankings MUST offer the boards the table gives for the mix in view, opening on the first, and Weekly & Daily its own
two, Weekly Charts (see BOARDS-016) then Daily Step (see BOARDS-017), each under the line that says what it adds up.
PUMBILITY and Hardmode MUST offer their three pools, All first. The board and the pool MUST be part of the address, so
a link opens the same one.

| Board | On | Ranks by | Its line |
|---|---|---|---|
| PUMBILITY · All | a mix with PUMBILITY | the player's PUMBILITY (see RATING-003) | "Your best 50 charts, added up." |
| PUMBILITY · Singles | the same | their Singles PUMBILITY | "Your best 50 singles, added up." |
| PUMBILITY · Doubles, H. Doubles on Rise | the same | their Doubles PUMBILITY | "Your best 50 doubles, added up.", "half-doubles" on Rise |
| Completion | the same | their Total Rating less their CO-OP Rating (see RATING-006, RATING-007) | "Every chart you've passed, singles and doubles, added up at its PUMBILITY." |
| Hardmode · All, Singles and Doubles | Phoenix 2 | their stored Hardmode total for the pool (see HARDMODE-004) | "Your best 50 from this week's Hardmode charts." |
| CO-OP | Phoenix and Phoenix 2 | their CO-OP Rating as a share of a Perfect Game on every co-op (see BOARDS-014) | "Your CO-OP Rating as a share of a Perfect Game on every co-op." |
| Chart #1s | Rise and Rise Arcade, once a chart there counts (see BOARDS-015) | how many charts they have the best score on | "Charts where you have the best score on PIU Scores, counting only charts three or more players have a score on." |
| Net Score | every other mix | their net score (see CBOARD-007), then their passes at SSS | "Every score you've recorded, added up." |

#### Scenario: Completion leaves co-ops out
- **GIVEN** PlayerNine's Phoenix 2 Total Rating is 91,240 and their CO-OP Rating 1,043.00
- **WHEN** a visitor opens the Completion board
- **THEN** PlayerNine's row reads 90,197

#### Scenario: an older mix
- **GIVEN** a visitor's mix in view is XX
- **WHEN** they open `/Leaderboards/Rankings`
- **THEN** the page shows the Net Score board and offers no other

### Requirement: BOARDS-005 What a row shows
Each row MUST show the place, the player's avatar, name and flag, opening `/Player/{id}`, and the figures the table
gives for its board, under a header row. A figure MUST be a whole number unless the table says otherwise, and one
nothing is known for MUST read "—".

| Board | Its columns, in order |
|---|---|
| PUMBILITY | "Playstyle", the archetype (see RATING-014); "Charts", how many charts the player has passed (see RATING-007); "Comp Lv", the competitive level that goes with the pool (see RATING-008), to two decimals; "PUMBILITY", the pool |
| Completion | "Playstyle"; "Charts", how many singles and doubles they have passed; "Average", the total shared over those charts; "Total" |
| Hardmode | "Playstyle"; "Held", the pool's held count as "{held} / 50"; "PUMBILITY", the stored total |
| CO-OP | "Co-ops passed", how many co-op charts they have passed; "Completion", the share to one decimal, as "37.5%" |
| Chart #1s | "Charts played", how many charts they have a score on; "Share", their #1s out of the charts that count, to one decimal; "#1s" |
| Weekly Charts | "Weeks", the weeks they have a counted entry in out of the weeks the mix has had, as "{n} of {m}", those counted by the calendar from its first finished week to the live one; "Best week", what their best week adds; "PUMBILITY" |
| Daily Step | "Days", the days they have an entry on out of the days the mix has had, as "{n} of {m}", those counted by the calendar from its first finished day to today, Limbo Days in neither; "Average", the sum shared over their days; "PUMBILITY" |
| Net Score | "SSS / SS / S / A", how many passes they have at each; "Net Score" |

#### Scenario: a PUMBILITY row
- **GIVEN** on Phoenix 2 PlayerTen's PUMBILITY is 17,828.40, their competitive level 21.63, and they have passed 412 charts
- **WHEN** a visitor opens the PUMBILITY board
- **THEN** PlayerTen's row reads 412, 21.63 and 17,828

### Requirement: BOARDS-006 A narrow screen drops whole columns
On a screen at most 600 pixels wide a board MUST leave out the column the table gives, and on one at most 500 pixels
wide every column but the place, the player and the last. The header row MUST lose the same columns, and figures MUST
NOT stack.

| Board | Left out at 600 pixels and under |
|---|---|
| PUMBILITY | "Charts" |
| Completion | "Average" |
| Hardmode | "Held" |
| CO-OP, Net Score | none |
| Chart #1s | "Share" |
| Weekly Charts | "Best week" |
| Daily Step | "Average" |

#### Scenario: a phone
- **GIVEN** a visitor's screen is 390 pixels wide
- **WHEN** they open the PUMBILITY board
- **THEN** each row shows the place, the player and the PUMBILITY

### Requirement: BOARDS-007 The board among just some players
A signed-in viewer MUST find a row of chips above the board, "Everyone" picked when it opens. Each other chip MUST
keep only the players the table gives and the viewer's own row, placed again among themselves (see BOARDS-003), and
the pick MUST be part of the address. A visitor who isn't signed in MUST NOT see the chips.

| Chip | Keeps | Offered |
|---|---|---|
| "Rivals" | the players the viewer holds as rivals | always |
| the viewer's country, "United States" for the United States of America | the players whose account has the same country | while the viewer has a country set |
| a community's name, one chip each | the community's members | for every user-created community the viewer belongs to |

#### Scenario: second among rivals
- **GIVEN** PlayerEleven is 40th on the PUMBILITY board, and one of the players they hold as rivals is above them
- **WHEN** they press "Rivals"
- **THEN** their row reads place 2

### Requirement: BOARDS-008 Find a player, fifty rows a page
A board MUST show 50 rows a page, with a pager when it has more. Pressing Enter in the "Find a player" box MUST keep
only the rows, from the whole board, whose shown name contains what was typed, or on Official Boards whose whole tag
does, ignoring letter case, each keeping its place, and MUST open the first page of them; emptying the box and
pressing Enter MUST bring every row back. The search and the page MUST be part of the address. When no name fits, the
board MUST say "No player here matches "{typed}".".

#### Scenario: finding a rival
- **GIVEN** a board lists 104 players, RivalTwelve among them in place 71
- **WHEN** a viewer types "rivalt" in "Find a player" and presses Enter
- **THEN** one row is listed, RivalTwelve in place 71

### Requirement: BOARDS-009 Your place, and the way to your row
Above the board a signed-in viewer who has a row MUST read "#{place} of {n}", colored as the place is, with the
board's name, left out on a screen at most 500 pixels wide, and "jump to your row"; pressing it MUST open the page of
the board that holds the row, with the row in view. One who has no row MUST read "You're not on this board yet.", or
on H. Doubles "You haven't scored a half-double yet.", on CO-OP "Pass a co-op and you'll be on this board.", on Weekly
Charts "Play one of this week's charts and you'll be on this board." and on Daily Step, except on a Limbo Day or while
no chart is drawn, "Play today's chart and you'll be on this board.". A visitor who isn't signed in MUST see neither.

#### Scenario: the row is on the second page
- **GIVEN** PlayerTwelve is 59th of 93
- **WHEN** they press "jump to your row"
- **THEN** the board shows places 51 to 93, with their row in view

### Requirement: BOARDS-010 A row opens to the player's top charts
Each row of a board in the table MUST carry a button that, once the page's live connection is up (see PAGE-002), opens
the charts it gives beneath the row, the most valuable first unless it says otherwise, and a second press MUST close
them. Choosing a chart MUST open the chart details dialog (see DETAILS-001).

| Board | The charts | Each shows |
|---|---|---|
| PUMBILITY | the 12 most valuable charts of the pool, over the line "Their top {12} of {held}, by what each adds.", "Your" on the viewer's own row | the jacket, the difficulty, the grade and the chart's value to two decimals |
| Net Score | the 12 records with the highest scores, one with no score last | the jacket, the difficulty, the letter grade and the score |
| Weekly Charts | the entries counted, a line for each week, the newest four weeks first with "Show all {n} weeks" under them; each line says "Week of {date}", "live now" or "{n} played", and what the week adds | the jacket, the difficulty, the grade, left out on a screen at most 620 pixels wide, and the entry's value to two decimals |
| Daily Step | the days counted, the newest 12 first with "Show all {n} days" under them | the jacket, the difficulty, the grade, the entry's value to two decimals and the date |

#### Scenario: a full pool
- **GIVEN** PlayerThirteen's Singles pool holds 50 charts
- **WHEN** a visitor opens PlayerThirteen's row on PUMBILITY · Singles
- **THEN** 12 singles open beneath it, over "Their top 12 of 50, by what each adds."

### Requirement: BOARDS-011 A board is at most a minute old
A board MUST show every player's figure as it stood no more than 60 seconds before the page was opened, the figures
`rebuild-leaderboards` keeps (see NUMBERS-008) as they were last worked out. A score MUST therefore show at most 60
seconds after the player's ratings were worked out again (see RATING-002).

#### Scenario: right after an import
- **GIVEN** PlayerFourteen's PUMBILITY went from 17,801 to 17,828 at 20:00:00 UTC
- **WHEN** they open the PUMBILITY board at 20:01:05 UTC
- **THEN** their row reads 17,828

### Requirement: BOARDS-012 The board says how many it ranks
Over the board the page MUST name the mix and the board, a pool after its board as in "PUMBILITY · Singles", CO-OP as
"CO-OP Completion", and MUST say "{n} players", with "so far" after it while "Everyone" is picked and there are fewer
than 20, and " · 50 per page" when there are more than 50. A count of players MUST be grouped in thousands on every page
of the section, and a place MUST NOT be. The page MUST NOT turn a place into a percentage. A board that lists nobody MUST
say "Nobody is on this board yet." in place of its rows.

#### Scenario: a count above a thousand
- **GIVEN** 3,019 board players are on Hardmode's Official Boards, one of them in 2,988th place
- **WHEN** a visitor opens the list at its sixtieth page
- **THEN** it says "3,019 players · 50 per page"
- **AND** that player's row reads #2988

#### Scenario: thirteen players
- **GIVEN** 13 players are listed on Rise's PUMBILITY board
- **WHEN** a visitor opens it
- **THEN** it says "13 players so far"

### Requirement: BOARDS-013 Hardmode also ranks players with no account
Hardmode MUST offer two lists, "PIU Scores", open first, and "Official Boards". Official Boards MUST list, over the
pool picked, every board player not linked to a PIU Scores account at the last rebuild of the week's Hardmode charts
whose Hardmode total on it is above zero, in places over those rows alone, with no chips and no place of the viewer's.
A board player's pools MUST be built as HARDMODE-002 builds them, from their priced charts (see RANKINGS-021) that are
on the week's Hardmode charts, and written again only when those are rebuilt. Each row MUST show the board player's
tag and avatar in place of a player, the playstyle the official rankings give them (see RANKINGS-006), and the board's
other columns, and a board player whose tag has since been linked MUST carry the linked mark only when that account is
public. A rival's tag MUST mark its row as a rival's. The list MUST say "Official-board players. Their pools are
rebuilt from the mirrored chart boards, which only exist at level 20 and up — so a board player's Hardmode pool is
level-20-plus by construction.". A signed-in viewer MUST find "See the list →" beside either line, opening
`/Pumbility/Hardmode` at "Which charts qualify" (see HARDMODE-012).

#### Scenario: a board player who links between rebuilds
- **GIVEN** board player TAGFIFTEEN is on Official Boards, and after the last rebuild TAGFIFTEEN was linked to a private account
- **WHEN** a visitor opens Hardmode's Official Boards
- **THEN** TAGFIFTEEN's row is still listed
- **AND** it carries no linked mark

### Requirement: BOARDS-014 CO-OP is a share of the most there is
A player's CO-OP figure MUST be their CO-OP Rating (see RATING-006) divided by what a Perfect Game on every co-op
chart of the mix would add up to, as a percentage.

#### Scenario: a tenth of the way
- **GIVEN** Phoenix 2 holds 145 co-op charts, a Perfect Game on each worth 121.60, and PlayerFifteen's CO-OP Rating is 1,763.20
- **WHEN** a visitor opens the CO-OP board
- **THEN** PlayerFifteen's Completion reads "10.0%"

### Requirement: BOARDS-015 Chart #1s counts best scores that somebody contested
A chart MUST count while three or more public players have a score on it on the mix, and each public player with the
highest score among the public players' passes on it MUST have a #1 there, every player tied for it included,
whatever a broken record scored. A private player's own figure, which only the viewers BOARDS-002 names see, MUST
count the charts where their pass scores at least that. A broken record MUST NOT hold a #1.

#### Scenario: a shared #1
- **GIVEN** PlayerSixteen and PlayerSeventeen both have 998,120 on a Rise S20, and five other public players have less
- **WHEN** a visitor opens the Chart #1s board
- **THEN** that chart counts for both

#### Scenario: nobody to beat
- **GIVEN** PlayerEighteen and one other public player are the only ones with a score on a Rise S24
- **WHEN** a visitor opens the Chart #1s board
- **THEN** that chart counts for neither

### Requirement: BOARDS-016 Weekly Charts adds up the best four of each week
On every mix with a weekly board (see WEEKLY-001), Weekly Charts MUST rank players by the sum, over every finished
week and the live one, of their four most valuable entries of that week. An entry MUST be worth what the Combined
monthly board gives it (see WEEKLY-014): its PUMBILITY on the mix, one with no plate priced as a Rough Game. A broken
entry, a co-op, and an entry worth nothing MUST NOT be counted. The board MUST say "Your best 4 charts each week,
added up. A fifth chart only counts if it beats one of them, so you don't have to play them all.".

#### Scenario: a fifth chart
- **GIVEN** PlayerNineteen's entries this week are worth 340.10, 335.00, 331.20, 328.40 and 312.00
- **WHEN** their week is added up
- **THEN** it adds 1,334.70

#### Scenario: a quiet week doesn't carry over
- **GIVEN** PlayerTwenty enters seven charts one week and one the next
- **WHEN** both weeks are added up
- **THEN** four entries of the first week count, and one of the second

### Requirement: BOARDS-017 Daily Step adds up every day but Limbo Days
On every mix with a Daily Step board (see DAILY-001), Daily Step MUST rank players by the sum of their entries on
every finished day and today, each worth its PUMBILITY on the mix as BOARDS-016 prices one, and a broken entry worth
nothing. A Limbo Day's entries MUST NOT be counted (see DAILY-004). The board MUST say "Every day's chart, added up.
Limbo Days don't count, because a low pass wins those.".

#### Scenario: a week with a Limbo Day
- **GIVEN** PlayerTwentyOne has a passing entry on each of the seven days of a week
- **WHEN** the week is added up
- **THEN** six entries count

### Requirement: BOARDS-018 What today and this week still offer you
Above the board a signed-in viewer MUST read the line the table gives, whichever chip is picked, beside when the board
turns, worded as its own page words it (see WEEKLY-002, DAILY-009), and a link to `/WeeklyCharts`, "Play this week →"
or "Today's board →".

| Board | The viewer | The line |
|---|---|---|
| Weekly Charts | has no counted entry this week | "This week: 0 of 4 counted" |
| Weekly Charts | has one to three | "This week: {n} of 4 counted · {sum}" |
| Weekly Charts | has four | "This week: 4 of 4 counted · {sum} · beat {lowest counted} to add more" |
| Daily Step | has no entry today | "Today: {song} {difficulty} · you haven't played it" |
| Daily Step | has one | "Today: {song} {difficulty} · {value}" |
| Daily Step, on a Limbo Day (see DAILY-004) | anyone signed in | "Today is Limbo Day, so it doesn't count here." |
| Daily Step, while no chart is drawn (see DAILY-002) | anyone signed in | no line |

#### Scenario: four are in
- **GIVEN** PlayerTwentyTwo's counted entries this week are worth 340.10, 335.00, 331.20 and 328.40
- **WHEN** they open Weekly Charts
- **THEN** the line reads "This week: 4 of 4 counted · 1,334.70 · beat 328.40 to add more"

### Requirement: BOARDS-019 The arrows say how far each player moved since Monday
While "Everyone" is picked each row MUST show, beside its place, "▲" and the places gained or "▼" and the places lost
since Monday, and nothing when the place is the same or the player had no figure on the board on Monday. Monday's
places MUST be worked out over the players the board lists now, from the figures `rebuild-leaderboards` keeps each
Monday (see NUMBERS-009). A board under any other chip, Hardmode's Official Boards, Net Score and the boards of By the
Numbers (see NUMBERS-011) MUST NOT show them. On Chart #1s a player going private or public can move others from the
next count on, because only the public players' scores decide which charts count and who holds the #1 (see
BOARDS-015).

#### Scenario: a climb
- **GIVEN** by Monday's figures PlayerTwentyThree was 31st, and they are 27th now
- **WHEN** a visitor opens the board on Thursday
- **THEN** their row reads 27 with ▲4

#### Scenario: somebody above goes private
- **GIVEN** no figure has changed since Monday, and the player in first place has just made their profile private
- **WHEN** a visitor opens the board
- **THEN** no row shows an arrow

### Requirement: BOARDS-020 The overview says who leads and where you stand
`/Leaderboards` MUST list the mix's boards in the table's order, pools other than All left out, headed "Where You
Stand" for a signed-in viewer and "Who Leads" for a visitor. Each line MUST show the board's name and short line, the
short line left out on a screen at most 620 pixels wide, the first player on it with their figure, and for a
signed-in viewer their own place, arrow (see BOARDS-019) and figure, or "Not on it yet". A line MUST open its board,
and a board nobody is on MUST be left out.

| Board | Its short line |
|---|---|
| PUMBILITY | "Best 50 charts" |
| Completion | "Every chart passed" |
| Hardmode | "Charts few players keep" |
| CO-OP | "Completion, every co-op" |
| Chart #1s | "Best score here on a chart" |
| Weekly Charts | "Best 4 each week" |
| Daily Step | "Every day's chart" |

#### Scenario: a player with no co-op passed
- **GIVEN** PlayerTwentyFour is 40th on PUMBILITY and has never passed a co-op, on Phoenix 2
- **WHEN** they open `/Leaderboards`
- **THEN** the PUMBILITY line shows their place 40
- **AND** the CO-OP line reads "Not on it yet"

### Requirement: BOARDS-021 Climbing This Week names who rose most
The overview MUST list up to six players who have gained places since Monday (see BOARDS-019) on one of its boards,
under "Climbing This Week". They MUST be the ones who gained the most places for the number of players on that board,
each player once and at most two from one board, listed by places gained, each with "▲{n}", the player, and their
place and the board's name. A player whose steepest climb is on a board with two already MUST be listed for their
next steepest on another, and of two climbs as steep the one to the higher place comes first. When nobody has, it
MUST say "Nobody has moved up this week.".

#### Scenario: a small board and a big one
- **GIVEN** PlayerTwentyFive gained 3 places on a board of 30, and PlayerTwentySix 5 on a board of 100, and nobody else moved
- **WHEN** a visitor opens `/Leaderboards`
- **THEN** both are listed, PlayerTwentySix first

#### Scenario: a Monday morning
- **GIVEN** no figure has changed since this Monday's were kept
- **WHEN** a visitor opens `/Leaderboards`
- **THEN** it says "Nobody has moved up this week."

### Requirement: BOARDS-022 Everyone Together adds up what the public players did
The overview MUST show, under "Everyone Together", the sums over the mix's public players of their Arrows Pressed,
their Time Played in whole hours, their Plays and their Perfect Games (see NUMBERS-002), each with its sign (see
NUMBERS-012), and "By the Numbers →". They MUST be the same for every viewer.

#### Scenario: a private player's hours
- **GIVEN** a mix's public players have 1,900 hours between them, and private PlayerTwentySeven has 40
- **WHEN** PlayerTwentySeven opens `/Leaderboards`
- **THEN** Time Played reads "1,900h+"
