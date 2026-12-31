---
prefix: PRESENCE
claims:
  jobs: [rebuild-chart-pumbility-presence]
---
# PUMBILITY top 50s by title - where a chart sits on the PUMBILITY ladder

## Purpose

A graph headed "PUMBILITY top 50s by title" answers two questions about one Phoenix 2 chart, title by title up the
PUMBILITY level ladder: what share of the players on each title hold the chart in their top 50, and where it sits in
those top 50s, beside the rest of its folder. A daily job counts the players on the ladder - PIU Scores accounts and
the board players of the official PUMBILITY board - and stores the count; the chart page and the chart details dialog
draw it for anyone, and a signed-in player on the ladder also sees their own title and the chart's spot in their own
top 50. The official boards are read through the mirror of the official PIU site, whose behavior is not described
here; where the graph sits on the chart page and on the dialog's `Stats` tab belongs to those surfaces (see CPAGE-011,
CSTATS-019).

## Requirements

### Requirement: PRESENCE-001 Where the graph shows, and when it shows nothing
The graph MUST show, to anyone, signed in or not, in the chart page's hero (see CPAGE-011) and on the chart details
dialog's `Stats` tab (see CSTATS-019), for the chart on the mix that surface shows it on. It MUST show nothing at all,
heading included, as the table says.

| Case | The graph |
|---|---|
| a Phoenix 2 chart held in a top 50 on some title of the latest count, or sharing its folder - the same chart type and level - with a chart held there | shows |
| any mix but Phoenix 2 | shows nothing: only Phoenix 2 is counted (see PRESENCE-002) |
| Phoenix 2 before its first count has been stored | shows nothing |
| a chart neither held in a top 50 on any title of the latest count nor sharing its folder with a chart held there | shows nothing |
| a co-op chart, or a chart below level 10, which no top 50 holds (see PRESENCE-004) | shows nothing |

#### Scenario: a chart on Rise
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open a chart's details dialog on `Stats`
- **THEN** no "PUMBILITY top 50s by title" graph shows

#### Scenario: a chart below level 10
- **GIVEN** a visitor's mix in view is Phoenix 2, and a count of Phoenix 2 is stored
- **WHEN** they open the page of an S9
- **THEN** no "PUMBILITY top 50s by title" graph shows

### Requirement: PRESENCE-002 The count is taken daily for Phoenix 2
Where recurring jobs are not parked (`PreventRecurringJobs`), `rebuild-chart-pumbility-presence` MUST run every day at
12:30 UTC and count Phoenix 2 alone. Each run's count MUST replace the mix's whole stored count in one write, the
previous count removed and the new one stored together, so that a count that fails, or that a restart cuts short, leaves
the previous one in place; a failed count MUST NOT be tried again, and the next count MUST be the next run's, on its
schedule or by hand (see JOBS-007). A run MUST store nothing, and keep the previous count, when the mix has no singles or
doubles chart its PUMBILITY prices above zero, or when nobody stands on any title. A new count MUST show from the next
time a graph is read, and the graph MUST NOT say when its count was taken.

#### Scenario: a run with nobody on the ladder
- **GIVEN** a count of Phoenix 2 is stored, and no PIU Scores account or board player now stands on BRONZE or above
- **WHEN** `rebuild-chart-pumbility-presence` runs at 12:30 UTC
- **THEN** nothing is stored
- **AND** every graph keeps showing the stored count

#### Scenario: a count that fails while it is stored
- **GIVEN** the count taken at 12:30 UTC on 2026-11-25 is stored
- **WHEN** the count started at 12:30 UTC on 2026-11-26 fails while it is being stored
- **THEN** every graph shows the count of 2026-11-25 until the next run

### Requirement: PRESENCE-003 Who stands on a title
The players counted MUST be the two kinds in the first table, each counted once, on the one title of the PUMBILITY
level ladder (see TITLE-005) their PUMBILITY stands on, and never below BRONZE. What the count reads of the official
boards MUST be as the second table says.

