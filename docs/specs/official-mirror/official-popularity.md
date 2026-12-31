---
prefix: POPULAR
claims:
  routes: [/OfficialLeaderboards/Popularity]
  api: [GET api/v2/official/popularity]
---
# Popularity - the official play ranking, week by week

## Purpose

The official PIU site ranks every chart of Phoenix and Phoenix 2 by how much it was played in the month. PIU Scores
reads that ranking with each weekly import of the official boards and keeps it with that week, so a chart's place can be
followed from week to week. The ranking is shown on `/OfficialLeaderboards/Popularity`, by chart or by song, to anyone,
signed in or not; it feeds the Popularity tier list, which bands each folder's charts by how played they are and which
`GET api/tierlist/popularity` serves (see CTIER-017); it gives a chart's details on `/Charts` its two popularity places;
and partner tools read it through the API. The official site's own behavior is not described here, nor are the weekly
import itself (see SWEEP-003), the Official Leaderboards header and tabs (see OFFICIAL-001), or the PIU Scores
Supplemented reading, which have specs of their own.

## Requirements

### Requirement: POPULAR-001 Each weekly import reads the play ranking
Each weekly import of a mix's official boards MUST read the official play ranking at its `Popularity` stage (see
SWEEP-003) and keep it with that week, readable once the week is sealed (see SWEEP-011) and not before. A ranking that
cannot be read MUST fail the run (see SWEEP-014), leaving the ranking of the latest sealed week the one shown. The
ranking's history MUST start with the first week an import kept one: no earlier week is filled in.

#### Scenario: a Sunday import
- **GIVEN** the Phoenix 2 boards were last imported a week ago
- **WHEN** this week's Phoenix 2 import is sealed
- **THEN** this week's play ranking is the one `/OfficialLeaderboards/Popularity` shows for Phoenix 2

### Requirement: POPULAR-002 How the official ranking is read
The ranking MUST be read page after page of 50 tiles until the official site serves a page of fewer than 50, for the
calendar month holding the day before the read, Phoenix 2's with the service sign-in (see SWEEP-009) and Phoenix's
without signing in, each tile as the table says. A tile that is skipped MUST still count toward its page's 50, and the
places MUST be kept as the site printed them, with no renumbering. A read that fails, for any reason the table gives
or any other, MUST keep nothing from it.

| Official ranking tile | In PIU Scores |
|---|---|
| the place number | the chart's place, as printed |
| no place number, and a gold, silver or bronze medal | place 1, 2 or 3 |
| no place number and no medal, or another medal | the tile is skipped |
| the song name | read through the official import's song-name corrections (see IMPMAP-006); a tile with no song name is skipped |
| the step ball's level digits | the level they spell; a level of 0 skips the tile, except for 1948, read as level 29; a tile with no level digits fails the read |
| the step ball's type art | art named for one letter: `c` CoOp, `s` Single, `d` Double, any other letter skips the tile; art named any other way reads as SinglePerformance; a tile with no type art fails the read |
| song, type and level together | the chart of that song, type and level on the mix; none there, and the tile goes to Missing charts (see SWEEP-020) instead of the ranking |
| the jacket image | not kept; a tile without one fails the read |

#### Scenario: a medal tile
- **GIVEN** the official ranking's first tile shows a gold medal for Papasito S20
- **WHEN** an import reads the ranking
- **THEN** Papasito S20 is at place 1

#### Scenario: a chart missing from the catalog
- **GIVEN** a tile names a D24 of a song PIU Scores holds with no D24 on Phoenix 2
- **WHEN** an import reads the Phoenix 2 ranking
- **THEN** the tile is listed under Missing charts
- **AND** no chart is ranked from it

### Requirement: POPULAR-003 A place below 1 is not a place
A chart read with a place of 1 or more MUST be kept at that place for the week; a chart read with any other place, -1
among them, MUST NOT be kept on the week's ranking, though it still takes its band on the Popularity tier list (see
POPULAR-006).

#### Scenario: an unranked chart
- **GIVEN** the ranking reads Papasito S20 at place 5 and Move Like This S18 at place -1
- **WHEN** the import keeps the ranking
- **THEN** the week's ranking holds Papasito S20 at place 5
- **AND** Move Like This S18 is not on it

