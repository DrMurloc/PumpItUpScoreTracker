---
prefix: SKILLS
---
# Chart skills - Core Skills and Features read against the folder

## Purpose

A chart's skill chips say what playing it asks of you: how much of the pad it uses, how far it turns you, how fast it
runs, whether it is made of holds, which PIU Center badges it carries more of than the charts around it, and where it
is hardest. Every chip is judged from the chart's banked PIU Center analysis (see PIUC-010, PIUC-011, PIUC-012)
against the other charts of its folder on the mix being shown - its own level and the levels one either side (see
PIUC-015) - so the same chart can earn different chips on two mixes. The chips come in two tiers, a chart's **Core
Skills** (what the chart is) and its **Features** (what it also has); chart cards show the Core Skills, and the chart
page and Chart Details show both, named. This spec also owns the badge vocabulary every surface speaks: each badge's
display name and family. The chips' colors are the Themes spec's (see THEME-015, THEME-016). PIU Center's own analysis
and how it is published are not described here.

## Requirements

### Requirement: SKILLS-001 Where a chart's chips are shown
A chart's skill chips MUST be shown on the surfaces below, read for the mix each surface shows, and a chart with no
chips MUST show no chip row and no group label. While a tier list is ranked by Chabala its cards show no chips of
their own (see TIERS-018).

| Surface | Shows |
|---|---|
| A tier list's chart cards, while its Show Skills switch is on (see TIERS-012) | every Core Skill, in one row with no label and no cap; no Features |
| A tier list grouped by Speed (see SPEED-007) | the same, without the Very Fast or Very Slow chip |
| The PUMBILITY section's chart lists (the pools, peers and Hardmode lists; see PMBPLAY-022, HARDMODE-010) | every Core Skill, in one row with no label and no cap; no Features |
| The chart page `/Charts/{MixSlug}/{SongSlug}/{DifficultySlug}`, under its verdict | every chip, Core Skills then Features, each group labelled "Core Skills" or "Features" and shown only when it has a chip |
| The Stats tab of Chart Details | the same as the chart page |

#### Scenario: a chart that earns only Features
- **GIVEN** a chart whose chips on Phoenix 2 are all Features
- **WHEN** a visitor opens a Phoenix 2 tier list holding it
- **THEN** its card shows no chips
- **AND** its chart page shows a "Features" group and no "Core Skills" group

#### Scenario: the Speed grouping
- **GIVEN** a chart whose Core Skills are Very Fast and Twist-heavy
- **WHEN** a visitor views its tier list grouped by Speed
- **THEN** its card shows Twist-heavy alone

### Requirement: SKILLS-002 A chart is judged in its own folder on the mix shown
A chart's chips MUST be judged on the mix being shown, against the folder baselines of the chart's type and its level
on that mix, from the chart's banked PIU Center analysis. A chart with no banked analysis, or that the mix's catalog
does not hold, MUST show no chips on that mix. Where a folder has no baseline for a measure, a chip that needs one MUST
NOT be earned. Chips MUST follow a new run's analysis and baselines from the first read after the run's rebuild (see
PIUC-014, PIUC-015).

#### Scenario: one chart, two levels
- **GIVEN** Hymn of Golden Glory SC is a D20 on Phoenix and a D21 on Phoenix 2
- **WHEN** its chips are shown on Phoenix 2
- **THEN** they are judged against the Phoenix 2 D21 folder's baselines

### Requirement: SKILLS-003 Chips stack, and come in a fixed order
Every chip a chart earns MUST be shown, none excluding another except as a rule here says, and a chart that earns
none MUST show none. The chips MUST come in this order, each step in its own rule.

