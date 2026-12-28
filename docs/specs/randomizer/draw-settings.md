---
prefix: DRAWSET
---
# Draw settings - what a draw can pick and how it picks

## Purpose

A draw picks a handful of charts at random from one mix. Its settings say which charts it may pick - levels per
folder, song types, channels, versions, a player's own scores - how likely each one is, how many cards it deals,
which groups it must deal at least some of, whether a chart may come up twice and in what order the cards are laid
out. Players set them in the settings panel of the Chart Randomizer on `/ChartRandomizer`; the same draw serves the
randomizer's tournament matches, the API's random charts and the Discord bot's `/piu random`, each of which builds
its settings in its own spec (see TDRAW-004, RANDAPI-001). This spec owns how a draw picks charts, and the panel that
sets them. Drawing and marking the cards (see RAND-003), remembering a player's settings (see RAND-005), saving them
under a name (see PRESET-001) and following a draw live (see SPECTATE-001) have their own specs, as do the Channels
row (see CHANNEL-014) and the Added in row (see VERSION-008).

## Requirements

### Requirement: DRAWSET-001 Every draw picks from one mix, by these rules
Every draw in the table MUST pick its charts by the rules in this spec, from one mix only: the charts that mix holds
(see CATALOG-004), each at that mix's level, and never a chart the mix does not hold. How each one builds its settings
is its own spec's. `/piu random` with a preset MUST deal the preset's plan instead (see DRAWPLAN-001, RANDAPI-011).

| Draw | Its mix |
|---|---|
| Randomize on `/ChartRandomizer` | the settings panel's Mix (see DRAWSET-002) |
| A tournament match's New match and Redraw | the mix of the preset or settings it draws from (see TDRAW-004, TDRAW-009) |
| `GET api/charts/random` and `GET api/v2/charts/random` | the mix the request names, Phoenix when a v1 request names none (see RANDAPI-001) |
| `/piu random` without a preset | the mix the command names, Phoenix 2 when it names none (see RANDAPI-009) |

#### Scenario: a chart the mix dropped
- **GIVEN** PlayerOne's settings panel is on Phoenix 2, and a D24 the catalog lists on Phoenix but not on Phoenix 2 would pass every setting
- **WHEN** they press Randomize
- **THEN** that D24 is not among the cards

### Requirement: DRAWSET-002 The mix the settings panel draws from
The settings panel's Mix MUST list every mix, newest first, and MUST start on the mix the table names. Picking another
mix in the panel MUST NOT change the mix in view, MUST clear the panel's version and channel picks (see VERSION-008,
CHANNEL-014), MUST clear the personal score filters when the new mix has legacy scoring and otherwise drop only the
picked letters the new mix does not have (see DRAWSET-012), and MUST keep every other setting as it was.

| The page | The panel's Mix |
|---|---|
| opened by a visitor who is not signed in | the mix in view |
| opened by a signed-in player with remembered settings (see RAND-005) | the remembered mix |
| opened by a signed-in player with none | the mix in view |
| after saved settings or a tournament preset are loaded, New match included | that preset's mix |
| after Reset, or after the Saved Settings choice is cleared | unchanged |

#### Scenario: picking another mix
- **GIVEN** a visitor's mix in view is Phoenix 2, and their panel's Added in row has two versions picked
- **WHEN** they pick XX in the panel's Mix
- **THEN** the mix pill still reads "Phoenix 2"
- **AND** no version is picked

### Requirement: DRAWSET-003 What travels with the settings
Every setting in this spec, the panel's Mix with them, MUST travel whole wherever the settings go - remembered settings
(see RAND-005), saved settings and their settings links (see PRESET-001, PRESET-009), tournament presets (see
TDRAW-006) and the preset a match is drawn from (see TDRAW-004) - except Min CoOp Scoring Level and Max CoOp Scoring
Level, which MUST hold only on the open page: settings that are remembered, saved, loaded or copied MUST arrive with
both empty.

