---
prefix: PMBBRK
claims:
  routes: [/Pumbility/Breakdown, /Pumbility/Pool]
---
# PUMBILITY Breakdown - what your number is worth and what it is made of

## Purpose

The PUMBILITY Breakdown page is the PUMBILITY section's page about what a signed-in player already holds: how close
their PUMBILITY is to the next title, where the total comes from, how it compares with the players who hold the same
title, and the fifty charts it is the sum of. It is where a tier list's "Looking for title progress? See the PUMBILITY
page" lands (see TIERS-020). It shares the section's header, tabs and pool selector with the other PUMBILITY pages (see
PMBPLAY-001, PMBPLAY-002), and the pools themselves (see RATING-003), the per-chart formula (see PMBCALC-001), the title
ladders (see TITLE-004) and the peers' score colors (see PEERS-014) each have their own spec.
Some of the players it compares against come from the official PIU site's PUMBILITY boards as PIU Scores mirrors them
each week; what the official site does is not described here.

## Requirements

### Requirement: PMBBRK-001 One page at two addresses, for signed-in players
`/Pumbility/Breakdown` and `/Pumbility/Pool` MUST both show the PUMBILITY Breakdown page, the section's
`PUMBILITY Breakdown` tab, which is a signed-in player's and shows the PUMBILITY of the mix the section shows (see
PMBPLAY-001, PMBPLAY-002). Under the section's header the page MUST show, in this order, the blocks below; the first
is drawn only on a mix that plays by Phoenix 2's PUMBILITY rules (see PMBBRK-002).

| Block | Heading | Rule |
|---|---|---|
| The next title | "Your PUMBILITY titles" | PMBBRK-002 to PMBBRK-005 |
| Where the total comes from | "Where your PUMBILITY comes from" | PMBBRK-006 to PMBBRK-014 |
| The fifty charts | "Your top 50" | PMBBRK-015 to PMBBRK-021 |

#### Scenario: the older address
- **GIVEN** PlayerOne is signed in with Phoenix 2 in view
- **WHEN** they open `/Pumbility/Pool`
- **THEN** the PUMBILITY Breakdown page is shown, its tab lit

### Requirement: PMBBRK-002 One title ladder, for the pool in scope
On a mix that plays by Phoenix 2's PUMBILITY rules (Phoenix 2, Rise and Rise Arcade), the "Your PUMBILITY titles"
block MUST show one ladder, the one of the pool in scope: the merged ladder for All, the singles ladder for
Singles, the doubles ladder for Doubles, each with the mix's own rungs and thresholds (see TITLE-004). Its lede MUST read "Each rung
asks a flat value of every one of your fifty charts. Switch pools above to see the other ladders." The ladder MUST be
labeled "Total", "Singles" or "Doubles" and MUST print the pool's PUMBILITY to two decimals. On any other mix the
block MUST NOT be shown. A pool with no charts in it MUST still get its ladder.

#### Scenario: switching to Doubles
- **GIVEN** PlayerOne is signed in with Phoenix 2 in view and the pool selector on All
- **WHEN** they switch the pool selector to Doubles
- **THEN** the ladder shown is labeled "Doubles" and measures the doubles pool

#### Scenario: Phoenix
- **GIVEN** PlayerTwo is signed in with Phoenix in view
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** no "Your PUMBILITY titles" block is shown

### Requirement: PMBBRK-003 How close the pool is to its next title
The ladder MUST measure the pool's PUMBILITY against the rung it holds - the highest rung whose threshold it reaches -
and the next rung - the lowest whose threshold it has not reached - and MUST read as the table says. On the merged
ladder the bar MUST also carry the PUMBILITY level ticks that fall between the two rungs, each labeled by its level
(see TITLE-005). At the top of a ladder the bar MUST be full, the far end MUST
read "nothing above this", and neither the cells (see PMBBRK-004) nor the examples (see PMBBRK-005) MUST be shown.

| Part | Reads |
|---|---|
| The near end | the rung held and its threshold, whole, as "{rung} · {threshold}"; "not started · 0" under the first rung |
| The bar | filled by how far the pool has come from the rung held toward the next |
| The middle | "{0} PUMBILITY remaining", the next threshold less the pool, to two decimals |
| The far end | the next rung and its threshold, whole, as "{rung} · {threshold}" |

