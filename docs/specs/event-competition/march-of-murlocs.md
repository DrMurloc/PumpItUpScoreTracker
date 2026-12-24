---
prefix: MOM
claims:
  routes: [/MarchOfMurlocs, "/MarchOfMurlocs/{SeasonId:guid}", /MarchOfMurlocs/Rules]
  api: [GET Tournaments/MarchOfMurlocs, GET Tournament/Stamina/{id:guid}]
  jobs: [try-schedule-mom]
---
# March of Murlocs - the quarterly stamina ladder, its boards and scoring

## Purpose

March of Murlocs is a stamina event: a March of Murlocs session is 1 hour 45 minutes of real time in which a player
plays as many charts as they can, and each chart pays points for how hard it is and how well it was scored. Every
calendar quarter is a March of Murlocs season (not a Phoenix 2 season), opened by a daily job, and each season seats
four March of Murlocs boards - Doubles and Singles on Phoenix and on Phoenix 2 - each pricing its charts on the
season's frozen PUMBILITY+ tables and ranking its published sessions. Anyone, signed in or not, reads the season page
at `/MarchOfMurlocs`, every past season, the Past seasons dialog and the rules at `/MarchOfMurlocs/Rules`; the old
tournament addresses send their readers to the season. Recording a session - drafting, importing, publishing and
deleting it (see MOMREC-002, MOMREC-014) - one session's breakdown (see MOMBRK-001) and the Planner (see MOMPLAN-001)
each have their own spec; so do the head each page serves to search engines (see SEO-009), what the pages show before
their live connection is up (see PAGE-002) and the March of Murlocs entry in the Compete menu (see NAV-002).

## Requirements

### Requirement: MOM-001 Phoenix and Phoenix 2 run March of Murlocs, and every other mix sees Phoenix
Phoenix and Phoenix 2 MUST be the only mixes with March of Murlocs boards. The season page and the Rules page, and the
Past seasons dialog either of them opens, MUST show the mix in view when it is Phoenix or Phoenix 2, and Phoenix
otherwise, except that the page of an ended season with no Phoenix 2 board, and the dialog opened from it, MUST show
Phoenix on Phoenix 2 too when the season has a Phoenix board. The season page and the Rules page MUST open with the
eyebrow "{mix} · March of Murlocs", naming the mix shown, "Phoenix" or "Phoenix 2".

#### Scenario: a Rise visitor
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open `/MarchOfMurlocs`
- **THEN** the eyebrow reads "Phoenix · March of Murlocs"
- **AND** the page shows the season's Phoenix boards

#### Scenario: an ended season that only Phoenix played
- **GIVEN** Winter 2025 has ended and holds Phoenix boards only, 11 sessions on Doubles and 5 on Singles
- **WHEN** a Phoenix 2 visitor opens Winter 2025 by its id
- **THEN** the eyebrow reads "Phoenix · March of Murlocs"
- **AND** the Doubles board lists its 11 sessions

### Requirement: MOM-002 A season is a calendar quarter on UTC−5
Every March of Murlocs season the daily run opens (see MOM-003) MUST be one calendar quarter, read on UTC−5, named for
its quarter and its year as the table says, MUST start at the moment it is opened and MUST end at 23:59:59 UTC−5 on the
last day of its last month, and each quarter MUST have at most one season. The earlier seasons, carried over from the
tournaments March of Murlocs once ran as, MUST keep the names, dates and Phoenix boards they ran with.

| Quarter | Months | Name |
|---|---|---|
| 1 | January - March | Winter {year} |
| 2 | April - June | Spring {year} |
| 3 | July - September | Summer {year} |
| 4 | October - December | Fall {year} |

#### Scenario: New Year's Eve on the season clock
- **GIVEN** Fall 2026 is open, and no season is open for the first quarter of 2027
- **WHEN** an attempt to open a season runs at 03:00 UTC on 2027-01-01, which is 22:00 UTC−5 on 2026-12-31
- **THEN** no season is opened, because the attempt falls in Fall 2026's quarter

