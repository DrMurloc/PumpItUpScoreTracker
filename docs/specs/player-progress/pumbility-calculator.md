---
prefix: PMBCALC
claims:
  routes: [/PumbilityCalculator, "/PumbilityCalculator/{MixSlug}"]
  api: [GET RatingCalculator]
---
# PUMBILITY Calculator - the formula behind the number and what scoring buys

## Purpose

PUMBILITY is built from what each chart a player holds is worth. This spec owns that per-chart formula on every mix
that has PUMBILITY - Phoenix, Phoenix 2, Rise and Rise Arcade - with its grade multipliers, its plate bonuses and the
plays worth nothing, and it owns the measured picture of where a mix's PUMBILITY comes from across the full pools of
the players PIU Scores tracks. Which charts make up a player's pools, and how they are summed, are the ratings spec's
(see RATING-003, RATING-004).

It also owns the page that explains the formula, the PUMBILITY Calculator at `/PumbilityCalculator/{mix}`: one page
each for Phoenix 2 and Phoenix, which anyone can read without signing in. It states the formula and every constant,
prints what any grade on any level is worth, turns a score into the levels of passing it equals, works out a chart's
value from a level, a grade and a plate, and answers three questions with measured numbers: should I push levels or
push scores, how much do plates matter, and does scoring matter more than it did on the other mix. How the page loads,
its head and the menus that lead to it have their own specs.

## Requirements

### Requirement: PMBCALC-001 Each mix's per-chart formula
What one chart is worth to a player's PUMBILITY MUST be worked out from their score and plate on it by their mix's
formula in the table, with the grade read from the score on the ladder the table names (see PSCALC-002), the grade
multiplier from PMBCALC-002 and the plate bonus from PMBCALC-003. A Phoenix 2, Rise or Rise Arcade Single MUST be
priced one level up the base curve, so an S17 is worth Base(18) and an S24 Base(25). A play worth nothing under
PMBCALC-004 MUST be worth 0, and a mix not in the table MUST have no PUMBILITY.

| Mix | A chart is worth | Base(level) | Grades read on |
|---|---|---|---|
| Phoenix | Base(level) × grade | 100 + 5 × (level − 10) × (level − 9) | the Phoenix ladder |
| Phoenix 2, Rise Arcade | Base(priced level) × (grade + plate) | 130 + 5 × level, plus 5 more for each level above 24 | the Phoenix 2 ladder |
| Rise | Base(priced level) × (grade + plate) | as Phoenix 2 | the Phoenix 2 ladder, read from the raw score |

| Level | Phoenix base | Phoenix 2 base |
|---|---|---|
| 10 | 100 | 180 |
| 17 | 380 | 215 |
| 20 | 650 | 230 |
| 24 | 1,150 | 250 |
| 25 | 1,300 | 260 |
| 29 | 2,000 | 300 |

#### Scenario: a Phoenix 2 Double
- **GIVEN** PlayerOne holds an S grade with a Marvelous Game on a Phoenix 2 D24
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is 250 × (1.45 + 0.006) = 364.00

#### Scenario: a Phoenix 2 Single is priced one level up
- **GIVEN** PlayerTwo holds an AA with a Fair Game on a Phoenix 2 S17
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is Base(18) 220 × (1.36 + 0.002) = 299.64

#### Scenario: the same grade on Phoenix
- **GIVEN** PlayerThree holds an S on a Phoenix D24
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is 1,150 × 1.20 = 1,380.00

### Requirement: PMBCALC-002 The grade multipliers
Each grade MUST multiply as the table says. Phoenix MUST price a Single and a Double alike, and Phoenix 2, Rise and
Rise Arcade MUST price a Single's grades from AA down at the Single column. A perfect 1,000,000 MUST keep SSS+'s
×1.50 on every mix: Perfect Game is a plate, never a grade.