### Requirement: POPULAR-004 The maintainer can read the ranking again
`Refresh popularity` on `/Admin/OfficialLeaderboards` (see SWEEP-017) MUST read the play ranking of the page's mix again
as POPULAR-002 says and keep it with the latest sealed week in place of the one kept there, banding the charts it
matches again (see POPULAR-006); that week's boards, highlights and seal time MUST stay as they were, and no new run
MUST appear among the import runs. With no sealed week for the mix, a press MUST change nothing. The ranking kept MUST
be removed before the new one is read, so a read that fails leaves the latest sealed week with no ranking, and reads
then answer an older one as POPULAR-005 says.

#### Scenario: refreshing a ranking
- **GIVEN** the latest sealed Phoenix 2 week holds a ranking read on Sunday
- **WHEN** the maintainer presses `Refresh popularity` for Phoenix 2 on Tuesday
- **THEN** that week holds the ranking read on Tuesday
- **AND** no new run appears among the import runs

### Requirement: POPULAR-005 What a read of the ranking holds
A read of a mix's ranking MUST look at the mix's latest sealed weeks, eight by default, and answer the ranking of the
newest among them that holds one, every chart on it once, lowest place first, each with the fields the table names.
A read MUST show a change from the next time it is read.

| Field | What it holds |
|---|---|
| place | the chart's place on that ranking |
| previous place | the chart's place on the next older week looked at that holds a ranking; none when there is no such week or the chart is not on it |
| recent places | the chart's places on every week looked at that ranks it, oldest first |

#### Scenario: a chart's trend
- **GIVEN** the last three sealed Phoenix 2 weeks ranked Papasito S20 at 4, then 3, then 1
- **WHEN** a visitor opens `/OfficialLeaderboards/Popularity` on Phoenix 2
- **THEN** Papasito S20 is at place 1, its previous place 3
- **AND** its recent places read 4, 3, 1

#### Scenario: a week with no ranking
- **GIVEN** the newest sealed Phoenix 2 week holds no ranking and the one before it ranks Papasito S20 at 2
- **WHEN** a visitor opens `/OfficialLeaderboards/Popularity` on Phoenix 2
- **THEN** Papasito S20 is at place 2

### Requirement: POPULAR-006 The Popularity tier list bands each folder by its places
Each read of the ranking MUST band every chart it matched into the mix's Popularity tier list as it reads them, before
the week is sealed (see SWEEP-011), keeping its place as the chart's order, against the mean and the sample standard
deviation of the places read for the charts of its type and level, a place of -1 included in both. The band MUST be the
first row of the table the chart's place fits, written with the tier list's own category names (see TIERS-006).

| A chart's place, against its folder's mean (m) and standard deviation (s) | Its band |
|---|---|
| -1 | `Unrecorded` |
| below m - 1.5s | `Overrated` |
| below m - s | `VeryEasy` |
| below m - s/2 | `Easy` |
| below m + s/2 | `Medium` |
| below m + s | `Hard` |
| below m + 1.5s | `VeryHard` |
| any other, and every ranked chart that is alone in its folder | `Underrated` |

#### Scenario: the most played chart of its folder
- **GIVEN** the ranking places Phoenix 2's S20 charts at 10, 400, 410, 420, 430 and 900
- **WHEN** an import reads the ranking
- **THEN** the S20 at place 10 is banded `VeryEasy`
- **AND** the S20 at place 400 is banded `Medium`
- **AND** the S20 at place 900 is banded `Underrated`

### Requirement: POPULAR-007 A chart keeps its band until the ranking reads it again
A chart's band on the Popularity tier list MUST change only when a read of the ranking matches the chart, and a chart
a read does not match MUST keep the band and order it last had.

#### Scenario: a chart the ranking stopped serving
- **GIVEN** Witch Doctor D24 was banded `Medium` last week and this week's ranking serves no tile for it
- **WHEN** this week's import reads the ranking
- **THEN** Witch Doctor D24 is still banded `Medium`

### Requirement: POPULAR-008 The Popularity page shows the mix's ranking
`/OfficialLeaderboards/Popularity` MUST show the ranking of the mix the Official Leaderboards pages show (see
CURMIX-007), as the table says, offering a `Charts` and a `Songs` view and showing `Charts` until `Songs` is picked.
On the `Charts` view a caption MUST read "{0} charts ranked · Official play ranking - trend deepens weekly as snapshots
accumulate.", the count being every chart on the ranking, and with no ranking only "Official play ranking - trend
deepens weekly as snapshots accumulate.".