#### Scenario: between two singles rungs
- **GIVEN** PlayerOne's Phoenix 2 singles pool is 17,950.00 and the pool selector is on Singles
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** the near end reads "[S] EXPERT LV.3 · 17,900" and the far end "[S] EXPERT LV.4 · 18,100"
- **AND** the middle reads "150.00 PUMBILITY remaining"

#### Scenario: the top of the doubles ladder
- **GIVEN** PlayerTwo's Phoenix 2 doubles pool is 19,612.40, past DOUBLE MASTER's 19,500
- **WHEN** they open the page with the pool selector on Doubles
- **THEN** the bar is full and the far end reads "nothing above this"

### Requirement: PMBBRK-004 What the next rung asks of every chart
Below a ladder that has a next rung, a row of cells MUST read as the table says, each figure to two decimals. The
projected cell MUST be marked as reaching the rung when it is at or above the ask, and as falling short otherwise.

| Cell | Its figure | Shown |
|---|---|---|
| "{0} asks", the next rung's name without its "[S] " or "[D] " | the next rung's threshold divided by 50 | always |
| "Your charts average" | the pool's PUMBILITY divided by the charts in it; 0 with none | always |
| "Your bar" | what the pool's fiftieth chart is worth | when the pool holds fifty charts |
| "Your projected top 50" | the fifty highest values the player could hold on the pool's charts - each chart's held value, or its projected value from the Play page's suggestions (see PMBPLAY-020), priced at the `Energy` the player last picked there (see PMBPLAY-013, PMBPLAY-014), where that is higher - summed and divided by 50 | when there is any value to project from |

#### Scenario: a pool not yet full
- **GIVEN** PlayerThree's Phoenix 2 singles pool holds ten charts worth 4,000.00 together
- **WHEN** they open the page with the pool selector on Singles
- **THEN** "Your charts average" reads 400.00
- **AND** no "Your bar" cell is shown

#### Scenario: the ask
- **GIVEN** PlayerOne's next singles rung is [S] EXPERT LV.4 at 18,100
- **WHEN** they open the page with the pool selector on Singles
- **THEN** the first cell reads "EXPERT LV.4 asks" over 362.00

### Requirement: PMBBRK-005 The charts that would meet the ask
Below the cells, the ladder MUST say what chart meets the ask, as "{ask} a chart is:" followed by one example for each
of SSS+, AAA and A, in that order, each written "{chart type and level} at {grade}": the lowest level at which a chart
scored at that grade's lowest score with the Rough Game plate is worth the ask or more. The examples
MUST be singles charts on the merged and singles ladders and doubles charts on the doubles ladder. A grade that meets the
ask at no level MUST be left out, and with none left the line MUST NOT be shown.

#### Scenario: a grade that cannot reach the ask
- **GIVEN** PlayerOne's next rung asks more than an A at the highest singles level is worth, and less than an AAA at it
- **WHEN** they open the page
- **THEN** the line names examples at SSS+ and AAA only

### Requirement: PMBBRK-006 Where the total comes from, in three parts
When the pool's PUMBILITY is above zero, the "Where your PUMBILITY comes from" card MUST be shown with
"{total} total · {charts} charts", the total being the sum of the three parts below, each summed over the pool's
charts as the PUMBILITY formula splits one chart's value, and each part rounded to two decimals. A bar MUST stack the
three parts at their true widths, a part below zero drawing no width and a zero plate part drawing nothing, and a key
per part MUST print its figure to two decimals - the Score and Plate figures signed - and its share of the total to one
decimal. With no PUMBILITY in the pool, the card MUST NOT be shown.

| Part | What it is | Key reads |
|---|---|---|
| Level | what the fifty charts are worth before any score is applied | "{share} · the charts themselves" |
| Score | what the grades add on top; below zero where a grade's multiplier is under 1 | "{share} · what your grades add" |
| Plate | what the plates add | "{share} · what your plates add", or "this mix's formula has no plate term" (see PMBBRK-007) |

#### Scenario: an empty pool
- **GIVEN** PlayerFour holds no chart in their Phoenix 2 pool
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** no "Where your PUMBILITY comes from" card is shown

