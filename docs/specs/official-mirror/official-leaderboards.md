---
prefix: OFFICIAL
claims:
  routes: [/OfficialLeaderboards]
  api: [GET api/v2/official/weekly-highlights]
  discord: [Official Leaderboards digest]
---
# Official Leaderboards - the section, This Week and the weekly digest

## Purpose

The Official Leaderboards are PIU Scores' mirror of the official PIU site's boards: each Sunday's weekly import reads
a mix's chart boards and PUMBILITY board into a snapshot, and the section's five pages read the latest finished one.
This spec owns the section's header and tabs, shared by all five pages, with the `PIU Scores Supplemented` switch;
This Week at `/OfficialLeaderboards`, the week's highlights worked out when an import finishes - movers, board
climbers, the week's counts, debuts, PUMBILITY gainers, the floors, world firsts and new #1s; the digest posted to
the Discord channels that subscribe to it; and `GET api/v2/official/weekly-highlights`, which serves the same
highlights to tools. Anyone can read the section without signing in. The weekly import itself, the other four pages,
the supplemented boards, the Discord feed registrations and the API's keys and conventions have their own specs. The
official PIU site and Discord are named only where PIU Scores works with them; their behavior is not described here.

## Requirements

### Requirement: OFFICIAL-001 Every page in the section wears one header
Every Official Leaderboards page MUST open with the title `Official Leaderboards`, the line `Last Updated · {time}`
giving when the shown mix's latest weekly import finished, or `Last Updated · —` before any has, and one row of the
five tabs below, in this order, the page's own filled and the rest outlined; a tab MUST load its page as a new page.
The browser tab MUST read the page's tab name, then ` · Official Leaderboards`. Which mix the section shows, when the
mix in view has no official boards, is the current-mix spec's (see CURMIX-007). The header MUST NOT show how a weekly
import failed: that is for the maintainer's import page alone.

| Tab | Page |
|---|---|
| `This Week` | `/OfficialLeaderboards` |
| `Rankings` | `/OfficialLeaderboards/Rankings` |
| `Players` | `/OfficialLeaderboards/Players` |
| `Popularity` | `/OfficialLeaderboards/Popularity` |
| `What It Takes` | `/OfficialLeaderboards/WhatItTakes` |

#### Scenario: a mix with no finished import
- **GIVEN** no weekly import of Phoenix 2 has finished, and a visitor's mix in view is Phoenix 2
- **WHEN** they open `/OfficialLeaderboards/Players`
- **THEN** the header reads `Last Updated · —`
- **AND** the `Players` tab is the filled one

### Requirement: OFFICIAL-002 The PIU Scores Supplemented switch closes the tab row
Every page in the section MUST end its tab row with the `PIU Scores Supplemented` switch, shown to every viewer and
off until the viewer turns it on; the choice MUST be remembered as `OfficialLeaderboards__Supplemented` (see
ACCOUNT-014) and MUST hold on every page of the section, and turning it re-reads the page (see SUPPL-001). While it is
on, the `What It Takes` tab MUST leave the row, and when PIU Scores players were folded into the latest finished
import, the header MUST add, under the row, the line `{players} players added · {scores} scores, rolled up {date}` that
SUPPL-003 counts. What the switch changes on each page is the supplemented leaderboards' spec (see SUPPL-002), This
Week's highlights aside (see OFFICIAL-017).

#### Scenario: turning the switch on
- **GIVEN** 214 PIU Scores players with 9,830 scores were folded into the latest Phoenix 2 import
- **WHEN** a visitor turns `PIU Scores Supplemented` on at `/OfficialLeaderboards`
- **THEN** the header adds "214 players added · 9,830 scores, rolled up" and the import's date
- **AND** the `What It Takes` tab leaves the row

### Requirement: OFFICIAL-003 Older links to the section land on its pages
`/OfficialLeaderboards` MUST send an address carrying the old `view` or `player` parameter to the page the table
names, replacing the address rather than adding to the history, and MUST show This Week for any other `view`. The
`view` value MUST be read in any letter case.

