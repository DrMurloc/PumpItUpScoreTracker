---
prefix: BYLEVEL
---
# By-Level Breakdown - one graph of your scores by level

## Purpose

By-Level Breakdown is a home page widget that draws one graph of a signed-in player's own records across a range of
levels: how their scores spread, which grades and plates they hold, how much of each folder they have cleared, or how
old their scores are. The player picks a mix, the charts it covers, a level range, a metric and an aggregation, and the
graph follows; seven ready-made graphs are offered when a widget is added. It is offered on every mix, and an older mix
offers only the metrics its scores can answer. One widget is one graph: a wall of graphs is several widgets. The home
page itself - its pages, the Add Widgets panel, the sizes and mixes each widget type takes (see HOME-009), how a widget is
placed, sized, renamed and exported, and when it reloads (see HOME-019) - has its own spec.

## Requirements

### Requirement: BYLEVEL-001 Added only as one of its graphs
The Add Widgets panel MUST offer By-Level Breakdown only as its seven ready-made graphs (see BYLEVEL-002), under
Progress, on a page of any mix; the type's own description, "One configurable graph of your scores, grades, plates, or
clears by level.", MUST show only in the Widget schema (see HOME-018). Each widget MUST draw one graph.

#### Scenario: a Prime 2 page
- **GIVEN** PlayerSeven's home page shows Prime 2
- **WHEN** they open the Add Widgets panel
- **THEN** under Progress it offers the seven graphs, Score Distribution to Co-Op Completion
- **AND** no card is named By-Level Breakdown

### Requirement: BYLEVEL-002 The seven ready-made graphs
The Add Widgets panel MUST offer the widget as the seven graphs below, each adding an ordinary widget with the settings shown;
every setting not shown keeps its default (see BYLEVEL-016). The Clear Progress by Grade name and description MUST read
in English in every language (see LANG-011).

| Graph | Its description | Metric | Aggregation | Charts | Range | Other settings |
|---|---|---|---|---|---|---|
| Score Distribution | "Score spread per level — min, quartiles, max, with the IQR shaded." | Score | Distribution | Singles + Doubles, not separated | 17 to 23 | series Min, P25, Median, P75, Max; band P25 – P75 |
| Singles vs Doubles | "Your score spread per level, Singles against Doubles, the middle 50% shaded." | Score | Distribution | Singles + Doubles, separated | 17 to 23 | per type: Shaded range: IQR (P25–P75) |
| Grade Distribution | "Every grade stacked per folder, with a broken / unplayed cap for the folder count." | Letter Grade | Breakdown | Singles + Doubles | 17 to 24 | counts, with the unplayed segment |
| Plate Distribution | "Every plate stacked per folder, with a broken / unplayed cap for the folder count." | Plate | Breakdown | Singles + Doubles | 17 to 23 | counts, with the unplayed segment |
| Clear Progress | "How much of every folder you've cleared, per level." | Pass | Breakdown | Singles + Doubles | 1 to 28 | counts |
| Clear Progress by Grade | "How much of every folder you've cleared, coloured by the grades you hold." | Letter Grade | Breakdown | Singles + Doubles | 1 to 28 | normalized to 100%, with the unplayed segment |
| Co-Op Completion | "How many co-op charts you've cleared, by player count." | Pass | Breakdown | Co-Op | 2 to 5 players | counts |

#### Scenario: adding Co-Op Completion
- **GIVEN** PlayerSeven's page has room for another widget
- **WHEN** they pick Co-Op Completion in the Add Widgets panel
- **THEN** a By-Level Breakdown widget is added that stacks passed and unpassed co-op charts for 2 to 5 players

### Requirement: BYLEVEL-003 The title follows the settings
A widget that carries no name of its own MUST be titled by its metric and aggregation as the table says, except that a
separated Singles + Doubles Score Distribution MUST be titled Singles vs Doubles and a Co-Op Pass graph MUST be titled
Co-Op Completion, and a combination the table leaves blank MUST be titled By-Level Breakdown; the Clear Progress by
Grade graph is titled Grade Distribution.

| Metric | Distribution | Breakdown | Completion % |
|---|---|---|---|
| Score | Score Distribution | - | Score Completion |
| Letter Grade | Average Grade by Level | Grade Distribution | Grade Completion |
| Plate | Average Plate by Level | Plate Distribution | Plate Completion |
| Pass | - | Pass Breakdown | Clear Progress |
| Chart Age | Chart Age by Level | Chart Age by Level | Chart Age by Level |

#### Scenario: a Plate graph switched to Completion
- **GIVEN** PlayerSeven's widget is a Plate Distribution with no name of its own
- **WHEN** they save its settings with the aggregation Completion %
- **THEN** the widget is titled Plate Completion