### Requirement: PMBBRK-007 The plate, magnified, or the mix that has none
Where the mix's formula pays anything for a plate, the card MUST show "The plate, magnified" with "every plate at once,
end to end, is worth {0}" - what the pool's plates add plus what a perfect plate on every chart would add more - a bar
filled to the share of that span the held plates reach, and "A perfect plate on every chart in your pool would add {0}
— {1} of it.", the extra and its share of the total. Where the formula pays nothing for a plate, as on Phoenix, the
Plate figure MUST be shown muted and the card MUST say instead "A perfect plate on every chart in your pool would add
nothing. Not a rounding argument — every plate here carries a modifier of exactly 1.0, so the plate you walked away
with never entered the number."

#### Scenario: Phoenix
- **GIVEN** PlayerTwo is signed in with Phoenix in view and a pool of fifty charts
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** the Plate key reads "this mix's formula has no plate term"
- **AND** no "The plate, magnified" bar is shown

### Requirement: PMBBRK-008 Compared against the players who hold your title
Inside the card, below the plate, a "Compared against" selector MUST name the band of players the rest of the card is
compared with, with the band's name, how many players hold it - "1 player holds it" or "{0} players hold it" - and,
where any of them come from the official board, "{0} from the official board, as of {1}", the date being the day and
short month of the board's sweep. The band MUST be the viewer's own, as the table says, unless they picked another
(see PMBBRK-009); a band MUST run from its own threshold up to the next band's, that threshold excluded, and the top
band has no ceiling. When there is no band, the selector, the band's bar in PMBBRK-011, and the sections in
PMBBRK-012 and PMBBRK-013 MUST NOT be shown.

| Mix and pool | The viewer's own band | No band when |
|---|---|---|
| Phoenix 2's PUMBILITY rules, All | the gem level the PUMBILITY on their row of ratings (see RATING-001) stands on, such as "[P.B] DIAMOND LV.3"; when fewer than 25 players hold that level, the gem around it | their PUMBILITY is under the ladder's first level |
| Phoenix 2's PUMBILITY rules, Singles or Doubles | the rung of that ladder the Singles or Doubles PUMBILITY on their row stands on, however few hold it | that PUMBILITY is under the ladder's first rung |
| Phoenix | their highest difficulty title (see TITLE-015) | they hold none |

#### Scenario: a level too thin to read
- **GIVEN** PlayerOne's Phoenix 2 PUMBILITY stands on [P.B] DIAMOND LV.3, which 18 players hold, and 210 hold [P.B] DIAMOND
- **WHEN** they open the page with the pool selector on All
- **THEN** the card reads "Compared against" [P.B] DIAMOND, "210 players hold it"

### Requirement: PMBBRK-009 Picking another band
The selector MUST offer every band of the ladder in scope, in the ladder's order, as the table says, the line selected
reading the band's whole name. Picking a band MUST compare the card against that band at once. A pick MUST NOT be
remembered: every visit MUST open on the viewer's own band, and a picked band that is not a band of the ladder the pool
selector moves to MUST give way to the viewer's own.

| Ladder | Lines |
|---|---|
| Phoenix 2's merged ladder | one group per gem, headed by the gem's name: "All Levels" for the gem itself, then "Level {0}" for each of its levels; the top gem's group holds only itself |
| A singles or doubles ladder | each rung, by name |
| Phoenix | each difficulty title, by name |

#### Scenario: picking another band
- **GIVEN** PlayerOne's card compares against [P.B] DIAMOND LV.3
- **WHEN** they pick "All Levels" under [P.B] RED BERYL
- **THEN** the card compares against [P.B] RED BERYL

#### Scenario: the next visit
- **GIVEN** PlayerOne's own band is [P.B] DIAMOND LV.3, and on their last visit they picked [P.B] RED BERYL
- **WHEN** they open `/Pumbility/Breakdown` again
- **THEN** the card compares against [P.B] DIAMOND LV.3