| Kind | Who | Placed on a title by | Their top 50 built from |
|---|---|---|---|
| PIU Scores accounts | every account whose stored combined Phoenix 2 PUMBILITY (see RATING-003) is 10,000 or more | that stored PUMBILITY | their own passes (see PRESENCE-004) |
| board players | every board player no account claims whose pool on the combined PUMBILITY board is 10,000 or more (see RANKINGS-020) | that pool | their chart-board scores, as the second table reads them |

| What the mirror holds | What the count does with it |
|---|---|
| a board player an account claims (see RANKINGS-019) | not counted as a board player: the account counts by its own stored PUMBILITY, or not at all below BRONZE |
| a board player's singles and doubles chart-board rows in the latest sealed week, at level 10 and up as the board names the level | their highest score on each chart (see RANKINGS-020), priced as the chart's type and level on Phoenix 2, at the plate RANKINGS-010 expects for the score |
| their co-op and other chart-board rows | not read |
| every chart a chart board has been mirrored for on the mix, in any week | which way the chart is counted (see PRESENCE-005) |
| a mix with no sealed week, or a latest sealed week without the combined PUMBILITY board | no board players |

#### Scenario: an account and its own board tag
- **GIVEN** DIAMOND shows its five levels, PlayerThree's account has a stored PUMBILITY of 17,250.00, and the board tag `PLAYERTHREE#1234`, which that account claims, publishes 17,450.00 on the combined board
- **WHEN** the count is taken
- **THEN** PlayerThree counts once, on DIAMOND LV.2
- **AND** nobody is counted on DIAMOND LV.3 for `PLAYERTHREE#1234`

### Requirement: PRESENCE-004 A top 50, and a chart's spot in it
A player's top 50 MUST be the fifty most valuable of their singles and doubles charts at level 10 and up on Phoenix
2, the two types together, each priced by Phoenix 2's per-chart formula (see PMBCALC-001): an account's passes at the
plate each carries, Rough Game where it carries none, never a broken record (see RATING-005), and a board player's
scores as PRESENCE-003 prices them. A chart worth nothing MUST NOT enter it, and a tie for the fiftieth place MUST be
broken by chart, the same way on every count. A chart's spot MUST be its place in that top 50, #1 the chart worth the
most, and charts worth exactly the same MUST share the middle of the places they fill.

#### Scenario: five charts worth the same
- **GIVEN** PlayerOne's top 50 holds five charts worth exactly the same in its 12th to 16th places
- **WHEN** the count reads their spots
- **THEN** each of the five is at #14

### Requirement: PRESENCE-005 Charts with an official board count everyone, the rest count PIU Scores accounts alone
A chart that a chart board has been mirrored for MUST be counted over everyone on the ladder; any other chart MUST be
counted over PIU Scores accounts alone, so that its titles, which of its gems open into levels (see PRESENCE-006), each
title's players and its holders are all the accounts', since no board player can be seen holding it.

#### Scenario: a chart below the official boards
- **GIVEN** no chart board has been mirrored for a Phoenix 2 S19, 400 counted players stand in DIAMOND, 90 of them PIU Scores accounts, and 18 of those 90 hold the S19 in their top 50
- **WHEN** a visitor opens the S19's graph
- **THEN** DIAMOND shows as one title rather than its five levels
- **AND** DIAMOND's share reads 20%

### Requirement: PRESENCE-006 Every title, weakest first
The graph MUST show every title of the ladder, weakest first, from BRONZE up to ABYSS ABSOLUTE, whether or not anyone on
it holds the chart: each gem as one title, or as its five levels where 125 or more of the players it is counted over
stand in the gem. ABYSS ABSOLUTE MUST always show as one title. A title MUST be written as its gem's name without
"[P.B] ", followed by " LV." and its level when it is a level: "DIAMOND LV.4". A title with fewer than 25 players MUST
show faded, and its tooltip says so (see PRESENCE-013).

#### Scenario: an opened gem
- **GIVEN** 130 counted players stand in RED BERYL and 60 in GOLD
- **WHEN** a visitor opens a D22's graph
- **THEN** RED BERYL shows as RED BERYL LV.1 to LV.5
- **AND** GOLD shows as one title

