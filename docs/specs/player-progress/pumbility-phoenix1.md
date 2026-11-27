---
prefix: PMBP1
claims:
  routes: [/Pumbility/Phoenix1]
---
# PUMBILITY Phoenix 1 - your Phoenix 1 record priced under Phoenix 2's rules

## Purpose

On Phoenix 2, the PUMBILITY section's Phoenix 1 tab shows a signed-in player what their Phoenix 1 record would be
worth if they cleared every chart again to the same standard: their Phoenix 1 personal bests priced under Phoenix 2's
rules, the singles and doubles split of that pool beside the split it had on Phoenix 1, where it would land on the
three PUMBILITY title ladders, how much of it is not scored on Phoenix 2 yet, and the bar it would set. It is never
the player's Phoenix 2 PUMBILITY, and the page says "would" wherever it names a title. The same repriced scores can
join the Play page's projected gains as Phoenix 1 rows. The section's header and tabs (see PMBPLAY-002, PMBPLAY-004),
the Play page and its `Project Phoenix 1 scores` switch (see PMBPLAY-013), the per-chart PUMBILITY formula (see
PMBCALC-001) and the title ladders (see TITLE-004) belong to their own specs.

## Requirements

### Requirement: PMBP1-001 The Phoenix 1 tab is Phoenix 2's alone
`/Pumbility/Phoenix1` MUST show its page only to a signed-in player whose mix in view is Phoenix 2, and never on Rise
or Rise Arcade though they have PUMBILITY; who is sent where otherwise, the tab and its page title are the section's
own (see PMBPLAY-001, PMBPLAY-002). Under the section's header (see PMBPLAY-004), whose number on this tab MUST be
the player's own Phoenix 2 PUMBILITY for the pool in view and never the repriced record, the page MUST hold the
repriced record of PMBP1-002 to PMBP1-009 under the heading "What Phoenix 1 is worth here".

#### Scenario: the header keeps the real number
- **GIVEN** PlayerOne's Phoenix 2 PUMBILITY is 12,400.50, and their Phoenix 1 record reprices to 18,041.16
- **WHEN** they open `/Pumbility/Phoenix1` with Phoenix 2 in view
- **THEN** the header reads 12,400.50
- **AND** the column "Phoenix 2 · same scores, repriced" reads 18,041.16

#### Scenario: a Rise player
- **GIVEN** a signed-in player's mix in view is Rise
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** they are sent to `/Pumbility`

### Requirement: PMBP1-002 Which Phoenix 1 scores are repriced
The repriced record MUST be built from the player's Phoenix 1 personal bests as the table says, scoped by the
section's pool selector (`Pumbility__Pool`, see PMBPLAY-005): All keeps every chart type, Singles keeps the singles
charts and Doubles keeps the doubles charts. Picking another pool MUST read the record again for that pool.

| A Phoenix 1 personal best | In the repriced record |
|---|---|
| a pass with a score, on a chart the Phoenix 1 catalog lists, of the selected pool's chart type | kept |
| a pass with no score | left out |
| a broken record | left out |
| on a chart the Phoenix 1 catalog does not list | left out |
| of a chart type the selected pool leaves out | left out |

#### Scenario: the Doubles pool
- **GIVEN** a player's Phoenix 1 personal bests are 30 passes on S22 charts and 30 passes on D23 charts
- **WHEN** they pick Doubles in the pool selector on `/Pumbility/Phoenix1`
- **THEN** the repriced record holds the 30 D23 charts
- **AND** no S22 chart

### Requirement: PMBP1-003 The repriced pool is the fifty worth most under Phoenix 2's rules
Each kept score MUST be priced by Phoenix 2's per-chart PUMBILITY formula (see PMBCALC-001) with the price inputs the
table gives. A score priced at nothing (see PMBCALC-004) MUST take no place, so a co-op chart and a chart below level
10 never enter. The fifty charts worth most, highest first, MUST be the repriced pool, and the Phoenix 2 column (see
PMBP1-004), the count not scored yet (see PMBP1-007) and the bar (see PMBP1-008) MUST come from it; with fewer than
fifty charts worth something, the pool MUST be just those.

| Price input | What it reads |
|---|---|
| the score | the Phoenix 1 personal best |
| the level | the chart's Phoenix 2 level (see CATALOG-005); its Phoenix 1 level when Phoenix 2 does not hold the chart |
| the chart type | the chart's type, so a singles chart pays one level up the base curve |
| the plate | the plate on the Phoenix 1 record; Rough Game when none was recorded |