| State | What the page shows |
|---|---|
| reading the ranking | a placeholder block |
| no ranking for the mix | "No popularity snapshot yet - it lands with the weekly import." |
| a ranking | the view picked |

#### Scenario: the first visit to a mix with no ranking yet
- **GIVEN** no sealed Phoenix week holds a ranking
- **WHEN** a visitor opens `/OfficialLeaderboards/Popularity` on Phoenix
- **THEN** the page says "No popularity snapshot yet - it lands with the weekly import."

### Requirement: POPULAR-009 The Leaderboard lists every chart by its place
The `Charts` view MUST end in a `Leaderboard` table of the charts on the ranking, lowest place first, 50 rows a page,
with the columns the table names; the chart's name, the `Chart Details` button and every card and chip on the `Charts`
view MUST open the chart's details (see DETAILS-010).

| Column | What it shows |
|---|---|
| `Place` | the chart's place |
| `Chart` | the chart's difficulty, jacket and song name |
| `Song Artist` | the song's artist |
| `Step Artist` | the chart's step artist, or "—" when it has none |
| (trend) | the chart's place history, when it has more than one recent place, and its trend mark (see POPULAR-010) |
| (info) | a `Chart Details` button |

#### Scenario: the second page
- **GIVEN** the Phoenix 2 ranking holds 4,037 charts
- **WHEN** a visitor moves to the Leaderboard's second page
- **THEN** it lists the ranking's 51st to 100th charts

### Requirement: POPULAR-010 A trend mark says how far a chart moved
Each chart and song row MUST carry a trend mark comparing its place with its previous place, as the table says, and
the place history MUST draw the recent places with the lowest place highest.

| The previous place | The mark |
|---|---|
| none | "＊", "New this week" on hover |
| higher than the place | "▲" and the places gained |
| lower than the place | "▼" and the places lost |
| the same | "—" |

#### Scenario: a climbing chart
- **GIVEN** Papasito S20 was at place 3 and is now at place 1
- **WHEN** a visitor reads the Leaderboard
- **THEN** Papasito S20's row shows "▲2"

### Requirement: POPULAR-011 A folder narrows the Leaderboard, its places unchanged
The `Charts` view MUST offer a folder picker with the mix's Singles and Doubles folders and no CoOp, picking no folder
until one is picked; a folder picked MUST narrow the Leaderboard to that folder's charts, keeping each chart's place on
the whole ranking, and a button labelled `All Folders` MUST bring every chart back. A folder with no chart on the
ranking MUST say "Nothing from this folder is on the popularity board.".

#### Scenario: picking a folder
- **GIVEN** the ranking holds Papasito S20 at place 1 and Witch Doctor D24 at place 2
- **WHEN** a visitor picks the Doubles 24 folder
- **THEN** the Leaderboard lists Witch Doctor D24 alone, at place 2

### Requirement: POPULAR-012 The top of the board, with no folder picked
On the `Charts` view with no folder picked, the page MUST show the cards and chips the table names above the
Leaderboard, and with a folder picked, or on the `Songs` view, it MUST NOT.

| Section | What it holds |
|---|---|
| `Hottest Charts` | the three charts at the lowest places, each with its jacket, difficulty, song name, place and trend mark |
| `Coldest Charts` | the three charts at the highest places, each with its place over the number of charts ranked |
| `Biggest Movers` | only when some chart has a previous place: the four charts with a previous place that moved furthest either way, then the two best-placed charts with none, starred with their place |

#### Scenario: a debut among the movers
- **GIVEN** Move Like This S18 is new on the ranking at place 3, and the other charts on it held places last week
- **WHEN** a visitor opens the `Charts` view with no folder picked
- **THEN** `Biggest Movers` shows Move Like This S18 starred "＊", with its place, 3

### Requirement: POPULAR-013 Two graphs read the ranking per folder
On the `Charts` view with no folder picked, the page MUST show each graph the table names whenever one of its lines
holds more than one level, one line for Single charts and one for Double charts, levels along the bottom.

| Graph | Each level's point | Its note |
|---|---|---|
| "Folder heat - the median chart's standing per folder (red = Singles, green = Doubles); higher is hotter" | the median place of the level's charts, as a percent of the charts ranked to one decimal, shaded from its 25th to its 75th percentile, the top of the graph being the top of the ranking | "Biased towards smaller folders" |
| `Weighted Sum Popularity` | the sum, over the level's charts, of the number of charts ranked less the chart's place | "Biased towards larger folders" |