### Requirement: MOM-003 The daily run opens the quarter's season and seats any missing board
Where recurring jobs are not parked (`PreventRecurringJobs`), `try-schedule-mom` MUST run every day at 11:00 UTC. A
run MUST open the season of the quarter it runs in when that quarter has none, and otherwise MUST seat any of that
season's four boards (see MOM-005) it is missing, each priced on that day's balanced levels (see MOM-006), and MUST
schedule one more attempt to open a season for one minute after that season ends. That attempt is held only while the
site keeps running, so after a restart it is the next daily run that opens the season. Opening a season MUST seat all
four of its boards at once.

#### Scenario: the quarter turns
- **GIVEN** recurring jobs are not parked, and Fall 2026 ends at 23:59:59 UTC−5 on 2026-12-31
- **WHEN** the attempt `try-schedule-mom` scheduled runs at 05:00:59 UTC on 2027-01-01
- **THEN** Winter 2027 is open, from that moment until 23:59:59 UTC−5 on 2027-03-31
- **AND** it holds a Doubles and a Singles board on Phoenix and on Phoenix 2

#### Scenario: a live season missing a board
- **GIVEN** recurring jobs are not parked, and the live season has every board but Phoenix 2 Singles
- **WHEN** `try-schedule-mom` runs at 11:00 UTC
- **THEN** the season holds a Phoenix 2 Singles board, priced on that day's balanced levels
- **AND** the other three boards keep the prices they were seated with

### Requirement: MOM-004 An ended season nobody played leaves when the next one opens
Opening a season MUST delete every season that has ended and holds no session on any of its boards, published or
draft, with its boards; a season holding any session MUST be kept.

#### Scenario: an empty summer
- **GIVEN** Summer 2026 ended with no session on any board, and Spring 2026 holds one published session
- **WHEN** Fall 2026 is opened
- **THEN** Summer 2026 is gone, from the season page's links and the Past seasons dialog
- **AND** Spring 2026 is kept

### Requirement: MOM-005 Each season seats four boards, each one chart type
Each season the daily run opens MUST seat one board for each mix and chart type in the table; each such board MUST pay
nothing for a chart of another chart type, a co-op chart included, and MUST keep the window of 1 hour 45 minutes.

| Mix | Boards |
|---|---|
| Phoenix | Doubles, Singles |
| Phoenix 2 | Doubles, Singles |

#### Scenario: a single on a Doubles board
- **GIVEN** a Phoenix 2 Doubles board
- **WHEN** Phoenix 2's S22 of a song is priced on it
- **THEN** the chart pays nothing there

### Requirement: MOM-006 A board's prices are frozen when it is seated
A board MUST keep, from the moment it is seated, its grade table, its level values and each chart's balanced level:
the chart's kept scoring level on that day (see SCLVL-008), held between its folder level plus 0.5 and its folder level
plus 1.5, or its folder level plus 0.5 when it has no kept scoring level. A later change to a chart's kept scoring
level, and a later season's tables, MUST NOT change the price of a chart on that board. A chart the board holds no
balanced level for, such as one added to the catalog after the board was seated, MUST be priced at its folder level
plus 0.5, its folder level read from the catalog as it stands. The boards of the earlier seasons (see MOM-002) MUST keep
the tables they ran under; MOM-007 and MOM-009 to MOM-011 give the tables every season the daily run opens is seated
with.

| Folder level | Kept scoring level | Balanced level |
|---|---|---|
| 24 | none | 24.5 |
| 24 | 24.2 | 24.5 |
| 24 | 25.1 | 25.1 |
| 24 | 26.0 | 25.5 |
| 10 | 9.0 | 10.5 |

#### Scenario: a scoring level that moves mid-season
- **GIVEN** a Phoenix D24 had a kept scoring level of 25.1 when Winter 2027's boards were seated
- **WHEN** its kept scoring level moves to 24.2 in February 2027
- **THEN** the Winter 2027 Phoenix Doubles board still prices it at balanced level 25.1

