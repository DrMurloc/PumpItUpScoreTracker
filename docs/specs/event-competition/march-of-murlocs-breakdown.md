---
prefix: MOMBRK
claims:
  routes: ["/MarchOfMurlocs/Session/{SessionId:guid}"]
---
# March of Murlocs session breakdown - one session in full

## Purpose

A March of Murlocs session's own page, `/MarchOfMurlocs/Session/{SessionId}`, reached from its board row: its place
and total, where the points came from in four numbers read against the board, the session's charts in three densities
and its pace across the clock, and Compare - against another session on the same board, or against the player's own
sessions in other seasons of the same mix and chart type, re-priced so the game's changes are kept apart from the
player's. A published session is anyone's to read, signed in or not; a draft is its owner's alone (see MOMREC-001). A
published session's page also makes its picture through the Download image dialog. How a chart is priced and how a
board ranks its sessions are March of Murlocs' own rules (see MOM-011, MOM-012, MOM-013); recording, importing and
publishing a session have their own spec (see MOMREC-002, MOMREC-012).

## Requirements

### Requirement: MOMBRK-001 A published session is anyone's, a draft only its owner's
The page MUST show a published session to every viewer, signed in or not, and a draft only to the signed-in player who
owns it; every other case in the table MUST show "This session isn't here." with "Back to the season" leading to
`/MarchOfMurlocs`, on the page itself rather than the 404 page. While the session is read the page MUST show "Reading
the session and the board it sits on."

| The address names | The viewer | The page shows |
|---|---|---|
| a published session | anyone | the session |
| a draft | its owner, signed in | the session, as a draft |
| a draft | anyone else, or a visitor not signed in | "This session isn't here." |
| no session, or a session whose board or season no longer exists | anyone | "This session isn't here." |

#### Scenario: someone else's draft
- **GIVEN** PlayerOne has a draft on the live Phoenix 2 Doubles board
- **WHEN** PlayerTwo opens that draft's address
- **THEN** the page says "This session isn't here."
- **AND** "Back to the season" leads to `/MarchOfMurlocs`

### Requirement: MOMBRK-002 The page's sections, its links back and its title
The page MUST show, in this order, the links back, the hero, "Where the points came from", "The session" with the
song time "{h:mm:ss} of songs", "Pace" and "Compare". The links back MUST read "March of Murlocs", the season's name and
the board's type, "Doubles" or "Singles", leading to `/MarchOfMurlocs`, to the season and to the season with its board
named (`?board=Double` or `?board=Single`), with "← Board" leading to the board as well; the season MUST be reached by
the bare `/MarchOfMurlocs` while it is live (see MOM-014) and by `/MarchOfMurlocs/{season id}` otherwise. Once its live
connection is up the page MUST title itself "{player} · {season} {type} · March of Murlocs", the player "Unknown player"
when the site cannot find the account, and "March of Murlocs" while the session is read or when it is not there.

#### Scenario: an ended season's session
- **GIVEN** PlayerOne's published session sits on the Phoenix Singles board of Summer 2099, which has ended
- **WHEN** a visitor opens its address
- **THEN** "← Board" leads to `/MarchOfMurlocs/{Summer 2099's id}?board=Single`
- **AND** the title reads "PlayerOne · Summer 2099 Singles · March of Murlocs"

### Requirement: MOMBRK-003 The hero names the place, the player and the total
The hero MUST show the session's place on its board (see MOM-013) as a large figure with its ordinal suffix, or a
"Draft" chip for a draft; the player with their avatar; the day it was published as "{d MMM yyyy}", today's date for a
draft; "{n} charts"; "{type} · {mix}", the mix "Phoenix 2" or "Phoenix"; and the stored total, whole, over "Points ·
{nth} of {n}", n the board's published sessions, or "Points" alone for a draft.

#### Scenario: the leader of three
- **GIVEN** PlayerOne's published session of 6,388 points leads the three sessions on the Phoenix Doubles board
- **WHEN** a visitor opens it
- **THEN** the hero shows 1st and 6,388
- **AND** it reads "Points · 1st of 3" and "Doubles · Phoenix"

### Requirement: MOMBRK-004 The formula line
Under the hero the page MUST print "{n} charts × {p} per chart = {total}", n the charts the session lists, p their
session points added up and divided by n, rounded down to a whole point, and total the session's stored total.

#### Scenario: three charts
- **GIVEN** a session lists three charts paying 6,388 points in all
- **WHEN** a visitor opens it
- **THEN** the line reads "3 charts × 2,129 per chart = 6,388"

### Requirement: MOMBRK-005 Watch and Download image
The hero MUST offer "Watch", opening the session's video in a new tab, when the session carries a video, and "Download
image", opening the Download image dialog (see DLIMG-001), on a published session and never on a draft. Arriving with
`?download=1`, as the recording page's "Download image" does (see MOMREC-013), MUST open that dialog as the page loads,
on any session the viewer may see, a draft included.