#### Scenario: a saved co-op ceiling
- **GIVEN** PlayerTwo set Max CoOp Scoring Level to 18.5 and saved the settings as "Co-op Night"
- **WHEN** they choose "Co-op Night" from Saved Settings the next day
- **THEN** Max CoOp Scoring Level is empty
- **AND** every other setting reads as it was saved

### Requirement: DRAWSET-004 The defaults, and settings that would pick nothing
Settings with no level picked in Singles, Doubles or Co-Op MUST be given Singles 15 to 18, and settings with every song
type off MUST be given every song type, whenever the page starts, Reset is pressed, the Saved Settings choice is
cleared, or saved settings or a tournament preset are loaded. Reset MUST return every setting to the default in the
table and keep the panel's Mix.

| Setting | Default |
|---|---|
| Cards per draw | 3 |
| Singles | 15 to 18 |
| Doubles, Co-Op | none |
| Song Types | every type |
| Channels, Added in | none picked |
| Minimum Counts | none |
| Filter By Personal Scores | `Any`, no letter grade |
| Allow Repeat Charts, Use Scoring Level | off |
| Min CoOp Scoring Level, Max CoOp Scoring Level | empty |
| Results Order | `Randomized` |

#### Scenario: Reset on XX
- **GIVEN** PlayerThree's panel is on XX with Doubles 20 to 23 and Remix alone among the song types
- **WHEN** they press Reset
- **THEN** the panel is still on XX
- **AND** it picks Singles 15 to 18, no Doubles, and every song type

### Requirement: DRAWSET-005 Cards per draw
Cards per draw MUST offer the presets 3, 5, 7 and 10 and a field taking 1 to 30, and the draw MUST deal that many cards
except as DRAWSET-013 and DRAWSET-016 say. While the minimums add up to 1 or more, the row MUST show
"{0} Charts From Minimums", `{0}` the minimums added up.

#### Scenario: a preset
- **GIVEN** PlayerOne's Cards per draw is 3
- **WHEN** they tap the 7 preset
- **THEN** Cards per draw is 7

### Requirement: DRAWSET-006 Singles, Doubles and Co-Op pick the levels
The panel MUST pick a draw's levels per folder (see CATALOG-008) as the table says, each picked level at weight 1, and a
chart MUST be drawable only when its folder has its level picked: a Singles level covers Single and Single Performance
charts, a Doubles level covers Double, Double Performance and Half-Double charts, and a Co-Op chip covers the co-op
charts for that many players. A slider MUST be disabled while its switch is off. While Weighted Levels holds the
levels (see DRAWSET-008), the switches MUST read "Managed by Weighted Levels" and the sliders and chips MUST be
disabled.

| Control | Picks |
|---|---|
| `Singles` switch, `Doubles` switch | on: levels 15 to 18 of that folder; off: none of it |
| `Singles` slider (S), `Doubles` slider (D) | one unbroken run of levels from 1 to 29 |
| `Co-Op` chips `×2`, `×3`, `×4`, `×5` | toggles the co-op charts for that many players |

#### Scenario: a half-double counts as a double
- **GIVEN** PlayerTwo's panel is on Rise with Doubles 20 to 20 and Singles off
- **WHEN** they press Randomize
- **THEN** every card is a level-20 Half-Double chart

### Requirement: DRAWSET-007 Song Types
Song Types MUST show one chip per song type - `Arcade`, `Short Cut`, `Full Song`, `Remix` - each toggling whether charts of
that song type may be drawn, and the last chip still on MUST stay on when tapped.

#### Scenario: the last song type
- **GIVEN** PlayerThree's Song Types has Remix alone on
- **WHEN** they tap `Remix`
- **THEN** Remix stays on