### Requirement: MOM-007 PUMBILITY+ is the grade table, in two tunings
PUMBILITY+ MUST pay each grade the multiplier the table gives, on Phoenix's own grade cutoffs for Phoenix and on Phoenix
2's for Phoenix 2. Between one grade's cutoff and the next, and from SSS+'s cutoff up to a perfect 1,000,000, the
multiplier MUST climb in a straight line. A score below A's cutoff MUST pay nothing, and the plate and a broken score
MUST NOT change what a score pays.

| Grade | From score, Phoenix | Multiplier, Phoenix | From score, Phoenix 2 | Multiplier, Phoenix 2 |
|---|---|---|---|---|
| below A | 0 | 0 | 0 | 0 |
| A | 750,000 | 0 | 800,000 | 0 |
| A+ | 825,000 | 0.5 | 900,000 | 0.7 |
| AA | 900,000 | 0.75 | 920,000 | 0.8 |
| AA+ | 925,000 | 0.9 | 940,000 | 0.9 |
| AAA | 950,000 | 1.0 | 950,000 | 1.0 |
| AAA+ | 960,000 | 1.15 | 960,000 | 1.1 |
| S | 970,000 | 1.2 | 970,000 | 1.2 |
| S+ | 975,000 | 1.26 | 975,000 | 1.26 |
| SS | 980,000 | 1.32 | 980,000 | 1.32 |
| SS+ | 985,000 | 1.38 | 985,000 | 1.38 |
| SSS | 990,000 | 1.44 | 990,000 | 1.44 |
| SSS+ | 995,000 | 1.5 | 995,000 | 1.5 |
| a perfect game | 1,000,000 | 1.6 | 1,000,000 | 1.6 |

#### Scenario: between two cutoffs
- **WHEN** a score of 890,000 is priced on a Phoenix 2 board
- **THEN** it pays a multiplier of 0.63

#### Scenario: an A on Phoenix
- **WHEN** a score of 812,000 is priced on a Phoenix board
- **THEN** it pays a multiplier of about 0.4133

### Requirement: MOM-008 The PUMBILITY+ value of a single score
Where PIU Scores reports a score's PUMBILITY+ value outside a board, it MUST be the score's grade multiplier under
Phoenix's tuning of PUMBILITY+ and Phoenix's cutoffs, whatever the score's mix, times, for a Single or a Double, the
chart's level value without the stamina bonus - 10 times the level for levels 1 to 9, and 100 + 5 × (L − 10) × (L − 9)
from level 10 - or times 2,000 for a co-op chart, with no song-length scaling, no balanced level, and no change for the
plate or a broken score; a chart of any other chart type MUST be worth nothing.

#### Scenario: a Phoenix 2 score read on Phoenix's cutoffs
- **GIVEN** a Phoenix 2 record of 910,000 on a D20
- **WHEN** its PUMBILITY+ value is reported
- **THEN** the value is 526.5, the 0.81 multiplier Phoenix's AA band gives 910,000, times 650

### Requirement: MOM-009 A level's value on a board
On every board the daily run seats, a chart MUST be worth its level's value: 10 times the level for levels 1 to 9, and
100 + 5 × (L − 10) × (L − 9) from level 10, with the stamina bonus in the table added from level 22. Both mixes MUST use
the same values.

| Level | Stamina bonus | Level value |
|---|---|---|
| 1 - 9 | none | 10 - 90 |
| 10 | none | 100 |
| 20 | none | 650 |
| 22 | 50 | 930 |
| 23 | 150 | 1,160 |
| 24 | 300 | 1,450 |
| 25 | 500 | 1,800 |
| 26 | 750 | 2,210 |
| 27 | 1,050 | 2,680 |
| 28 | 1,400 | 3,210 |
| 29 | 1,800 | 3,800 |

#### Scenario: a level 26
- **WHEN** a level 26 chart is priced on a board at its folder level
- **THEN** its level value is 2,210