#### Scenario: a chart Phoenix 2 rerated
- **GIVEN** a player's Phoenix 1 best of 985,000 on a chart Phoenix 1 lists at S23 and Phoenix 2 at S22
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the chart is priced as an S22

#### Scenario: charts that pay nothing
- **GIVEN** a player's Phoenix 1 bests are 45 passes on S22 charts and 10 perfect scores on S9 charts
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the repriced pool holds the 45 S22 charts
- **AND** none of the S9 charts

### Requirement: PMBP1-004 The two pools side by side
The page MUST show two columns of the same scores. "Phoenix 1 · your real top 50" MUST draw a bar of the fifty charts
worth most under Phoenix 1's own PUMBILITY formula (see PMBCALC-001) at their Phoenix 1 levels, from the same kept
scores, a chart worth nothing there taking no place. "Phoenix 2 · same scores, repriced" MUST print the repriced
pool's total to two decimals and draw a bar of the repriced pool. Each bar MUST hold a doubles segment reading "{n} D"
followed by a singles segment reading "{n} S", each as wide as its share of the charts, and a segment with no charts
MUST NOT be drawn.

#### Scenario: a doubles pool that turns into a singles pool
- **GIVEN** a player's Phoenix 1 top fifty is 46 doubles and 4 singles
- **AND** the same scores reprice to a pool of 18 doubles and 32 singles worth 18,041.16
- **WHEN** they open `/Pumbility/Phoenix1` with All selected
- **THEN** the Phoenix 1 bar reads "46 D" followed by "4 S"
- **AND** the Phoenix 2 column reads 18,041.16 above a bar reading "18 D" followed by "32 S"

### Requirement: PMBP1-005 The flip sentence
The page MUST say "Phoenix 2 prices a Singles chart one level up the base curve — an S22 is paid like a 23. Grinding
the same charts you ground last mix is the wrong plan." only when the Phoenix 1 bar holds fewer singles than doubles
and the repriced bar holds more singles than doubles.

#### Scenario: the pool changed hands
- **GIVEN** a player's Phoenix 1 bar holds 46 doubles and 4 singles and the repriced bar 18 doubles and 32 singles
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the sentence is shown

#### Scenario: the pool kept its shape
- **GIVEN** a player's Phoenix 1 bar holds 46 doubles and 4 singles and the repriced bar 46 doubles and 4 singles
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** no sentence is shown

### Requirement: PMBP1-006 Where this record would land you
Under "Where this record would land you" the page MUST show one chip for each of Phoenix 2's three PUMBILITY title
ladders (see TITLE-004) that the player's whole repriced Phoenix 1 record reaches, whatever pool is selected. Each
ladder's value MUST be the total of the fifty charts worth most in the whole repriced record of the ladder's chart
type, priced as PMBP1-003 says. A chip MUST name the highest title on its ladder whose threshold the value meets, the ladder's label
and the value to two decimals, and, while a title above remains, "next at {n}" with that title's threshold as a whole
number. A ladder whose value meets no threshold MUST show no chip, and with no chip at all the block MUST NOT be shown.
These are never titles held, and no chip claims one.

| Ladder | Its label | Charts in its value |
|---|---|---|
| the `[P.B]` ladder | Total | every chart type |
| the `[S]` ladder | Singles | singles charts |
| the `[D]` ladder | Doubles | doubles charts |

#### Scenario: a singles record with no doubles
- **GIVEN** a player's whole Phoenix 1 record is singles, repricing to 17,969.21
- **WHEN** they open `/Pumbility/Phoenix1` with Doubles selected
- **THEN** the Singles chip reads "[S] EXPERT LV.3", "Singles 17,969.21" and "next at 18,100"
- **AND** no Doubles chip is shown

### Requirement: PMBP1-007 Not scored yet in Phoenix 2
The page MUST print, as "{n} / {m}" over "Not scored yet in Phoenix 2", how many charts of the repriced pool have no
Phoenix 2 personal best that is a pass with a score, out of how many charts the repriced pool holds. A chart whose
Phoenix 2 best is a broken record, and a chart Phoenix 2 does not hold, MUST count as not scored yet.

#### Scenario: a player new to Phoenix 2
- **GIVEN** a player's repriced pool holds 50 charts and they hold a Phoenix 2 pass on one of them
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the page reads "49 / 50" over "Not scored yet in Phoenix 2"