### Requirement: DRAWSET-008 Weighted Levels
Weighted Levels MUST let a player pick any set of folder levels, gaps included, each with its own weight. Add Weighted
Levels MUST open the mix's folder picker with the levels already picked highlighted; every level tapped there MUST
toggle, and the first tap MUST hand the levels to Weighted Levels. Each picked level MUST be listed as a row, written
as CATALOG-009 writes a folder with its level (`S20`, `D21`, `HD20` on Rise, `CoOp ×2`), with a `Weight` from 1 to 99
and a remove. Back to sliders MUST first read "Tap again to clear weights" and, on the second tap, give each folder the
one run from its lowest to its highest picked level at weight 1 and set every picked co-op chip to weight 1. Settings
that arrive with a gap or a weight above 1 in Singles or Doubles, or a co-op weight above 1, MUST open with Weighted
Levels holding the levels.

#### Scenario: back to sliders
- **GIVEN** PlayerOne's Weighted Levels holds S15 at weight 1 and S18 at weight 3
- **WHEN** they tap Back to sliders twice
- **THEN** Singles picks 15 to 18, each at weight 1
- **AND** the Singles switch and slider are back

### Requirement: DRAWSET-009 Which charts a draw may pick
A chart MUST be drawable only when every row of the table lets it through; the filters in DRAWSET-011 and DRAWSET-012
apply on top.

| Setting | A chart is left out when |
|---|---|
| Levels (DRAWSET-006, DRAWSET-008) | its folder's weight at its level is 0 |
| Song Types (DRAWSET-007) | its song type is off |
| Channels | channels are picked and its song sits in none of them on the mix (see CHANNEL-014, CHANNEL-008) |
| Added in | versions are picked and it was added in none of them, or in no known version (see VERSION-008, VERSION-005) |
| `debut`, through the API only | it does not match the debut asked for (see VERSION-005) |

#### Scenario: a song type turned off
- **GIVEN** PlayerTwo's panel picks Singles 20 to 20 with Remix off, and the mix's S20s include one Remix chart
- **WHEN** they press Randomize
- **THEN** the Remix S20 is not among the cards

### Requirement: DRAWSET-010 How likely each chart is
Each card MUST be picked at random among the charts still drawable for it, each chart's chance in proportion to its
weight: the larger of its folder level's weight and its song type's weight, and never less than 1.

#### Scenario: a weighted level
- **GIVEN** PlayerThree's Weighted Levels holds S20 at weight 3 and S21 at weight 1, every song type on, Cards per draw 1, and the mix has one S20 and one S21
- **WHEN** they press Randomize
- **THEN** the S20 is three times as likely as the S21 to be the card

### Requirement: DRAWSET-011 Use Scoring Level and the co-op scoring level bounds
With Use Scoring Level on, a Singles or Doubles chart MUST be weighted by its folder at its kept scoring level rounded
down (see SCLVL-008), and every chart with no kept scoring level MUST be left out. Min CoOp Scoring Level and Max CoOp
Scoring Level MUST each, when set, leave out a co-op chart with no kept scoring level or one below the minimum or above
the maximum, with Use Scoring Level on or off, and MUST NOT touch any other chart; the fields MUST take 0 to 29, neither
past the other.

#### Scenario: a chart that scores harder than its level
- **GIVEN** PlayerOne picks Singles 21 to 21 with Use Scoring Level on, and an S20 has a kept scoring level of 21.4
- **WHEN** they press Randomize
- **THEN** that S20 can be among the cards
- **AND** a level-21 chart with no kept scoring level cannot

### Requirement: DRAWSET-012 Filter By Personal Scores
Filter By Personal Scores MUST be shown only to a signed-in player and, on a mix with legacy scoring (see
CATALOG-002), MUST show "Score filters need Phoenix scoring — not available for this mix yet" in place of its
controls. Changing the draw's mix MUST drop every picked letter the new mix does not have. Its filters MUST read the
player's own best on each chart on the draw's mix and leave charts out as the table says, the two together when both
are set.