### Requirement: PMBBRK-010 Who holds a band, and the fifty each one holds
The players holding a band MUST be the PIU Scores players whose PUMBILITY for the pool, on their row of ratings, stands
on it - on Phoenix, those whose highest difficulty title it is - the viewer among them when they stand on it, and on a
mix that plays by Phoenix 2's PUMBILITY rules also the official board's players as the table says. Each holder's fifty
MUST be their fifty highest-valued charts of the pool's chart types at level 10 and above, a chart worth nothing taking
no place: a PIU Scores player's best non-broken scores with their plates, a board player's published scores priced with
the plate PIU Scores expects for that score (see RANKINGS-010). The viewer's own fifty for PMBBRK-011 to PMBBRK-013 MUST
be their fifty highest-valued best non-broken scores on the pool's chart types, a chart worth nothing taking no place.

| From the mirrored official PUMBILITY board | In the band |
|---|---|
| the board read | the latest sealed week's; the combined board for the merged ladder, the singles or doubles board for those ladders; none for a mix that has never swept it |
| the rows | official rows only, of the players whose whole fifty the mirror can rebuild (see RANKINGS-020) |
| `AccountId` | a row any PIU Scores account claims, public or private, MUST be left out: that player is counted from their account |
| `BoardPlayerIds` | one board player each, since the band holds only board players no account claims (see RANKINGS-019) |
| `Pool` | the holder is in the band when it is at or above the band's threshold and under the next band's |
| `Tag` | not shown |
| `Score`, by `ChartId` | the holder's score on that chart: the highest across the rows they own |
| the board's `AsOf` | the date in "{0} from the official board, as of {1}" |

#### Scenario: a board player in the band
- **GIVEN** BoardPlayerOne holds no PIU Scores account and the latest sealed combined board shows their PUMBILITY inside [P.B] RED BERYL
- **WHEN** PlayerOne compares against [P.B] RED BERYL
- **THEN** BoardPlayerOne is counted among its holders and in "{0} from the official board, as of {1}"

### Requirement: PMBBRK-011 Singles and doubles, against the band
For the merged pool alone - All on a mix that plays by Phoenix 2's PUMBILITY rules, and always on Phoenix - while the
pool holds a chart, the card MUST show "Singles and doubles" with "your real top 50 against theirs, by type": a bar
labeled "You" splitting the viewer's fifty, and below it a bar labeled with the band's name splitting the average fifty
of the band's holders who hold a full fifty. Each bar MUST draw its doubles, then its singles, each as wide as its share
of the bar's value and reading its PUMBILITY whole and its chart count whole, as "{value} ({count})". The legend MUST
read "{band}: the average top 50 of the {count} of them holding a full one". When no holder has a full fifty, the
viewer's bar MUST stand alone.

#### Scenario: nobody holds a full fifty
- **GIVEN** none of the players holding PlayerThree's band holds fifty charts
- **WHEN** PlayerThree opens the page with the pool selector on All
- **THEN** the "You" bar is shown alone

### Requirement: PMBBRK-012 Where your scores sit
For the merged pool alone (see PMBBRK-011), when at least one holder of the band holds ten or more charts, the card MUST show "Where your
scores sit" with "the archetypes their top 50 lands in, and where yours lands": the five playstyle archetypes in their
order, each as wide as the share of those holders whose fifty's average score lands in it on the mix's own cutoffs (see
RATING-014), labeled where it is at least a twentieth of the strip, with each archetype's grade span in the
legend. A marker MUST show where the viewer's fifty falls, and the line under it MUST read "Your fifty averages {0} —
{1}, so {2}. {3}% of {4} are there too.", their average whole, its grade, their archetype, the share of holders in it
and the band. A viewer whose fifty holds fewer than ten charts MUST get no marker and "Your fifty is too short to place
on this yet — 10 charts does it." The section MUST NOT name a rank or a standing.

#### Scenario: a short fifty
- **GIVEN** PlayerFour's merged fifty holds six charts
- **WHEN** they open the page with the pool selector on All
- **THEN** the spectrum is drawn with no marker
- **AND** the line reads "Your fifty is too short to place on this yet — 10 charts does it."

### Requirement: PMBBRK-013 Where the levels sit
The card MUST show "Where the levels sit" with "how many charts of each level they hold in their top 50, and where
yours sit" when the band has a column to draw: for every level from the lowest drawn to the highest, a column per chart
type, of how many charts of that level and type each holder keeps in their fifty, with a mark for the viewer's own
count. A level MUST be drawn when at least one holder in fifty keeps a chart of it, or the viewer does. Where the pool
holds both types, singles and doubles MUST draw as two tiles, singles first, labeled "Singles" and "Doubles"; one type
draws one unlabeled tile. Every tile MUST share one scale, from 0 up to the higher of the 99th percentile of the
holders' counts above zero and the viewer's highest count, rounded up to a step of 5 (10 past 30), and never below 10; a column
whose holders run past it MUST end in a mark that says so. A column MUST read as the table says when it is pointed at.

