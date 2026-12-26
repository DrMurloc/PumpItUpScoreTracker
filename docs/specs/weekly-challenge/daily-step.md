---
prefix: DAILY
claims:
  jobs: [rotate-daily-step]
  events: [DailyStepRotatedEvent]
---
# Daily Step - one chart a day, its board and the weekly Limbo Day

## Purpose

Phoenix, Phoenix 2, Rise and Rise Arcade each run a Daily Step beside their weekly board: one singles or doubles
chart drawn every day at 05:00 UTC, a board holding everyone's entry on it, and once a week a Limbo Day, when an
easy chart is drawn and the lowest passing score wins. Entries come from official imports on Phoenix and Phoenix 2,
from the plays a tool posts on Rise and Rise Arcade, and from scores signed-in players record on
the board; when the day ends, its placements are kept as each player's Daily Step history. The board shows on
`/WeeklyCharts`, whose other parts are Weekly Charts' spec, and on the home dashboard's Daily Step widget, whose
display is the home dashboard's (see COMPWID-008, COMPWID-009). What the official PIU site, the official import and
the plays endpoint do is not described here (see IMPMAP-014, PLAYAPI-001), nor are the Discord posts (see FEEDS-014)
and session-card lines (see CARD-008) that read this board. Deleting a player's Daily Step entries and placements
follows Weekly Charts (see WEEKLY-023).

## Requirements

### Requirement: DAILY-001 Phoenix, Phoenix 2, Rise and Rise Arcade each run a board
Phoenix, Phoenix 2, Rise and Rise Arcade MUST each run their own Daily Step board, holding at most one chart at a
time, with their own entries and history, and no other mix SHALL have one.

#### Scenario: two boards on the same day
- **GIVEN** today's Phoenix board and today's Phoenix 2 board are both drawn
- **WHEN** PlayerOne records 950,000 on the Phoenix 2 board
- **THEN** PlayerOne is on the Phoenix 2 board
- **AND** the Phoenix board does not list PlayerOne

#### Scenario: one chart on two boards
- **GIVEN** today's Rise Arcade board and today's Phoenix 2 board are both Conflict S20
- **WHEN** PlayerTwo records 950,000 on the Rise Arcade board
- **THEN** PlayerTwo is on the Rise Arcade board
- **AND** the Phoenix 2 board does not list PlayerTwo

### Requirement: DAILY-002 The board rotates at 05:00 UTC once its day has ended
Where recurring jobs are not parked (see JOBS-003), `rotate-daily-step` MUST run every day at 05:00 UTC
for each mix that runs a board (see DAILY-001). A run MUST rotate a mix's board only once its expiration has passed,
or when the mix has no board, and a mix with no charts in its catalog MUST be skipped, its board left as it was. A
rotation MUST record the finished day (see DAILY-011), clear the board and its entries, draw the day's chart (see
DAILY-003) and set it to expire at the first 05:00 UTC after the rotation. Until a rotation replaces it, a board MUST
keep taking entries, its expiration passed or not. When no chart of the mix fits the day's band, the finished day MUST
still be recorded and the board cleared, and the mix MUST have no board until a later rotation draws one.

#### Scenario: the daily rotation
- **GIVEN** the Phoenix board expires at 05:00 UTC on 2026-11-24
- **WHEN** `rotate-daily-step` runs at 05:00 UTC on 2026-11-24
- **THEN** the finished day's placements are recorded
- **AND** the board holds a newly drawn chart that expires at 05:00 UTC on 2026-11-25

#### Scenario: a run while the day is live
- **GIVEN** the Phoenix board expires at 05:00 UTC on 2026-11-25
- **WHEN** `rotate-daily-step` runs again at 12:00 UTC on 2026-11-24
- **THEN** the board keeps its chart and its entries

#### Scenario: a mix's first board
- **GIVEN** Rise has never had a Daily Step board
- **WHEN** `rotate-daily-step` runs at 05:00 UTC on 2026-12-02
- **THEN** the Rise board holds a newly drawn chart that expires at 05:00 UTC on 2026-12-03

### Requirement: DAILY-003 One singles or doubles chart from the day's band
A rotation MUST draw one chart at random, every candidate equally likely, from the mix's singles and its doubles -
the charts of the type that fills its Doubles folder (see RATING-003), Double on Phoenix, Phoenix 2 and Rise Arcade
and Half-Double on Rise - whose level is in the day's band; co-op and performance charts MUST NOT be drawn. A chart
MUST be able to be drawn again on any later day, the next day included.

