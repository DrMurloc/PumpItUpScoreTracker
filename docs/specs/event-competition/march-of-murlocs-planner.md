---
prefix: MOMPLAN
claims:
  routes: [/MarchOfMurlocs/Planner, "/MarchOfMurlocs/Planner/{BoardId:guid}"]
---
# March of Murlocs Planner - a set built from your record book

## Purpose

The Planner is where a signed-in player plans a March of Murlocs session before playing it. It takes their record
book - their scores on one board's charts, each priced the way that board prices it - and offers a suggested set that
fits the session's 1 hour 45 minutes at the rest they take between charts, shelves of rest charts and finishers, and
the same four numbers a played session is described by. The player ticks the charts they want, saves named sets for
the board, and downloads the set as a CSV to take to the machine. How a board prices a chart and ranks its sessions
belongs to March of Murlocs itself (see MOM-011, MOM-012), and what a player is projected to score on a chart belongs to
the Personalized tier list (see PERSTL-009); recording and publishing a session has its own spec.

## Requirements

### Requirement: MOMPLAN-001 The Planner is for signed-in players
The Planner MUST plan only from the signed-in player's own scores. A visitor who is not signed in MUST see, under the
page's header and the section's chips (see MOMPLAN-002), "Sign in to plan a session from your own scores." in place of
every Planner control, number and list.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/MarchOfMurlocs/Planner`
- **THEN** the page says "Sign in to plan a session from your own scores."
- **AND** no board button, Planner control or chart is shown

### Requirement: MOMPLAN-002 The page's header and the section's chips
The Planner MUST open with the eyebrow "{mix} · March of Murlocs", naming "Phoenix 2" for a signed-in player whose mix
in view is Phoenix 2 and "Phoenix" otherwise, the heading "Planner" and the line "Build a set, tune it, take it to the
machine.", then the section's chips "This season", "Planner", "Past seasons" and "How it works", with "Planner" filled;
its Past seasons dialog (see MOM-023) MUST list a signed-in player the seasons of the mix in view itself, so none for
a mix without boards, and a visitor who is not signed in Phoenix's.
While a board is planned, the page MUST also offer "Record a session" for that board (see MOMREC-002) beside the chips,
on a screen wider than 700 pixels only.

#### Scenario: a Phoenix 2 player
- **GIVEN** PlayerOne is signed in and their mix in view is Phoenix 2
- **WHEN** they open `/MarchOfMurlocs/Planner`
- **THEN** the eyebrow reads "Phoenix 2 · March of Murlocs"
- **AND** the "Planner" chip is the filled one

### Requirement: MOMPLAN-003 Which board the Planner plans
`/MarchOfMurlocs/Planner` MUST plan for a board of the season the bare `/MarchOfMurlocs` shows (see MOM-014), among the
boards of the mix in view, as the table says, and while that season has a board of the mix in view
`/MarchOfMurlocs/Planner/{BoardId}` MUST plan for the board the id names instead. The page MUST say "This season's boards are being set up. Check back shortly." when that season has no board of
the mix in view - which is so for every mix but Phoenix and Phoenix 2 - and when the id names no board.

| The season's boards of the mix in view | Planned |
|---|---|
| a Doubles board and a Singles board | the Doubles board |
| one board | that board |
| none | nothing: the page says the boards are being set up |

#### Scenario: a Rise player
- **GIVEN** PlayerOne is signed in and their mix in view is Rise
- **WHEN** they open `/MarchOfMurlocs/Planner`
- **THEN** the page says "This season's boards are being set up. Check back shortly."
- **AND** the eyebrow reads "Phoenix · March of Murlocs"

### Requirement: MOMPLAN-004 The controls, their defaults and what a change does
The Planner MUST offer the controls in the table, each starting at its default every time the page loads, none of
them remembered. Each change of one MUST read the plan again with every control as it then stands, and the controls
MUST be disabled while it is read. A change of `Board` MUST empty the set (MOMPLAN-011); a change of any other control
MUST tick the new suggested set (MOMPLAN-010) in place of the set, the empty set the page opens on included, and MUST
leave a set the player built by hand as it was, save what MOMPLAN-007 takes out of it.

| Control | Offers | Default |
|---|---|---|
| `Board` | "Doubles" then "Singles", one button per board of the season the page reads (MOMPLAN-003), the planned one filled | MOMPLAN-003 |
| "Include projected scores" | a checkbox (MOMPLAN-007) | off |
| `Energy` | "Good", "Great" and "Top of my game", only while "Include projected scores" is on (MOMPLAN-008) | "Good" |
| "Rest between charts" | a slider from 10 to 180 seconds in steps of 5, read out as "35s", applied when it is let go | 35 seconds |
| "How hard to push" | "Steady", "Push" and "All out" (MOMPLAN-009) | "Steady" |

#### Scenario: more rest after Auto-select set
- **GIVEN** PlayerOne pressed "Auto-select set" and has ticked nothing by hand
- **WHEN** they move "Rest between charts" from 35s to 60s
- **THEN** the set is the suggestion the Planner makes at 60 seconds of rest

#### Scenario: more rest after ticking by hand
- **GIVEN** PlayerOne ticked Slam D24 and Gargoyle D20 by hand
- **WHEN** they move "Rest between charts" from 35s to 60s
- **THEN** the set is still Slam D24 and Gargoyle D20

### Requirement: MOMPLAN-005 The record book and the score each chart is priced at
The record book MUST hold the charts of the planned board's mix and chart type that the table gives a score for, each
at that score, and nothing else; a chart MUST be left out when its score pays nothing on the board (see MOM-011). A
projected score is what the player is projected to score on the chart (see PERSTL-009), read at the rung PERSTL-012
gives the Planner for the energy, and it MUST replace the player's own record wherever there is one.

| Energy | "Include projected scores" | A chart with a projected score | A chart with only the player's record (see BEST-001) | A chart with neither |
|---|---|---|---|---|
| "Top of my game" | on or off | the player's record, when they hold one | the player's record | left out |
| "Good" or "Great" | off | the player's record, when they hold one | the player's record | left out |
| "Good" or "Great" | on | the projected score, marked "Projected" | the player's record | left out |

#### Scenario: a chart never played
- **GIVEN** PlayerOne has never played Love is a Danger Zone D22, and their peers' median on it is 950,000
- **WHEN** they turn "Include projected scores" on and pick "Great"
- **THEN** Love is a Danger Zone D22 joins the record book at 950,000, marked "Projected"

#### Scenario: a played chart with a projection
- **GIVEN** PlayerOne holds 980,000 on Slam D24, and their peers' median on it is 955,000
- **WHEN** they turn "Include projected scores" on and pick "Great"
- **THEN** Slam D24 is priced at 955,000, marked "Projected"

### Requirement: MOMPLAN-006 What each chart of the book is worth
Each chart of the record book MUST be shown with what it pays on the planned board for its score (see MOM-011), its
points per second - those points divided by the song's length in seconds, shown to one decimal as "11.3 pts/s" - and
its song length as minutes and seconds, as each density shows a row (see MOMPLAN-018).

#### Scenario: a chart in Comfortable
- **GIVEN** Slam D24 is 2:08 long and pays 1,450 points at PlayerOne's record on the Phoenix Doubles board, and the list is in Comfortable
- **WHEN** PlayerOne opens the Planner on that board
- **THEN** Slam D24 reads "1,450 pts" and "11.3 pts/s · 2:08"

### Requirement: MOMPLAN-007 Include projected scores is off until ticked
"Include projected scores" MUST be off when the page loads, so the record book holds only charts the player has
scored. Turning it on while "Top of my game" is the energy MUST move the energy to "Good". Turning it off MUST take
every chart the player holds no record on out of the book and out of the set, and price every other chart at the
player's record again (see MOMPLAN-005).

#### Scenario: turning projections off again
- **GIVEN** PlayerOne's set holds Love is a Danger Zone D22 at a projected score, and Slam D24 at their record
- **WHEN** they turn "Include projected scores" off
- **THEN** the set holds Slam D24 alone

### Requirement: MOMPLAN-008 Energy is offered only with projected scores
`Energy` MUST be shown only while "Include projected scores" is on, each option carrying its hint as the table says,
and while it is shown the projection's heading MUST read "Projected points · {energy}"; otherwise it MUST read
"Projected points". Beneath the projection the page MUST say "At what players like you score on each chart." while
projected scores are on and the energy is not "Top of my game", and "A ceiling — every chart at your best." otherwise.

| Option | Hint |
|---|---|
| "Good" | "A score three in four of your peers reach." |
| "Great" | "The middle of your peers." |
| "Top of my game" | "Your best on every chart." |

#### Scenario: projected scores off
- **GIVEN** PlayerOne has "Include projected scores" off
- **WHEN** they open the Planner
- **THEN** no `Energy` control is shown
- **AND** the page says "A ceiling — every chart at your best."

### Requirement: MOMPLAN-009 How hard to push sets the level suggested sets stop at
A suggested set MUST take no chart whose folder level is above the level the push gives, read from the player's
average as the table says; the record book MUST still list and allow ticking every chart above it. The average MUST be
the average level of the player's most recently published session on a board of the planned board's season and chart
type, or, with none, the folder level holding most of the record book's charts plus 0.5, and with an empty book there
is none. "How hard to push" MUST show that average as a folder, the level at or below it, as "D23 your last session's
average", and then "Suggested sets stop at {level} — a level below your session average is where most players hold
up." while there is a level to stop at, and "Nothing is capped. Harder charts are faded, still tickable." otherwise.

| Push | Suggested sets stop at |
|---|---|
| "Steady" | one level below the folder of the average |
| "Push" | the folder of the average |
| "All out" | nothing: no level is too hard |
| any, with no average | nothing: no level is too hard |

#### Scenario: after a session averaging 23.67
- **GIVEN** PlayerOne's last published Phoenix Doubles session of the season averaged 23.67
- **WHEN** they pick "Steady"
- **THEN** the page says "Suggested sets stop at D22 — a level below your session average is where most players hold up."
- **AND** no suggested set takes a chart above level 22

#### Scenario: no session yet
- **GIVEN** PlayerOne has published no session this season, and their book holds two D21s and one D25
- **WHEN** they pick "Push"
- **THEN** suggested sets stop at D21

### Requirement: MOMPLAN-010 Auto-select set ticks the suggested set
"Auto-select set" MUST tick the suggested set in place of whatever was ticked, and the suggested set MUST be built
from the record book as the table says, its last chart being its closing chart.

| Step | The suggested set |
|---|---|
| Which charts may be taken | charts paying points, with a song length, at or below the level suggested sets stop at (MOMPLAN-009) |
| The order they are taken in | most points per second first, more points first among equal rates |
| How many | charts are taken in that order while the song lengths taken, each with the rest between charts added, are short of the board's 1 hour 45 minutes (see MOM-012), so the chart that crosses the line is taken too |
| The closing chart | the last chart taken is swapped for the chart worth the most points of those that may be taken but were not, when that chart is worth more |

#### Scenario: the closing swap
- **GIVEN** the charts the rate takes end on Gargoyle D20 at 650 points, and the chart worth most left untaken is Uh-Heung D22 at 1,200 points
- **WHEN** PlayerOne presses "Auto-select set"
- **THEN** Uh-Heung D22 takes Gargoyle D20's place as the set's last chart, its closing chart
- **AND** the set holds no more charts than before the swap

### Requirement: MOMPLAN-011 The set opens empty, and a set built by hand stays the player's
The set MUST be empty when the page loads and when the board is changed, so every number reads zero until something is
ticked. Ticking or unticking a chart, or opening a saved set (MOMPLAN-021), MUST make the set the player's own: from
then on the controls MUST leave it as it is (MOMPLAN-004) and the page MUST say "Yours now — Suggest a set to retune."
beneath "Rest between charts", until "Auto-select set" is pressed again.

#### Scenario: a hand tick
- **GIVEN** PlayerOne opened the Planner and ticked nothing
- **WHEN** they tick Love is a Danger Zone D22, worth 930 points
- **THEN** the projected points read 930
- **AND** the page says "Yours now — Suggest a set to retune."

### Requirement: MOMPLAN-012 Projected points and the four numbers
The projection MUST describe the ticked set, never the suggested one, as the table says.

| Label | Shows |
|---|---|
| "Projected points" | the ticked charts' points added up, as a whole number with thousands grouped |
| "Charts" | how many charts are ticked |
| "Level value" | the mean of the ticked charts' balanced levels on the board (see MOM-006), to two decimals |
| "Avg grade" | the mean of the ticked charts' scores, as a whole number |
| "Downtime" | 1 hour 45 minutes less the ticked charts' song lengths, never below zero, as minutes and seconds; the rest between charts is not taken off |

#### Scenario: two charts ticked
- **GIVEN** PlayerOne ticks Slam D24, 2:08 long and worth 1,450 points, and Gargoyle D20, 1:55 long and worth 650 points
- **WHEN** the projection is shown
- **THEN** it reads 2,100 projected points over 2 charts
- **AND** "Downtime" reads "100:57"

### Requirement: MOMPLAN-013 The share of the plan already banked
While the player has published a session on the planned board and something is ticked, the projection MUST show their
best published session's total on that board as a percentage of the ticked set's projected points, as a whole number,
followed by "of this plan is what you actually banked"; otherwise it MUST show no percentage.

#### Scenario: a banked session
- **GIVEN** PlayerOne's best published session on the board totals 1,050 points
- **WHEN** they tick a set projecting 2,100 points
- **THEN** the projection reads "50% of this plan is what you actually banked"

### Requirement: MOMPLAN-014 A Phoenix planner says whose points it prices
A Planner for a Phoenix board MUST say, beneath the projection, "These are Phoenix board points. A few grades price
slightly differently here than on the rules page, mostly below AAA." with a link "The rules" to `/MarchOfMurlocs/Rules`,
and a Planner for a Phoenix 2 board MUST NOT.

#### Scenario: a Phoenix 2 board
- **GIVEN** PlayerOne plans the Phoenix 2 Doubles board
- **WHEN** the projection is shown
- **THEN** no line about Phoenix board points is shown

### Requirement: MOMPLAN-015 Rest charts
While the record book holds a rest chart, the page MUST show a "Rest charts" section under the line "Few steps,
hold-heavy, no drills, soft crux — against their own level. Nothing is woven in; tick what you want.", listing at most
the 12 rest charts worth the most points, most first, a rest chart scored 950,000 or more marked "clean". A chart MUST
be a rest chart when it passes every test in the table, each measured from its PIU Center analysis (see PIUC-010, PIUC-011)
against the other analysed charts of its folder - its mix, chart type and level - a percentile being the share of that
folder measuring strictly lower, rounded to a whole number. A chart with no analysis, no song length or no note count
MUST NOT be a rest chart. No suggested set takes a chart for being a rest chart.

| Test | Passes when |
|---|---|
| Steps per second: tap rows divided by the song's seconds | at or below the 25th percentile |
| Hold share: notes less tap rows, divided by notes, never below zero | at or above the 75th percentile |
| Drills and anchor runs | the chart has none |
| Hard twists: over-90 and far twists, as a share of the chart | at most 0.50 |
| Crux density | at or below the 60th percentile |

#### Scenario: a busy chart
- **GIVEN** PlayerOne's book holds a D24 in the top tenth of its folder for steps per second
- **WHEN** the "Rest charts" section is shown
- **THEN** that D24 is not in it

### Requirement: MOMPLAN-016 Finishers
While the record book holds a chart three minutes long or longer, the page MUST show a "Finishers" section under the
line "Three minutes or more. The last chart only has to start inside the window, so the biggest one is worth starting
with seconds left.", listing at most the 8 such charts worth the most points, most first, the suggested set's closing
chart marked "closing chart".

#### Scenario: a short chart
- **GIVEN** PlayerOne's book holds a D24 3:20 long and a D24 1:40 long
- **WHEN** the "Finishers" section is shown
- **THEN** it lists the 3:20 chart alone

### Requirement: MOMPLAN-017 Everything and In your set
The list MUST show the whole record book under "Your record book" when "Everything" is chosen, which it is when the page
loads, and only the ticked charts under "Your set" when "In your set" is chosen, that button reading "In your set · 2"
while two charts are ticked. "Everything" MUST list the suggested set first, in the order it would be played, then the
rest of the book by points per second, most first; "In your set" MUST list the ticked charts in the order they were
ticked, a suggested set's in its played order.

#### Scenario: a hand-built set
- **GIVEN** PlayerOne ticked Gargoyle D20 and then Slam D24
- **WHEN** they choose "In your set"
- **THEN** the list shows Gargoyle D20, then Slam D24

### Requirement: MOMPLAN-018 The three densities and what a row shows
The list MUST be shown in the density the player picked - Comfortable, Compact or Table - Compact when they have picked
none, and the pick MUST be kept under `Density__MoMPlanner` as ACCOUNT-014 says. Each density MUST show a row as the
table says, a projected chart marked "Projected" in every one.

| Density | A row shows | A row is marked picked when |
|---|---|---|
| Comfortable | the jacket with the difficulty bubble, the song, the score with its plate, "{n} pts", a tick, points per second and length | the suggested set holds it |
| Compact | the jacket with the difficulty bubble and the points, a tick in its corner | it is ticked |
| Table | the columns: a tick; `#`, its place in the ticked set for a chart the suggested set holds, read as 0 when it is not ticked, and blank for any other chart; "Chart", the bubble, jacket and song with the "Rest" and "closing" marks; the score, headed "Your best" at "Top of my game" and "Expected" otherwise; the points, headed "Projected"; "Pts / s"; and "Length" | the suggested set holds it |

