---
prefix: CHARTLB
---
# Chart leaderboard - a chart's board from World to your rivals

## Purpose

Every chart has one leaderboard, the same one in the Leaderboard section of the chart's page and on the `Scores` tab
of Chart Details. A row of chips, or in Chart Details one list, picks whose scores it ranks - World, Region,
Community, Rivals, Peers, the Official board and, on the few charts flagged for it, Lowest Passing - and each choice
is ranked as a board of its own, with the viewer's place on it named above the rows. Anyone can read World, the
Official board and Lowest Passing without signing in, and Competitive Peers where the page names the player whose
peers to show; the other boards are about a signed-in viewer's own country, communities, rivals and peers. Which board
a host opens on is the host's (see CPAGE-018 and DETAILS-010). The Official board and the official rows mixed into the
Rivals and PUMBILITY peers boards come from PIU Scores' mirror of the official PIU site's chart boards; the official
site's own behavior is not described here. Who is in a community (see CMTY-007, CMTY-012, CMTY-013), who a player's
rivals (see RIVAL-017) and peers are (see RATING-009, PMBPLAY-007) and how a row is marked as yours, a rival's or a
clubmate's (see VISIBLE-005) are their own features' rules, which this board reads.

## Requirements

### Requirement: CHARTLB-001 The chips and when each can be chosen
The leaderboard on a chart's page MUST show its chips in the order of the table, each under its label. A chip whose
board is not available MUST be shown greyed and MUST NOT be choosable, except Lowest Passing and Official board, which
MUST NOT be shown at all where they are not available.

| Chip | Label | Available when |
|---|---|---|
| World | "World" | always |
| Region | "Region" | the viewer is signed in, has a country and is a member of its community |
| Community | "Community" | the viewer is signed in and belongs to at least one community other than World and the places (see PLACE-001) |
| Rivals | "Rivals" | the viewer is signed in and has at least one rival on the mix |
| Peers | "Peers" where the PUMBILITY peers board is available (see CHARTLB-005), "Competitive Peers" everywhere else | the chart is of a type the mix keeps in Singles or Doubles (see CATALOG-008), and the viewer is signed in or the host names the player whose peers to show |
| Official board | "Official board" | the mix has official boards: Phoenix and Phoenix 2 |
| Lowest Passing | "Lowest Passing" | the chart is flagged for Lowest Passing on the mix (see CHARTLB-016) |

#### Scenario: a visitor not signed in
- **GIVEN** a visitor is not signed in and Conflict S20 is not flagged for Lowest Passing on Phoenix
- **WHEN** they open Conflict S20's leaderboard on Phoenix
- **THEN** World and Official board can be chosen
- **AND** Region, Community, Rivals and Competitive Peers are greyed
- **AND** there is no Lowest Passing chip

#### Scenario: a guest of another country
- **GIVEN** PlayerOne lives in Peru and is a guest of Spain, and PlayerTwo has no country and is a guest of Spain
- **WHEN** each opens Conflict S20's leaderboard and looks for Region
- **THEN** PlayerOne's Region ranks Peru
- **AND** PlayerTwo's Region is greyed

#### Scenario: a co-op chart
- **GIVEN** PlayerOne is signed in
- **WHEN** they open a 2-player co-op chart's leaderboard
- **THEN** the Competitive Peers chip is greyed

#### Scenario: a half-double on Phoenix 2
- **GIVEN** PlayerOne is signed in, and Phoenix 2 holds Conflict HD21 as a ghost chart
- **WHEN** they open its leaderboard on Phoenix 2
- **THEN** the Competitive Peers chip is greyed

#### Scenario: a Rise chart
- **GIVEN** a visitor is not signed in
- **WHEN** they open a Rise chart's leaderboard
- **THEN** there is no Official board chip

### Requirement: CHARTLB-002 What each board ranks
Each board MUST rank, for the chart on the mix the leaderboard is shown on, the rows the table names, and MUST show
every row it holds, Lowest Passing excepted (see CHARTLB-017). A public player's row from PIU Scores MUST be their
all-time best on the chart (see BEST-001), and a best with no score MUST NOT be a row. World, Region, Community and
Competitive Peers MUST read only records kept as a score out of 1,000,000, so on a mix scored by letter grade (see
CATALOG-002) they hold no rows. Region and Community, which only a member has, MUST hold their private members' bests
too.