| Address | Lands on |
|---|---|
| `?view=rankings` | `/OfficialLeaderboards/Rankings` |
| `?view=players` | `/OfficialLeaderboards/Players`, keeping `player` when the address has one |
| `?view=popularity` | `/OfficialLeaderboards/Popularity` |
| `?view=takes` | `/OfficialLeaderboards/WhatItTakes` |
| `?player=<tag>`, with no `view` or any other `view` | `/OfficialLeaderboards/Players?player=<tag>`, the tag URL-escaped |

#### Scenario: a shared player link
- **GIVEN** a visitor follows a link to `/OfficialLeaderboards?view=Players&player=NOVA%232210`
- **WHEN** the page loads
- **THEN** the address becomes `/OfficialLeaderboards/Players?player=NOVA%232210`

### Requirement: OFFICIAL-004 This Week reads the latest finished import against the one before it
This Week MUST show the highlights of the shown mix's latest finished weekly import, measured against the import
that finished before it, from the next time the page is read. Its first line MUST read `Week of {date}`, followed by
` · vs {date}` for the import it is measured against, and ` ({n} weeks)` after that when the two lie more than a week
apart, counting whole weeks rounded to the nearest. Which week each official read shows is the weekly import's spec
(see SWEEP-011).

| The shown mix has | This Week shows |
|---|---|
| no finished weekly import | only "The first weekly snapshot has not landed yet - highlights light up after the next Sunday import." |
| no movers, board climbers, world firsts or new #1s in its latest finished import | only "This week's snapshot is the baseline - week-over-week highlights begin next import." |
| any of them | the week line, the header of OFFICIAL-016 when it applies, then the movers, board climbers, world firsts and new #1s, in that order |

#### Scenario: a skipped week
- **GIVEN** Phoenix 2's latest finished import is dated 2026-11-22, and the one before it 2026-11-08
- **WHEN** a visitor opens `/OfficialLeaderboards` on Phoenix 2
- **THEN** the first line reads "Week of", 2026-11-22, then "vs" 2026-11-08 and "(2 weeks)"