### Requirement: PRESENCE-007 What each title shows
Each title MUST show the share of its players holding the chart in their top 50 and, among those who hold it, where its
spots sit, with the rest of the chart's folder behind it, as the table says, each percentile read between the two spots
either side of it, as a sorted list of the spots gives it. A title MUST NOT show any player's name, how many players it
counts beyond saying it has none or fewer than 25 (see PRESENCE-013, PRESENCE-015), or how many of them are board
players.

| Part | Shows |
|---|---|
| share | the title's holders over its players |
| five holders or more | a box from the 25th to the 75th percentile of their spots, a line at the median, and whiskers out to the spot nearest #1 and the spot furthest from it |
| one to four holders | each holder's spot as a dot, and no box |
| the folder's shadow | where the spots every other chart of the same chart type and level takes on that title sit: a box from their 25th to their 75th percentile and a line at their median, drawn only where the rest of the folder takes 5 spots or more there |

#### Scenario: three holders
- **GIVEN** three of DIAMOND LV.2's players hold a D21, at #4, #9 and #30
- **WHEN** a visitor opens the D21's graph
- **THEN** DIAMOND LV.2 shows three dots, at #4, #9 and #30, and no box

### Requirement: PRESENCE-008 Rates higher, lower or about the same as its folder
A title MUST rate the chart against its folder only when the title has 25 players or more, the chart 5 holders or more
there, and the rest of the folder 10 spots or more there: higher when the chart's median spot is 5 or more places
nearer #1 than the folder's, lower when it is 5 or more places further from #1, and about the same otherwise.

#### Scenario: a chart players keep near the top
- **GIVEN** on RED BERYL LV.1, with 40 players, a D23's 12 holders sit at a median of #14 and the other D23s' 80 spots at a median of #22
- **WHEN** a visitor opens the D23's graph
- **THEN** RED BERYL LV.1 rates it higher than other D23s

### Requirement: PRESENCE-009 The headline names the most held title
The headline MUST name the title with the highest share among the titles holding the chart, a title with fewer than 25
players winning only when no title with 25 or more holds it, more players breaking a tie, then the weaker title. It MUST
read "Most held at {title}: {share} hold it, typically around {median spot} in their top 50." where that title has five
holders or more, "Most held at {title}: {share} hold it, at {each spot} in their top 50." where it has fewer, and
"Nobody on the PUMBILITY ladder holds this chart in their top 50 yet." where no title holds it.

#### Scenario: the headline
- **GIVEN** 27 of RED BERYL LV.1's 100 players hold a D23, the highest share of any title, at a median spot of #21
- **WHEN** a visitor opens the D23's graph
- **THEN** the headline reads "Most held at RED BERYL LV.1: 27% hold it, typically around #21 in their top 50."

#### Scenario: a thin title with a higher share
- **GIVEN** 5 of ALEXANDRITE's 10 players hold a D23, and 27 of RED BERYL LV.1's 100 players hold it, the highest share among the titles of 25 players or more
- **WHEN** a visitor opens the D23's graph
- **THEN** the headline names RED BERYL LV.1

### Requirement: PRESENCE-010 The rating line sums the folder comparison up per gem
Under the headline, where any title rates the chart (see PRESENCE-008), a line MUST sum the ratings up per gem: each gem
with a rated title, in ladder order, takes the rating under which most of its rated titles' holders sit - higher before
about the same, and about the same before lower, on a tie - and a gem whose rating matches the gem before it in the line
MUST join that gem's run, even across a gem with no rated title. The first run MUST read "Rates higher than other
{folder}s at {gems}", "Rates lower than other {folder}s at {gems}" or "Rates about like other {folder}s at {gems}", each
later run "higher at {gems}", "lower at {gems}" or "about the same at {gems}", the runs joined by commas and ended with a
full stop, {folder} being the chart's difficulty as CATALOG-006 writes it and {gems} the run's gems joined as
PRESENCE-014 joins a list. Where no title rates the chart, the line MUST NOT show.

#### Scenario: two gems that disagree
- **GIVEN** a D23 rates higher on every rated DIAMOND level and about the same on RED BERYL
- **WHEN** a visitor opens the D23's graph
- **THEN** the line reads "Rates higher than other D23s at DIAMOND, about the same at RED BERYL."