| Day | Its band |
|---|---|
| A normal day | levels 16 to 24 |
| Limbo Day (see DAILY-004) | levels 1 to 15 |

#### Scenario: a Limbo Day draw
- **GIVEN** today is its week's Limbo Day, and Phoenix's singles and doubles are an S20 and an S8
- **WHEN** the rotation draws
- **THEN** the S8 is drawn
- **AND** the board is a Limbo Day board

#### Scenario: a half-double on Rise
- **GIVEN** today is a normal day, and Rise's only chart from level 16 to 24 is an HD20
- **WHEN** the Rise rotation draws
- **THEN** the HD20 is drawn

### Requirement: DAILY-004 One Limbo Day each week
Exactly one day of each week, Monday to Sunday by the UTC date of the rotation, MUST be Limbo Day, the same day
on every mix that runs a board, and it MUST NOT fall on the same weekday every week. A board MUST stay a Limbo Day
board or a normal one for its whole day, as its rotation drew it.

#### Scenario: a week of boards
- **GIVEN** a week runs from Monday 2026-11-23 to Sunday 2026-11-29
- **WHEN** the seven rotations of that week draw Phoenix's, Phoenix 2's, Rise's and Rise Arcade's boards
- **THEN** exactly one of each mix's seven boards is a Limbo Day board
- **AND** the four mixes' Limbo Day boards are drawn on the same date

### Requirement: DAILY-005 Places on the board
A normal day's places MUST go as a weekly chart's do (see WEEKLY-009): by score, highest first, equal scores
sharing a place, the next place skipping one for each player tied, and a broken entry ranking by its score like
a pass. On a Limbo Day only passing entries MUST place, lowest score first, with ties shared the same way, and a
broken entry MUST NOT place. How many are on the board MUST be the number of entries that place. These are the
places the Daily Step card, the finished day's placements and a player's standing show, except the home page's Daily
Step widget, whose "You #n" and "Your standing" rows number by the full board's order (see COMPWID-009); the full board orders its
rows as DAILY-010 says.

#### Scenario: a Limbo Day board
- **GIVEN** today is Limbo Day, and the entries are PlayerOne 720,000, PlayerTwo 650,000, PlayerThree 650,000 and PlayerFour 600,000 broken
- **WHEN** a visitor opens `/WeeklyCharts`
- **THEN** the Daily Step card reads "3 on board", with these places:

| Player | Score | Place |
|---|---|---|
| PlayerTwo | 650,000 | 1 |
| PlayerThree | 650,000 | 1 |
| PlayerOne | 720,000 | 3 |

### Requirement: DAILY-006 An official import enters today's board
When an official import reports what a player played on a mix's current Daily Step chart (see IMPMAP-014), the
Daily Step MUST enter it for the player as the table says, marked as imported, and meeting any entry they already hold as
DAILY-008 says; a report on any other chart MUST be ignored.

| `DailyStepScoreObservedEvent` field | On a normal day | On a Limbo Day |
|---|---|---|
| `UserId`, `Mix` | the player and the board | the player and the board |
| `ChartId` | must be the board's current chart, or nothing is entered | must be the board's current chart, or nothing is entered |
| `BestScore` | the entry's score | not used |
| `BestPlate` | the entry's plate; empty, or not a plate's name, is no plate | not used |
| `BestIsBroken` | whether the entry is broken | not used |
| `LowestPassScore` | not used | the entry's score; when empty, nothing is entered |
| `LowestPassPlate` | not used | the entry's plate; empty, or not a plate's name, is no plate |
| (none) | - | the entry is a pass |

#### Scenario: an import on Limbo Day
- **GIVEN** today is Limbo Day, and PlayerTwo holds no entry on today's S8
- **WHEN** an import reports `BestScore` 980,000 and `LowestPassScore` 690,000 with `LowestPassPlate` `FairGame` on that S8
- **THEN** PlayerTwo's entry is 690,000, a Fair Game pass, marked imported

#### Scenario: no passing run on Limbo Day
- **GIVEN** today is Limbo Day on an S8
- **WHEN** an import reports PlayerThree's broken `BestScore` 540,000 and an empty `LowestPassScore` on that S8
- **THEN** nothing is entered for PlayerThree

### Requirement: DAILY-007 A signed-in player records a score on today's board
A signed-in player MUST find Record on the Daily Step card on `/WeeklyCharts` and on the home dashboard's Daily Step
widget while a board is drawn, and a visitor who is not signed in MUST NOT. Record MUST take a score from 0 to
1,000,000 and a plate, with Submit off until a score is given, and MUST enter the score on the board of the
mix it was recorded from - on whichever chart is that board's current one when it is submitted - marked as
recorded by hand, meeting the player's entry as DAILY-008 says. A recorded score MUST NOT be saved as the
player's score anywhere else, MUST be dropped when the mix has no board, and MUST show on the board from the
next time it is read.