| Grade | Phoenix | Phoenix 2 Double | Phoenix 2 Single |
|---|---|---|---|
| SSS+ | 1.50 | 1.50 | 1.50 |
| SSS | 1.44 | 1.49 | 1.49 |
| SS+ | 1.38 | 1.48 | 1.48 |
| SS | 1.32 | 1.47 | 1.47 |
| S+ | 1.26 | 1.46 | 1.46 |
| S | 1.20 | 1.45 | 1.45 |
| AAA+ | 1.15 | 1.43 | 1.43 |
| AAA | 1.10 | 1.41 | 1.41 |
| AA+ | 1.05 | 1.39 | 1.39 |
| AA | 1.00 | 1.37 | 1.36 |
| A+ | 0.90 | 1.35 | 1.33 |
| A | 0.80 | 1.30 | 1.28 |
| B | 0.70 | 1.25 | 1.20 |
| C | 0.60 | 1.20 | 1.10 |
| D | 0.50 | 1.10 | 1.00 |
| F | 0.40 | 1.00 | 0.90 |

#### Scenario: a perfect score keeps the SSS+ multiplier
- **GIVEN** PlayerFour scores 1,000,000 with a Perfect Game on a Phoenix 2 S22
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is Base(23) 245 × (1.50 + 0.020) = 372.40

### Requirement: PMBCALC-003 The plate bonuses
On Phoenix 2, Rise and Rise Arcade a plate MUST add the bonus in the table to the grade multiplier before the base
multiplies it, a Single taking the Single column; a play with no plate recorded MUST be priced as a Rough Game, apart
from a Hardmode pool, which prices it at the plate its score is expected to carry (see HARDMODE-002), and a Rise mark
MUST be priced as the plate it is kept as (see PSCALC-005). On Phoenix the plate MUST NOT change a chart's value: every
plate carries ×1.0.

| Plate | Double | Single |
|---|---|---|
| Rough Game | +0.000 | +0.000 |
| Fair Game | +0.002 | +0.002 |
| Talented Game | +0.004 | +0.004 |
| Marvelous Game | +0.006 | +0.006 |
| Superb Game | +0.008 | +0.008 |
| Extreme Game | +0.012 | +0.014 |
| Ultimate Game | +0.016 | +0.017 |
| Perfect Game | +0.020 | +0.020 |

#### Scenario: a plate on Phoenix
- **GIVEN** PlayerFive holds an SSS+ Rough Game and PlayerSix an SSS+ Perfect Game on the same Phoenix S20
- **WHEN** both charts' PUMBILITY is worked out
- **THEN** both are worth 975.00

### Requirement: PMBCALC-004 What is worth nothing
A play MUST be worth 0 PUMBILITY in every case the table names. A CO-OP chart MUST add nothing to PUMBILITY on any mix,
even where its mix prices it for the CO-OP Rating (see RATING-006).

| Play | Worth 0 on |
|---|---|
| a chart below level 10 | every mix |
| a broken record (see BEST-008) | every mix |
| a CO-OP chart | every mix |
| a Single Performance or Double Performance chart, which the page lists as "U.C.S." | every mix |
| a Half-Double chart | every mix but Rise, which prices its half-doubles as its doubles at their printed level |

#### Scenario: a Rise half-double
- **GIVEN** PlayerSeven scores 972,000 with No Miss on a Rise HD20
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is priced as a Phoenix 2 D20 S with a Superb Game: 230 × (1.45 + 0.008) = 335.34

#### Scenario: a broken run
- **GIVEN** PlayerEight's best on a Phoenix 2 D22 is 985,000, broken
- **WHEN** the chart's PUMBILITY is worked out
- **THEN** it is worth 0

### Requirement: PMBCALC-005 One calculator page per mix, and the old address
The calculator MUST have one page each for Phoenix 2 at `/PumbilityCalculator/phoenix-2` and for Phoenix at
`/PumbilityCalculator/phoenix`, the mix part read in any letter case; any other mix part, Rise's and Rise Arcade's
included, MUST answer as not found with the 404 page (see PAGE-012). `/PumbilityCalculator` MUST show the page of the
mix CURMIX-007 names, and `GET RatingCalculator` MUST answer with a permanent redirect (301) to
`/PumbilityCalculator`. Each page MUST be the same for every visitor apart from the eyebrow's last link, and MUST
read, top to bottom: the eyebrow "PUMBILITY / {mix}" with a link to the other mix's page and, for a signed-in player
only, "Your PUMBILITY" linking to `/Pumbility`; the heading "PUMBILITY Calculator" and its lede; then the sections in
the table's order.