#### Scenario: Compact by default
- **GIVEN** PlayerOne has never picked a density on the Planner
- **WHEN** they open it
- **THEN** the list is shown in Compact

### Requirement: MOMPLAN-019 Choosing a chart opens it, and the tick picks it
Choosing a chart's jacket, or in Table and in the "Rest charts" and "Finishers" sections its bubble and jacket, MUST open the chart details dialog on the planned board's
mix (see DETAILS-001) and MUST NOT tick or untick it; only the tick picks a chart.

#### Scenario: a jacket in Compact
- **GIVEN** PlayerOne's set is empty and the list is in Compact
- **WHEN** they choose Slam D24's jacket
- **THEN** the chart details dialog opens on Slam D24
- **AND** the set is still empty

### Requirement: MOMPLAN-020 Saving a named set
"Saved sets" and "Save this set" MUST open the "Saved sets" dialog, "Save this set" only while something is ticked.
While something is ticked the dialog MUST offer "Name this set", up to 60 characters, opening each time on "{type} —
{n} charts, up to {type}{level}", the chart type as "Doubles" or "Singles" and the level the highest folder in the set;
`Save` or Enter MUST save the ticked set in its order under the name with its ends trimmed, refused while the name is
blank, close the dialog and say "Saved.". A name already in use, letter for letter, MUST say "Replaces the set already
called that." and saving MUST replace that set. With nothing ticked the dialog MUST say "Tick some charts to save a set." instead.
Saved sets MUST be kept per board under `MoMSets__{board id}` as ACCOUNT-014 says, newest first, at most 20, the
oldest past 20 dropped; a stored value that cannot be read MUST count as no saved sets.

