---
prefix: WEEKLY
claims:
  routes: [/WeeklyCharts]
  api: [GET api/weeklyCharts, GET api/weeklyCharts/scores, GET api/v2/weekly-charts, GET api/v2/weekly-charts/scores]
  jobs: [update-weekly-charts]
  events: [WeeklyChartsRotatedEvent, UserWeeklyChartsProgressedEvent]
---
# Weekly Charts - this week's charts, their leaderboards and the monthly standings

## Purpose

Phoenix, Phoenix 2, Rise and Rise Arcade each run a weekly board of their own: a set of charts drawn every Monday, one
from each difficulty bucket, a leaderboard on every chart, and a monthly leaderboard built from each player's best
entries of the month. Players find it on `/WeeklyCharts` and record scores there, and their scores also enter on their
own: from an official import on Phoenix and Phoenix 2, and on Rise and Rise Arcade, which have no official site, from
the plays a tool posts. The home dashboard's Weekly Charts widget shows it too (see COMPWID-004).
Anyone can read the boards without signing in, and partner tools read them through the API. The Daily Step shares the
page and has its own spec (see DAILY-009), as do the official import (see IMPMAP-013), the plays a tool posts (see
PLAYAPI-001), the API's keys and limits (see APIAUTH-001, APIAUTH-008), and the Discord posts (see FEEDS-011, CARD-007)
and milestones (see HILITE-017) that react to the board.

## Requirements

### Requirement: WEEKLY-001 Phoenix, Phoenix 2, Rise and Rise Arcade each run a board
Phoenix, Phoenix 2, Rise and Rise Arcade MUST each run a weekly board with its own charts, its own charts not yet drawn
(see WEEKLY-017), entries, history and monthly leaderboard, and on any other mix `/WeeklyCharts` MUST say the mix has
no rotation of its own yet and show no board.

#### Scenario: an XX viewer
- **GIVEN** a visitor's mix in view is XX
- **WHEN** they open `/WeeklyCharts`
- **THEN** the page says "Boards run per mix, and this one doesn't have its own rotation yet."
- **AND** no charts or leaderboards are shown

#### Scenario: one chart on two boards
- **GIVEN** this week's Rise Arcade board and this week's Phoenix 2 board both hold Conflict S20
- **WHEN** PlayerOne records 950,000 on Conflict S20 from the Rise Arcade board
- **THEN** Conflict S20's leaderboard on the Rise Arcade board lists PlayerOne
- **AND** its leaderboard on the Phoenix 2 board does not

#### Scenario: a draw on one mix leaves the other's pool alone
- **GIVEN** Conflict S20 has not been drawn on Rise Arcade since its bucket last started over
- **WHEN** a Phoenix 2 rotation draws Conflict S20
- **THEN** Conflict S20 is still among Rise Arcade's charts not yet featured

### Requirement: WEEKLY-002 The board rotates on the first daily run after its week ends
Where recurring jobs are not parked (see JOBS-003), `update-weekly-charts` MUST run every day at 05:00 UTC
for each mix that runs a board (see WEEKLY-001). A run MUST rotate a mix's board only once none of its charts is live,
and a mix with no charts in its catalog MUST be skipped. A rotation MUST record the finished week (see WEEKLY-012),
clear the board, draw the next charts (see WEEKLY-003) and set them to expire at 05:00 UTC on the following Monday,
which the page words as "rotates Monday midnight ET".

#### Scenario: the Monday rotation
- **GIVEN** the Phoenix 2 board's charts expire at 05:00 UTC on Monday 2026-11-23
- **WHEN** `update-weekly-charts` runs at 05:00 UTC on 2026-11-23
- **THEN** the finished week's placements are recorded
- **AND** the board holds newly drawn charts that expire at 05:00 UTC on Monday 2026-11-30

#### Scenario: a run inside the week
- **GIVEN** the Phoenix board's charts expire at 05:00 UTC on Monday 2026-11-30
- **WHEN** `update-weekly-charts` runs at 05:00 UTC on Wednesday 2026-11-25
- **THEN** the board keeps its charts and its entries

#### Scenario: a mix's first board runs a short week
- **GIVEN** Rise has never had a weekly board
- **WHEN** `update-weekly-charts` runs at 05:00 UTC on Wednesday 2026-12-02
- **THEN** the Rise board holds newly drawn charts that expire at 05:00 UTC on Monday 2026-12-07