#### Scenario: a gem with no rating between two that agree
- **GIVEN** a D23 rates higher on DIAMOND and on ALEXANDRITE, and no RED BERYL title rates it
- **WHEN** a visitor opens the D23's graph
- **THEN** the line reads "Rates higher than other D23s at DIAMOND and ALEXANDRITE."

### Requirement: PRESENCE-011 A signed-in player on the ladder sees where they stand
A signed-in player whose stored combined Phoenix 2 PUMBILITY, read when the graph is read, stands on one of the chart's
titles MUST see that title marked as theirs and a line reading "You're {title}: it's {spot} in your top 50." or, when the
chart is not in their top 50, "You're {title}: it isn't in your top 50."; the spot MUST come from their own top 50
worked out when the graph is read, by the rule in PRESENCE-004, never from the stored count; in Chart Details it MUST
be the place the player's score shows there (see DETAILS-015). Their spot MUST be drawn as
a diamond on their title, with a "You" legend key, only when the chart is in their top 50. A visitor not signed in, and
a player under BRONZE, MUST see no line and no mark.

#### Scenario: a chart in your top 50
- **GIVEN** a D23's graph shows DIAMOND's five levels, PlayerTwo is signed in with a PUMBILITY of 17,700.00, and the D23 is the 11th most valuable chart in their top 50
- **WHEN** they open the D23's page
- **THEN** the line reads "You're DIAMOND LV.4: it's #11 in your top 50."
- **AND** a diamond marks #11 on DIAMOND LV.4

#### Scenario: a chart outside your top 50
- **GIVEN** a D24's graph shows DIAMOND's five levels, and PlayerTwo is signed in with a PUMBILITY of 17,700.00 and does not hold the D24 in their top 50
- **WHEN** they open the D24's page
- **THEN** the line reads "You're DIAMOND LV.4: it isn't in your top 50."
- **AND** no diamond is drawn

### Requirement: PRESENCE-012 A crowded official board says the chart is likely held more than shown
Where the chart's official board in the latest sealed week is crowded, read as PMBPLAY-019's table reads a chart's
ranking, and at least one of the chart's titles counts board players, the graph MUST show a note headed "Likely more
common than shown", reading "This chart is popular or easy enough that its official top 300 only reaches down to
{grade} ({lowest score}). From {gem} up, players who hold it in their top 50 with a lower score can't be counted, so
it's likely in more top 50s than this shows.", {grade} and {lowest score} being the grade (see PSCALC-002) and the score
of the board's lowest place, and {gem} the gem of the weakest title that counts board players. Every title that counts
board players MUST then draw a dashed extension past its share and add "Likely held by more players than shown" to its
tooltip, and the legend MUST add "Likely more than shown". A title counted over PIU Scores accounts alone, and every
title of a chart whose board is not crowded, MUST NOT be marked. Whether a board is crowded MUST be read from the latest
sealed week each time the graph is read, so a newly sealed week moves the note from the next time the graph is read,
without waiting for the next count.

#### Scenario: a crowded D21
- **GIVEN** a D21's official board in the latest sealed week holds 300 places, its lowest at 990,893, and DIAMOND LV.1 is the weakest title that counts board players
- **WHEN** a visitor opens the D21's graph
- **THEN** the note reads "This chart is popular or easy enough that its official top 300 only reaches down to SSS (990,893). From DIAMOND up, players who hold it in their top 50 with a lower score can't be counted, so it's likely in more top 50s than this shows."

### Requirement: PRESENCE-013 A title's tooltip
Each title MUST open, on hover, focus or tap, a tooltip headed with the title and holding the lines in the table, in
the table's order, each only where its case holds, and MUST carry the same heading and lines for a screen reader.

| Line | When |
|---|---|
| "No players on this title yet", and nothing else | the title has no players |
| "{share} hold it" | always otherwise |
| "Likely held by more players than shown" | the title is marked as PRESENCE-012 says |
| "At {each spot} in top 50" | one to four holders |
| "Typically {25th percentile}–{75th percentile} in top 50, centered around {median}", or "Typically {median} in top 50" where the two percentiles read the same spot | five holders or more |
| "Rates higher than other {folder}s", "Rates lower than other {folder}s" or "Rates about like other {folder}s" | the title rates the chart (see PRESENCE-008) |
| "Low data count for this title, read loosely" | fewer than 25 players |
| "You: {spot} in your top 50", or "Not in your top 50" | the title is the signed-in player's (see PRESENCE-011) |