| | Record on `/WeeklyCharts` | Record on the widget |
|---|---|---|
| Opens with | the player's entry when it places - with no plate for a broken entry, "Broken" on Rise and Rise Arcade - or else no score and Superb Game (NM on Rise) | never the player's entry: no score and Superb Game (NM on Rise) at first, then what was last chosen in that widget |
| Beside the score | the letter grade it earns on the mix (see PSCALC-002) | nothing |
| The plate, on Phoenix and Phoenix 2 | may be left empty ("Leave empty if broken."), which records a broken run with Rough Game as its plate | must be chosen; the run is a pass |
| The plate, on Rise and Rise Arcade | the Record Score form's list (see RECORD-003): "Broken", then the mix's awards by their shorthand; "Broken" records a broken run with no plate, and left empty it records a pass with no plate | as on `/WeeklyCharts` |
| A photo | not taken | not taken |
| After Submit | "Recorded", then the page reloads | the dialog closes and the widget's board reloads |
| Recording fails | "There was an error while recording the score." | no message of its own |
| No board when submitted | "Recorded", and nothing is kept | the dialog closes, and nothing is kept |

#### Scenario: a deliberate low run on Limbo Day
- **GIVEN** today is Limbo Day on an S8, and PlayerTwo's best score on that S8 is 990,000
- **WHEN** they record 650,000 with Fair Game from the Daily Step card
- **THEN** their Daily Step entry is 650,000, a Fair Game pass, recorded by hand
- **AND** their best score on that S8 stays 990,000

#### Scenario: a score submitted after the reset
- **GIVEN** PlayerThree opens Record at 04:59 UTC on 2026-11-24, while the board drawn on 2026-11-23 is live
- **WHEN** they submit 940,000 after the 05:00 UTC rotation has drawn the 2026-11-24 chart
- **THEN** 940,000 is entered on the 2026-11-24 chart

#### Scenario: a pass with no mark from the widget on Rise
- **GIVEN** PlayerSix's Daily Step widget reads Rise, and they hold no entry on today's board
- **WHEN** they record 912,000 from the widget with the plate cleared
- **THEN** their entry is 912,000, a pass with no plate, recorded by hand

### Requirement: DAILY-008 One entry per player, replaced only by a better submission
A player MUST hold at most one entry on a board, and a submission - imported, recorded or posted by a tool (see
DAILY-016) - MUST replace it only when its score is better by the day's rule, as the table says, taking the
submission's score, plate, broken flag and source whole; any other submission, an equal score with a higher plate
included, MUST leave the entry as it was. An entry MUST carry the player's competitive level from when it was last
replaced: their singles level on a single, their doubles level on a chart of the type that fills the mix's Doubles
folder (see RATING-003) - a double, or a half-double on Rise.

| Day | A submission replaces the entry when its score is |
|---|---|
| A normal day | higher, broken or not |
| Limbo Day | lower, broken or not |

#### Scenario: a higher broken run on a normal day
- **GIVEN** PlayerOne's entry on today's S20 is a 900,000 Superb Game pass
- **WHEN** an import reports their broken `BestScore` 930,000 on that S20
- **THEN** their entry is 930,000, broken, marked imported

#### Scenario: a broken low run on Limbo Day
- **GIVEN** today is Limbo Day on Phoenix, and PlayerFour's entry is a 610,000 pass
- **WHEN** they record 550,000 from the Daily Step card with the plate left empty
- **THEN** their entry is 550,000, broken
- **AND** they no longer place on the board

### Requirement: DAILY-009 The Daily Step card on /WeeklyCharts
Every view of `/WeeklyCharts` that shows a board - the current week or a finished one - MUST carry a Daily Step
card showing today's board for the mix in view as the tables say, and the list of charts not yet featured MUST
NOT carry it; the page's mobile dock MUST show the same "resets in" time.

| Part | What it shows |
|---|---|
| The head | "Daily Step", Record for a signed-in player (see DAILY-007), and a trophy that opens the full board (see DAILY-010) for anyone |
| The chart | its jacket and name, each linking to the chart's page, its difficulty bubble, and "resets in …" |
| On Limbo Day | "Limbo — lowest pass wins" |
| The rows | the first five rows of the board's places (see DAILY-005), each with player, score and plate, then the signed-in player's own row when its place is below fifth, under the dotted line a weekly chart's card draws (see WEEKLY-010) |
| The foot | "{n} on board" and "Full board" |
| No entries | "No entries yet." |
| No board | "Today's Step posts at midnight.", with no chart, rows or Record |