| Order | Tier | Chips |
|---|---|---|
| 1 | Core Skill | the width chip (SKILLS-006) |
| 2 | Core Skill | the twist chip (SKILLS-007) |
| 3 | Core Skill | the speed chip (SKILLS-008) |
| 4 | Core Skill | the hold chip (SKILLS-009) |
| 5 | Core Skill | Longest run (SKILLS-010) |
| 6 | Core Skill | the rare badges, marked ✦ (SKILLS-011) |
| 7 | Core Skill | the badges the chart is made of (SKILLS-012) |
| 8 | Core Skill | Sustained (SKILLS-013) |
| 9 | Core Skill | Difficulty Spike (SKILLS-014) |
| 10 | Core Skill or Feature | the hardest stretch (SKILLS-015) |
| 11 | Core Skill | PIU Center's own picks (SKILLS-016) |
| 12 | Feature | every other badge on the chart, then the middle-pad Features (SKILLS-017) |
| 13 | Feature | PIU Center's picks, when nothing else was earned (SKILLS-018) |

#### Scenario: a half-double that is also twisty
- **GIVEN** a Phoenix 2 D23 that never leaves the middle six pads and whose side-on share is above its folder's 90th percentile
- **WHEN** its chart page is opened
- **THEN** its Core Skills read Half-Double, then Twist-heavy

### Requirement: SKILLS-004 What a folder's cutoffs are
A folder's cutoff at a percentile MUST be the value at position ⌈percentile × N⌉, counted from the lowest, among the N
charts of its window - the charts with banked analysis at the folder's level and one either side, same mix and type
(see PIUC-015) - and a chart MUST be past a cutoff only as each rule says. For a badge every chart in the window MUST
count, one that does not carry it as 0; for a measure (a pad share, a stance share, time under tension, the hold
share) only the charts that have the measure MUST count. A badge's **prevalence** MUST be the share of the window's
charts that carry it at all, any coverage above zero.

| Cutoff | Percentile | Read by |
|---|---|---|
| a badge's core cutoff | 75th | the order of SKILLS-012 and SKILLS-017 |
| a badge's drenched cutoff | 90th | SKILLS-012 |
| middle-six share, low | 10th | Wide |
| middle-four and middle-six share, high | 75th | the middle-pad Features |
| side-on share, high | 90th | Twist-heavy |
| diagonal share, low | 10th | Twistless |
| time under tension, high | 90th | Sustained, and PIU Center's `sustained` pick |
| hold share, low and high | 10th and 90th | Few Holds and Hold-heavy |

#### Scenario: a twenty-chart window
- **GIVEN** a folder's window holds 20 charts, and 15 of them carry no `jack`
- **WHEN** its `jack` baselines are rebuilt
- **THEN** its core cutoff for `jack` is 0, the value at position 15
- **AND** its prevalence for `jack` is 25%