| Control | Leaves out a chart when |
|---|---|
| `Any` | never |
| `Not Passed` | the player has a best on it that is not broken |
| `Passed` | the player has no best on it, or a broken one |
| a chip for each letter grade the mix has from `A` up, any number picked: `A` to `SSS+`, or `A`, `AA`, `S`, `SS` and `SSS` on Rise | the player has no best score on it, or its letter on the chart's mix (see PSCALC-002) is not one picked |

#### Scenario: passed charts only
- **GIVEN** PlayerTwo's panel is on Phoenix, whose four S20s they have passed two of and broken a third
- **WHEN** they pick `Passed` and draw with Singles 20 to 20
- **THEN** the cards come from the two they passed

#### Scenario: a letter Rise does not have
- **GIVEN** PlayerTwo's panel is on Phoenix 2 with the letters `AA+` and `S` picked
- **WHEN** they change its mix to Rise
- **THEN** `S` stays picked and `AA+` is dropped

### Requirement: DRAWSET-013 Allow Repeat Charts
With Allow Repeat Charts on, each card MUST be picked from every drawable chart, so a chart can be dealt more than
once. With it off, a chart MUST NOT be dealt twice by one minimum or by the fill (DRAWSET-016 says how minimums and
the fill meet), and when fewer charts are drawable than Cards per draw, the draw MUST be every drawable chart once, in
the order the mix's catalog holds them, without the Results Order and without its minimums. A draw with no drawable
chart MUST come back empty.

#### Scenario: a pool smaller than the draw
- **GIVEN** PlayerThree's settings leave four drawable charts, Allow Repeat Charts off and Cards per draw 7
- **WHEN** they press Randomize
- **THEN** the draw holds the four charts, once each

#### Scenario: repeats on
- **GIVEN** PlayerOne's settings leave two drawable charts, Allow Repeat Charts on and Cards per draw 5
- **WHEN** they press Randomize
- **THEN** the draw holds five cards

### Requirement: DRAWSET-014 Minimum Counts come in four kinds, one kind at a time
Minimum Counts MUST offer the four kinds in the table, starting on `Chart Type` whatever kind the settings' minimums
are, with a field for each group a kind lists taking 0 or more, and setting a minimum of one kind MUST clear every
minimum of the other kinds. A bucket MUST be added with Add, which stays off until some level is picked, and listed
with its levels, `x{n}` for its size and a remove; a blank bucket MUST be listed with no levels and skipped by the
draw.

| Kind | Its groups |
|---|---|
| `Chart Type` | each folder with a level picked: `Single`, `Double`, `CoOp` |
| `Level` | each level picked in Singles or Doubles |
| `Type + Level` | each picked folder level: `S20`, `D21`, `CoOp2` |
| `Buckets` | any set of picked folder levels, chips `S20`, `D21`, `C2`, with a `Bucket Size` of 1 or more |

#### Scenario: switching kinds
- **GIVEN** PlayerTwo has a `Chart Type` minimum of 2 Single
- **WHEN** they enter a `Level` minimum of 1 at level 20
- **THEN** the `Single` minimum is cleared

### Requirement: DRAWSET-015 How each minimum is drawn
Each minimum MUST deal its count from the charts the table names, with every other setting of the draw - song types,
channels, versions, personal score filters, Use Scoring Level, the co-op bounds and Allow Repeat Charts - still
applying, the way DRAWSET-013 deals a draw. A `Type + Level` or `Buckets` minimum MUST keep dealing from its own
folder levels after those levels stop being picked, a `Type + Level` minimum's field being hidden then, and a minimum
of any kind MUST stay counted in "{0} Charts From Minimums" until it is cleared.

| Kind | Deals its count from |
|---|---|
| `Chart Type` | that folder's picked levels, at their weights |
| `Level` | the picked charts at that level in every folder, equally weighted, and the picked co-op charts for that many players |
| `Type + Level` | that one folder level, whether or not it is still picked |
| `Buckets` | the bucket's folder levels, equally weighted, whether or not they are still picked |