### Requirement: WEEKLY-003 One chart per bucket, none repeated until its bucket runs out
A rotation MUST draw one chart at random from each bucket below, among the charts it has not drawn since the bucket
last started over; once every chart in a bucket has been drawn, the bucket MUST start over with all of its charts.
Charts below level 10 MUST NOT be drawn, co-op charts aside. The buckets MUST go by the mix's folders: its doubles are
the charts of the type that fills its Doubles folder (see RATING-003) - Double on Phoenix, Phoenix 2 and Rise Arcade,
Half-Double on Rise.

| Bucket | Its charts |
|---|---|
| Co-op for 2 players | the 2-player co-op charts |
| Co-op for 3 to 5 players | the 3-, 4- and 5-player co-op charts |
| Singles 25 | the S25 and S26 charts |
| Doubles 27 | the doubles at 27, 28 and 29: D27, D28 and D29, or HD27, HD28 and HD29 on Rise |
| Each other chart type and level, from 10 up | that type's charts at that level |

#### Scenario: a drawn chart waits its turn
- **GIVEN** the D23 bucket holds four charts, three of them drawn since it last started over
- **WHEN** the next rotation draws
- **THEN** the fourth D23 chart is drawn

#### Scenario: a bucket that has run out starts over
- **GIVEN** every chart in the Singles 25 bucket has been drawn since it last started over
- **WHEN** the next rotation draws
- **THEN** the bucket starts over
- **AND** the week's Singles 25 chart is drawn from all of its charts

#### Scenario: Rise's top half-doubles share a bucket
- **GIVEN** Rise holds one HD27 and one HD28, neither drawn since the Doubles 27 bucket last started over
- **WHEN** the next Rise rotation draws
- **THEN** the board holds one of the two
- **AND** not the other

### Requirement: WEEKLY-004 The board reads hardest first
The board MUST list its charts by level, highest first, a level's singles before its other charts, with the co-op
charts after all the rest - 3 to 5 players before 2 - and charts that tie on all of that in song-name order.

#### Scenario: a mixed board
- **GIVEN** this week's board holds an S22, a D22, a D24, a 2-player co-op chart and a 3-player co-op chart
- **WHEN** a visitor opens `/WeeklyCharts`
- **THEN** the charts read D24, S22, D22, the 3-player co-op chart, then the 2-player co-op chart

### Requirement: WEEKLY-005 A signed-in player records a score from the chart's card
A signed-in player MUST find a Record button on every chart card outside the Compact density, and a visitor who is
not signed in MUST NOT; the record dialog MUST open filled in with the player's current entry on that chart, or with
no score and Superb Game (NM on Rise) when there is none, and MUST take a score from 0 to 1,000,000 - showing beside
it the letter grade it earns on the mix (see PSCALC-002), Submit staying off until one is given - a plate from the
mix's list in the first table, and an optional photo, then say "Recorded" and reload the page with the entry on the
board. A score recorded there MUST NOT be saved as the player's score anywhere else.

| | On Phoenix and Phoenix 2 | On Rise and Rise Arcade |
|---|---|---|
| Above the score | "Importing with your PIUGAME login records scores automatically — manual entry is the fallback." | nothing |
| The plate list | the eight plates by their shorthand, left empty ("Leave empty if broken.") to record a broken run with Rough Game as its plate | the Record Score form's (see RECORD-003): "Broken", then the mix's awards by their shorthand; "Broken" records a broken run with no plate, and left empty it records a pass with no plate |
| A broken entry opens with | no plate | "Broken" |

| Case | What happens |
|---|---|
| A photo | one file, the picker offering PNG, GIF and JPEG |
| A photo over 10 MB | refused: "Your file was larger than 10MB, please reduce it and try again." |
| A photo upload fails | "There was an error while uploading your image, please try again."; the score can still be recorded |
| Recording fails | "There was an error while recording the score." |
| A finished week's card | the Record button is there too; what it records is kept only as WEEKLY-007 allows |

#### Scenario: recording a broken run
- **GIVEN** PlayerOne is signed in, viewing Phoenix 2, with no entry on this week's D24
- **WHEN** they record 912,345 with the plate left empty
- **THEN** their D24 entry is 912,345, broken
- **AND** it carries the Rough Game plate

#### Scenario: the record dialog on Rise
- **GIVEN** PlayerTwo is signed in, viewing Rise, with no entry on this week's HD21
- **WHEN** they open the record dialog on HD21
- **THEN** its plate list reads "Broken", NM, FC and PG, with NM picked
- **AND** it says nothing about importing with PIUGAME