### Requirement: BYLEVEL-004 Your own records, on the mix the widget follows
The widget MUST draw the signed-in player's own records and no one else's. Its Mix setting MUST offer "Follow current
mix" first, then every mix newest first; a widget that follows MUST read the mix its home page shows (see HOME-006),
and a widget set to a mix MUST read that mix whatever the page shows.

#### Scenario: a widget pinned to Phoenix
- **GIVEN** PlayerSeven's widget has the Mix setting Phoenix and their page shows Phoenix 2
- **WHEN** the page loads
- **THEN** the graph is drawn from their Phoenix records

### Requirement: BYLEVEL-005 Which metrics and aggregations are offered
The settings MUST offer the metrics the widget's mix setting allows and, for the chosen metric, only the aggregations
the table marks. A mix that does not use Phoenix scoring (see CATALOG-002) MUST offer only Letter Grade, Pass and Chart
Age, with the note "This mix isn't score-normalized — only Letter Grade & Pass are available."; "Follow current mix"
and a Phoenix-scored mix MUST offer all five. When the settings open or the mix or metric changes, a metric the mix
does not offer MUST become the first one offered, and an aggregation the metric does not offer MUST become the first
one it offers.

| Metric | Distribution | Breakdown | Completion % |
|---|---|---|---|
| Score | yes | no | yes |
| Letter Grade | yes | yes | yes |
| Plate | yes | yes | yes |
| Pass | no | yes | yes |
| Chart Age | yes | no | yes |

#### Scenario: a Score graph pinned to XX
- **GIVEN** PlayerSeven's widget has the Mix setting XX and the metric Score
- **WHEN** they open its settings and save
- **THEN** the widget is saved with the metric Letter Grade and the aggregation Distribution

### Requirement: BYLEVEL-006 The charts it covers and the range it spans
The Charts setting MUST offer Singles + Doubles (the default), Singles, Doubles and Co-Op. Singles MUST cover the
Singles folder and Doubles the Doubles folder as a mix's folders are made up (see CATALOG-008), Singles + Doubles MUST
cover both, and Co-Op MUST cover the co-op charts. The graph MUST work out one column per level of the Level range,
which spans 1 to 29 and defaults to 17 to 23, or per player count of the Players range under Co-Op, which spans 2 to 5
and defaults to 2 to 5. A range saved high end first MUST be read from its low end.

#### Scenario: a Doubles Pass graph
- **GIVEN** PlayerSeven has passed one D21 chart and one S21 chart on Phoenix 2
- **WHEN** their Pass Breakdown with Charts set to Doubles is drawn over 21 to 21
- **THEN** level 21 counts one passed chart, the D21 one

### Requirement: BYLEVEL-007 What one chart contributes
Each chart on the widget's mix in range MUST contribute the player's personal best on it (see BEST-001), or count as
unplayed when there is none. A best that is not broken MUST count as cleared, and only a cleared best MUST carry a
score, a letter grade on the mix's own ladder (see PSCALC-002) and a plate; a broken best MUST count as played and not
cleared. Its Chart Age MUST be the whole days since the best's date (see BEST-011), never below zero, for any played
chart. A mix that does not use Phoenix scoring MUST carry no score and no plate.

#### Scenario: a broken best
- **GIVEN** PlayerSeven's only level-20 best on Phoenix 2 is a broken 912,000 on an S20
- **WHEN** their Score Distribution over 20 to 20 is drawn
- **THEN** level 20 draws no score

### Requirement: BYLEVEL-008 Distribution reads the cleared charts
A Distribution MUST read, per level, the values of the cleared charts - the score, the letter grade's rung or the
plate's rung - and, for Chart Age, the ages of every played chart. Its stats MUST be computed as the table says; Pass
MUST have no Distribution.

| Stat | Computed as |
|---|---|
| Min, Max | the lowest and highest value |
| Avg | the mean |
| Median, P10, P25, P75, P90, a custom percentile | the percentile, interpolated linearly between the two nearest values |
| −1σ, +1σ | the mean less or plus the population standard deviation, which is zero for one value |

#### Scenario: an even folder
- **GIVEN** PlayerSeven's cleared S20 scores on Phoenix 2 are 900,000, 950,000, 970,000 and 990,000
- **WHEN** their Score Distribution over Singles, 20 to 20, is drawn with the series Median
- **THEN** level 20's Median is 960,000