#### Scenario: a session with a video
- **GIVEN** PlayerTwo's published session carries a video
- **WHEN** a visitor opens it
- **THEN** the hero offers "Watch" and "Download image"

### Requirement: MOMBRK-006 Where the points came from: four numbers
"Where the points came from" MUST show the four numbers in the table, each read from the charts the session lists.

| Cell | The number | Under it |
|---|---|---|
| "Charts" | how many charts the session lists | "{h:mm:ss} of songs", the song lengths added up |
| "Avg difficulty" | the mean of the charts' balanced levels (see MOM-006), to two decimals | "balanced · {x.xx} by folder", the mean of their folder levels |
| "Avg grade" | the letter grade, on the board's mix, of the mean score rounded to the nearest point, and that score, whole; no grade when the session lists no chart | "avg score" |
| "Downtime" | 1 hour 45 minutes less the song lengths, never below zero, as "{m:ss}" | "not on a chart" |

#### Scenario: a closing chart that overhangs the window
- **GIVEN** a session's song lengths add up to 1 hour 47 minutes because its last chart started with seconds left
- **WHEN** a visitor opens it
- **THEN** "Downtime" reads 0:00

### Requirement: MOMBRK-007 Each number's place on the board
Each of the four numbers MUST carry its place among the board's published sessions: one more than the number of
sessions that beat it, so equals share the better place, a session beating it with more charts, a higher average
balanced level, a higher whole average score or less downtime. Place 1 MUST read the cell's superlative in the table
and any other place "{nth} of {n}", n the board's published sessions; a draft MUST read "not on the board" in every cell.

| Cell | Place 1 reads |
|---|---|
| "Charts" | "Most on the board" |
| "Avg difficulty" | "Highest on the board" |
| "Avg grade" | "Cleanest on the board" |
| "Downtime" | "Least on the board" |

#### Scenario: second on charts
- **GIVEN** a board's three sessions list 4, 3 and 2 charts, and PlayerOne's lists 3
- **WHEN** a visitor opens PlayerOne's session
- **THEN** its "Charts" cell reads "2nd of 3"

### Requirement: MOMBRK-008 Each number's strip of the board
Under each of the four numbers the page MUST draw a strip with one mark per published session on the board, the worst
on the left and the best on the right, marking this session and, while Compare is against a session on this board, the
session compared against; a draft MUST have no mark of its own.

#### Scenario: the compared session lit
- **GIVEN** a board holds three published sessions and Compare is against PlayerTwo's on the same board
- **WHEN** PlayerOne opens their own session
- **THEN** every strip carries three marks, PlayerOne's and PlayerTwo's marked

### Requirement: MOMBRK-009 A chart missing from the catalog leaves the list, not the total
A chart the session holds that is missing from the board's mix's catalog MUST be left out of the session's chart
list, its pace, its four numbers, its chart count and its comparisons, and the hero and the formula line MUST still show
the session's stored total.

#### Scenario: a chart gone from the catalog
- **GIVEN** PlayerOne's session of 3,000 points holds two charts, one of them gone from the Phoenix catalog
- **WHEN** a visitor opens it
- **THEN** the session lists one chart and the hero reads "1 charts"
- **AND** the total still reads 3,000

### Requirement: MOMBRK-010 Where each chart sits on the clock
Each chart MUST start where its play's time says, when every chart in the session carries one: a play's time is when
it ended, so a chart starts its song length before it, counted from the first chart's start and never before zero.
When any chart carries no play time, the session's charts MUST be laid end to end in their order with the downtime
spread evenly between them. Each chart's pace MUST be its session points divided by its song length in seconds.

#### Scenario: a hand-entered session
- **GIVEN** a hand-entered session of three two-minute charts with 99 minutes of downtime
- **WHEN** a visitor opens it
- **THEN** the charts start at 0:00, 51:30 and 103:00

### Requirement: MOMBRK-011 The session in three densities
"The session" MUST offer the Comfortable, Compact and Table densities as three icon buttons named in their tooltips,
Comfortable until the viewer picks another; a signed-in player's choice MUST be remembered for the page
(`Density__MoMSession`, kept as ACCOUNT-014 says), and a visitor's MUST last only while the page is open.

#### Scenario: a signed-in player's density
- **GIVEN** PlayerOne picked Table on a session's page
- **WHEN** they open another session's page
- **THEN** the session is listed in Table

### Requirement: MOMBRK-012 What each density shows
Each chart MUST show what the table gives for the density in view, its difficulty bubble always before its jacket.