#### Scenario: a pass with no mark on Rise
- **GIVEN** PlayerTwo is signed in, viewing Rise, with no entry on this week's HD21
- **WHEN** they record 905,000 with the plate cleared
- **THEN** their HD21 entry is a 905,000 pass with no plate

### Requirement: WEEKLY-006 An official import enters the board on its own
When an official import has read a player's recent plays - before it saves any score, so an import that fails
afterwards still enters the board (see IMPMAP-013) - every imported score on a chart on that mix's current board
MUST be entered for the player as a submission (see WEEKLY-008) marked as imported, as the table says, and
imported scores on other charts MUST NOT be entered.

| `ScoreImportCompletedEvent` field | On the weekly board |
|---|---|
| `UserId`, `Mix` | the player and the board |
| each of `Scores`, by its `ChartId` | one submission when the chart is on the board; ignored otherwise |
| `Score` | the submission's score |
| `Plate` | the submission's plate; empty, or not a plate's name, is no plate |
| `IsBroken` | whether the submission is broken |
| `EventId`, `OccurredAt`, `SchemaVersion`, `Source` | not used |
| (none) | the submission is marked as imported and carries no photo |

#### Scenario: an import mid-week
- **GIVEN** this week's Phoenix board holds an S21, and PlayerTwo's import brings scores on that S21 and on an S19 that is not on the board
- **WHEN** the import completes
- **THEN** PlayerTwo's S21 score is in S21's full leaderboard, marked ✔
- **AND** nothing is entered for the S19

### Requirement: WEEKLY-007 Only the current week's charts take entries
An entry MUST be kept only when its chart is on its mix's current board, whether or not that board's week has ended,
and any other entry MUST be dropped without an error.

#### Scenario: a score recorded on last week's card
- **GIVEN** PlayerThree is viewing last week's board, and its D21 is not on this week's board
- **WHEN** they record 950,000 on that D21
- **THEN** the dialog says "Recorded"
- **AND** no entry is kept

### Requirement: WEEKLY-008 One entry per player per chart, improved by each submission
A player MUST hold at most one entry per chart on the board, each new submission - recorded, imported or posted by a
tool (see WEEKLY-025) - MUST change it as the table says, and the entry's competitive level MUST be refreshed with
every submission: the player's singles level on a single, their doubles level on a chart of the type that fills the
mix's Doubles folder (see RATING-003) - a double, or a half-double on Rise - and their overall level on any other
chart.

| A new submission that | The entry |
|---|---|
| scores higher | takes the new score, and the new submission's source |
| scores the same or lower | keeps its score and its source |
| passes, where the entry is broken | becomes a pass with the new plate, keeping the higher of the two scores |
| carries a higher plate, where the entry is a pass | takes the new plate |
| is broken, where the entry is a pass | stays a pass with its plate, even when the new score replaced its own |
| carries a photo | takes the photo |
| carries no photo | keeps the photo it had |

#### Scenario: a lower score never demotes an imported entry
- **GIVEN** PlayerOne's imported 985,000 on S23 is marked ✔ and has a photo
- **WHEN** they record 960,000 on S23 with no photo
- **THEN** the entry stays 985,000, marked ✔, with its photo

#### Scenario: a half-double carries the doubles level
- **GIVEN** PlayerThree's Rise singles competitive level is 21.4 and their doubles level 18.2
- **WHEN** they record a score on this week's Rise HD19
- **THEN** their HD19 entry carries 18.2

### Requirement: WEEKLY-009 How a chart's entries are placed
A chart's places MUST go by score, highest first: equal scores share a place, the next place skips one for each
player tied, and a broken entry ranks by its score like a pass. These are the places a chart's card shows, a
finished week keeps and `UserWeeklyChartsProgressedEvent` carries. A chart's full leaderboard MUST instead list every
pass before every broken entry, each group highest score first, numbering the rows in that order, with two rows
sharing a place only when they have the same score and both are passes or both broken.

#### Scenario: a tie
- **GIVEN** S22's entries are PlayerOne 990,000, PlayerTwo 975,000, PlayerThree 975,000 and PlayerFour 940,000 broken
- **WHEN** a visitor opens S22's leaderboard
- **THEN** the places read:

| Player | Score | Place |
|---|---|---|
| PlayerOne | 990,000 | 1 |
| PlayerTwo | 975,000 | 2 |
| PlayerThree | 975,000 | 2 |
| PlayerFour | 940,000, broken | 4 |

#### Scenario: a broken entry that outscores a pass, on the card
- **GIVEN** S22's entries are PlayerOne 960,000 broken and PlayerTwo 940,000, a pass
- **WHEN** a visitor opens this week's board
- **THEN** S22's card places PlayerOne 1st and PlayerTwo 2nd