### Requirement: BYLEVEL-009 A pooled distribution draws the series you pick
A Distribution that is not separated MUST draw one line per series picked under Series, in the order Min, P10, P25,
Median, Avg, P75, P90, Max, −1σ, +1σ, followed by each custom percentile from low to high; the default series are P25,
Median and P75. Score and Chart Age MUST offer every series, custom percentiles from 1 to 99 added with Add, and a
Shade band of None (the default), P25 – P75, Min – Max or Avg ± 1σ. Letter Grade and Plate MUST honor only Min, Avg and
Max and offer no percentile or band. A graph left with no series it honors MUST draw Avg.

#### Scenario: an Average Grade graph from the default series
- **GIVEN** PlayerSeven's Letter Grade Distribution over Singles keeps the default series P25, Median and P75
- **WHEN** it is drawn
- **THEN** it draws one line, Avg

### Requirement: BYLEVEL-010 Singles and Doubles drawn apart
A Distribution over Singles + Doubles MUST offer "Show Singles & Doubles as separate data", on by default; when it is
on, the graph MUST draw Singles and Doubles each in its chart type's color (see THEME-012) and MUST show for each type
the one thing "Show per type" picks, in place of the Series and Shade band settings. Every other aggregation over
Singles + Doubles MUST pool both types into one stack per level.

| Show per type | Each type draws |
|---|---|
| Median (the default), Avg, Min, Max | that one line |
| Shaded range: IQR (P25–P75) | the range shaded, solid Min, Median and Max lines, dashed P25 and P75 lines |
| Shaded range: Min–Max | the range shaded, solid Min, Median and Max lines |
| Shaded range: ±1σ | the range shaded, solid Min, Median and Max lines, dashed −1σ and +1σ lines |

#### Scenario: Singles vs Doubles
- **GIVEN** PlayerSeven has cleared Singles and Doubles charts at levels 17 to 23 on Phoenix 2
- **WHEN** their Singles vs Doubles graph is drawn
- **THEN** each type shows its P25 to P75 range shaded, with solid Min, Median and Max lines and dashed P25 and P75 lines

### Requirement: BYLEVEL-011 Breakdown stacks each level's charts
A Breakdown MUST draw one stacked bar per level for Letter Grade, Plate or Pass, and Score MUST have no Breakdown. A
Letter Grade or Plate bar MUST stack one segment per letter grade or plate, worst at the bottom - every Phoenix grade
and plate on a mix with Phoenix scoring (see PSCALC-002), XX's letter grades on an older mix - counting the cleared
charts holding it, above a "Not cleared" segment for the rest of the folder when "Include an unplayed segment" is on
(the default). A Pass bar MUST stack Unpassed beneath Passed and offer no unplayed setting. With
"Normalize to 100%" on, each segment MUST be its share of the folder, or of the cleared charts when the unplayed
segment is off, and a level with nothing to share MUST draw no bar.

#### Scenario: Clear Progress by Grade
- **GIVEN** Phoenix 2 holds four level-20 singles and doubles charts in all, and PlayerSeven holds an SSS on one and an AA on another
- **WHEN** their Clear Progress by Grade graph is drawn
- **THEN** level 20 stacks 50% Not cleared, 25% AA and 25% SSS

### Requirement: BYLEVEL-012 Completion % stacks the whole folder by threshold
A Completion % MUST draw one bar per level that stacks the whole folder to 100%, unplayed charts meeting no threshold:
a bottom segment for the charts below the loosest threshold, then one segment per threshold from loosest to strictest
holding the charts that meet it and no stricter one. The thresholds MUST be the table's, a graph with none MUST use
its metric's default, and Pass MUST always use the one threshold Passed. The "At least" choices MUST be the pinned
mix's letter grades or plates, the Phoenix ones while the widget follows the current mix, and a grade or plate the
widget's mix does not hold MUST be met by no chart. The settings MUST accept up to six thresholds.

| Metric | A threshold | Met by | Default | Segment, and the bottom segment |
|---|---|---|---|---|
| Score | a score from 0 to 1,000,000 | a cleared chart scoring at least it | 990,000 | "≥ 990,000"; "< 990,000" |
| Letter Grade | a grade under "At least" | a cleared chart holding it or better | SSS | "SSS"; "< SSS" |
| Plate | a plate under "At least" | a cleared chart holding it or better | PG | "PG"; "< PG" |
| Pass | Passed | a cleared chart | Passed | "Passed"; "Not cleared" |
| Chart Age | "Within days", from 1 to 3,650 | a played chart recorded within that many days | 30 | "≤ 30 days"; "> 30 days" |

#### Scenario: two score thresholds
- **GIVEN** PlayerSeven's S21 folder on Phoenix 2 holds four charts, scored 1,000,000 and 992,000 and two unplayed
- **WHEN** their Score Completion over Singles with the thresholds 990,000 and 1,000,000 is drawn
- **THEN** level 21 stacks 50% "< 990,000", 25% "≥ 990,000" and 25% "≥ 1,000,000"