### Requirement: SKILLS-005 When a badge is on a chart
A badge measured by coverage (the share of the chart's segments carrying it) MUST count as on the chart when its
coverage is above zero and at least the folder's presence bar for it; where the folder has no baseline for the badge
the bar MUST be a coverage of 30%. The four whole-chart badges, `bursty`, `sustained`, `twists` and
`run_without_twists`, MUST count as on the chart when PIU Center picked them for it, and carry no coverage. A pick of a
coverage badge MUST NOT put it on the chart.

| Bar | Value |
|---|---|
| the presence bar | the coverage of the window's chart at position P counted from the most coverage down, where P is the allowed share × the window's charts, rounded up, kept between 1 and the number of charts carrying the badge; the allowed share is the smaller of the badge's prevalence and 0.10 ÷ its prevalence |
| the claim bar | the presence bar where the badge's prevalence is at most √0.10 (about 31.6%); otherwise 1.25 × the presence bar |

#### Scenario: a rare technique
- **GIVEN** 2 of a window's 20 charts carry `yog_walk`, at coverages of 0.125 and 0.25
- **WHEN** the chart at 0.125 is judged
- **THEN** `yog_walk` is on it

#### Scenario: a technique on most charts
- **GIVEN** 10 of a window's 20 charts carry `jump`, the five that carry it most at a coverage of 0.5
- **WHEN** a chart with a `jump` coverage of 0.4 is judged
- **THEN** `jump` is not on it

### Requirement: SKILLS-006 Quarter Double, Half-Double and Wide
A doubles chart MUST earn at most one width chip, the first of these that fits: **Quarter Double** when 99.5% or more
of its arrows are on the middle four pads, **Half-Double** when 99.5% or more are on the middle six, and **Wide** when
its middle-six share is at or below the folder's low cutoff for it. A singles chart MUST NOT earn a width chip.

#### Scenario: a chart that steps outside twice
- **GIVEN** a D20 with 99.48% of its arrows on the middle six pads, above its folder's low cutoff
- **WHEN** its chips are judged
- **THEN** it earns no width chip

### Requirement: SKILLS-007 Twistless and Twist-heavy
A chart with a measured side-on share MUST earn **Twistless** when its side-on share is at most 5% (10% on a doubles
chart), its crossed share at most 2%, and its diagonal share at or below the folder's low cutoff for it - the diagonal
test passing when the chart has no diagonal share or the folder's low cutoff for it is missing or 0; otherwise it MUST
earn **Twist-heavy** when its side-on share is at or above the folder's high cutoff for it, a cutoff above 0, and no
twist chip when neither holds.

#### Scenario: a chart that rarely turns but crosses over
- **GIVEN** a D20 measuring 8.8% side-on and 7.8% crossed
- **WHEN** its chips are judged
- **THEN** it does not earn Twistless

### Requirement: SKILLS-008 Very Fast and Very Slow
A chart MUST earn **Very Fast** when its notes per second are at least the window's mean plus 1.5 standard deviations,
and **Very Slow** when they are at most the mean less 1.5 standard deviations, both read across the window's charts
with notes per second above zero, the standard deviation taken as a sample's. A chart MUST NOT earn a speed chip in a
window with fewer than two such charts, or without notes per second of its own.

#### Scenario: just short of the band
- **GIVEN** a D20 whose notes per second sit 1.46 standard deviations above its window's mean
- **WHEN** its chips are judged
- **THEN** it earns no speed chip

### Requirement: SKILLS-009 Hold-heavy and Few Holds
A chart's hold share MUST be its note count on the mix less its banked tap rows, over its note count, a Phoenix 2
chart with no note count taking its Phoenix one (see CATALOG-011); it MUST have none when there is no note count, no
banked tap rows, or more tap rows than notes. In a window where at least 15 charts have a hold share, a chart MUST earn
**Hold-heavy** when its share is at or above the folder's high cutoff, a cutoff above 0, and its holds - note count
less tap rows - are at most 1.5 times its banked `hold_ticks`, or it has none banked; a chart at or above the high
cutoff that fails that check MUST earn no hold chip. Any other chart MUST earn **Few Holds** when its share is at or
below the folder's low cutoff and that cutoff is above zero.

#### Scenario: a file that cannot account for its holds
- **GIVEN** a D20 whose hold share is above its folder's high cutoff, implying 525 holds, with 123 `hold_ticks` banked
- **WHEN** its chips are judged
- **THEN** it earns neither Hold-heavy nor Few Holds

#### Scenario: a thin window
- **GIVEN** a D28 whose window holds 11 charts with a hold share
- **WHEN** its chips are judged
- **THEN** it earns no hold chip

### Requirement: SKILLS-010 Longest run
A chart MUST earn **Longest run** when its longest unbroken run (`sustain_time`) is at least 22% of its span
(`chart_span`), both above zero, whatever its folder.

#### Scenario: a run chart
- **GIVEN** an S21 spanning 120 seconds whose longest run is 30 seconds
- **WHEN** its chips are judged
- **THEN** it earns Longest run, reading "Longest run: 30s"

### Requirement: SKILLS-011 Rare badges, marked ✦
A coverage badge on the chart MUST be a rare Core Skill, marked ✦, when its prevalence in the folder is above zero and
at most 12% and its coverage reaches the claim bar; at most two MUST be shown, the fewest-carried first, then by badge
key.

#### Scenario: the one chart with brackets
- **GIVEN** a chart is the only one of its 31-chart window carrying `hands`, at a coverage of 0.4
- **WHEN** its chips are judged
- **THEN** it shows "✦ Hands" among its Core Skills

### Requirement: SKILLS-012 The badges a chart is made of
Every coverage badge on the chart that is not a rare chip, a middle-pad badge (`mid4_doubles`, `mid6_doubles`,
`side3_singles`) or a whole-chart badge MUST be a Core Skill when its coverage is at least 0.15, at least the folder's
drenched cutoff for it and at least its claim bar, ordered by how far its coverage stands above the folder's core
cutoff, most first, then by badge key.

#### Scenario: the most doublesteps in the folder
- **GIVEN** all 20 charts in a D20's window carry `doublestep`, the D20 most at 0.7143, the next at 0.5 and the rest less
- **WHEN** its chips are judged
- **THEN** Doublesteps is among its Core Skills

#### Scenario: just over a common badge's bar
- **GIVEN** a D22 with a `jack` coverage of 0.4286 in a window where jacks are common, its claim bar above that, and PIU Center did not pick `jack` for it
- **WHEN** its chips are judged
- **THEN** Jacks is not among its Core Skills

### Requirement: SKILLS-013 Sustained
A chart MUST earn **Sustained** as a Core Skill when PIU Center picked `sustained` for it and its time under tension is
at or above the folder's high cutoff; a `sustained` pick that fails that test MUST be a Feature.

#### Scenario: a pick on a short chart
- **GIVEN** PIU Center picked `sustained` for a D23 whose time under tension is below its folder's high cutoff
- **WHEN** its chart page is opened
- **THEN** Sustained is among its Features, not its Core Skills

### Requirement: SKILLS-014 Difficulty Spike
A chart MUST earn **Difficulty Spike** as a Core Skill when its crux runs at least 0.7 above its printed level
(`crux_peakiness`, see PIUC-011), and the chip MUST print that amount signed, to at most one decimal.

#### Scenario: a spike
- **GIVEN** a D20 whose `crux_peakiness` is 1.2
- **WHEN** its chips are judged
- **THEN** it shows "Difficulty Spike +1.2"

### Requirement: SKILLS-015 The hardest stretch
A chart whose `crux_peakiness` is at least 0.25 MUST earn one chip for its crux, reading "Hardest {N}s:" with N the
crux's length rounded to whole seconds, followed by up to two of the crux's badges in PIU Center's order. A crux badge
MUST be left out when it is a middle-pad badge, a bracket badge the chart's bracket rows do not bear out (see
SKILLS-019), or already one of the chart's rare, made-of or Sustained chips, and a crux with no badge left MUST earn no
chip. The chip MUST be a Core Skill at a `crux_peakiness` of 0.5 or more and a Feature below it, and a badge it carries
MUST NOT also be shown as a Feature.