#### Scenario: the same entries in the full leaderboard
- **GIVEN** S22's entries are PlayerOne 960,000 broken and PlayerTwo 940,000, a pass
- **WHEN** a visitor opens S22's full leaderboard
- **THEN** PlayerTwo is 1st and PlayerOne 2nd

### Requirement: WEEKLY-010 What a chart's card and leaderboard show
Each chart card MUST show its entries as the density the viewer picked says, each row marked as VISIBLE-005 says,
the signed-in player's own row as "You" wherever it ranks, and how many players entered, and a chart's jacket or name MUST open the chart's details in a
dialog. Each card MUST open, for anyone, the full leaderboard of the chart's current-week entries - from a finished
week's card too - which says "No entries yet." when there are none and gives each row the trust mark of its entry,
under the legend "✔ Imported · 📷 Photo proof". A board with no charts MUST say "This week's charts post Monday at
midnight ET.", and the density MUST be remembered for a signed-in player. While Relevant players is on (see
WEEKLY-011) the dotted line MUST count only players in the chart's band, and a player outside the band MUST get none.

| Density | Each card shows |
|---|---|
| Comfortable, the default | the top three, then your row when it isn't one of them, under a dotted line reading "{n} more" when {n} players place above you and aren't shown; or, with no entry of yours, a dim "—" |
| Compact | the jacket and the player count, which opens the leaderboard |
| Table | the best entry that is not yours, and your row; with no entry of yours, the dim "—" only when the card shows no other row |

| The entry | Its mark |
|---|---|
| its score came from an official import | ✔ ("Verified from official import") |
| otherwise, it has a photo attached | 📷, which opens the photo |
| neither | none |

#### Scenario: tenth is not fourth
- **GIVEN** S22 has 14 entries, no two of them tied, and PlayerFour's places 10th
- **WHEN** PlayerFour opens this week's board at Comfortable
- **THEN** S22's card shows places 1 to 3, a dotted line reading "6 more", then PlayerFour's row

#### Scenario: fourth needs no line
- **GIVEN** S22 has 14 entries, no two of them tied, and PlayerFive's places 4th
- **WHEN** PlayerFive opens this week's board at Comfortable
- **THEN** S22's card shows places 1 to 4 with no line between them

#### Scenario: Table on a phone
- **GIVEN** PlayerSix is signed in with an entry on S22, which PlayerFour leads
- **WHEN** they open this week's board at Table on a screen 390 pixels wide
- **THEN** S22's row fits the screen, PlayerFour's entry and theirs each on a line under its name, count and buttons

#### Scenario: a photo-backed row
- **GIVEN** PlayerThree recorded their S22 entry by hand with a photo
- **WHEN** a visitor opens S22's full leaderboard
- **THEN** PlayerThree's row carries 📷, a link to the photo

### Requirement: WEEKLY-011 Relevant players hides the entries outside a chart's band
Relevant players MUST be offered to a signed-in player above the board and to anyone in a weekly chart's full
leaderboard; switched on, it hides the entries whose competitive level sat outside the chart's band at their last
submission, renumbers the rest (see WEEKLY-009) and counts only the rest as the card's players, while the signed-in
player's own row stays on the card, placed "—", when it is outside the band. The switch MUST stay as a signed-in
player left it, on the board and in the leaderboard alike, and MUST NOT filter the monthly leaderboard or the Daily
Step. A competitive level is in a chart's band when its whole-number part is from one below the chart's level to two
above it, and every co-op chart is in band for everyone.

#### Scenario: the band of an S20
- **GIVEN** an S20 on this week's board
- **WHEN** entries arrive with these competitive levels
- **THEN** each is in the band or out of it as the table shows:

| Competitive level | In the band |
|---|---|
| 18.9 | No |
| 19.0 | Yes |
| 22.9 | Yes |
| 23.0 | No |

### Requirement: WEEKLY-012 Every finished week stays readable
A rotation MUST keep every entry of the finished week - player, chart, place, score, plate, broken, competitive
level, band verdict and source (see WEEKLY-008) - dated by the rotation. The week picker MUST list each finished week
that had at least one entry, newest first, by the date the week began, and choosing one MUST show that week's kept
entries on the charts that had any, placed again from their scores (see WEEKLY-009), with no trust marks and no
suggestions. `?week=` naming a finished week's rotation date MUST open that week, and any other value MUST open the
current week.