| Section | Its heading | Stated by |
|---|---|---|
| the formula | "The formula" | PMBCALC-006 |
| the Singles and Doubles switch (Phoenix 2 only) | none | PMBCALC-007 |
| the ruler | "What scoring buys, in levels" | PMBCALC-008 |
| the value table | "Every level, every grade" | PMBCALC-009, PMBCALC-010, PMBCALC-021 |
| the quick calculator | "Quick calculator" | PMBCALC-011 |
| the constants | "The constants" | PMBCALC-012 |
| the average pool | "Should I push levels or push scores?" | PMBCALC-015, PMBCALC-016 |
| the plates | "How much do plates matter?" | PMBCALC-017 |
| the comparison | "Does scoring matter more than it did on {other mix}?" | PMBCALC-018 |

| Page | Its lede |
|---|---|
| Phoenix 2 | "PUMBILITY is the sum of your fifty highest-valued charts. Phoenix 2 keeps three pools — Singles, Doubles, and the total across both — each its own top fifty." |
| Phoenix | "PUMBILITY is the sum of your fifty highest-valued charts — one pool across Singles and Doubles." |

#### Scenario: a bookmark to the old name
- **GIVEN** a visitor kept a bookmark to `/RatingCalculator`
- **WHEN** they open it
- **THEN** the answer is a 301 to `/PumbilityCalculator`

#### Scenario: a mix with no calculator page
- **GIVEN** a visitor holds a link naming Rise's calculator page
- **WHEN** they open `/PumbilityCalculator/rise`
- **THEN** the answer is not found
- **AND** the 404 page shows

### Requirement: PMBCALC-006 The formula section
The formula section MUST state the page's mix's formula from PMBCALC-001 to PMBCALC-004 as the table says, read the
same for both chart types, and MUST end with four worked examples, each giving its chart, grade and, on Phoenix 2, its
plate, then its arithmetic and its value to two decimals: a D24 S with a Marvelous Game, an S17 AA with a Fair Game,
an S22 1,000,000 with a Perfect Game and a D10 A+ with a Rough Game, on Phoenix written by level alone with no plate.
The Phoenix 2 asterisk MUST say that Phoenix 2 prices a CO-OP chart at a flat base of 80, the way Phoenix priced one
at 2,000, but that this is the CO-OP Rating and adds nothing to PUMBILITY on either mix; the Phoenix base cell MUST
say instead that CO-OP charts were priced at a flat 2,000 but never counted in the total.

| Page | The formula line | "Worth zero" lists |
|---|---|---|
| Phoenix 2 | "Base(level) × (grade + plate)", the base "130 + 5 × level" "+5 more per level above 24", that a Single is priced one level up, the grade span ×1.00 to ×1.50, and the plate as "An additive bonus, not a multiplier — at most 1.3% of a chart." | below level 10, a broken run, CO-OP with an asterisk, U.C.S., Half-Double |
| Phoenix | "Base(level) × grade", the base "100 + 5 × (level − 10) × (level − 9)", the grade span ×0.40 to ×1.50 with AA the neutral point, and the plate as "×1.0" on every plate | below level 10, a broken run, U.C.S., Half-Double |

#### Scenario: the worked examples on Phoenix
- **GIVEN** a visitor opens `/PumbilityCalculator/phoenix`
- **WHEN** the formula section shows
- **THEN** one worked example reads "Level 24 · S" with 1,150 × 1.20 = 1,380.00

### Requirement: PMBCALC-007 Phoenix 2 shows one chart type at a time
The Phoenix 2 page MUST carry a Singles and Doubles switch directly above the ruler, Singles chosen when the page
opens, and the switch MUST change the ruler, the value table, the quick calculator and the comparison together to the
chosen type, leaving every other section as it is. The Phoenix page MUST carry no switch and MUST show one set of
those sections for both types, saying "One table for both types — Phoenix priced a Single and a Double at the same
level alike."

#### Scenario: switching to Doubles
- **GIVEN** a visitor has `/PumbilityCalculator/phoenix-2` open on Singles
- **WHEN** they press Doubles
- **THEN** the ruler, value table, quick calculator and comparison show the Doubles figures
- **AND** the formula and the constants do not change

### Requirement: PMBCALC-008 The ruler reads a grade as levels of passing
The ruler MUST draw one row per level of the value table (see PMBCALC-009), each bar starting at a 900,000 on that
level - the AA floor on Phoenix and the A+ floor on Phoenix 2 - and climbing through the grades on the axis of which
level's 900,000 is worth the same, starting two grades below that 900,000. Each row MUST end with the levels an SSS+
buys over a 900,000 there, to one decimal, a value past level 29 reading as worth more than a 900,000 on any chart in
the game. The levels bought MUST be as the table says, and the legend MUST name each band by the grades it covers.