### Requirement: BYLEVEL-013 Lines and bars name what they show
The graph's x-axis MUST read levels, or player counts under Co-Op. A line graph MUST show no legend and on hover MUST
show the level and each line's value there as a whole number, or as a rung's name on a Letter Grade or Plate graph,
and a bar graph MUST show a legend naming its segments. A Letter Grade or Plate Distribution MUST label its y-axis
with the ladder's names, start and end it on whole rungs, and, when every value sits on one rung, show a rung on each
side of it, or the two above it at the bottom of the ladder. A Score axis MUST stay between 0 and 1,000,000. The segment and line names of BYLEVEL-010, BYLEVEL-011 and BYLEVEL-012 MUST read in English in every
language (see LANG-011).

#### Scenario: an Average Plate graph
- **GIVEN** PlayerSeven's cleared S22 charts on Phoenix 2 average a plate between MG and SG
- **WHEN** they hover level 22 on their Average Plate by Level graph
- **THEN** the readout names a plate, not a number

### Requirement: BYLEVEL-014 Segments wear the colors that carry their meaning
A grade segment MUST wear its grade's color and a plate segment its plate's (see THEME-011), score and Chart Age
threshold segments MUST climb the rarity scale from the loosest to the strictest (see THEME-006), a Passed segment MUST
wear the success color, and the Not cleared, Unpassed and below-threshold segments MUST wear one muted color. A pooled
distribution MUST draw every line in one neutral hue, the median and average strongest and the extremes faintest. The
colors MUST follow the theme the page wears (see THEME-002, THEME-003), not the mix the widget reads.

#### Scenario: a Plate Completion
- **GIVEN** PlayerSeven's Plate Completion has the thresholds SG and PG
- **WHEN** it is drawn
- **THEN** the SG and PG segments wear the SG and PG plate colors

### Requirement: BYLEVEL-015 Nothing to draw
A graph with nothing to draw - a mix with no charts, a Distribution with no value in its range, a Pass Distribution or
a Score Breakdown - MUST say "No scores in this range yet — record or import to see your breakdown." with an Import
Scores link to `/UploadPhoenixScores`. A Breakdown or Completion % of a range the player has not played MUST draw its
folders as Not cleared or below-threshold segments instead.

#### Scenario: a new account
- **GIVEN** PlayerTwelve has recorded no scores on Phoenix 2
- **WHEN** their Score Distribution is drawn
- **THEN** it says "No scores in this range yet — record or import to see your breakdown."

### Requirement: BYLEVEL-016 The settings and their defaults
The widget's settings MUST be saved, exported and imported as the fields below with their defaults, Cancel MUST leave
them as they were, a field missing from a widget's settings MUST take its default, and settings that cannot be read
MUST all take their defaults.

| Field | Accepts | Default |
|---|---|---|
| `mix` | a mix, or none to follow | none |
| `scope` | `SinglesDoubles`, `Singles`, `Doubles`, `CoOp` | `SinglesDoubles` |
| `separateSinglesDoubles` | true or false | true |
| `separateDisplay` | `Average`, `Median`, `Min`, `Max`, `RangeIqr`, `RangeMinMax`, `RangeStdDev` | `Median` |
| `minLevel`, `maxLevel` | levels | 17, 23 |
| `minPlayers`, `maxPlayers` | player counts | 2, 5 |
| `metric` | `Score`, `LetterGrade`, `Plate`, `Pass`, `ChartAge` | `Score` |
| `aggregation` | `Distribution`, `Breakdown`, `Completion` | `Distribution` |
| `series` | `Min`, `P10`, `P25`, `Median`, `Average`, `P75`, `P90`, `Max`, `MinusSigma`, `PlusSigma` | `P25`, `Median`, `P75` |
| `customPercentiles` | whole numbers; only 1 to 99 are drawn | none |
| `band` | `None`, `InterQuartile`, `MinMax`, `StdDev` | `None` |
| `normalize` | true or false | false |
| `includeUnplayed` | true or false | true |
| `thresholds` | a list of `kind` (`Score`, `Grade`, `Plate`, `Pass`, `Age`) and `value` (a score or a day count as text, a grade or plate name) | none |

#### Scenario: a widget added with empty settings
- **GIVEN** a By-Level Breakdown widget is imported with the settings `{}`
- **WHEN** it is drawn
- **THEN** it is a Score Distribution over Singles + Doubles, levels 17 to 23, with Singles and Doubles separated and one Median line per type