#### Scenario: opening last week
- **GIVEN** the Phoenix board rotated at 05:00 UTC on Monday 2026-11-16 with PlayerOne 1st on S21
- **WHEN** a visitor opens `/WeeklyCharts?week=2026-11-16`
- **THEN** the picker reads "Week: Nov 9"
- **AND** S21 shows PlayerOne 1st, with no trust mark

#### Scenario: an imported entry and a typed one
- **GIVEN** the Phoenix 2 board holds PlayerOne's imported 985,000 and PlayerTwo's recorded 960,000 on S23, and its week has ended
- **WHEN** the board rotates
- **THEN** PlayerOne's entry is kept as imported from the official site
- **AND** PlayerTwo's is kept as recorded by hand

### Requirement: WEEKLY-013 Calibrated players open on their suggested charts
For a signed-in player whose singles and doubles competitive levels are both 10 or more, the current week's board
MUST mark as suggested each chart in their band (see WEEKLY-011) - a single by their singles level, any other chart
by their doubles level - and MUST open showing the suggested charts only, with "show all" or `?suggested=all`
showing every chart; for anyone else it MUST show every chart and mark none.

#### Scenario: a player calibrated on singles only
- **GIVEN** PlayerTwo is signed in with a singles competitive level of 14 and a doubles level of 8
- **WHEN** they open `/WeeklyCharts`
- **THEN** every chart on the board is shown, and none is marked suggested

### Requirement: WEEKLY-014 The monthly leaderboard counts each player's best entries of the month
Each mix's monthly leaderboard MUST rank players by the total of their most valuable entries of the month's weeks,
counting at most four for each week so far - the live week included - from whichever weeks they come, and MUST break
a tie by the sum of those entries' scores, its places running 1, 2, 3 with none shared. A finished week MUST count
in the month its board began, and the live week in the month of the day the leaderboard is read.

| Board | Entries counted | Each entry is worth |
|---|---|---|
| Combined, the default | every chart but co-op | its PUMBILITY on the mix; a broken entry is worth 0 |
| Singles | singles | as on Combined |
| Doubles, H. DOUBLE on Rise | the charts of the type that fills the mix's Doubles folder (see RATING-003) | as on Combined |
| Co-Op | co-op | its score |

#### Scenario: the second week of the month
- **GIVEN** it is November's second week, and PlayerOne has eleven entries across November's two weeks
- **WHEN** a visitor opens the Combined board
- **THEN** PlayerOne's total is the PUMBILITY of their eight most valuable entries

#### Scenario: a week that began in October
- **GIVEN** a week began on Monday 2026-10-26 and rotated on Monday 2026-11-02
- **WHEN** a visitor opens `/WeeklyCharts?week=2026-11-02`
- **THEN** the monthly boards count October's weeks, that week included

#### Scenario: the live week at the turn of a month
- **GIVEN** the live week began on Monday 2026-11-30
- **WHEN** a visitor opens `/WeeklyCharts` on Tuesday 2026-12-01
- **THEN** the monthly boards count that week as December's first, reading "Week 1 — best 4 count · PUMBILITY"

### Requirement: WEEKLY-015 Where the monthly standings show
The page MUST show each monthly board's top 20, every row with the player's avatar, their competitive level to two
decimals (the highest stored on their entries of that board) and their total as a whole number, then the signed-in
player's own row when it sits below 20th, under the dotted line a chart's card draws (see WEEKLY-010), or "Scores land
here as boards close." when the board is empty; the mix's tabs in the table MUST switch between the boards, on the page
and in the full board's dialog. The page MUST open the current month's full board in a dialog whichever week it shows, each row there adding the player's
top four entries and every counted one; a signed-in player viewing the current week MUST see their own place as
"Monthly #N" on the board the page opens on (Combined, or the tab `?type=Single`, `Double` or `CoOp` names when the mix
has it, `Double` naming H. DOUBLE on Rise) when they hold one. On Phoenix the page MUST explain how entries are priced
under "How Scoring Works", and on every other mix it MUST NOT.

| Mix | Its monthly tabs |
|---|---|
| Phoenix, Phoenix 2 | Combined, Singles, Doubles, Co-Op |
| Rise | Combined, Singles, H. DOUBLE |
| Rise Arcade | Combined, Singles, Doubles |

#### Scenario: the full board's subtitle
- **GIVEN** it is November's second week
- **WHEN** a visitor opens the full Combined board
- **THEN** its subtitle reads "Week 2 — best 8 count · PUMBILITY"