| Level | Phoenix | Phoenix 2 Singles | Phoenix 2 Doubles |
|---|---|---|---|
| 16 | +2.1 | +5.5 | +4.7 |
| 20 | +2.7 | +4.5 | +4.6 |
| 24 | +3.5 | +3.3 | +2.8 |

| Band | Phoenix | Phoenix 2 |
|---|---|---|
| below the pass line, faded | A · A+ | B · A |
| copper | AA · AA+ | A+ · AA · AA+ |
| silver | AAA · AAA+ | AAA · AAA+ |
| gold | S · S+ · SS · SS+ | S · S+ · SS · SS+ |
| ice | SSS · SSS+ | SSS · SSS+ |

#### Scenario: an SSS+ on a Phoenix 2 D20
- **GIVEN** a visitor views the Doubles ruler on `/PumbilityCalculator/phoenix-2`
- **WHEN** they read the D20 row
- **THEN** it ends "+4.6"

### Requirement: PMBCALC-009 The value table prints every level and every grade
The value table MUST hold a row for each level from the highest the mix's catalog holds - on Phoenix 2 the highest of
the chosen type - down to 10, and a column for each grade F to SSS+ headed with its score floor in thousands ("920k",
F "—"). Each cell MUST be the value of PMBCALC-001 at that grade's floor with a Rough Game, printed as a whole number
with its two-decimal value on hover, or fifty times it as PMBCALC-021 says, and shaded by the level whose 900,000 it
equals. Each row MUST show its level, the
base it is priced on - a Phoenix 2 Single's "priced base", one level up - and a last column counting the catalog's
charts at that level: of the chosen type on Phoenix 2, Singles and Doubles together on Phoenix.

| Page | Extra rows and notes |
|---|---|
| Phoenix 2 | levels 28 and 29 marked †, "No pool on PIU Scores has held a level 28 / 29 yet, so their base (290, 300) follows the curve rather than a reading."; a note that score floors changed below AAA on Phoenix 2 |
| Phoenix | a CO-OP row at the flat 2,000 base, its cells muted and counting the catalog's CO-OP charts, and "CO-OP: priced at a flat 2,000 base, never counted in the total." |

#### Scenario: Singles stop where Singles stop
- **GIVEN** the Phoenix 2 catalog's highest Single is an S26 and its highest Double a D29
- **WHEN** a visitor reads both value tables
- **THEN** the Singles table runs S26 down to S10 and the Doubles table D29 down to D10
- **AND** the S20 row's priced base is 235

### Requirement: PMBCALC-010 Clicking a value finds what equals it
Clicking a value in the table MUST mark it and, on every other level, the closest value, dimming each level whose
values all sit more than 1.5% away; the caption under the table MUST then read the clicked level, grade and value to
two decimals, "≈ the closest value on each other level:" and up to five of the marked values that sit within two
levels or within 0.4% of it, highest level first, each as "{grade} on {level}" with its whole value, or "nothing within
reach", and a Clear button that returns the table to "Nothing selected — click a value." With fifty charts chosen the
caption MUST read as PMBCALC-021 says.

#### Scenario: a click on D20 S
- **GIVEN** a visitor views the Doubles table on `/PumbilityCalculator/phoenix-2`
- **WHEN** they click the D20 S value
- **THEN** the caption begins "D20 S = 333.50"
- **AND** the closest value on every level within reach is marked

### Requirement: PMBCALC-011 The quick calculator
The quick calculator MUST take a level from the value table's rows, a grade from SSS+ down to F and, on Phoenix 2, a
plate from Perfect Game down to Rough Game - on Phoenix "any — ×1.0" - and MUST show the chart's value by PMBCALC-001
to two decimals with its arithmetic, a Phoenix 2 Single adding "Base({level + 1}) — a Single is priced one level up".
It MUST open on an S with a Marvelous Game at the highest level of 24 or below that the table holds, worked out in the
page as it first arrives. Under "Worth about the same" it MUST list, for each of the levels 4, 3, 2 and 1 above and 1
and 2 below that the table holds, the grade there whose Rough Game value is closest, or the cases in the table.