| Density | Each chart shows |
|---|---|
| Comfortable | a card: the jacket with the difficulty bubble, and "▲ {balanced level to one decimal}" titled "Balanced at {x.xx}" when its balanced level paid more than its folder level would have; the song name; the grade, plate and score stacked; "{n} pts" in the corner; "{x.x} pts/s · {m:ss length} · at {m:ss start}"; and "closing chart" on the chart that started last |
| Compact | a sticker: the jacket with the difficulty bubble, the grade, marked when broken, in one corner and the session points in the other, titled "{song} · {score} · {n} pts"; under a sort the sticker does not print, a second line with that value: "{x.x}/s" for Points Per Second, the score for Score, the balanced level to two decimals for Level |
| Table | the columns `#` (its place in play order, whatever the sort), "Chart" (bubble, jacket and, on a screen wider than 700 pixels, the song name), "Score" (grade, plate and score stacked), "Points", and, on a screen 900 pixels wide or wider, "Pts / s", "Length" and "At" (when it started) |

#### Scenario: Table sorted by points
- **GIVEN** a session's third chart earned the most points
- **WHEN** a visitor sorts its Table by "Points"
- **THEN** that chart is the first row
- **AND** its `#` reads 3

### Requirement: MOMBRK-013 Sorting the session
The session MUST be listed in play order until the viewer picks another sort from the sort menu, which MUST offer the
orders in the table, in every density; in Table, the `#`, "Score", "Points" and "Pts / s" headers MUST sort by their
own order as well, and the sorted header MUST be marked. The sort MUST NOT be remembered.

| Sort | Order |
|---|---|
| "Play order" | as played |
| "Points" | most session points first |
| "Points Per Second" | the highest pace first |
| "Level" | the highest balanced level first, then the most session points |
| "Score" | the highest score first |

#### Scenario: Compact by pace
- **GIVEN** a visitor is reading a session in Compact
- **WHEN** they pick "Points Per Second"
- **THEN** the stickers run from the highest pace down
- **AND** each sticker carries its pace as a second line

### Requirement: MOMBRK-014 A chart opens its details, and nothing plays
Choosing a chart's jacket, sticker or Table row MUST open the chart details dialog on the board's mix (see
DETAILS-001), its video not started (see VIDEO-004), and the page MUST NOT offer a play button.

#### Scenario: a sticker
- **GIVEN** a visitor reads a Phoenix 2 session in Compact
- **WHEN** they choose the sticker of Slam D24
- **THEN** the chart details dialog opens on Slam D24 on Phoenix 2
- **AND** no video plays

### Requirement: MOMBRK-015 The pace chart
"Pace" MUST draw the session's points per second across the clock: each chart a shaded span from its start for its
song length with a dot at its middle titled "{song} · {x.x} pts/s", a line through the dots, and a dashed line at the
session's average, its points added up over its song lengths added up, labelled "avg {x.x}". The clock MUST run from 0
to 1 hour 45 minutes, or to the last chart's end when that is later, labelled every 15 minutes as "{n}m". The note
beside "Pace" MUST read "points per second · dashed = average", with " · rest is derived for hand-entered sessions"
added when any chart carries no play time (see MOMBRK-010).

#### Scenario: a hand-entered session's note
- **GIVEN** a session whose charts were entered by hand
- **WHEN** a visitor opens it
- **THEN** the note reads "points per second · dashed = average · rest is derived for hand-entered sessions"

### Requirement: MOMBRK-016 Compare's two modes and what each offers
"Compare" MUST offer "This board" and, for the session's owner, "My past seasons", or "Their past seasons" for anyone
else, the second off when the owner has no other session to offer, and a session of another mix or chart type MUST NOT be
offered in either. A board with no other session MUST say "Nobody else has played this board yet." under "This
board".

| Mode | The picker lists | It starts on |
|---|---|---|
| "This board" | every other published session on the board, as "{player} · {nth}", the player "Unknown player" when the site cannot find the account | on arrival, the session one place better than this one, else the best-placed other session, which for a draft is the board's leader; on switching back to the mode, the best-placed other session |
| the past seasons | the owner's published sessions on the boards of the same mix and chart type in every other season, as "{season} · {MMM yyyy}", the latest season first and, within a season, the highest total first | the first in the list |

#### Scenario: the leader's default
- **GIVEN** PlayerOne's session leads a board of three
- **WHEN** a visitor opens it
- **THEN** Compare is against the board's 2nd session

### Requirement: MOMBRK-017 The four numbers side by side
A comparison MUST show the four numbers of this session against the other's, "{mine} vs {theirs}", each with its
difference signed "+", "−" or "±": charts as "{n} charts", average difficulty to two decimals, the whole average score's
difference under the two grades, and downtime as "{m:ss}"; a difference in this session's favor MUST read as a gain and
the other way as a loss, less downtime being the better.

#### Scenario: more downtime than the other session
- **GIVEN** PlayerOne's session has 12:30 of downtime and PlayerTwo's on the same board 9:10
- **WHEN** PlayerOne compares against PlayerTwo's
- **THEN** the "Downtime" cell reads "12:30 vs 9:10" with "+3:20" as a loss