| Line | Reads |
|---|---|
| the column | its type and level, such as S22 |
| the median | the median holder's count, and "median · middle half {0}–{1}", a quartile whole or to one decimal |
| the range | "{fewest}–{most}" and "fewest to most" |
| holding | the share holding at least one, whole, and "hold at least one" |
| you | "You {0}", then "· like the {0}% who hold none" when the viewer holds none, otherwise "· more than {0}% of them" |

#### Scenario: a level only the viewer plays
- **GIVEN** none of PlayerOne's band keeps a D26 in their fifty, and PlayerOne keeps two
- **WHEN** they open the page with the pool selector on All
- **THEN** a D26 column is drawn with PlayerOne's mark at 2

### Requirement: PMBBRK-014 The comparison is up to a day old
What a band's holders hold MUST be read once for each mix, pool and band and shared by every viewer of that band for up
to 24 hours. The viewer's own fifty MUST NOT be kept with it, and a read that fails MUST NOT be kept.

#### Scenario: a holder plays
- **GIVEN** PlayerOne's band was read an hour ago, and since then a holder added a D24 to their fifty
- **WHEN** PlayerOne opens the page
- **THEN** "Where the levels sit" counts that holder as it was read an hour ago

### Requirement: PMBBRK-015 Your top 50
The "Your top 50" block MUST read "The fifty charts your PUMBILITY is the sum of, grouped by what each is worth to you —
its place, its value, and the score that earned it." and show, in this order, the pool curve (see PMBBRK-016), a row
with Download and the three densities, and the pool's charts banded by value (see PMBBRK-017). With no chart in the
pool, the block MUST say "Nothing in your pool yet — every non-broken pass at level 10 or above takes a slot." with no
curve and no Download or density buttons.

#### Scenario: a first visit with no scores
- **GIVEN** PlayerFour holds no chart in their Phoenix 2 pool
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** "Your top 50" says "Nothing in your pool yet — every non-broken pass at level 10 or above takes a slot."

### Requirement: PMBBRK-016 The pool curve
While the pool holds a chart, "Your pool" MUST draw one bar per chart, highest first, in the singles or doubles color,
followed by up to six of the charts ranked just behind the pool, drawn faint as "Waiting room". Its head MUST read
"{charts} charts · {highest} down to {lowest}", values to two decimals, and pointing at a bar MUST read "#{place} {song}
— {value}". When the pool holds fifty charts the fiftieth MUST be marked and a line labeled "The bar" MUST cross at its
value. Under the curve, with two or more charts, it MUST say the table's sentence, the gap being how far below the top
chart the fiftieth sits, as a whole percent of the top chart.

| The pool | Sentence |
|---|---|
| fewer than fifty charts | "Your pool isn't full yet, so every new chart counts whole — nothing is being displaced." |
| fifty, with two or more charts level with the fiftieth to two decimals, the waiting room counted | "Your top and bottom are {0}% apart, and {1} charts sit level with your 50th. That shape says grind volume, not one hero chart." |
| fifty, otherwise | "Your top and bottom are {0}% apart." |

#### Scenario: a flat pool
- **GIVEN** PlayerOne's pool is full, its top chart worth 400.00 and its fiftieth 360.00, with four charts worth 360.00
- **WHEN** they open the page
- **THEN** the curve says "Your top and bottom are 10% apart, and 4 charts sit level with your 50th. That shape says grind volume, not one hero chart."

### Requirement: PMBBRK-017 The value bands a top 50 is grouped into
A player's top 50 MUST be grouped into seven bands by what each chart is worth, measured against the mean and the
population standard deviation of the fifty values, as the table says; a chart on a cut MUST fall in the band above it.
The bands MUST be listed Highest first, a band holding no chart MUST NOT be listed, and the charts inside a band MUST
keep their pool order. Each band MUST wear its color on the rarity scale (see
THEME-010).