#### Scenario: two doubles guaranteed
- **GIVEN** PlayerThree picks Singles 18 to 22 and Doubles 18 to 22, with a `Chart Type` minimum of 2 Double and Cards per draw 5
- **WHEN** they press Randomize
- **THEN** at least two of the five cards are doubles

#### Scenario: a folder minimum outlives its slider
- **GIVEN** PlayerOne set a `Type + Level` minimum of 1 at `S20` and then moved the Singles slider to 15 to 18
- **WHEN** they press Randomize
- **THEN** one of the cards is an S20

### Requirement: DRAWSET-016 Minimums count toward the draw
The minimums MUST be dealt first, and the rest of the draw MUST then be filled from every drawable chart until it holds
Cards per draw cards. The fill MUST be able to pick a chart a minimum already dealt, and two buckets that share a
folder level MUST each be able to deal the same chart, Allow Repeat Charts off included; minimums that add up to Cards
per draw or more MUST leave no fill, so the draw holds every card they dealt, more than Cards per draw included; and a
minimum with no chart to deal MUST deal nothing without stopping the draw.

#### Scenario: minimums past the count
- **GIVEN** PlayerOne's settings leave dozens of drawable singles and doubles, with Cards per draw 3 and `Chart Type` minimums of 2 Single and 2 Double
- **WHEN** they press Randomize
- **THEN** the draw holds four cards

#### Scenario: a minimum with nothing to deal
- **GIVEN** PlayerTwo's panel is on Rise, which has no co-op charts, with Singles 15 to 18, the `×2` chip on, a `CoOp` minimum of 1 and Cards per draw 3
- **WHEN** they press Randomize
- **THEN** the draw holds three cards from the rest of their settings

### Requirement: DRAWSET-017 Results Order
Results Order MUST lay out a draw's cards as the table says, by each chart's listed level whether or not Use Scoring
Level is on, cards at the same level keeping the order they were dealt in, minimums first.

| Option | Order |
|---|---|
| `Randomized` | shuffled |
| `Increasing Level` | lowest level first |
| `Decreasing Level` | highest level first |

#### Scenario: hardest first
- **GIVEN** PlayerThree picks `Decreasing Level`, and their settings deal an S18, an S22 and an S20 in that order
- **WHEN** they press Randomize
- **THEN** they read S22, S20, S18

### Requirement: DRAWSET-018 The live "charts match" count
The settings panel's footer MUST show how many charts the settings leave drawable (DRAWSET-009, DRAWSET-011,
DRAWSET-012) with "charts match", whatever Cards per draw, the minimums and Allow Repeat Charts say. It MUST be counted
when the page has loaded and again 300 milliseconds after the last change to the settings, and MUST read "–" until it
is first counted.

#### Scenario: narrowing the levels
- **GIVEN** PlayerOne's panel picks Singles 15 to 18
- **WHEN** they drag the Singles slider to 17 to 18 and stop
- **THEN** the footer reads the number of drawable S17 and S18 charts with "charts match"

### Requirement: DRAWSET-019 Advanced Filters
Advanced Filters MUST hold Weighted Levels, Minimum Counts, Filter By Personal Scores (see DRAWSET-012), Allow Repeat
Charts, Use Scoring Level, Min CoOp Scoring Level, Max CoOp Scoring Level and Results Order. It MUST start closed,
MUST open on its own when the page starts, or saved settings or a tournament preset are loaded, with Weighted Levels
holding the levels, some song type off, minimums adding up to 1 or more, or a personal score filter set, and MUST NOT
close on its own.

#### Scenario: loading settings with a minimum
- **GIVEN** PlayerTwo's remembered settings carry a `Level` minimum of 1 at level 20, and they have opened `/ChartRandomizer`
- **WHEN** they open the settings drawer
- **THEN** Advanced Filters is open