| Case on that level | It reads |
|---|---|
| the value is more than 0.5% above that level's best (SSS+, with a Perfect Game on Phoenix 2) | "{level} can’t reach it (SSS+ = {best})" |
| the value is more than 0.5% below that level's F | "{level} beats it at any pass" |
| otherwise | "{grade} on {level}" and that grade's whole value |

#### Scenario: the calculator as the page opens
- **GIVEN** the Phoenix 2 catalog holds Doubles up to D29
- **WHEN** a visitor opens the Doubles quick calculator
- **THEN** it shows D24, S and Marvelous Game
- **AND** the value 364.00 as 250 × (1.45 + 0.006)

### Requirement: PMBCALC-012 The constants section
The constants section MUST print the grade multipliers of PMBCALC-002 and the plate bonuses of PMBCALC-003 as tables,
the grade table carrying each grade's score floor in thousands. On Phoenix 2 each table MUST carry a Double row and a
Single row in which only the cells that differ from the Double are written - seven grades and two plates - the rest
reading "–"; on Phoenix the grade table MUST carry one multiplier row and the plate table one row, "both", reading
"×1.0" under every plate, with "Every plate carried ×1.0. Not a rounding argument — the plate never entered the
number."

#### Scenario: the Singles row
- **GIVEN** a visitor opens `/PumbilityCalculator/phoenix-2`
- **WHEN** they read the plate bonuses
- **THEN** the Single row writes only Extreme Game "+0.014" and Ultimate Game "+0.017"

### Requirement: PMBCALC-013 The average pool is built from every full pool
Where recurring jobs are not parked (`PreventRecurringJobs`), `process-pumbility-tier-list` MUST rebuild, for each mix
with PUMBILITY, where that mix's PUMBILITY comes from across the full pools of the players PIU Scores tracks. A
player's pool here MUST be their fifty highest-valued charts across the mix's Singles and Doubles types together - on
Rise its Singles and Half-Doubles - counting only charts worth more than 0, and a player with fewer than fifty such
charts MUST NOT be counted. Each pooled chart MUST be split three ways, measured from a bare base of ×1.00 as the
player's own PUMBILITY page splits it, and summed into the band its pool's total falls in (see PMBCALC-014), with the
pooled charts' levels and grades.

| Part | Of one chart |
|---|---|
| Level | its base (Phoenix 2: its priced base) |
| Score | its base × (grade − 1), below 0 on a grade under ×1.00 |
| Plate | its base × its plate bonus on Phoenix 2, Rise and Rise Arcade; 0 on Phoenix |

#### Scenario: a player short of fifty
- **GIVEN** PlayerNine holds 49 Phoenix 2 charts worth more than 0
- **WHEN** `process-pumbility-tier-list` rebuilds Phoenix 2's average pool
- **THEN** PlayerNine's charts are not counted in it

### Requirement: PMBCALC-014 The bands a mix's pools are read in
A pool MUST fall in the one band of its mix that holds its total, each band running from its floor up to one below
the next band's. Phoenix 2, Rise and Rise Arcade MUST band by the [P.B] gem titles of their mix, a gem's band starting
at its first level's start (see TITLE-005), with a band under the first gem; Phoenix MUST band by the totals in the
table. A gem's band MUST be shown with its gem's name without "[P.B] ", and every other band as the table writes it.

| Band | Written |
|---|---|
| under the first gem, on Phoenix 2, Rise and Rise Arcade | "under 10,000" |
| Phoenix, 0 to 19,999 | "under 20,000" |
| Phoenix, each ten thousand from 20,000 to 79,999 | "20,000–29,999" … "70,000–79,999" |
| Phoenix, 80,000 and above | "80,000 and up" |

#### Scenario: a Phoenix pool of 63,400
- **GIVEN** PlayerTen's full Phoenix pool totals 63,400
- **WHEN** the average pool is rebuilt
- **THEN** the pool is counted in "60,000–69,999"