| Time left before the board expires | "resets in" reads |
|---|---|
| a day or more | days and hours, as "1d 2h" |
| an hour or more | hours and minutes, as "3h 15m" |
| under an hour | minutes, at least 1, as "4m" |
| none | nothing |

#### Scenario: a player below the top five
- **GIVEN** PlayerFive is signed in and places 7th of 9 on today's board
- **WHEN** they open `/WeeklyCharts`
- **THEN** the card shows places 1 to 5, a dotted line reading "1 more", then PlayerFive's row
- **AND** its foot reads "9 on board"

### Requirement: DAILY-010 The full board
Anyone MUST be able to open the full board of today's Daily Step from the Daily Step card, and a signed-in player
from the widget too, listing its entries with their place, player, score and plate, a ✔ ("Verified from official
import") beside an entry whose score came from an official import, and "✔ Imported · 📷 Photo proof" as its legend;
it MUST NOT offer Relevant players. On a Limbo Day it MUST list only passing entries, lowest score first; on a
normal day it MUST order and number its rows as a weekly chart's full leaderboard does (see WEEKLY-009): the passes
before the broken entries, each group highest score first, equal scores sharing a place only when both are passes or
both broken.

#### Scenario: a broken entry above a pass on a normal day
- **GIVEN** today's normal-day board holds PlayerOne 960,000 broken and PlayerTwo 940,000, a pass
- **WHEN** a visitor opens the full board
- **THEN** PlayerTwo's row is placed first and PlayerOne's second

### Requirement: DAILY-011 A finished day's placements are kept
A rotation MUST keep, for every entry that places on the finishing board (see DAILY-005), the player, the chart,
the mix, the board's date, whether it was Limbo Day, the place, score, plate, broken flag, competitive level and
source (see DAILY-008), before the board's entries are cleared; an entry that does not place - a Limbo Day's broken
entry - MUST NOT be kept.

#### Scenario: a Limbo Day ends
- **GIVEN** today's Limbo Day board holds PlayerOne's 640,000 pass and PlayerTwo's 590,000 broken entry
- **WHEN** the next rotation runs
- **THEN** PlayerOne's placement is kept as 1st of 1, on a Limbo Day
- **AND** no placement is kept for PlayerTwo

#### Scenario: an imported entry and a typed one
- **GIVEN** today's Phoenix 2 board holds PlayerOne's imported 950,000 and PlayerTwo's recorded 930,000
- **WHEN** the next rotation runs
- **THEN** PlayerOne's placement is kept as imported from the official site
- **AND** PlayerTwo's is kept as recorded by hand

### Requirement: DAILY-012 Your Daily Step History
On the current week's `/WeeklyCharts`, a signed-in player MUST see "Your Daily Step History", labelled "last 14
days", listing their 14 most recent kept placements on the mix in view, newest first, each with the board's
date (as "Nov 23"), the chart linked to its page, "Limbo" on a Limbo Day, "#{place} / {how many placed}" and the
score with its plate; with none it MUST say "Play today's Step to start your streak.". A visitor who is not
signed in MUST see "Sign in to record scores, track your standings and keep your Daily Step history." with a
link to sign in instead, and a finished week's view MUST NOT show the section.

#### Scenario: a player who skipped days
- **GIVEN** PlayerThree placed on 20 days, the last of them Nov 2
- **WHEN** they open `/WeeklyCharts` on Nov 23
- **THEN** their history lists their 14 most recent placements, Nov 2 first

### Requirement: DAILY-013 What the rotation announces
A rotation that draws a board MUST publish `DailyStepRotatedEvent` for its mix, carrying the finished board's
chart, its date, whether it was a Limbo Day, and its placements in place order, each with the place, player,
score, plate and broken flag; when the mix had no board, the chart MUST be empty, the date the rotation's, the
Limbo flag off and the placements none. A rotation that draws no board MUST NOT publish it.

#### Scenario: the first board of a mix
- **GIVEN** Phoenix 2 has never had a Daily Step board
- **WHEN** the rotation draws Phoenix 2's first board
- **THEN** `DailyStepRotatedEvent` is published for Phoenix 2 with an empty chart and no placements

### Requirement: DAILY-014 A player's standing on today's board
A player's standing on a mix's current board MUST be their place (see DAILY-005), how many place, and whether it is
Limbo Day, and MUST be none while they hold no entry that places.

#### Scenario: a broken entry on Limbo Day
- **GIVEN** today is Limbo Day, and PlayerFour's only entry is 580,000, broken
- **WHEN** PlayerFour's standing on today's board is read
- **THEN** there is none

### Requirement: DAILY-015 Today's chart is the page's preview image
The link preview image of `/WeeklyCharts` MUST be the jacket of today's Daily Step chart on the mix in view - on
Phoenix when the mix in view runs no board - and, while that mix has no Daily Step board, the jacket of the first
chart of its weekly board in board order (see WEEKLY-004), with no image when it has neither.

#### Scenario: a shared link
- **GIVEN** today's Phoenix 2 Daily Step chart is drawn, and a visitor's mix in view is Phoenix 2
- **WHEN** that visitor's request for `/WeeklyCharts` is answered
- **THEN** its preview image is that chart's jacket

### Requirement: DAILY-016 On Rise and Rise Arcade, the plays a tool posts enter today's board
On Rise and Rise Arcade, which have no official site to import from, each play that `POST api/v2/players/me/plays`
records on that mix's current Daily Step chart, with its `playedAt` in the board's day (the 24 hours before it
expires), MUST be entered for the player as the table says, whatever its `source` says and whether or not it carries
judgments (see PLAYAPI-005) - not marked as imported (no ✔), with no photo - meeting any entry they already hold as
DAILY-008 says, and the entry MUST show on the board within a minute of the endpoint answering, its sitting open or
not (see PLAYAPI-017). A walk-off (see BEST-006), a play on any other chart and a play from outside the board's day
MUST NOT be entered, and a play posted on Phoenix or Phoenix 2 MUST NOT enter that mix's board.

| The play | On a normal day | On a Limbo Day |
|---|---|---|
| a pass | entered with its score, and the award it is recorded with (see PLAYAPI-008, PLAYAPI-009) as its plate | entered as on a normal day |
| a broken play | entered with its score, broken, with no plate (see PLAYAPI-010) | not entered |

#### Scenario: a play before the reset, its sitting still open
- **GIVEN** at 04:50 UTC on 2026-12-09 a tool posted PlayerTen's judged 955,000 pass on today's Rise chart, played at 04:48 UTC, and their sitting is still open
- **WHEN** the Rise Daily Step rotates at 05:00 UTC on 2026-12-09
- **THEN** the finished day keeps PlayerTen's 955,000 placement

#### Scenario: a best read off the song list
- **GIVEN** today is a normal day, today's Rise board is an HD18, and PlayerSixteen holds no entry on it
- **WHEN** a tool posts PlayerSixteen's pass on that HD18 with `score` 978,000, no judgments, no `award` and a `playedAt` in the board's day
- **THEN** PlayerSixteen's entry is 978,000, a pass with no plate

#### Scenario: a break on Limbo Day
- **GIVEN** today is Limbo Day on Rise Arcade, and PlayerEleven's entry on today's S8 is a 640,000 pass
- **WHEN** a tool posts their judged broken play of 520,000 on that S8
- **THEN** their entry stays the 640,000 pass

#### Scenario: a play from the day before
- **GIVEN** today's Rise board expires at 05:00 UTC on 2026-12-10
- **WHEN** a tool posts PlayerTwelve's judged pass on today's chart, played at 04:30 UTC on 2026-12-09
- **THEN** nothing is entered for PlayerTwelve

#### Scenario: a tool's play on Phoenix 2
- **GIVEN** today's Phoenix 2 board is Conflict S20
- **WHEN** a tool posts PlayerThirteen's judged pass on Conflict S20 with `mix` `Phoenix2`
- **THEN** nothing is entered on the Phoenix 2 board for PlayerThirteen

#### Scenario: a Rise Arcade play on a chart Phoenix 2 shares
- **GIVEN** today's Rise Arcade board and today's Phoenix 2 board are both Conflict S20
- **WHEN** a tool posts PlayerFourteen's judged pass on Conflict S20 with `mix` `RiseArcade`
- **THEN** PlayerFourteen is on the Rise Arcade board
- **AND** the Phoenix 2 board does not list PlayerFourteen

#### Scenario: a broken play on a normal day
- **GIVEN** today is a normal day, today's Rise board is an S20, and PlayerFifteen holds no entry on it and no record on that S20
- **WHEN** a tool posts PlayerFifteen's judged broken play of 870,000 on that S20 with `recordBrokenAsBest` left out
- **THEN** PlayerFifteen's entry is 870,000, broken
- **AND** PlayerFifteen still has no record on that S20