#### Scenario: a hot folder
- **GIVEN** 1,000 charts are ranked, the S20 charts at places 10, 20 and 400 and the S22 charts at 100 and 200
- **WHEN** a visitor reads Folder heat
- **THEN** the Singles line at level 20 is at 2.0

### Requirement: POPULAR-014 The Songs view ranks each song by its best chart
The `Songs` view MUST list the 100 songs whose best chart holds the lowest place, numbered from 1, each with its
jacket, its name and a trend mark comparing its best chart's place with its best previous place; it MUST read the
whole ranking whatever folder was picked, offering no folder picker.

#### Scenario: a song with two charts
- **GIVEN** the ranking holds Papasito S20 at place 4 and Papasito D21 at place 2
- **WHEN** a visitor opens the `Songs` view
- **THEN** Papasito is one row, ranked by place 2

### Requirement: POPULAR-015 The Supplemented switch adds nothing here
The ranking MUST be the official site's own with the PIU Scores Supplemented switch on or off, and with the switch on
and a ranking shown, the page MUST say "Popularity always comes from the official leaderboards. It's ranked on full
play data, not on a truncated board, so there's nothing for PIU Scores to add.".

#### Scenario: the switch on
- **GIVEN** a visitor has the PIU Scores Supplemented switch on
- **WHEN** they open `/OfficialLeaderboards/Popularity` on Phoenix 2
- **THEN** the page says the ranking has nothing for PIU Scores to add
- **AND** the places are the same as with the switch off

### Requirement: POPULAR-016 A phone shows the jacket in place of the name
At a width of 760 pixels or less, the Leaderboard MUST NOT show the song name, the `Song Artist` and `Step Artist`
columns or the place history, keeping the difficulty and the jacket.

#### Scenario: on a phone
- **GIVEN** a visitor reads the Leaderboard 390 pixels wide
- **WHEN** the page lays out
- **THEN** each row shows its place, difficulty, jacket and trend mark
- **AND** no song name or artist

### Requirement: POPULAR-017 A chart's popularity places in its details
For a chart of a mix scored the Phoenix way, the details opened from `/Charts` MUST read the chart's places as the table
says, under `Played` on the `Stats` tab, the ranking being read once per visit to the page for each mix its results
show, and MUST show neither line for a chart not on the ranking or one stepped into (see DETAILS-017).

| Line | The place |
|---|---|
| "Popularity overall", then "· #" and the place | the chart's place on its mix's ranking (see POPULAR-005) |
| "Popularity in", the chart's difficulty, then "· #" and the place | its place among the charts of its own type and level on the ranking, the lowest place first |

#### Scenario: the most played chart of a folder
- **GIVEN** Wire Shock D20 is at place 412 on Phoenix's ranking, and no other Phoenix D20 holds a lower place
- **WHEN** a visitor opens Wire Shock D20's details from `/Charts` on Phoenix
- **THEN** `Played` reads "Popularity overall" with place 412
- **AND** "Popularity in D20" with place 1

### Requirement: POPULAR-018 `GET api/v2/official/popularity` serves the ranking to tools
`GET api/v2/official/popularity` MUST answer a mix's ranking as POPULAR-005 reads it, as one page (see APICONV-006),
lowest place first, each row carrying `chartId`, `place`, `previousPlace` and `recentPlaces`, with no PIU Scores
player in it, to any credential (see APIAUTH-001) within the v2 rate limit (see APIAUTH-008). It MUST require the mix
(see APICONV-003), and MUST read `trendSnapshots` as how many sealed weeks to look at: 8 when not sent or not a number
(see APICONV-010), a value below 1 read as 1 and above 52 as 52. A mix with no ranking MUST be answered with no rows.

#### Scenario: a short window
- **GIVEN** the last eight sealed Phoenix 2 weeks each rank Papasito S20
- **WHEN** a tool asks for Phoenix 2 with `trendSnapshots=2`
- **THEN** Papasito S20's `recentPlaces` holds two places

#### Scenario: a window out of range
- **GIVEN** Phoenix 2 has three sealed weeks, each ranking Papasito S20
- **WHEN** a tool asks for Phoenix 2 with `trendSnapshots=500`
- **THEN** Papasito S20's `recentPlaces` holds three places