#### Scenario: a hard coda on a flat chart
- **GIVEN** a D23 whose `crux_peakiness` is 0.29 and whose 23-second crux carries `run` and `anchor_run`, neither of them a rare or made-of chip
- **WHEN** its chart page is opened
- **THEN** its Features include "Hardest 23s: Runs, Anchor Runs"
- **AND** it shows no Difficulty Spike

### Requirement: SKILLS-016 PIU Center's own picks are Core Skills
Each badge PIU Center picked for the chart (`top3:<badge>`, see PIUC-010) that is not already a rare, made-of or
Sustained chip MUST be a Core Skill, in PIU Center's order, except a middle-pad badge, a bracket or footswitch badge the
chart's arrows do not bear out (see SKILLS-019), and a `sustained` pick that fails SKILLS-013; a badge the hardest
stretch carries is not exempt, so it can show both inside that chip and as a pick of its own.

#### Scenario: a pick under the presence bar
- **GIVEN** PIU Center picked `anchor_run`, `drill` and `bracket_drill` for a D24, and its bracket rows are 5% of its rows
- **WHEN** its chips are judged
- **THEN** Bracket Drills is among its Core Skills

### Requirement: SKILLS-017 Features are what else the chart has
Every other badge on the chart that is not already one of its chips, nor carried by its hardest-stretch chip, MUST be
a Feature, ordered by how far its coverage stands above the folder's core cutoff, most first, then by badge key; a
whole-chart badge MUST order as standing 0 above. After them, a doubles chart MUST show **Mid-6 Doubles** and then
**Mid-4 Doubles** as Features when its middle-six or middle-four arrow share is at or above the folder's high cutoff
for it.