### Requirement: MOM-010 A balanced level is priced between two level values
A chart MUST be priced on a board at the value of its balanced level b (see MOM-006): with n the whole number at or below
b and m the whole number at or above it, V(n) + (V(m) − V(n)) × (b − 0.5 − n), where V is the level value of MOM-009. A
chart at level 29 MUST always be priced at the level 29 value, whatever its balanced level.

| Folder level | Balanced level | Priced at |
|---|---|---|
| 24 | 24.5 | 1,450 |
| 24 | 24.8 | 1,555 |
| 24 | 25.0 | 1,800 |
| 24 | 25.3 | 1,718 |
| 24 | 25.5 | 1,800 |
| 29 | any | 3,800 |

#### Scenario: a 24 that scores like a 25
- **GIVEN** a Phoenix D24 holds a balanced level of 25.5 on the Winter 2027 Phoenix Doubles board
- **WHEN** it is priced on that board
- **THEN** it is priced at 1,800

### Requirement: MOM-011 What one chart pays on a board
A chart MUST pay, on a board, its balanced level's price (see MOM-010) times the grade multiplier of its score (see
MOM-007) times the song's length divided by two minutes, rounded down to a whole point.

#### Scenario: a four-minute D23
- **GIVEN** a Phoenix 2 D23 four minutes long, priced at its folder level
- **WHEN** a score of 940,000 is priced on the Phoenix 2 Doubles board
- **THEN** it pays 2,088 points
- **AND** a score of 950,000 on it would pay 2,320

### Requirement: MOM-012 What a session holds, and its total
A session MUST hold one board's charts, each at most once, the same song at another level or chart type being another
chart. A chart MUST be taken only when it is of the board's mix and chart type and pays something on the board at a
perfect score; a chart the session does not hold yet MUST be taken only while the song lengths already in it add up to
less than the board's window, 1 hour 45 minutes, so the chart that crosses the line counts in full. A chart the session
already holds MUST be taken again whatever the session's song lengths add up to, keeping the higher score, and a play scoring no
higher MUST be dropped. A session's total MUST be the sum of its charts' points, its chart count every chart it holds -
those paying nothing for their score included - its downtime the window less its song lengths, never below zero, and its
average level the mean of its charts' balanced levels.

#### Scenario: the same chart twice
- **GIVEN** PlayerOne's draft holds a Phoenix 2 D23 at 948,000
- **WHEN** they enter the same D23 again at 961,000
- **THEN** the session holds that D23 once, at 961,000
- **AND** its total and chart count are computed with that one play

### Requirement: MOM-013 A board ranks published sessions
A board MUST rank every published session on it, never a draft, highest total first, a tie going to the session
published earlier, with places 1, 2, 3 and so on in that order, so one player MUST be able to hold several places. A
published session MUST NOT change (see MOMREC-013); it MUST leave the board only when its player deletes it (see
MOMREC-014) or the account is purged (see PURGE-004). Deleting a player's "Tournament results" MUST leave their
sessions on the boards (see DELDATA-006).

#### Scenario: two sessions of one player and a tie
- **GIVEN** the Phoenix Doubles board holds PlayerOne's sessions of 410,220 and 398,150 points and PlayerTwo's 398,150, published after both of PlayerOne's
- **WHEN** a visitor opens the board
- **THEN** PlayerOne is 1st and 2nd, and PlayerTwo is 3rd

### Requirement: MOM-014 Which season is live
A season MUST be live from its start until its end, and the bare `/MarchOfMurlocs` MUST show the live season or, when
none is live, the season started most recently. `/MarchOfMurlocs/{SeasonId}` MUST show the season the id names, the
live one included.

#### Scenario: the minute after a season ends
- **GIVEN** Fall 2026 ended at 23:59:59 UTC−5 on 2026-12-31, and Winter 2027 is not open yet
- **WHEN** a visitor opens `/MarchOfMurlocs`
- **THEN** the page shows Fall 2026, ended

### Requirement: MOM-015 The season page's header
The season page MUST open with the season's name, "1 hour 45 minutes. Bank as many points as you can.", the season's
dates, a bar filled by the share of the season gone by, and the note the table gives.

| Season | Note |
|---|---|
| live | "{n} days left", n the days to its end rounded up |
| ended | "Ended" |