#### Scenario: a player below the top 20
- **GIVEN** PlayerSix is signed in and stands 34th on the Combined board
- **WHEN** they open `/WeeklyCharts`
- **THEN** the board shows places 1 to 20, a dotted line reading "13 more", then PlayerSix's row

#### Scenario: Rise's tabs
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open `/WeeklyCharts`
- **THEN** the monthly leaderboard's tabs read Combined, Singles and H. DOUBLE, with no Co-Op tab

### Requirement: WEEKLY-016 The monthly leaderboard catches up within a minute
The site-wide monthly boards of the current month MUST show a new entry no later than 60 seconds after it is saved,
from the next time they are read.

#### Scenario: right after recording
- **GIVEN** PlayerFour records their first entry of the month at 18:00:00 UTC
- **WHEN** a visitor opens `/WeeklyCharts` at 18:01:00 UTC
- **THEN** PlayerFour is on the Combined board

### Requirement: WEEKLY-017 The charts not yet drawn
`/WeeklyCharts?pool=1` MUST list for anyone, under "Charts not yet featured", every chart of the mix that a rotation
can draw (see WEEKLY-003) and has not drawn since its bucket last started over, grouped by level, highest first, each
opening its chart's page, and "Every eligible chart has been featured." when there are none; the board MUST link to
it.

#### Scenario: a chart leaves the pool when drawn
- **GIVEN** a D24 is listed under "Charts not yet featured"
- **WHEN** a rotation draws it
- **THEN** it is no longer listed

### Requirement: WEEKLY-018 The maintainer's Process Weekly Charts runs the same rotation
On the current week the maintainer MUST find Process Weekly Charts, which after its confirmation MUST run the
rotation of WEEKLY-002 for the viewed mix - so a board whose week has not ended is left as it is - and MUST say
"Rotation started." either way; it MUST NOT be shown to anyone else.

#### Scenario: pressing it mid-week
- **GIVEN** the Phoenix board's charts expire at 05:00 UTC on Monday 2026-11-30
- **WHEN** the maintainer confirms Process Weekly Charts on Wednesday 2026-11-25
- **THEN** the page says "Rotation started."
- **AND** the board keeps its charts and its entries

### Requirement: WEEKLY-019 What the board announces
A rotation that draws a new board MUST publish `WeeklyChartsRotatedEvent` for its mix, and a run that rotates
nothing MUST NOT. A kept submission that gives its player a place on the chart for the first time, or changes that
player's place, MUST publish `UserWeeklyChartsProgressedEvent` with the player, chart, mix, new place, and the
entry's score, plate and broken flag after the submission; a player moved by someone else's submission MUST NOT get
one.

#### Scenario: an improvement that keeps first place
- **GIVEN** PlayerOne is alone in 1st on S22 with 900,000
- **WHEN** they record 950,000 on S22
- **THEN** no `UserWeeklyChartsProgressedEvent` is published

### Requirement: WEEKLY-020 The week is in the page's first response
`/WeeklyCharts` MUST carry the week's charts and their top entries in its first response, readable without scripts,
and every view it offers - each density, each monthly board, every chart, suggested or not, and both Relevant
players states - so that switching between them MUST NOT reload the page. The response MUST carry the title "Weekly
Charts", the description "{n} Pump It Up challenge charts this week, a daily chart with live standings, and the
monthly PUMBILITY board." with this week's chart count, `/WeeklyCharts` as its canonical address whatever the query
string, and a list of the week's charts, each with its name and link, as structured data for search engines; its
preview image is the Daily Step's (see DAILY-015). Until the page's live connection is up, the buttons that open a
dialog MUST do nothing and a chart's jacket or name MUST open the chart's page.

#### Scenario: a crawler's view
- **GIVEN** this week's Phoenix board is drawn
- **WHEN** a crawler requests `/WeeklyCharts` without running scripts
- **THEN** the response shows every chart on the board with its top entries
- **AND** carries the same charts as a structured list

### Requirement: WEEKLY-021 The v1 API reads the current board
The v1 API MUST answer from a mix's current board, taking `Mix` as `Phoenix` - the default when it is left out or
blank - or `Phoenix2` in any letter case, and refusing any other value with 400 and "Mix is invalid, valid values:
Phoenix, Phoenix2"; an entry's plate MUST be its stored one, written as its name in one word (`SuperbGame`), which is
none on an imported broken entry and Rough Game on a broken run recorded by hand (see WEEKLY-005).