| Band | A chart's value |
|---|---|
| Highest | at or above the mean plus 1.5 deviations |
| Very High | from the mean plus 1 deviation |
| High | from the mean plus half a deviation |
| Average | from the mean less half a deviation |
| Low | from the mean less 1 deviation |
| Very Low | from the mean less 1.5 deviations |
| Lowest | under the mean less 1.5 deviations |

#### Scenario: an even pool
- **GIVEN** every chart in PlayerOne's top 50 is worth 380.00
- **WHEN** they open the page
- **THEN** all fifty are listed under Highest

### Requirement: PMBBRK-018 What each chart in the top 50 shows
Each chart MUST show what it is worth in the pool, to two decimals, and MUST wear the passed border; how it reads in
each density is the table's. A chart's score MUST be colored by where it stands among the viewer's chosen peers (see
PEERS-021), with no peers' figures written on the chart. Choosing a chart MUST open its details
dialog (see DETAILS-001), and choosing a source from the score's popover MUST open it on that source's board (see
DETAILS-010); every chart MUST carry the To Do bookmark (see CHARTS-021).

| Density | Shows |
|---|---|
| Comfortable | the value on the jacket's corner, and "In your pool #{place}" |
| Compact | the value on one corner, the score's letter grade on the other, and a hover note ending "In your pool #{place} · {value} · {score}" |
| Table | the jacket, "#", "Song Name", "Chart", "My Score" with its plate, "Value", the To Do bookmark and the details button |

#### Scenario: the Compact jacket
- **GIVEN** PlayerOne holds Conflict S21 at 987,654 in their pool, worth 401.25, and the density is Compact
- **WHEN** they open the page
- **THEN** the jacket's corners read 401.25 and the score's letter grade

### Requirement: PMBBRK-019 The density and folded bands are remembered
The density the player picks MUST be remembered for this page apart from every other page
(`Density__PumbilityBreakdown`), Comfortable when they never picked one. A band folded or unfolded MUST stay so on the
player's next visit (`PumbilityBreakdown__CollapsedTiers`), and with nothing remembered every band MUST be open. Both
are kept where every remembered choice is (see ACCOUNT-014).

#### Scenario: the Table, next visit
- **GIVEN** PlayerOne picked the Table density on this page and Compact on `/Pumbility`
- **WHEN** they open `/Pumbility/Breakdown` again
- **THEN** the top 50 is shown as the Table

### Requirement: PMBBRK-020 Download the top 50 as an image
Download MUST open the Download image dialog (see DLIMG-015) for the top 50, and the image MUST hold the same bands,
charts and values as the list, folded bands included. While the image is built the button MUST give way to a spinner.
The image's header and file MUST read as the table says, the date being the server's day.

| Part | Reads |
|---|---|
| title | "PUMBILITY Breakdown — Your top 50" |
| line under it | on a mix that plays by Phoenix 2's PUMBILITY rules "All pools", "Singles pool" or "Doubles pool", then the mix's name, then the date as yyyy-MM-dd, joined by " · "; on any other mix the mix's name and the date |
| byline | "Personalized for {0}", the player's game tag, or their name when they have none |
| link | the address of `/Pumbility/Breakdown` |
| file name | `PumbilityTop50_{mix}_{pool}_{date}.png`: the mix's name without spaces, `All` or the chart type's name, and the date as yyyy-MM-dd |

#### Scenario: the singles file
- **GIVEN** PlayerOne is on the page with Phoenix 2 in view and the pool selector on Singles, on 2026-11-27
- **WHEN** they download the image
- **THEN** the file is named `PumbilityTop50_Phoenix2_Single_2026-11-27.png`
- **AND** the line under the title reads "Singles pool · Phoenix 2 · 2026-11-27"

### Requirement: PMBBRK-021 The page follows the pool selector
Changing the section's pool selector MUST redraw every block for the new pool - the title ladder, the breakdown and its
comparisons, the curve and the top 50 - without leaving the page.

#### Scenario: All to Singles
- **GIVEN** PlayerOne is on the page with Phoenix 2 in view and the pool selector on All
- **WHEN** they pick Singles
- **THEN** "Singles and doubles" and "Where your scores sit" are no longer shown
- **AND** "Your top 50" lists the singles pool