#### Scenario: the last weeks of a season
- **GIVEN** Winter 2027 ends at 23:59:59 UTC−5 on 2027-03-31
- **WHEN** a visitor opens `/MarchOfMurlocs` at 12:00 UTC on 2027-03-10
- **THEN** the note reads "22 days left"

### Requirement: MOM-016 One board in view, switched by its button
The season page MUST show one board of the mix at a time, and a button for each of the mix's boards on the season,
Doubles first; the board in view MUST be the one named by `?board=` (`Double` or `Single`, in any letter case), else
the Singles board when the viewer has a published session on Singles and none on Doubles, else the Doubles board, or
the season's only board of the mix when it has no Doubles board. Each button MUST link to the same season with its
board named, the live season by the bare route, and MUST carry what the table says.

| The viewer | The button shows |
|---|---|
| has a published session on that board | their best total, their place "of {n}", n the board's sessions, and "· {n} sessions" when they have more than one |
| has none, and the board has sessions | "—" and "not played yet · {n} on the board" |
| has none, and the board has none | "—" and "nobody yet" |

#### Scenario: a Singles player
- **GIVEN** PlayerThree has a published session on this season's Phoenix Singles board and none on Doubles
- **WHEN** they open `/MarchOfMurlocs`
- **THEN** the Singles board is in view

### Requirement: MOM-017 Your standing
A signed-in player with a published session on the board in view MUST see "Your standing" with that board's type, the
place of their best session "of {n}", n the board's sessions, its total, charts and downtime, "your best of {n}
sessions" or "your only session this season", a "See this session" button and, while the season is live, a "Record
another" button; anyone else MUST NOT see the panel.

#### Scenario: a second session
- **GIVEN** PlayerOne holds 1st and 4th of 9 sessions on the live Phoenix Doubles board
- **WHEN** they open `/MarchOfMurlocs`
- **THEN** their standing reads 1st of 9
- **AND** it says "your best of 2 sessions"

### Requirement: MOM-018 The board's rows
The board in view MUST be headed "{type} board" with "{n} sessions", or "no sessions yet", and MUST list its ranked
sessions (see MOM-013), each row linking to its session (see MOMBRK-001) and showing the place, the player, or "Unknown
player" when the site cannot find the player's account, a "{nth} session" chip on a player's second session and later
counted by publication, the total, the chart count, the average level to two decimals and the downtime, and, on a screen
wider than 760 pixels, the day it was published and whether it has a video. Rows MUST be marked as you, your rival or
your community's member (see VISIBLE-005), with the legend "You", "Rival" and "Your Communities" shown to a signed-in
viewer when the board has sessions. A board with no session MUST say "Nobody has played {type} yet this season.", an
ended season's board included.

#### Scenario: a player's second session
- **GIVEN** PlayerTwo published two sessions on the Phoenix 2 Doubles board, the second scoring higher
- **WHEN** a visitor opens that board
- **THEN** the row of PlayerTwo's later session carries "2nd session"

### Requirement: MOM-019 Newcomers get How March of Murlocs works
The season page MUST show the card "How March of Murlocs works", with "Read the rules" leading to
`/MarchOfMurlocs/Rules` and "Plan a session" to the Planner (see MOMPLAN-001), to every viewer who has not published a
session on any board of any season or mix, a visitor who is not signed in included, and MUST NOT show it to anyone
else.

#### Scenario: a Phoenix veteran on Phoenix 2
- **GIVEN** PlayerOne has published sessions on Phoenix boards only, and their mix in view is Phoenix 2
- **WHEN** they open `/MarchOfMurlocs`
- **THEN** no "How March of Murlocs works" card is shown

### Requirement: MOM-020 The section's chips, and recording only while a season is live
The season page and the Rules page MUST carry the chips "This season", "Planner", "Past seasons" and "How it works",
the chip of the page shown filled. While the season in view is live and has a board in view, the season page MUST offer
"Record a session" for that board (see MOMREC-002) to every visitor, beside the chips, or docked at the bottom of a
screen 700 pixels wide or narrower; an ended season's page MUST NOT offer it.