### Requirement: PMBCALC-015 Should I push levels or push scores
Under "Should I push levels or push scores?" the page MUST show only the bands holding at least five pools. When none
does, or the mix has never been rebuilt, it MUST say "Nothing to draw for {mix} yet — the population figures build with
the nightly PUMBILITY sweep, and a band needs at least 5 full pools before it is drawn." Otherwise it MUST show, over
those bands together: a bar of the Level, Score and Plate parts true to scale with each share to one decimal place of
a percent - Plate "0%" with "this mix's formula has no plate term" on Phoenix - the pools and their average level, each
band's name and its pool count, and "not enough players yet:" naming the bands holding one to four pools. The heading's
line MUST name, once any pool was counted, every pool counted - those in the bands not shown included - and the day it
was rebuilt.

#### Scenario: a thin band
- **GIVEN** Phoenix 2's last rebuild counted 7 pools in PLATINUM and 3 in DIAMOND
- **WHEN** a visitor opens `/PumbilityCalculator/phoenix-2`
- **THEN** the bar is built from PLATINUM's pools alone
- **AND** the band line reads "not enough players yet: DIAMOND"

### Requirement: PMBCALC-016 The answer follows the numbers
When at least two bands are shown the page MUST say how the Score share moves from the lowest band shown to the
highest, with each band's average level and its charts at S or better per fifty; whenever any band is shown it MUST
answer as the table says, the Score share moving only when two bands are shown and the lowest's and the highest's
Score shares differ by more than 3 percentage points. When fewer than 100 pools were counted the answer MUST add
"Early days: {count} full pools."

| The Score share | The sentence opens | The answer opens |
|---|---|---|
| moves | "It moves, and that is the whole answer:" | "Levels first, then scores." |
| barely moves | "And it barely moves from band to band:" | "Push levels." |

#### Scenario: a flat split
- **GIVEN** the lowest Phoenix 2 band shown has a Score share of 31% and the highest one 32%
- **WHEN** a visitor opens `/PumbilityCalculator/phoenix-2`
- **THEN** the answer opens "Push levels."

### Requirement: PMBCALC-017 How much do plates matter
On the Phoenix 2 page, under "How much do plates matter?", the plates MUST be shown as one bar from Rough Game to
Perfect Game, each plate a segment sized by its bonus and labelled with what it adds to a D23 at a 900,000 (Base 245),
and the answer MUST open "A tiebreaker." and give the figures in the table. When any band of the average pool is shown the
bar MUST mark those pools' average plate with the plate nearest it, and the answer MUST add the share plates carry of those
pools. The Phoenix page MUST answer "Nothing." and say that every plate on Phoenix carried exactly ×1.0.

| On a D23 at a 900,000 | Worth |
|---|---|
| each step up from Rough Game to Superb Game | +0.49 |
| each step up from Superb Game to Perfect Game | +0.98 |
| Rough Game to Perfect Game | +4.90 |
| AA to AA+, for scale | +4.90 |
| the same 900,000 one level higher | +6.75 |
| Perfect Game on every chart of a pool over Rough Game | about 1.5% - 0.4 of a level at 24, 0.7 at 20 |

#### Scenario: the Phoenix answer
- **GIVEN** a visitor opens `/PumbilityCalculator/phoenix`
- **WHEN** they read "How much do plates matter?"
- **THEN** the answer opens "Nothing."

### Requirement: PMBCALC-018 Does scoring matter more than it did on the other mix
Under "Does scoring matter more than it did on {other mix}?" each page MUST compare its mix with the other one - the
Phoenix 2 page its chosen type against Phoenix, the Phoenix page against Phoenix 2 Singles - by the levels an SSS+
buys over a 900,000: paired bars at levels 16, 18, 20, 22, 24 and 26, then three figures at level 20 as the table
says, the third the hero with the ratio between the two. Both pages MUST say that from level 23 up an SSS+ buys fewer
levels on Phoenix 2 than on Phoenix, and the answer MUST name the grade that matches passing one level higher at 20 on
each mix with its floor: S (970,000) on Phoenix, AA (920,000) for a Phoenix 2 Single and AA+ (940,000) for a Double.

| Figure at level 20 | Phoenix | Phoenix 2 Singles | Phoenix 2 Doubles |
|---|---|---|---|
| ① a 900,000 to an SSS+ is worth | +50% | +12.8% | +11.1% |
| ② one level higher is worth | +17% | +2.1% | +2.2% |
| ③ levels an SSS+ buys | 2.7 levels | 4.5 levels | 4.6 levels |