### Requirement: PMBP1-008 The bar this pool would set
When the repriced pool holds fifty charts, the page MUST print what its fiftieth chart is worth, to two decimals, over
"The bar this pool would set"; with fewer than fifty, the figure MUST NOT be shown.

#### Scenario: a full fifty
- **GIVEN** a player's repriced pool holds fifty charts, the fiftieth worth 358.08
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the page reads 358.08 over "The bar this pool would set"

#### Scenario: a short record
- **GIVEN** a player's repriced pool holds 45 charts
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** no bar figure is shown

### Requirement: PMBP1-009 The lede counts the Phoenix 2 scores held
Under the heading "What Phoenix 1 is worth here" the page MUST say "You have {n} scores in Phoenix 2. This is your
Phoenix 1 record priced under Phoenix 2's rules — what your pool becomes if you re-clear everything to the same
standard.", where {n} is how many Phoenix 2 personal bests the player holds that are passes with a score, of every
chart type and whatever pool is selected; a broken record MUST NOT count.

#### Scenario: a break is not a score held
- **GIVEN** a player's only Phoenix 2 personal best is a broken record
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** the lede reads "You have 0 scores in Phoenix 2."

### Requirement: PMBP1-010 Phoenix 1 scores as targets on the Play page
On Phoenix 2, the Play page's projected gains MUST be offered Phoenix 1 rows from the first 200 charts of the repriced
record for the pool in view, the pool and the charts ranked behind it alike, as the table says, at most 100 of them,
those with the largest gains; on every other mix no Phoenix 1 row MUST be offered. A Phoenix 1 row's projected score
MUST be the Phoenix 1 personal best itself, at its Phoenix 1 plate or a Rough Game when none was recorded, and its gain
MUST be worked out as every projected gain is (see PMBPLAY-020): after the play the chart MUST hold the higher of the
two scores with the better of the two plates, a broken Phoenix 2 record or none leaving the Phoenix 1 score and plate
as they are, and a chart with no Phoenix 2 pass MUST be worth nothing now.

| A repriced chart | As a Phoenix 1 row |
|---|---|
| Phoenix 2 does not hold the chart | never offered |
| its gain is above zero | offered |
| its gain is zero or less | not offered |

#### Scenario: a better plate held on Phoenix 2
- **GIVEN** a player's Phoenix 1 best on Clematis Rapsodia S22 is 991,632 with a Marvelous Game
- **AND** their Phoenix 2 best there is 985,708 with a Superb Game
- **AND** their Phoenix 2 pool holds fewer than fifty charts
- **WHEN** they open `/Pumbility` with Phoenix 2 in view
- **THEN** the chart's Phoenix 1 row projects 991,632
- **AND** its gain is 2.45, the value of 991,632 with a Superb Game less the value held

#### Scenario: a chart Phoenix 2 dropped
- **GIVEN** a player's best Phoenix 1 score is on a chart Phoenix 2 does not hold
- **WHEN** they open `/Pumbility` with Phoenix 2 in view
- **THEN** no Phoenix 1 row is offered for that chart

### Requirement: PMBP1-011 One row per chart when the peers estimate it too
When the Play page's peers also project a chart that has a Phoenix 1 row, the chart MUST keep one row (see
PMBPLAY-020): the Phoenix 1 row when its Phoenix 1 score would raise the score held on Phoenix 2, or when its gain is
at least the estimate's, and the peers' estimate otherwise. A Phoenix 1 score raises the score held when it beats the
Phoenix 2 pass held, or when no pass is held.

#### Scenario: a score already hit beats a bigger estimate
- **GIVEN** a player holds 900,000 on a Phoenix 2 D22, their Phoenix 2 pool holds fewer than fifty charts, and their Phoenix 1 best there is 940,000
- **AND** the peers project 990,000 for the chart, a larger gain than the Phoenix 1 row's
- **WHEN** they open `/Pumbility` with Phoenix 2 in view
- **THEN** the chart's one row is the Phoenix 1 row projecting 940,000

#### Scenario: a row that pays only through its plate
- **GIVEN** a player holds 988,000 with a Marvelous Game on an S22 on Phoenix 2
- **AND** their Phoenix 1 best there is 982,000 with a Superb Game
- **AND** the peers project 993,000 for the chart with a gain of 2.45
- **WHEN** they open `/Pumbility` with Phoenix 2 in view
- **THEN** the chart's one row is the peers' estimate projecting 993,000