| Endpoint | Returns | Narrowed by |
|---|---|---|
| `GET api/weeklyCharts` | the board's charts, lowest level first, then by type | `ChartType`, a type name in its exact letter case, and `LevelMin` and `LevelMax`, each 1 to 29 and inclusive; another type name or a level out of range is a 400 naming what is allowed, checked before `Mix`, while a number or a comma list of names is accepted and read as one type value, so a list never narrows to two types, and a level that is not a whole number is ignored |
| `GET api/weeklyCharts/scores` | the board's entries, each with its chart, player and score | `ChartIds`, a comma list; a value that is not a chart id is ignored, and a list with none matches no entry |

#### Scenario: Phoenix 2's board
- **GIVEN** Phoenix 2's board holds this week's charts
- **WHEN** a toolmaker calls `GET api/weeklyCharts?Mix=phoenix2`
- **THEN** the response lists Phoenix 2's charts, lowest level first, then by type

### Requirement: WEEKLY-022 The v2 API reads the current board
`GET api/v2/weekly-charts` MUST return the ids of the charts on a mix's current board, and
`GET api/v2/weekly-charts/scores` the board's entries, each with its chart id, the player, score, plate and broken
flag, each as a single page. The plate MUST be the entry's stored one, written as it reads, `Superb Game`, or none
where the entry holds none, a Rise mark reading as the plate it is kept as (see PSCALC-005), so a Full Combo reads
`Ultimate Game`. `mix` MUST be given, and a request without a mix the v2 API knows MUST be refused (see APICONV-003),
while a mix that runs no board MUST answer an empty page.

#### Scenario: no mix
- **GIVEN** a toolmaker with a v2 key
- **WHEN** they call `GET api/v2/weekly-charts` with no `mix`
- **THEN** the call is refused with the v2 API's missing-mix problem

#### Scenario: a Full Combo on Rise
- **GIVEN** PlayerFour's entry on this week's Rise HD21 is a Full Combo
- **WHEN** a toolmaker calls `GET api/v2/weekly-charts/scores?mix=Rise`
- **THEN** PlayerFour's row has the plate `Ultimate Game`

### Requirement: WEEKLY-023 Deleting a player's weekly and Daily Step entries
When a player deletes their "Weekly & Daily Step entries" among their contributions, or their account is purged,
their entry on every chart of every board, their placements in every finished week, and their Daily Step entries
and placements MUST be deleted, and deleting any other kind of contribution MUST leave them in place. Every chart's
leaderboard and every finished week MUST stop showing the player from the next time it is read, and the monthly
leaderboard no later than 60 seconds after the deletion (see WEEKLY-016).

#### Scenario: deleting the entries
- **GIVEN** PlayerTwo holds this week's S21 entry and 1st place on last week's D22, ahead of PlayerThree in 2nd
- **WHEN** they delete their "Weekly & Daily Step entries"
- **THEN** neither this week's S21 leaderboard nor last week's D22 lists PlayerTwo
- **AND** PlayerThree reads 1st on last week's D22

#### Scenario: deleting another kind of contribution
- **GIVEN** PlayerTwo holds this week's S21 entry
- **WHEN** they delete only their "Chart difficulty ratings"
- **THEN** their S21 entry stays on the board

### Requirement: WEEKLY-024 On a phone the page docks its jump links
Below 960 pixels wide, `/WeeklyCharts` MUST dock a bar above the bottom nav (see NAV-016) holding "Daily", "Weekly"
and "Monthly", which MUST jump to the Daily Step card, this week's charts and the monthly leaderboard on the same
page; while the mix in view runs a Daily Step board the bar MUST also show its "resets in" time (see DAILY-009). At
960 pixels and wider the bar MUST NOT show.

#### Scenario: jumping to the monthly leaderboard on a phone
- **GIVEN** a visitor reads `/WeeklyCharts` on a screen 390 pixels wide
- **WHEN** they tap "Monthly" in the docked bar
- **THEN** the page scrolls to the monthly leaderboard

#### Scenario: no docked bar on a wide screen
- **GIVEN** a visitor reads `/WeeklyCharts` on a screen 1280 pixels wide
- **WHEN** the page opens
- **THEN** no bar with "Daily", "Weekly" and "Monthly" shows at the foot of the screen

### Requirement: WEEKLY-025 On Rise and Rise Arcade, the plays a tool posts enter the board
On Rise and Rise Arcade, which have no official site to import from, each play that `POST api/v2/players/me/plays`
records on a chart of that mix's current board, with its `playedAt` in the board's week (the seven days before its
charts expire), MUST be entered for the player as a submission (see WEEKLY-008) as the table says, whatever its
`source` and `recordBrokenAsBest` say and whether or not it carries judgments (see PLAYAPI-005), and the entry MUST
show on the board within a minute of the endpoint answering, its sitting open or not (see PLAYAPI-017). A walk-off (see
BEST-006), a play on any other chart and a play from outside the board's week MUST NOT be entered, and a play posted
on Phoenix or Phoenix 2 MUST NOT enter that mix's board.