| Board | A public player's best is on it when they are |
|---|---|
| World | anybody, a member of the World community or not (see CMTY-015) |
| Region | a member of the community of the viewer's own country, never of one they are a guest of (see PLACE-005) |
| Community | a member of the community picked (see CHARTLB-006) |
| Rivals | one of the viewer's rivals, or the viewer (see CHARTLB-013) |
| Competitive Peers | a competitive peer on the chart's type (see RATING-009) |
| PUMBILITY peers | one of the viewer's PUMBILITY peers, or the viewer (see CHARTLB-014) |
| Official board | (no PIU Scores rows: the chart's mirrored official board, see CHARTLB-011) |
| Lowest Passing | (their lowest passing score instead, see CHARTLB-017) |

#### Scenario: a clubmate on the Community board
- **GIVEN** PlayerOne and PlayerTwo belong to the community Night Owls, and PlayerTwo's best on Conflict S20 is 951,200
- **WHEN** PlayerOne chooses Community on Conflict S20's leaderboard
- **THEN** PlayerTwo's 951,200 is on the board

### Requirement: CHARTLB-003 The board it opens on
The leaderboard MUST open on the board its host asks for, and on World when that board is not available to the
viewer (see CHARTLB-001); a host that asks for none MUST get World. Asked for the Community board with a community
named, it MUST open on that community when the viewer belongs to it, and otherwise on the community it last showed,
which is the first of the viewer's communities until another is picked (see CHARTLB-006).

#### Scenario: asked for a board the viewer cannot have
- **GIVEN** a visitor is not signed in
- **WHEN** a page opens a chart's leaderboard on Rivals for them
- **THEN** the leaderboard shows the World board

### Requirement: CHARTLB-004 A standing's source opens that source's board
Where a score's standing names its sources (see PEERS-013) and the viewer chooses one, the board it opens MUST be
the one the table gives for that source.

| Source | Board |
|---|---|
| Rivals | Rivals |
| Competitive level | Competitive Peers |
| PUMBILITY peers | PUMBILITY peers |
| World | World |
| A country | Region |
| Any other community | Community, on that community |

#### Scenario: a community source
- **GIVEN** PlayerOne's standing on Conflict S20 counts the community Night Owls among its sources
- **WHEN** PlayerOne chooses the Night Owls source
- **THEN** the leaderboard shows the Community board on Night Owls

### Requirement: CHARTLB-005 One Peers chip over two boards
On the chart's page, on a mix that plays by Phoenix 2's PUMBILITY rules, for a signed-in viewer on a chart of a type the
mix keeps in Singles or Doubles (see CATALOG-008), the Peers chip MUST open the Competitive Peers board, and a row under
the chips MUST offer "Competitive" and "PUMBILITY" to switch between the Competitive Peers and PUMBILITY peers boards,
with the Peers chip lit on either; choosing the Peers chip while either is shown MUST change nothing. Anywhere else
there MUST be no such row and no PUMBILITY peers board, and the chip MUST be the Competitive Peers board alone.

#### Scenario: switching pools on Phoenix 2
- **GIVEN** PlayerOne is signed in with the leaderboard of an S21 open on Phoenix 2
- **WHEN** they choose Peers, then "PUMBILITY"
- **THEN** the PUMBILITY peers board is shown with the Peers chip still lit

#### Scenario: on Phoenix
- **GIVEN** PlayerOne is signed in with the leaderboard of an S21 open on Phoenix
- **WHEN** they choose Competitive Peers
- **THEN** the Competitive Peers board is shown with no row under the chips

### Requirement: CHARTLB-006 Picking a community
On the Community board of the chart's page, a viewer who belongs to more than one community other than World and the
places (see PLACE-001) MUST find a row under the chips with one button per such community, the one shown lit, and
choosing one MUST rank that community's board; a viewer with only one MUST NOT find the row.

#### Scenario: two communities
- **GIVEN** PlayerOne belongs to Night Owls and Pump Crew, and the Community board shows Night Owls
- **WHEN** they choose "Pump Crew"
- **THEN** the board ranks Pump Crew's members' bests

### Requirement: CHARTLB-007 How rows are placed
Every board MUST be ranked on its own rows, its places counting from 1, as the table says.

| Rule | |
|---|---|
| Order | passes before broken runs; within each, the higher score first, and on Lowest Passing the lower score first |
| Ties | rows with the same score, both passes or both broken, share a place, and the next place skips past them |
| Within a tie | the row dated earliest first; rows with no date after the dated ones, in the order their source gave |

#### Scenario: five Perfect Games
- **GIVEN** five players hold 1,000,000 on Conflict S20 and a sixth holds 994,000
- **WHEN** a visitor opens its World board
- **THEN** the places read "#1", "#1", "#1", "#1", "#1", "#6"

#### Scenario: a pass above a higher broken run
- **GIVEN** PlayerOne holds a broken 990,000 and PlayerTwo a passing 950,000 on the chart
- **WHEN** a visitor opens its World board
- **THEN** PlayerTwo is in first place and PlayerOne in second

### Requirement: CHARTLB-008 The viewer's place on the board
Each printed place MUST be colored by its share of the board's rows (see THEME-007). Where the board holds the viewer's
own row, a line above the rows MUST read "#{place} of {rows}" in its place's color, followed by the board's name: the
chip's label, "Competitive Peers" on the Competitive Peers board and "PUMBILITY peers" on the PUMBILITY peers board. In
Chart Details no place MUST be colored, and the line MUST read "You’re #{place} of {passes}" beside the list of boards,
without the board's name (see CHARTLB-020).

#### Scenario: fourth on a club board
- **GIVEN** the Night Owls board on Conflict S20 holds 8 rows and PlayerOne's is fourth
- **WHEN** PlayerOne views it
- **THEN** the line reads "#4 of 8" then "Community"
- **AND** the place is colored Emerald

### Requirement: CHARTLB-009 What a row shows
A row MUST show its place, its player and its score on one line with the grade the score earns on the mix (see
PSCALC-002) and its plate, a broken run with the broken grade. A public player's row from PIU Scores MUST show the
player's avatar and name, with their country's flag behind the name where they have a country; a board player's row MUST
show their board tag and the avatar the mirror holds for them, or a placeholder avatar where it holds none. A 1,000,000
pass with no plate MUST show the Perfect Game plate on every board but the Official board, and in Chart Details on that
one too.

#### Scenario: a mirrored Perfect Game
- **GIVEN** the official board of an S21 holds BOARDONE#1234 at 1,000,000
- **WHEN** a visitor views the Official board on the chart's page
- **THEN** the row shows BOARDONE#1234 at 1,000,000 with no plate

### Requirement: CHARTLB-010 Marked rows
Every board MUST mark the viewer's own row and the rows of the viewer's rivals and of the members of their
communities other than World and the places (see VISIBLE-005), whether their profiles are public or
private; a row from a PIU Scores account is matched by its account, and a board player's row only by a board-only
rival's tag. On the Official board, a row whose board tag is linked to an account MUST be marked as that account, and a
row whose board tag is one the viewer holds as a rival, in any letter case, MUST be marked as a rival. A private
player's row there MUST carry no mark for any other viewer.

#### Scenario: a board-only rival on the Official board
- **GIVEN** PlayerOne rivals the board tag GHOSTONE#9 and the Official board holds ghostone#9
- **WHEN** PlayerOne views the Official board
- **THEN** that row is marked as a rival's

#### Scenario: a private community member on the Official board
- **GIVEN** PlayerTwo's profile is private and linked to the board tag CREWTWO#2, and PlayerOne and PlayerTwo are both members of the community Example Crew
- **WHEN** PlayerOne views an Official board that holds CREWTWO#2
- **THEN** that row is marked as a community member's
- **AND** it is named CREWTWO#2

#### Scenario: a private stranger on the Official board
- **GIVEN** PlayerThree's profile is private and linked to the board tag STRANGER#3, and PlayerOne neither holds them as a rival nor shares a community with them
- **WHEN** PlayerOne views an Official board that holds STRANGER#3
- **THEN** that row carries no mark
- **AND** it is named STRANGER#3

### Requirement: CHARTLB-011 The Official board
The Official board MUST rank the chart's mirrored official board (see OPLAYER-005), taking each row as the table says,
and MUST name every row by its board tag, never by a PIU Scores name. Under the rows it MUST read "Official board data,
as of {day month}." with the snapshot's date, and its rows MUST NOT carry the asterisk (see CHARTLB-012). Where the host
asks for PIU Scores players folded in (see SUPPL-007), the folded-in rows MUST carry an edge and the board MUST explain
it under the rows: "Rows with this edge come from the player's PIU Scores account, not the official board." In Chart
Details those rows MUST carry a "PIU Scores" tag instead, and the words under the rows MUST end in "with {n} players
from PIU Scores", or "with 1 player from PIU Scores". The board MUST be read the first time it is chosen and kept until
another chart or mix is shown, or the host's choice to fold players in changes.

| A mirrored row's | On the board |
|---|---|
| board tag | the row's name |
| score | the row's score, a pass |
| avatar | the row's avatar (see CHARTLB-009) |
| linked account | the row's marks (see CHARTLB-010) |
| folded-in flag | the edge, or in Chart Details the tag |
| place | not used: the board ranks the scores itself |
| (none) | no plate |

#### Scenario: the snapshot's date
- **GIVEN** the mirrored board of an S21 was swept on 14 Nov and holds three rows
- **WHEN** a visitor chooses Official board
- **THEN** the board ranks the three rows by score
- **AND** reads "Official board data, as of 14 Nov." under them

### Requirement: CHARTLB-012 Official rows on a live board carry an asterisk
A board player's row on the Rivals or PUMBILITY peers board MUST carry "*" after its name, titled "Official board data",
and those boards MUST read "* Official board data, as of {day month}." under their rows, with the date of the mirror's
latest snapshot, whenever the viewer has a board-only rival (on Rivals, on a mix scored the Phoenix way) or a
board-player peer (on PUMBILITY peers), even one with no score on the chart. A row from a PIU Scores account MUST NOT
carry the asterisk, whatever its name. In Chart Details such a row MUST carry an "Official board" tag in place of the
asterisk, and the note, which reads as the Official board's own (see CHARTLB-011), MUST show only while the board holds
one.

#### Scenario: a board peer
- **GIVEN** PlayerOne's PUMBILITY peers on Phoenix 2 include the board player BOARDTWO#5678, whose score on the chart in the mirror's snapshot of 14 Nov is 995,000
- **WHEN** PlayerOne views the PUMBILITY peers board
- **THEN** BOARDTWO#5678 is ranked at 995,000 as "BOARDTWO#5678*"
- **AND** the board reads "* Official board data, as of 14 Nov." under the rows

### Requirement: CHARTLB-013 The Rivals board
The Rivals board MUST rank the viewer's rivals' scores on the chart (see RIVAL-017), board-only rivals' mirrored scores
among them, together with the viewer's own best where the viewer is public. Where some of the viewer's rivals on the mix
have no row on the chart, it MUST read "{n} more rivals have not played this." under the rows, after the official note
(see CHARTLB-012) and joined to it by " · " when both show. In Chart Details nothing MUST join the two, and a single
rival MUST read "One more rival has not played this."

#### Scenario: rivals who have not played it
- **GIVEN** PlayerOne has five rivals on Phoenix, none of them board-only, two of them have scores on Conflict S20, and PlayerOne's own best on it is 940,000
- **WHEN** PlayerOne views the Rivals board
- **THEN** it ranks those two scores and PlayerOne's own best
- **AND** reads "3 more rivals have not played this."

### Requirement: CHARTLB-014 The PUMBILITY peers board
The PUMBILITY peers board MUST rank, among public players' bests, those of the viewer's PUMBILITY peers on the
chart's type (see PMBPLAY-007) and the viewer's own, together with each board-player peer's
mirrored score on the chart. Who the peers are MUST be read the first time the board is chosen and kept until another
chart or mix is shown. An empty board for a viewer with no PUMBILITY peers MUST read "You have no PUMBILITY peers for
this type yet — a pool of 20 charts lights them up."

#### Scenario: no peers yet
- **GIVEN** PlayerOne has no PUMBILITY peers on Phoenix 2 Singles and no best on the S21
- **WHEN** they view the PUMBILITY peers board of an S21 on Phoenix 2
- **THEN** it reads "You have no PUMBILITY peers for this type yet — a pool of 20 charts lights them up."

### Requirement: CHARTLB-015 What an empty board says
A board with no rows MUST say so in the table's words.

| Board | It reads |
|---|---|
| Official board | "The official site doesn't publish a board for this chart." |
| PUMBILITY peers, for a viewer with no PUMBILITY peers | the sentence in CHARTLB-014 |
| any other | "Nobody here has played this yet." |

#### Scenario: a chart the mirror does not hold
- **GIVEN** the mirror holds no official board for an S8
- **WHEN** a visitor chooses Official board on it
- **THEN** the board reads "The official site doesn't publish a board for this chart."

### Requirement: CHARTLB-016 Which charts carry Lowest Passing
A chart MUST carry the Lowest Passing board on a mix only when it is flagged for that mix in `LimboChart`, one row per
chart and mix; no page sets or clears a flag. A flag set or cleared MUST show on a leaderboard opened five minutes or
more after it.

#### Scenario: a chart flagged on one mix
- **GIVEN** an S21 is flagged in `LimboChart` for Phoenix and not for Phoenix 2
- **WHEN** a visitor opens its leaderboard on Phoenix 2
- **THEN** there is no Lowest Passing chip

### Requirement: CHARTLB-017 The Lowest Passing board
The Lowest Passing board MUST hold a row for each public player with a passing play that carries a score on the chart
and mix, among every play PIU Scores has kept for them (see HISTORY-001), at that player's lowest such score, whatever
their best: lowest first, at most 100 rows, players tied on a score in the order they first passed the chart. A row
MUST carry no plate of its own, so it shows none unless its score is 1,000,000 (see CHARTLB-009), and a broken run
MUST NOT be a row. On a mix scored by letter grade the board MUST hold no rows.

#### Scenario: a lowball under a higher best
- **GIVEN** an S21 flagged for Phoenix, PlayerOne's plays on it a pass at 962,000 and a later pass at 312,004, and PlayerTwo's one pass at 640,500
- **WHEN** a visitor chooses Lowest Passing on its Phoenix leaderboard
- **THEN** PlayerOne is first at 312,004 and PlayerTwo second at 640,500

#### Scenario: a broken low run
- **GIVEN** PlayerThree's only play on that S21 is a broken 140,000
- **WHEN** a visitor chooses Lowest Passing
- **THEN** PlayerThree is not on the board

### Requirement: CHARTLB-018 When a new low pass shows
A chart's Lowest Passing board MUST be read again after a save that changes a player's record on that chart and mix,
and after an official import or a tool's posted plays (see PLAYAPI-014) add plays on it to a player's play history;
it MUST otherwise be at most 24 hours old.

#### Scenario: an import brings a lower pass
- **GIVEN** PlayerOne is first on a flagged S21's Lowest Passing board at 312,004
- **WHEN** PlayerTwo's official import saves a pass of theirs at 298,000 on it
- **THEN** the next time the board is opened PlayerTwo is first at 298,000

### Requirement: CHARTLB-019 One mix per board
Every board MUST read the scores of the one mix the leaderboard is shown on, never another mix's for the same chart,
and showing the same chart on another mix MUST build the leaderboard again for that mix.

#### Scenario: a returning chart
- **GIVEN** an S21 is on Phoenix and Phoenix 2, and PlayerOne's best on it is 980,000 on Phoenix and 930,000 on Phoenix 2
- **WHEN** a visitor opens its leaderboard on Phoenix 2
- **THEN** PlayerOne's row on World reads 930,000

### Requirement: CHARTLB-020 In Chart Details the boards are one list
On the chart details dialog's `Scores` tab the boards MUST stand in one list to pick from in place of the chips and the
rows under them (see CHARTLB-001, CHARTLB-005, CHARTLB-006), each of the viewer's communities under its own name, and a
board that isn't there for the viewer MUST be left out. The table says what the list has besides. Each board in it MUST
read the viewer's place, "#{place} of {passes}", which counts the passes on the board and not its broken runs, or how
many are on it for a viewer without a pass there. A board MUST show fifty rows at a time, MUST keep the viewer's own row
in sight (see GAMELIB-007) with "Go to your place" to its page, and one of more than fifty MUST have a search for a
player by name. On a mix scored by letter grade (see CATALOG-002) "{mix} is scored in letters, so there’s no board."
MUST stand in place of the list.

| Board | |
|---|---|
| "Your peers" | everybody the player counts as a peer (see PEERS-003), in one board, while any source is ticked. A private player who is a peer by competitive level or PUMBILITY alone isn't on it, though a score's standing counts them (see PEERS-007), and of World and a country the player is a guest of it holds the public members only |
| "Players like {name}" | the Competitive Peers board of the player whose peers the page names (see DETAILS-010) |
| PUMBILITY peers, of a player without any | there, and it says why it's empty (see CHARTLB-014) |
| "Official board" | on every mix scored the Phoenix way, reading "No board" where the chart has none. A signed-in player whose pass is below the last row of a full one, as the game shows it, reads "{score} gets you on it" under it |
| "Official board, with PIU Scores" | on a mix with official boards, wherever the dialog was opened from: the same with PIU Scores players folded in (see SUPPL-007) |

#### Scenario: picking by place
- **GIVEN** PlayerOne is #50 of the 122 who passed a chart in World and #34 of 96 among their peers
- **WHEN** they open the list of boards in its details
- **THEN** World reads "#50 of 122" and "Your peers" reads "#34 of 96"

#### Scenario: finding somebody
- **GIVEN** a chart's World board holds 122 rows
- **WHEN** a visitor searches it for "luz"
- **THEN** only the players with "luz" in their name are listed, each with their own place

#### Scenario: a guest
- **GIVEN** a visitor is not signed in
- **WHEN** they open the list of boards of a Phoenix 2 chart
- **THEN** it holds World and the two Official boards