#### Scenario: a chart that lives in the middle
- **GIVEN** a D22 with 95.8% of its arrows on the middle six pads, above its folder's high cutoff of 93.7%
- **WHEN** its chart page is opened
- **THEN** its Features include Mid-6 Doubles

### Requirement: SKILLS-018 PIU Center's picks when nothing else is earned
A chart that earns no chip by any other rule MUST show up to three of PIU Center's picks for it, in PIU Center's
order, as Features.

#### Scenario: every pick refused
- **GIVEN** PIU Center's only pick for a D20 is `bracket_jump`, its bracket rows are 1.3% of its rows, and it earns nothing else
- **WHEN** its chart page is opened
- **THEN** its Features read Bracket Jumps

### Requirement: SKILLS-019 Badges the arrows must bear out
A badge on the chart or picked for it MUST NOT become a chip under any rule but SKILLS-018 unless the chart's own
arrows bear it out as the table says, a chart with no banked share keeping the badge.

| Badges | Kept only when |
|---|---|
| `bracket`, `bracket_run`, `bracket_drill`, `bracket_jump`, `bracket_twist`, `staggered_bracket` | at least 3% of the chart's rows are brackets (`bracket_row_share`) |
| `footswitch`, `hold_footswitch`, `hold_footslide` | at least 5% of the chart's rows repeat the single pad of the row before (`repeated_panel_share`); not checked for the hardest-stretch chip |

#### Scenario: a chart that barely brackets
- **GIVEN** a D20 that earns other chips carries `bracket_jump` on most of its segments, with 1.3% of its rows brackets
- **WHEN** its chips are judged
- **THEN** Bracket Jumps is not among its Core Skills or Features

### Requirement: SKILLS-020 How each chip reads
Each chip MUST read, show its number and take its family as the table says, in the page's language; the number a badge
chip may show MUST appear only on a tier list's cards while its Show Skill Metric switch is on (see TIERS-012), and,
unless it's 0%, on the Features of Chart Details' `Stats` tab (see CSTATS-019).

| Chip | Reads | Number | Family |
|---|---|---|---|
| width | Quarter Double, Half-Double or Wide | none | Doubles Tech |
| twist | Twist-heavy or Twistless | none | Twist-heavy Twists; Twistless Stamina/Runs |
| speed | Very Fast or Very Slow | none | the Speed colors (see THEME-015) |
| hold | Hold-heavy or Few Holds | none | Hold-heavy Tech; Few Holds Stamina/Runs |
| Longest run | "Longest run: {N}s", N the run rounded to whole seconds | in the text | Stamina/Runs |
| a rare badge | "✦ " and the badge's name | its coverage, rounded to a whole percent | the badge's |
| any other badge | the badge's name | its coverage, rounded to a whole percent, 0% for a pick it has none of; none for a whole-chart badge or a SKILLS-018 pick | the badge's |
| Difficulty Spike | "Difficulty Spike" | the signed amount, always | its own (see THEME-016) |
| hardest stretch | "Hardest {N}s:" and its badges' names, joined by ", " | in the text | none; each badge name its own family |