| The play | On the weekly board |
|---|---|
| the request's `mix`, and the personal token's player | the board and the player |
| its chart (see PLAYAPI-004) | one submission when the chart is on the board; nothing otherwise |
| `playedAt` | in the board's week, or nothing is entered |
| `score` | the submission's score |
| `isBroken` | whether the submission is broken |
| the award it is recorded with (see PLAYAPI-008, PLAYAPI-009) | the submission's plate; a broken play carries none (see PLAYAPI-010) |
| (none) | the submission is posted by a tool: not marked as imported, and with no photo |

#### Scenario: a Sunday-night sitting still open at the rotation
- **GIVEN** at 04:10 UTC on Monday 2026-12-14 a tool posted PlayerFive's judged 951,000 pass on this week's Rise S20, played at 04:08 UTC, and their sitting is still open
- **WHEN** the Rise board rotates at 05:00 UTC on 2026-12-14
- **THEN** the finished week keeps PlayerFive's 951,000 on that S20

#### Scenario: a best read off the song list
- **GIVEN** this week's Rise board holds an HD21, and PlayerSix has no entry on it
- **WHEN** a tool posts PlayerSix's pass on that HD21 with `score` 978,000, no judgments, no `award` and a `playedAt` in the board's week
- **THEN** PlayerSix's HD21 entry is 978,000, a pass with no plate

#### Scenario: a play from before the week
- **GIVEN** this week's Rise Arcade board holds a D22, its charts expiring at 05:00 UTC on Monday 2026-12-21
- **WHEN** a tool posts PlayerSeven's judged pass on that D22, played at 03:00 UTC on Monday 2026-12-14
- **THEN** nothing is entered on the board for PlayerSeven

#### Scenario: a tool's play on Phoenix 2
- **GIVEN** this week's Phoenix 2 board holds Conflict S20
- **WHEN** a tool posts PlayerEight's judged pass on Conflict S20 with `mix` `Phoenix2`
- **THEN** nothing is entered on the Phoenix 2 board for PlayerEight

#### Scenario: a Rise Arcade play on a chart Phoenix 2 shares
- **GIVEN** this week's Rise Arcade board and this week's Phoenix 2 board both hold Conflict S20
- **WHEN** a tool posts PlayerNine's judged pass on Conflict S20 with `mix` `RiseArcade`
- **THEN** Conflict S20's leaderboard on the Rise Arcade board lists PlayerNine
- **AND** its leaderboard on the Phoenix 2 board does not

#### Scenario: a broken play enters the board but not the record
- **GIVEN** PlayerTen has no entry and no record on this week's Rise S20
- **WHEN** a tool posts PlayerTen's judged broken play of 870,000 on that S20 with `recordBrokenAsBest` left out
- **THEN** PlayerTen's S20 entry is 870,000, broken
- **AND** PlayerTen still has no record on that S20

### Requirement: WEEKLY-026 An entry knows when its score came in and what it replaced
An entry on a weekly board MUST keep the moment its score was entered and the score it had before, as the table says,
however the score came (see WEEKLY-006, WEEKLY-025). Both MUST go with the entry when the week ends. An entry that
holds no moment MUST be read as one whose moment isn't known, and MUST NOT pass for a new one.

| A submission that | The moment | The score before |
|---|---|---|
| is the player's first on the chart | when it was entered | none |
| scores higher | when it was entered | the score it replaced |
| scores the same or lower, whatever it changes about the plate or the pass | stays | stays |

#### Scenario: a better score
- **GIVEN** PlayerOne's 963,846 on this week's S21 was entered at 18:00 UTC on Tuesday 2026-11-24
- **WHEN** an import enters their 971,200 on that S21 at 20:30 UTC on Thursday 2026-11-26
- **THEN** the entry's score came in at 20:30 UTC on 2026-11-26
- **AND** the score before it is 963,846

#### Scenario: a better plate
- **GIVEN** PlayerTwo's entry on this week's D20 is a 950,000 Fair Game pass, entered on Tuesday 2026-11-24
- **WHEN** an import enters their 950,000 Talented Game pass on that D20 on Thursday 2026-11-26
- **THEN** the entry carries the Talented Game plate
- **AND** its score still came in on 2026-11-24