### Requirement: OFFICIAL-005 The highlights are worked out once, as an import finishes
A weekly import MUST work out its week's highlights as it finishes, against the mix's previous finished import, and
each highlight MUST follow its own rule (OFFICIAL-006 to OFFICIAL-014). A mix's first finished import MUST be its
baseline, working out no highlights at all while still setting every chart's and folder's standing record (see
OFFICIAL-012). A tag the import merges as a renamed player MUST be compared under its own history (see RENAME-007),
rather than as a newcomer. These highlights MUST be worked out from the boards as the official site
published them (the supplemented reading is OFFICIAL-017's), and co-op chart boards MUST NOT count toward any
highlight.

#### Scenario: a mix's first import
- **GIVEN** no weekly import of a mix has finished before
- **WHEN** its first import finishes
- **THEN** This Week shows only the baseline notice
- **AND** every chart board's best score is kept as its standing record

### Requirement: OFFICIAL-006 Movers of the week rank by places climbed on the PUMBILITY board
A mover MUST be a player whose place on the mix's PUMBILITY board is better than last week's, a player who was not
on last week's board counting as coming from one place below its last row; a mix MUST have no movers unless its
PUMBILITY board stands in both imports. The eight who climbed the most places MUST be the week's movers, a tie going to the
better place this week. `Movers of the week` MUST list each as `▲{places}`, the player, `#{last week} → #{this week}`
and their PUMBILITY to two decimals, the first row set larger, or "Nobody moved up the PUMBILITY board this week."
when there are none.

#### Scenario: arriving on the board
- **GIVEN** last week's PUMBILITY board held 7,000 rows, and NOVA#2210 was not on it
- **WHEN** this week's import finishes with NOVA#2210 at #1653
- **THEN** NOVA is a mover from #7001 to #1653, a climb of 5,348 places

#### Scenario: arriving below where the board ended
- **GIVEN** last week's PUMBILITY board held 7,000 rows, and this week's holds 7,100
- **WHEN** this week's import finishes with a newcomer at #7050
- **THEN** that newcomer is not a mover

### Requirement: OFFICIAL-007 Board climbers rank by net places gained across chart boards
A player MUST be counted on every chart board where they hold a better place than last week, gaining the places
between, and on every chart board they were not on last week, gaining the board's row count this week less their
place plus one, and never less than one. The eight with the most places gained in total MUST be the week's board
climbers, a tie going to the one who climbed more boards; an import with no previous one MUST have none.
`Biggest board climbers` MUST list each as the player, `+{places} places` and `{boards} chart boards`, followed by
` · {n} new`, how many of those boards they were not on last week, or "Nobody climbed a chart board this week." when there
are none.

#### Scenario: one deep climb against many shallow ones
- **GIVEN** KESTREL#5521 rose from #250 to #40 on one chart board, and ORBIT#1180 rose one place on each of 120 boards
- **WHEN** the import finishes
- **THEN** KESTREL leads the board climbers with +210 places on 1 chart board, ahead of ORBIT's +120

### Requirement: OFFICIAL-008 The week's counts are new and upscored chart-board entries
An import with a previous one MUST count its chart-board entries as the table says, and the players behind a new or
upscored entry MUST be the week's players active; an import with no previous one MUST have no counts.

| A chart-board row this week | Counts as |
|---|---|
| its player was not on that board last week | a new entry |
| its player was on that board last week with a lower score | an upscored entry |
| any other | neither |

#### Scenario: a player pushed down a board
- **GIVEN** NOVA#2210 kept the same score on a chart board and slipped one place
- **WHEN** the import finishes
- **THEN** that row is neither new nor upscored
- **AND** it does not make NOVA a player active

### Requirement: OFFICIAL-009 A debut is a player's first appearance on any chart board
A debut MUST be a player on a chart board in this import who holds no row on any chart board of the mix in any earlier
finished import, a row on a PUMBILITY board alone not counting as one; the baseline MUST have none. Every debut MUST be kept, ordered by the best place they landed, and
the week's debut count MUST count them all.

#### Scenario: a returning player
- **GIVEN** ORBIT#1180 was on a chart board three imports ago and on no board since
- **WHEN** this week's import finishes with ORBIT back on a chart board
- **THEN** ORBIT is not a debut

#### Scenario: a ranked player's first chart board
- **GIVEN** NOVA#2210 has been on the PUMBILITY board for three imports and never on a chart board
- **WHEN** this week's import finishes with NOVA on a chart board
- **THEN** NOVA is a debut

### Requirement: OFFICIAL-010 PUMBILITY gainers rank by value gained
Where the mix's PUMBILITY board stands in both imports, the three players whose PUMBILITY rose the most MUST be the
week's gainers, a tie going to the better place this week. A player who was not on last week's board MUST be
measured from that board's lowest value and from one place below its last row, the way OFFICIAL-006 counts them.

#### Scenario: a gainer new to the board
- **GIVEN** last week's PUMBILITY board ended at 13,000.00 with 7,000 rows, and NOVA#2210 was not on it
- **WHEN** this week's import finishes with NOVA at 15,984.50 and #1653
- **THEN** NOVA's gain is 2,984.50, from #7001 to #1653

### Requirement: OFFICIAL-011 The floors are what holds #100 and #1000 on the PUMBILITY board
For each of the ranks 100 and 1000 that the mix's PUMBILITY board reaches this import, the floor MUST be the value of
the board's row at that rank, beside last week's value at the same rank when last week's board reached it, and each
value MUST carry the lowest level at which fifty singles at the lowest SS score, each with a Superb Game plate, would
reach it under the per-chart PUMBILITY formula (see PMBCALC-001), or no level when none would.

#### Scenario: a short board
- **GIVEN** the mix's PUMBILITY board holds 640 rows this import
- **WHEN** the import finishes
- **THEN** its floors hold #100 alone

### Requirement: OFFICIAL-012 Each chart and folder keeps its standing record
Every chart board that has a level, co-op aside, MUST keep its best score ever as its standing record, and every
folder - one chart type at one level - MUST keep the best of its boards' scores; each import MUST raise a record only
when a score beats it. A board or folder without a record MUST take this import's best score silently, claiming no
world first and no new #1 for it. A record MUST be kept for the official boards alone.

#### Scenario: a chart's first board
- **GIVEN** a chart's board appears for the first time, its top score a 996,200
- **WHEN** the import finishes
- **THEN** 996,200 becomes the chart's standing record
- **AND** no world first or new #1 is claimed on it

### Requirement: OFFICIAL-013 A world first is the first time anyone reaches a grade, on a chart or a folder
On a chart board of level 24 or higher whose standing record falls this import, the new record MUST be a world first
when its grade band is higher than any the chart has reached, in this mix or any other, each score banded by the
grades of the mix it was earned on; the bands are every letter grade, with a perfect game, `PG`, above SSS+. A folder
first MUST be claimed in place of the chart first when the folder's best band rises above any the folder has reached
in any mix, on the folder's boards that hold its new best. The table says who is credited and how the list is
ordered. `World firsts · level 24+, first ever, any grade` MUST list each as its band's grade art, the chart, the
player and the score, a folder first framed and chipped `First in the folder · {S|D}{level}`, or "No new grade firsts
this week." when there are none.

| Case | World firsts |
|---|---|
| several players hold the new record score this week | each of them is credited |
| a later week matches the record | no one is credited |
| the record jumps several bands | only the highest new band is claimed |
| a folder no mix holds a record for | no folder first; its boards can claim chart firsts |
| a folder first | it absorbs the chart first it came from, and the folder's other boards can still claim their own chart firsts |
| ordering | folder firsts, then chart firsts, each by band, highest first, then by score |

#### Scenario: a band already reached on another mix
- **GIVEN** a chart's best score ever on Phoenix is an SS, its Phoenix 2 standing record is an S, and its folder has reached SSS on both mixes
- **WHEN** a Phoenix 2 import raises the record to an SS
- **THEN** no world first is claimed
- **AND** the new record is listed as a new #1

### Requirement: OFFICIAL-014 A new #1 must beat the standing record
On a chart board of level 24 or higher whose standing record falls this import without a world first, the players
holding the new record MUST each be a new #1, a perfect score aside, and the one who held first place last week MUST
be named as dethroned unless it is the same player. New #1s MUST be ordered by score, highest first.
`New #1s · level 24+, must beat the standing record` MUST show each as the chart, the player, the score and
`dethroned {name}`, or "Every record held this week." when there are none.

#### Scenario: matching the record
- **GIVEN** a D25's standing record is 998,410
- **WHEN** an import finds ORBIT#1180 at 998,410 on that board
- **THEN** no new #1 is claimed on it

### Requirement: OFFICIAL-015 The page's charts open their details on the Official board
Every chart This Week shows MUST open the chart details dialog on its `Official` board (see DETAILS-010), and a chart
the shown mix's catalog does not hold MUST show no chart, a new #1 naming it `?`. The rows of `Movers of the week`,
`Biggest board climbers`, the world firsts and the new #1s MUST mark the viewer, their rivals and their communities'
members (see VISIBLE-005), a rival matched by account or by a board tag the viewer holds as a rival. Every list MUST
print a player's name as the board player spec shows a board tag (see OPLAYER-002).

#### Scenario: a world first's chart
- **GIVEN** This Week lists a world first on Ugly Dee D25
- **WHEN** a visitor chooses its chart
- **THEN** the chart details dialog opens on Ugly Dee D25's `Official` board

### Requirement: OFFICIAL-016 This week on the boards heads a week with new or upscored entries
When the week's new and upscored entries add up to more than zero, This Week MUST head its lists with `This week on
the boards`, its sentence, three counts and the cards of the table, each card shown when it has something to show.
The sentence MUST read "{players} players left their mark — and {chart} fell to its first {band}." naming the highest
world first, or "{players} players left their mark on the chart boards." when the week has none or the catalog does not
hold its chart; the
highest world first is the one on the highest level, the better score breaking a tie.

| Part | Shows |
|---|---|
| `Chart board entries` | new and upscored entries together, with `{new} new · {upscored} upscored` |
| `Players active` | the week's players active, `on any chart board` |
| `World firsts` | how many world firsts the week has, `first ever, any grade` |
| `Biggest PUMBILITY gainer` | the first gainer: the gain, rounded as PUMBILITY gains are (see RATING-015), last week's and this week's PUMBILITY to two decimals, and `#{last week} → #{this week}` |
| `Highest world first` | the highest world first: its chart, `First`, its band's art, its score and its player |
| `Biggest board climber` | the first board climber: `+{places}`, `places · {boards} chart boards`, and ` · {n} new` |
| `Top 100 · Top 1000 floors — 50× SS` | each floor: `#{rank}`, `Lv.{last week} → Lv.{this week}` when the level moved, `Lv.{level} held` when it did not, `—` with no level, the value to two decimals with `▲` and its rise when it rose, and "what it takes to hold each rung of the PUMBILITY board" |
| `Debuted this week {count}` | the first six debuts, each linking to `/OfficialLeaderboards/Players?player=<tag>`, a `+{n} more` that shows every debut kept, and "first-ever appearance on any chart board" |

#### Scenario: a big debut class
- **GIVEN** 40 players debuted this week
- **WHEN** a visitor chooses `+34 more`
- **THEN** all 40 debuts show

### Requirement: OFFICIAL-017 With the switch on, This Week reads the supplemented boards
With `PIU Scores Supplemented` on, This Week MUST show highlights worked out from the boards with PIU Scores players
folded in (see SUPPL-007, SUPPL-008), under OFFICIAL-006 to OFFICIAL-011, measured against
last week's boards read the same way, and MUST show no world firsts and no new #1s. Those highlights MUST be worked
out each time PIU Scores players are folded into an import, replacing the previous ones, and the first time a mix's
players are folded in MUST work out none.

#### Scenario: the switch on
- **GIVEN** a week whose official boards hold three world firsts, the boards with PIU Scores players folded in have movers, and the switch is on
- **WHEN** a visitor opens `/OfficialLeaderboards`
- **THEN** the world firsts say "No new grade firsts this week."
- **AND** the movers are counted on the PUMBILITY board with PIU Scores players folded in

### Requirement: OFFICIAL-018 The maintainer can work every week out again
`Rebuild weekly highlights` on `/Admin/OfficialLeaderboards` (see NAV-017), for the page's mix, and Work the weekly
highlights out again on the admin home (see ADMIN-010), for the mix picked beside it, MUST clear every highlight, the
supplemented ones included, and every standing record, and work out every finished import's official highlights again
under OFFICIAL-005 to OFFICIAL-014, in the order they finished, the first silent like a baseline and each judged against
the imports before it, and the page MUST then say "Highlight rebuild queued"; it MUST post no digest. The page's button
MUST stay off once pressed until the page's mix changes.

#### Scenario: a rebuild
- **GIVEN** Phoenix 2 has eleven finished imports
- **WHEN** the maintainer chooses `Rebuild weekly highlights` with Phoenix 2 picked
- **THEN** all eleven imports' highlights are worked out again, the oldest with none
- **AND** no Discord post is made

### Requirement: OFFICIAL-019 The digest posts when a week's import finishes
When a mix's weekly import finishes, including one the maintainer finishes by hand, and it is not the mix's baseline,
PIU Scores MUST post one digest card to every Discord channel subscribed to the Official Leaderboards feed for that
mix (see FEEDS-001), composed once for each language those channels use (see FEEDS-009); it MUST post nothing
when no channel subscribes. The digest MUST read the official highlights, never the supplemented ones. The card
renders as every card PIU Scores sends to Discord does (see BOT-017).

#### Scenario: a baseline import
- **GIVEN** two channels subscribe to the Phoenix 2 Official Leaderboards feed
- **WHEN** Phoenix 2's first weekly import finishes
- **THEN** no digest is posted

### Requirement: OFFICIAL-020 The digest follows This Week's header, in a fixed order
The digest MUST open with `This week on the official boards` and a line holding `[{mix}] ` for every mix but Phoenix,
then `vs {month and day}` of the import it is measured against, or `first week`, then ` · ` and This Week's sentence
(see OFFICIAL-016) when the week has counts; the card MUST wear the highest world first's song jacket, or no picture
when the week has no world first or the catalog does not hold that one's chart. The sections of the table MUST follow in its order, each when it
has something to show, divided from one another, and the card MUST close with `{mix} · PIU Scores official mirror`
after the mix's mark, in the mix's accent color, and links `This Week` to `/OfficialLeaderboards` and `What It Takes` to
`/OfficialLeaderboards/WhatItTakes`. A week with none of the sections MUST post nothing.

| Section | Shows |
|---|---|
| the counts | `**{entries}** board entries · **{players}** players active · **{debuts}** debuts`, then `{new} new · {upscored} upscored` |
| `📈 Biggest PUMBILITY gain` | the first gainer: `{name} **+{gain}** to {PUMBILITY} · #{last week} → **#{this week}**` |
| `🧗 Biggest board climber` | the first board climber: `{name} **+{places} places** across {boards} chart boards`, and ` · {n} new` |
| `🎟 What holds the rungs — 50× AAA on singles` | each floor: its rank, `Lv.{last week} → **Lv.{this week}**` when the level moved or `**Lv.{level}**`, `—` with no level, the value, and `▲{rise}` when it rose; each level the lowest at which fifty singles at the lowest AAA score, each with a Superb Game plate, would reach the value |
| `🌍 World firsts` | up to six world firsts, highest level first, the better score breaking a tie: the chart's difficulty, `**{song}**` or `a chart` when the catalog does not hold it, `World First`, the band's grade art, the player, and ` · {S|D}{level} folder first` for a folder first |

#### Scenario: a week with no world first
- **GIVEN** a Phoenix 2 week with counts, a gainer and a board climber but no world first
- **WHEN** the digest posts
- **THEN** it has no `World firsts` section
- **AND** the card wears no picture

### Requirement: OFFICIAL-021 The digest's names, numbers and links
Each player in the digest MUST be named as the board player spec shows a board tag (see OPLAYER-002), linked to
`/OfficialLeaderboards/Players?player=<tag>` with the whole tag URL-escaped. Counts MUST be grouped in the channel's
language, PUMBILITY values and gains MUST print to two decimals, a floor's rise MUST print whole, and ranks MUST
print ungrouped.

#### Scenario: a Portuguese channel
- **GIVEN** a channel subscribed in Português, and a week with 12,480 board entries
- **WHEN** the digest posts
- **THEN** that channel's counts line prints the entries as **12.480**

### Requirement: OFFICIAL-022 `GET api/v2/official/weekly-highlights` serves the week to tools
`GET api/v2/official/weekly-highlights` MUST answer with the latest finished import's highlights for the required
`mix` (see APICONV-003), from any credential v2 accepts (see APIAUTH-001) and within the v2 rate limit (see
APIAUTH-008), read with PIU Scores players folded in
when `supplemented` is `true` and as the official site published them otherwise; a mix with no finished import MUST
be refused 404 `not-found` with "No weekly snapshot has been sealed for this mix yet.". Every player MUST carry
`playerId`, PIU Scores' own number for the board player, `gameTag` in full, `avatarUrl`, the board player's avatar as
PIU Scores keeps it, or null, and `isSupplemented`, and never a PIU Scores account (see OPLAYER-019).

| Field | Holds |
|---|---|
| `snapshotAt`, `previousSnapshotAt` | when this import and the one it is measured against finished; `previousSnapshotAt` null when there is none |
| `pulse` | `newEntries`, `upscoredEntries`, `playersActive`, `debutCount`; null when the import has no counts |
| `movers` | each mover's `player`, `previousRank`, `newRank` and `pumbility` |
| `gainers` | all three gainers' `player`, `previousPumbility`, `newPumbility`, `previousRank`, `newRank` |
| `debuts` | every debut's `player` and `bestPlace` |
| `boardsClimbed` | each board climber's `player`, `boardsClimbed`, `netPlacesGained` and `newBoards` |
| `worldFirsts` | each world first's `player`, `chartId`, `chartType`, `level`, `gradeBand`, `score` and `isFolderFirst` |
| `newNumberOnes` | each new #1's `player`, `chartId`, `score` and `dethroned`, null when no one is named |
| `floors` | each floor's `rank`, `value`, `previousValue`, `levelForSS` and `previousLevelForSS` |

#### Scenario: a mix with no official boards
- **GIVEN** a tool holding a valid tool key, and no weekly import of XX has ever finished
- **WHEN** it calls `GET api/v2/official/weekly-highlights?mix=XX`
- **THEN** the answer is 404 with a problem document of type `not-found`