#### Scenario: the name a set opens on
- **GIVEN** PlayerOne has ticked 33 Doubles charts, the hardest a D26
- **WHEN** they press "Save this set"
- **THEN** "Name this set" opens on "Doubles — 33 charts, up to Doubles26"

### Requirement: MOMPLAN-021 Opening and deleting a saved set
The dialog MUST list the planned board's saved sets by name, newest first, each with `Open` and a delete button, or say
"No saved sets yet." when there are none. `Open` MUST tick the set's charts that the record book holds now, in their
saved order, in place of whatever was ticked, and when some are not in the book it MUST say "{n} charts in that set
are not in this book, so they were left out."; the delete button MUST remove the set at once.

#### Scenario: a set with a projected chart
- **GIVEN** PlayerOne saved a set of 30 charts with "Include projected scores" on, two of them projected
- **WHEN** they open it with "Include projected scores" off
- **THEN** 28 charts are ticked
- **AND** the page says "2 charts in that set are not in this book, so they were left out."

### Requirement: MOMPLAN-022 Download CSV writes the ticked set
"Download CSV" MUST be offered only while something is ticked, and MUST save `march-of-murlocs-{season}-{type}.csv`, the
season's name and the chart type as the page's language writes "Doubles" or "Singles", in UTF-8 beginning with a byte-order mark: the header
`#,Song,Difficulty,Length,Score,Points,Points per second`, then one row per ticked chart in the set's order, as the
table says. A value holding a comma or a double quote MUST be written in double quotes, a double quote doubled; no
other value is quoted.

| Column | Written as |
|---|---|
| `#` | the chart's place in the set, from 1 |
| `Song` | the song's name |
| `Difficulty` | the chart's difficulty as the site writes it, as in `D24` |
| `Length` | the song's length as minutes and seconds, as in `2:08` |
| `Score` | the score the chart is priced at, a whole number without grouping |
| `Points` | its points on the board, a whole number without grouping |
| `Points per second` | its points per second to two decimals, with a decimal point |

#### Scenario: one chart
- **GIVEN** PlayerOne's set in Summer 2026 on the Phoenix Doubles board is Slam D24, 2:08 long, priced at its folder level, at 940,000 for 1,484 points
- **WHEN** they press "Download CSV"
- **THEN** `march-of-murlocs-Summer 2026-Doubles.csv` is saved
- **AND** its row reads `1,Slam,D24,2:08,940000,1484,11.59`