#### Scenario: a solid title's tooltip
- **GIVEN** 30% of DIAMOND LV.3's players hold an S21, their spots' middle half from #13 to #30 around #21, the title rates it higher than other S21s, and the S21's official board is not crowded
- **WHEN** a visitor hovers DIAMOND LV.3
- **THEN** the tooltip reads "DIAMOND LV.3", "30% hold it", "Typically #13–#30 in top 50, centered around #21", "Rates higher than other S21s"

### Requirement: PRESENCE-014 How shares and spots are written
A share MUST be written as a whole percent, rounded half away from zero, "<1%" for a share above nothing and under one
percent, and "0%" for none; a spot MUST be written as "#" and its place rounded half away from zero; a list of spots
or of gems MUST be joined by commas with "and" before the last.

| Value | Written |
|---|---|
| a share of 0.268 | 27% |
| a share of 0.004 | <1% |
| no holders | 0% |
| a spot of 14.5 | #15 |
| spots #3, #9 and #30 | #3, #9 and #30 |

#### Scenario: a sliver of a share
- **GIVEN** 1 of DIAMOND LV.1's 120 players holds a D20 in their top 50
- **WHEN** a visitor reads DIAMOND LV.1's share
- **THEN** it reads "<1%"

### Requirement: PRESENCE-015 Titles across on a wide chart page, titles down everywhere else
On the chart page in a window 900px wide or wider, the titles MUST run across, the share above the spots, #1 at the top
of the spots; in a narrower window, and always in the dialog, they MUST run down, one row per title, and the chart page
MUST turn from one to the other as its window crosses 900px, without a reload. The layouts MUST differ as the table
says, and in both a bar for a title that holds the chart MUST never draw shorter than 3% of its scale.

| | Titles across | Titles down |
|---|---|---|
| shown | the chart page, in a window 900px wide or wider | the chart page in a narrower window; the dialog at every width |
| title labels | each gem's name once, under its columns, a bracket under a gem shown as its levels, and the levels under it as "LV.{n}", the number alone where a column is too narrow | a row per title under a "Title" header: the gem's name on its first row, "LV.{n}" on each level |
| the spots | under "Spot in top 50", #1 at the top to #50 at the bottom, ticks at #1, #10, #20, #30, #40 and #50 | #50 on the left to #1 on the right, ticks at #1, #10, #20, #30, #40 and #50, or at #1, #25 and #50 where a row is too narrow for them |
| the share | under "% hold it", a bar on a scale up to 50%, or up to 100% once a title passes 45% - only titles with 25 players or more set the scale while any of them holds the chart, and a bar past the top stops there - with ticks at half the scale and at its top, and the most held title's share printed on its bar | a bar on a scale up to 100%, and each row's share printed at its end, "—" for a title with no players, under the header "% hold it", or "Hold" where the graph is narrow |
| your title | a "You" flag above its column, the diamond beside it when the chart is in your top 50 | your row marked, the diamond beside its label when the chart is in your top 50 |

#### Scenario: the dialog on a wide screen
- **GIVEN** a visitor's window is 1,400px wide
- **WHEN** they open a D23's details dialog on `Stats`
- **THEN** the graph's titles run down, #50 on the left and #1 on the right

### Requirement: PRESENCE-016 The legend
Under the graph the legend MUST read "% hold it", "Where it typically sits", "Other {folder}s" and "Low data count",
then "You" where PRESENCE-011 draws a diamond and "Likely more than shown" where PRESENCE-012 marks a title.

#### Scenario: a visitor's legend on a calm chart
- **GIVEN** a visitor is not signed in, and an S20's official board is not crowded
- **WHEN** they open the S20's graph
- **THEN** the legend reads "% hold it", "Where it typically sits", "Other S20s" and "Low data count"