#### Scenario: coverage on a card
- **GIVEN** a chart's Core Skills include Doublesteps at a coverage of 0.42, and a visitor turns Show Skill Metric on
- **WHEN** its tier list card is shown
- **THEN** the chip reads "Doublesteps 42%"

### Requirement: SKILLS-021 The chart page and Chart Details name the Speed band
The chart page and the Stats tab of Chart Details MUST show the chart's Speed band from the mix's Speed tier list (see
SPEED-003) in place of its speed chip: Very Slow and Very Fast first among its Core Skills, and Slow, Mid Tempo and Fast
last among its Features. Where the mix has no Speed tier list of its own, or the list does not hold the chart, its speed
chip MUST stay as SKILLS-008 earned it.

#### Scenario: a middle band
- **GIVEN** a chart in its folder's Fast Speed band, with Half-Double and Twist-heavy as its Core Skills
- **WHEN** its chart page is opened
- **THEN** its Core Skills read Half-Double, Twist-heavy
- **AND** its Features end with Fast

### Requirement: SKILLS-022 A badge's display name
Every surface that names a PIU Center badge MUST name it as the table says, and a badge the table does not hold MUST be
named by its key with each underscore read as a space and each word's first letter capitalized, its hyphens kept. The
chips of this spec MUST show the name in the page's language where its catalogue translates it (see LANG-011).

| Key | Name | Key | Name |
|---|---|---|---|
| `run` | Runs | `twist_far` | Far Twists |
| `anchor_run` | Anchor Runs | `mid6_doubles` | Mid-6 Doubles |
| `run_without_twists` | Runs Without Twists | `mid4_doubles` | Mid-4 Doubles |
| `drill` | Drills | `sustained` | Sustained |
| `jump` | Jumps | `bursty` | Bursty |
| `jack` | Jacks | `footswitch` | Footswitches |
| `bracket` | Brackets | `hold_footswitch` | Hold Footswitches |
| `staggered_bracket` | Staggered Brackets | `hold_footslide` | Hold Footslides |
| `bracket_run` | Bracket Runs | `5-stair` | 5-Stairs |
| `bracket_drill` | Bracket Drills | `10-stair` | 10-Stairs |
| `bracket_jump` | Bracket Jumps | `yog_walk` | Yog Walks |
| `bracket_twist` | Bracket Twists | `cross-pad_transition` | Cross-pad Transitions |
| `twists` | Twists | `co-op_pad_transition` | Co-op Pad Transitions |
| `twist_90` | Twist 90 | `split` | Splits |
| `twist_over90` | Over-90 Twists | `hands` | Hands |
| `twist_close` | Close Twists | `doublestep` | Doublesteps |
| | | `side3_singles` | Side-3 Singles |

#### Scenario: a badge PIU Center adds later
- **GIVEN** PIU Center's analysis names a badge `quad_anchor_stomp`
- **WHEN** a page names it
- **THEN** it reads "Quad Anchor Stomp"

### Requirement: SKILLS-023 A badge's family
Each named badge MUST belong to exactly one of five families, the same on every mix, and a badge the table does not
hold MUST belong to none.

| Family | Badges |
|---|---|
| Brackets | `bracket`, `staggered_bracket`, `bracket_run`, `bracket_drill`, `bracket_jump`, `bracket_twist` |
| Twists | `twists`, `twist_90`, `twist_over90`, `twist_close`, `twist_far`, `side3_singles` |
| Stamina/Runs | `run`, `anchor_run`, `run_without_twists`, `drill`, `sustained`, `bursty` |
| Tech | `jack`, `jump`, `footswitch`, `hold_footswitch`, `hold_footslide`, `5-stair`, `hands`, `doublestep` |
| Doubles Tech | `10-stair`, `mid4_doubles`, `mid6_doubles`, `split`, `yog_walk`, `cross-pad_transition`, `co-op_pad_transition` |

#### Scenario: a footswitch chip
- **GIVEN** a chart's Core Skills include Footswitches
- **WHEN** its chips are shown
- **THEN** the chip wears the Tech family