| Page | The answer opens |
|---|---|
| Phoenix 2, Doubles | "Yes — about 1.7× more, where most pools actually live." |
| Phoenix 2, Singles | "Yes — about 1.6× more, where most pools actually live." |
| Phoenix | "Phoenix 2 leans on scoring roughly 1.6× harder than Phoenix does." |

#### Scenario: the Doubles comparison
- **GIVEN** a visitor views Doubles on `/PumbilityCalculator/phoenix-2`
- **WHEN** they read the comparison
- **THEN** it says an SSS+ at 24 buys 2.8 levels on Phoenix 2 against 3.5 on Phoenix

### Requirement: PMBCALC-019 How fresh the average pool is
Where recurring jobs are not parked (`PreventRecurringJobs`), a mix's average pool MUST be rebuilt by each daily run of
`process-pumbility-tier-list` (see PMBTL-007), and the page MUST read a mix's average pool at most once an hour, or at
most once a minute while the mix has never been rebuilt, so a rebuild can take up to an hour to show. The maintainer's
"Rebuild {mix} PUMBILITY tier lists" on `/Admin` (see NAV-019) MUST rebuild that mix's average pool with its tier lists
(see PMBTL-008).

#### Scenario: the first rebuild
- **GIVEN** Phoenix 2 has never been rebuilt, and the page said so a minute ago
- **AND** the rebuild will find five full pools in one band
- **WHEN** the maintainer presses Rebuild Phoenix 2 PUMBILITY tier lists and the rebuild finishes
- **THEN** the next page load after a minute shows Phoenix 2's average pool

### Requirement: PMBCALC-020 Every fact arrives with the page
The page MUST arrive whole in its first response (see PAGE-002), both chart types' sections included on Phoenix 2,
and the switch, the table's click, its fifty-chart reading and the titles it names (see PMBCALC-021), the quick
calculator's changes and its "Worth about the same" list MUST be worked in the browser from what the page itself holds. Without the browser working them, the page MUST still show
every section, Phoenix 2's Doubles ones staying in the page hidden, the value table stays on one chart, and the quick calculator MUST stay on its opening
pick with nothing under "Worth about the same".

#### Scenario: a reader that runs no script
- **GIVEN** a visitor's browser runs no script, and the Phoenix 2 catalog holds Singles up to S26
- **WHEN** they open `/PumbilityCalculator/phoenix-2`
- **THEN** the formula, the Singles ruler and table and the constants all show
- **AND** the quick calculator shows its opening pick, S24, S and Marvelous Game, as 378.56

### Requirement: PMBCALC-021 Fifty charts at a value, and the titles it reaches
On a page whose mix has PUMBILITY title ladders (see TITLE-004) the value table's heading MUST carry a switch of two
buttons, "1 chart" and "50 charts", set to "1 chart" whenever the page opens and shared by the Singles and Doubles tables.
With "50 charts" on, every cell MUST print fifty times its exact value, rounded to a whole number, and the line beside the
heading MUST read as the table says. A clicked value's caption (see PMBCALC-010) MUST then open "{level} {grade} × 50 =
{value}", to two decimals, followed by "reaches" and the highest title that value reaches on the table's own ladder and on
the combined one, each by its name, or by "reaches no title yet", and MUST print the closest values on the other levels
fifty times over as well. Changing the switch MUST keep the value clicked and rewrite its caption. A cell's hover, its
shading, the ruler, the quick calculator and every other section MUST stay as they are for one chart.

| Switch | The line beside the heading |
|---|---|
| 1 chart | "Base × grade at the lowest plate, rounded to the point. Click any value to light up what equals it on every other level." |
| 50 charts | "What your PUMBILITY would be with fifty charts at this value. Click any value to see the titles it reaches." |

#### Scenario: fifty S20s at SS
- **GIVEN** a visitor views the Singles table on `/PumbilityCalculator/phoenix-2` with "50 charts" on
- **WHEN** they click the S20 SS value
- **THEN** the cell reads 17,273
- **AND** the caption begins "S20 SS × 50 = 17,272.50", then "reaches", `[S] ADVANCED LV.10` and `[P.B] DIAMOND`

#### Scenario: a mix whose titles are not priced in PUMBILITY
- **GIVEN** Phoenix has no PUMBILITY title ladder
- **WHEN** a visitor opens `/PumbilityCalculator/phoenix`
- **THEN** its value table has no such switch