### Requirement: MOMBRK-018 A same-board comparison's verdict
A comparison against a session on the same board MUST end in one line joining with " · " the parts in the table that
apply, in this order, each total being the session points of the charts the session lists.

| Part | When |
|---|---|
| "{n} ahead", or "{n} behind" | always; "ahead" when the totals are equal |
| "{n} more charts", or "{n} fewer charts" | the chart counts differ |
| "{m:ss} less downtime", or "{m:ss} more downtime" | the downtimes differ |
| "lower average score", or "higher average score" | the whole average scores differ |

#### Scenario: ahead with one more chart
- **GIVEN** PlayerOne's session has 6,388 points over three charts and PlayerTwo's 5,000 over two, with a higher average score
- **WHEN** PlayerOne compares against PlayerTwo's
- **THEN** the verdict begins "1,388 ahead · 1 more charts"
- **AND** it ends "lower average score"

### Requirement: MOMBRK-019 A season comparison re-prices the older session
A comparison against a session of another season MUST re-price the older of the two sessions - the same charts and
scores - under the newer season's board, each chart's points rounded down as a session stores them, and MUST show
"What changed underneath you" with "the old session re-priced under this season's balance and tables", the lines in the
table, and "The middle lines multiply, so they add to less than the total."

| Line | Shows |
|---|---|
| the older season's name | the older session's stored total |
| "charts re-rated" | what pricing it on the newer season's balanced levels alone, on the older season's tables, adds to its total |
| "scoring tables re-cut" | what pricing it on the newer season's tables alone, at the older season's balanced levels, adds to its total |
| "priced as {newer season}" | the stored total moved by what pricing it wholly as the newer season adds, and that move signed |
| the newer season's name, "— You" for the owner or "— them" for anyone else | the newer session's total, and what it holds above or below the re-priced one |

#### Scenario: the game moved under the player
- **GIVEN** PlayerOne's Summer 2098 session stored 4,400 points, re-rated charts add 801, re-cut tables add 2,447 and pricing it wholly as Winter 2099 makes it 7,648
- **WHEN** PlayerOne compares their Winter 2099 session against it
- **THEN** the ledger reads Summer 2098 4,400, "charts re-rated" +801, "scoring tables re-cut" +2,447 and "priced as Winter 2099" +3,248 at 7,648

### Requirement: MOMBRK-020 The charts both sessions played
A comparison MUST list the charts both sessions hold, each once, with this session's grade, plate, score and points
against the other's and the points gap signed, under the heading and order the table gives, with the count beside the
heading.

| Comparison | Heading | Order | The two sides read |
|---|---|---|---|
| same board | "Charts you both played", "{n} · worst gap first" | the gap most against this session first | this session, then "vs" the other |
| another season | "Charts in both sessions", "{n}" | the gap most in this session's favor first | "now" this session, then "then" the other |

#### Scenario: the worst gap first
- **GIVEN** PlayerOne's and PlayerTwo's sessions on one board both hold Gargoyle - FULL SONG - and Slam, PlayerOne earning 1,892 fewer points on Gargoyle and 94 fewer on Slam
- **WHEN** PlayerOne compares against PlayerTwo's
- **THEN** Gargoyle - FULL SONG - is listed first with −1,892

### Requirement: MOMBRK-021 The session's picture
A session's picture (see DLIMG-016) MUST be titled "March of Murlocs {season} — {type}", with "{player} · {total}
points · {n} charts · {mix} · {date}" under it, the session's place "{nth} of {n}" or "Draft" as its stamp, and a link to
the session's page. Its rows MUST be the session's twenty-minute sections by when each chart started, named "{from}–{to}
min" and "100 min +" for every chart starting at 100 minutes or later, a section with no chart left out and each
section's charts in starting order. The file MUST be named
`MarchOfMurlocs_{mix}_{season}_{type}_{player}_{date}.png`, the season and player with every character but letters and
digits taken out ("Session" when nothing is left or the site cannot find the account), the mix `Phoenix` or `Phoenix2`,
the type `Doubles` or `Single`, and the date the day the session was published as `yyyy-MM-dd`, today's for a draft.

| Started at | Row |
|---|---|
| 0:00 to 19:59 | "0–20 min" |
| 40:00 to 59:59 | "40–60 min" |
| 98:42 | "80–100 min" |
| 101:00 | "100 min +" |

#### Scenario: a Doubles session's file
- **GIVEN** PlayerOne published a Phoenix Doubles session of Winter 2099 on 2099-02-14
- **WHEN** they download its picture
- **THEN** the file is `MarchOfMurlocs_Phoenix_Winter2099_Doubles_PlayerOne_2099-02-14.png`