#### Scenario: last season's page
- **GIVEN** Fall 2026 has ended
- **WHEN** a visitor opens Fall 2026 by its id
- **THEN** no "Record a session" or "Record another" button is shown

### Requirement: MOM-021 Previous and next seasons
The season page MUST end with a link to the season of the mix it shows (see MOM-001) that started just before it, when
there is one, and to the one that started just after it, the live season by the bare route, or "This is the current
season" when there is none after it. Only seasons holding a board of that mix MUST count.

#### Scenario: the first Phoenix 2 season
- **GIVEN** Phoenix 2's first boards were seated in Fall 2025, and Summer 2025 holds Phoenix boards only
- **WHEN** a Phoenix 2 visitor opens Fall 2025
- **THEN** no link to an earlier season is shown

### Requirement: MOM-022 A season page with nothing to show
The season page MUST say "The first season is being set up. Check back shortly." when no season exists or the id names
no season, and "This season's boards are being set up." with "Check back shortly." when the season has no board of the
mix, unless it has ended and shows Phoenix's in their place (see MOM-001).

#### Scenario: a season seated before its Phoenix 2 boards
- **GIVEN** the live season holds Phoenix boards only
- **WHEN** a Phoenix 2 visitor opens `/MarchOfMurlocs`
- **THEN** the page says "This season's boards are being set up."

### Requirement: MOM-023 Past seasons
"Past seasons" MUST open a dialog headed "Seasons" listing every season holding a board of the mix, newest first, the
live one marked "running now", each linking to its season page and listing its boards Doubles first, each with what the
table says, the result line shown only to a signed-in viewer.

| The board | Shows | The signed-in viewer's result |
|---|---|---|
| has no session | "no sessions yet" | "you have not played it" |
| has sessions | "{n} sessions", the winner and the winning total | "you won it", "you were {nth} — {total}" for their best session, or "you sat this one out" |

#### Scenario: a board won by someone else
- **GIVEN** PlayerFour's best session on Summer 2026's Phoenix Doubles board is 3rd, scoring 352,004
- **WHEN** PlayerFour opens Past seasons on Phoenix
- **THEN** that board's line reads "you were 3rd — 352,004"

### Requirement: MOM-024 The Rules page
`/MarchOfMurlocs/Rules` MUST be headed "How March of Murlocs works" and MUST hold the sections "The session", "Seasons",
"Charts", "Scoring", "Recording a session" and "Questions", describing the rules of MOM-002, MOM-005, MOM-006, MOM-007
and MOM-009 to MOM-013. The numbers it prints - level values, the grade table beside regular Phoenix PUMBILITY's
multipliers (see PMBCALC-002), the continuous examples and the worked example - MUST be Phoenix 2's tuning whatever the
mix in view, and the quarter tile of the quarter now running on UTC−5 MUST be marked "LIVE".

#### Scenario: the worked example
- **WHEN** a visitor opens `/MarchOfMurlocs/Rules`
- **THEN** the worked example prices a four-minute D23 at 940,000 as 2,088 points and at 950,000 as 2,320

### Requirement: MOM-025 The old tournament addresses lead to the season
`GET Tournaments/MarchOfMurlocs` MUST redirect permanently to `/MarchOfMurlocs`. `GET Tournament/Stamina/{id}` MUST
redirect permanently as the table says.

| The id | Redirected to |
|---|---|
| a board of the live season | `/MarchOfMurlocs?board={Double or Single}` |
| a board of another season | `/MarchOfMurlocs/{season id}?board={Double or Single}` |
| anything else | `/Tournament/{id}/Qualifiers` |

#### Scenario: a link to last season's board
- **GIVEN** a board id belongs to Fall 2026's Phoenix Singles board, and Winter 2027 is live
- **WHEN** a visitor follows `/Tournament/Stamina/{that id}`
- **THEN** they are sent permanently to `/MarchOfMurlocs/{Fall 2026's id}?board=Single`
