---
prefix: LIFECALC
claims:
  routes: [/LifeCalculator]
---
# Lifebar Calculator - what a miss costs and how combo earns it back

## Purpose

`/LifeCalculator` is a lifebar anyone can play: pick a level, press judgments, and watch life, the gain multiplier
and the overflow move. Around the bar it answers the questions players bring to it - how many misses they can afford
before they fail, how much clean combo each miss costs, where life settles when they keep breaking, and what a harder
level changes. Every figure on the page is computed from one lifebar model, set out here; the same model is what
PIU Scores reasons about life with when it judges why a run broke (see HISTORY-007). The model
was data-mined from older mixes, and the page says it is unconfirmed against Phoenix and Phoenix 2. The menus that
lead here, the theme, the language and how the page loads have their own specs.

## Requirements

### Requirement: LIFECALC-001 A level's lifebar: a visible bar of 1,000 and the overflow above it
The lifebar model MUST give every level from 1 to 29 a visible bar of 1,000 life and an overflow of 3 x level squared
above it, so that a full bar holds 1,000 + 3 x level squared. A run MUST open at 500 life with a gain multiplier of
0.10, at every level. Life MUST stay between 0 and the full bar, and the gain multiplier between 0 and 0.80; a run
fails when its life reaches 0.

| Level | Overflow | Full bar |
|---|---|---|
| 1 | 3 | 1,003 |
| 9 | 243 | 1,243 |
| 10 | 300 | 1,300 |
| 20 | 1,200 | 2,200 |
| 23 | 1,587 | 2,587 |
| 29 | 2,523 | 3,523 |

#### Scenario: a level 23 bar
- **GIVEN** a visitor's level is 23
- **WHEN** they press Fill to max
- **THEN** life reads 2,587
- **AND** the overflow reads +1,587

### Requirement: LIFECALC-002 What each judgment does to life and to the gain multiplier
Each judgment MUST change life and then the gain multiplier as the table says, life computed from the multiplier
as it stood before the judgment, each result kept inside the bounds of LIFECALC-001. A fraction of life MUST be
dropped, never rounded up: so a miss costs 270 at 1,000 life or more, 45 at 100 life, and less than a bad below 120
life, and a perfect pays 9 and a great 8 at the capped multiplier, and a perfect at the opening multiplier pays 1.

| Judgment | Life | Gain multiplier |
|---|---|---|
| Perfect | gains 12 x the multiplier | rises by 0.020 |
| Great | gains 10 x the multiplier | rises by 0.016 |
| Good | unchanged | unchanged |
| Bad | loses 50 | falls by 0.35 |
| Miss | loses a quarter of its life, counting no more than 1,000, plus 20 | falls by 0.70 |

#### Scenario: a miss from the opening
- **GIVEN** a run at 500 life with a gain multiplier of 0.10
- **WHEN** a Miss is pressed
- **THEN** life reads 355
- **AND** the gain multiplier reads 0.00

#### Scenario: a perfect straight after a miss
- **GIVEN** a run at 355 life whose gain multiplier is 0.00
- **WHEN** a Perfect is pressed
- **THEN** life still reads 355
- **AND** the gain multiplier reads 0.02

### Requirement: LIFECALC-003 The page is the same for everyone, on every mix
`/LifeCalculator` MUST be open to every visitor, signed in or not, and MUST show the same bar and the same figures
whatever the mix in view; the page, its chart included, wears the theme as every page does (see THEME-002,
THEME-003), and the judgment and lifebar colors stay the game's (see THEME-013). The page MUST be headed
"Life Calculator" under "Tools", with "What a miss actually costs you, and how much clean combo it takes to earn it
back." beneath, and once its live connection is up the tab MUST read "PIU Life Calculator". The judgment names on its
keys MUST read Perfect, Great, Good, Bad and Miss in every language.

#### Scenario: a Prime visitor
- **GIVEN** a visitor who is not signed in has Prime as the mix in view
- **WHEN** they open `/LifeCalculator`
- **THEN** the page shows a level 23 bar at 500 of 2,587 max, as it does on Phoenix 2

#### Scenario: the tab, before and after
- **GIVEN** a visitor has opened `/LifeCalculator` in English, and its tab reads "Life Calculator | PIU Scores"
- **WHEN** the live connection comes up
- **THEN** the tab reads "PIU Life Calculator"

### Requirement: LIFECALC-004 The calculator opens at song start on level 23
The calculator MUST open on level 23 with a run at song start - 500 life, a gain multiplier of 0.10 and a combo of 0 -
and the Notes per press at ×1. Each time the page opens it MUST start this way.

#### Scenario: opening the page
- **GIVEN** a visitor pressed judgments on the calculator earlier
- **WHEN** they open `/LifeCalculator` again
- **THEN** life reads 500 "of 2,587 max"
- **AND** the state reads "50% of the bar"

### Requirement: LIFECALC-005 Changing the level carries the run across
The Level slider MUST run from 1 to 29 in steps of 1, and the calculator MUST take a new level only when the slider is
released, the number beside it following the thumb while it is dragged. Choosing a level - on the slider or on a row
of the level ladder (see LIFECALC-015) - MUST keep the run's life, gain multiplier and combo exactly, life lowered to
the new full bar only where it is above it.

#### Scenario: dropping to level 1 on a full bar
- **GIVEN** a level 23 run at 2,587 life
- **WHEN** the visitor picks level 1 on the ladder
- **THEN** life reads 1,003
- **AND** the gain multiplier is what it was

#### Scenario: stepping the slider up and back
- **GIVEN** a level 23 run at 501 life with a gain multiplier of 0.12
- **WHEN** the slider is released at 24, 25, 26, then back down to 21, one level at a time
- **THEN** life still reads 501 and the gain multiplier 0.12

### Requirement: LIFECALC-006 The bar is drawn to scale in its two zones
The bar MUST be drawn to scale with the visible bar and the overflow side by side, captioned "Visible bar" 1,000 and
"Overflow" +3 x level squared, with life read out in whole numbers as "<life> of <full bar> max". It MUST carry the
marks and states the table gives. A press MUST animate: gaining, the visible bar fills before the overflow does, and
draining, the overflow empties first; the life number counts to its new value, landing on it straight away where the
browser asks for reduced motion.

| Mark or state | Where, or when |
|---|---|
| the "12%" mark | at 120 life |
| the "Song start" mark | at 500 life |
| the "Rainbow" mark | at 1,000 life, the visible bar's end |
| the red danger border | while life is above 0 and no more than 120 |
| the rainbow glow | while life is 1,000 or more |

#### Scenario: four misses from the opening
- **GIVEN** a level 23 run at song start
- **WHEN** a fourth Miss in a row is pressed
- **THEN** life reads 105
- **AND** the bar wears the red danger border

### Requirement: LIFECALC-007 The state beside the life number
Beside the life number the calculator MUST show one state, the first in the table that holds.

| When | The state reads |
|---|---|
| life is 0 | "Failed" |
| life is the full bar | "Overflow full" |
| life is above 1,000 | "Into overflow" |
| the next Miss would end the run - life of 26 or less | "One miss from out" |
| otherwise | "<n>% of the bar", life as a share of 1,000, rounded to the nearest whole number and a half to the even one |

#### Scenario: inside the red zone but not yet one miss from out
- **GIVEN** a run at 105 life, three misses from failing
- **WHEN** two more Misses are pressed
- **THEN** life reads 25
- **AND** the state reads "One miss from out"

### Requirement: LIFECALC-008 Judgment keys press one, 20 or 50 notes at a time
The calculator MUST offer Perfect, Great, Good, Bad and Miss keys and a "Notes per press" choice of ×1, ×20 and ×50. A
press MUST apply its judgment as many times as the choice says, and each key MUST show beforehand what the whole press
would do to life from the current state - "+n", "−n" or "0" - without changing the run. Above ×1 each key MUST also
carry the ×20 or ×50 it presses. A Bad or a Miss MUST set the combo to 0, and any other key MUST add the notes it
pressed to the combo.

#### Scenario: twenty bads from a full bar
- **GIVEN** a level 23 run at 2,587 life and Notes per press at ×20
- **WHEN** the Bad key is pressed
- **THEN** life reads 1,587
- **AND** the combo reads 0

### Requirement: LIFECALC-009 Reset to song start and Fill to max
"Reset to song start" MUST put the run back to 500 life, a gain multiplier of 0.10 and a combo of 0 at the current
level. "Fill to max" MUST set life to the full bar and MUST leave the gain multiplier and the combo as they were.

#### Scenario: filling after a miss
- **GIVEN** a level 23 run at 355 life whose gain multiplier is 0.00
- **WHEN** Fill to max is pressed
- **THEN** life reads 2,587
- **AND** the gain multiplier still reads 0.00

### Requirement: LIFECALC-010 Four readouts show what the cabinet hides
Beside the bar the calculator MUST show the four readouts in the table, from the run's current state.

| Readout | Value | Note under it |
|---|---|---|
| Combo | notes since the last Bad or Miss | "Multiplier is on the floor" when the combo is 0, otherwise "Notes since your last break" |
| Gain multiplier | the multiplier to two decimals, with a meter against 0.80 | at 0.80, "Capped — perfects pay +n" with what one Perfect would pay; otherwise "n more perfects to cap", the gap to 0.80 counted at 0.02 a Perfect, rounded up |
| A miss right now | what one Miss would do to life | "and n notes of multiplier", the multiplier counted at 0.02 a note, rounded up; "multiplier already gone" at 0 |
| Misses left | Misses in a row from here that end the run; "—" once it has failed | "Back to back, from here" |

#### Scenario: the opening readouts
- **GIVEN** a level 23 run at song start
- **WHEN** the page opens
- **THEN** A miss right now reads −145, "and 5 notes of multiplier"
- **AND** Misses left reads 7

### Requirement: LIFECALC-011 The Phoenix 2 note lights at a full overflow
Under the keys the calculator MUST say that Phoenix 2 runs an electric effect along the bar once the overflow is
completely full, and the note MUST light up only while life is the full bar.

#### Scenario: a miss from a full overflow
- **GIVEN** a level 23 run at 2,587 life, its Phoenix 2 note lit
- **WHEN** a Miss is pressed
- **THEN** the note is no longer lit
- **AND** the state reads "Into overflow"

### Requirement: LIFECALC-012 Where life settles, and the combo that holds a line
Where life settles for a judgment between breaks, a break judgment and a combo MUST be found by starting at the full
bar and playing that many of the judgment then one break, over and over, until life after the break has come out the
same as after the break before it 25 times in a row, or after 900 of them: it settles at 0 if the run fails on the way. The combo that holds a line
MUST be the smallest combo from 0 to 120 whose life settles above it; where none does, the line cannot be held at that
level.

#### Scenario: the cliff
- **GIVEN** a level 23 run breaking on a Miss after every 17 Perfects
- **WHEN** the page works out where its life settles
- **THEN** it settles at 0
- **AND** with 18 Perfects between Misses it settles above 0

### Requirement: LIFECALC-013 The survival budget
"Your survival budget" MUST show the four tiles in the table for the current level, each with its combo and unit -
"notes per miss" or "notes per bad" - where its life settles, and a meter of that against the visible bar. A tile
whose line cannot be held MUST show "—" and its own sentence in place of the combo. A note under the tiles MUST give
the first three tiles' combos on Greats in place of Perfects ("—" for one that cannot be held), and how many Misses
and how many Bads in a row end a run from 500 life and from the full bar.

| Tile | Line held | Between breaks | Break | Cannot be held says |
|---|---|---|---|---|
| Just stay alive | above 0 | Perfects | Miss | (always held) |
| Hold half the bar | above 500 | Perfects | Miss | "Impossible at level <n> — the overflow is thinner than one miss." |
| Hold the rainbow | 1,000 or more | Perfects | Miss | "Impossible at level <n> — the overflow is thinner than one miss." |
| Hold the rainbow, on bads | 1,000 or more | Perfects | Bad | "Impossible at level <n> — the overflow is thinner than one bad." |

| Where life settles | The tile reads |
|---|---|
| 1,000 or more | "Settles at a full bar — <life> life" |
| below 1,000 | "Settles at <life> life, <n>% of the bar", the share rounded as LIFECALC-007 rounds it |

#### Scenario: a level 3 budget
- **GIVEN** a visitor's level is 23
- **WHEN** they pick level 3 on the ladder
- **THEN** Just stay alive reads 18 notes per miss
- **AND** Hold the rainbow reads "—" and "Impossible at level 3 — the overflow is thinner than one miss."

### Requirement: LIFECALC-014 What the budget comes to at each level
The model MUST give the figures in the table. The combos that hold a line MUST be the same at every level where the
line can be held: only the full bar, and so the Misses and Bads a full bar can take, grows with the level.

| Figure | Value |
|---|---|
| Perfects between Misses to stay alive | 18, at every level |
| Perfects between Misses to hold half the bar | 38, at every level |
| Perfects between Misses to hold the rainbow | 47 from level 10; cannot be held below 10 |
| Perfects between Bads to hold the rainbow | 18 from level 5; cannot be held below 5 |
| Greats between Misses: stay alive, half the bar, the rainbow | 22, 47 and 56; the rainbow cannot be held below level 10 |
| Greats between Bads to hold the rainbow | 22 from level 5 |
| Misses in a row that end a run from 500 life | 7, at every level |
| Bads in a row that end a run from 500 life | 10, at every level |
| Misses and Bads in a row that end a run from a full bar | grow with the level: 10 and 21 at level 1, 15 and 52 at level 23, 19 and 71 at level 29 |
| Perfects that rebuild the multiplier from 0 to 0.80 | 40; Greats, 50 |

#### Scenario: how many misses a level 23 run can afford
- **GIVEN** the calculator is on level 23
- **WHEN** the visitor reads the note under the survival budget
- **THEN** it says 7 straight misses or 10 straight bads end the run from the opening 500 life
- **AND** it says 15 and 52 from a full bar

### Requirement: LIFECALC-015 The level ladder
"Level only buys you overflow" MUST list every level from 1 to 29, each as a bar of its visible part and its overflow,
drawn against level 29's full bar, with its full bar in whole numbers, the current level marked, and a key reading
"Visible bar — always 1000" and "Overflow — 3 x level squared". Pressing a row MUST choose that level (see
LIFECALC-005).

#### Scenario: picking a row
- **GIVEN** the calculator is on level 23
- **WHEN** the visitor presses the ladder's first row
- **THEN** the level reads 1
- **AND** the first row is marked as the current level

### Requirement: LIFECALC-016 Combo, priced: where life settles and how long a run survives
"Combo, priced" MUST draw four lines against the combo between breaks, from 0 to 70 - "Perfect combo, miss break",
"Great combo, miss break", "Perfect combo, bad break" and "Great combo, bad break" - for the current level, in one of
two views, "Where life settles" first. The two Miss lines MUST share the Miss color and the two Bad lines the Bad
color, the Great lines dashed. In How long you survive, a run MUST open with one break from the full bar, then repeat
the combo and a break, counting each note after that opening break; it never fails once the bar is back at full
before a break, or once life after a break comes out the same 10 times in a row.

| View | Each point | Also drawn |
|---|---|---|
| Where life settles | where life settles at that combo (see LIFECALC-012) | reference lines "Rainbow · 1000" and "Half bar · 500" |
| How long you survive | notes played before the run fails, from a full bar, at that combo | nothing; a combo whose run never fails has no point |

#### Scenario: the survive view at level 23
- **GIVEN** the calculator is on level 23
- **WHEN** the visitor chooses How long you survive
- **THEN** the "Perfect combo, miss break" line reads 14 notes at a combo of 0 and 414 at 17
- **AND** it has no point from a combo of 18 up

### Requirement: LIFECALC-017 Rules of thumb and how the bar works
"Rules of thumb" MUST show the six cards in the table, each figure the table names worked out for the current level, and "How the bar works" MUST
set out the Gain, Loss and multiplier figures of LIFECALC-002 with their formulas.

| Card | Its number | What it says from the model |
|---|---|---|
| The cliff, not a slope | the Perfects between Misses to stay alive | below that combo the run dies at every level; at it, life clings on at about 1% |
| A miss costs 40 notes | 40 | 40 Perfects or 50 Greats rebuild the multiplier to the cap |
| The rainbow is expensive | the Perfects between Misses to hold the rainbow, "—" below level 10 | that combo, the same on Greats, and the combo to stay alive |
| Bads are cheap, then they are not | 3× | a bad is a flat −50, a miss up to −270 |
| The intro is the danger zone | the Misses in a row that end a run from 500 life | that count, and the Misses a full bar at the current level can take |
| A good is a dead note | 0 | a Good gives no life and does not build the multiplier |

#### Scenario: the intro card at level 29
- **GIVEN** the calculator is on level 23
- **WHEN** the visitor picks level 29
- **THEN** the intro card says 7 straight misses kill you from the opening
- **AND** that a 29 gives you 19

### Requirement: LIFECALC-018 The page says where the model comes from
A "NX2 / Prime data-mine" chip in the header MUST be collapsed when the page opens and MUST, when pressed, show that
the formulas were data-mined from NX2 and Prime by Team Infinitesimal and have not been re-verified against Phoenix or
Phoenix 2; pressing it again MUST hide that. The foot of the page MUST name the same source, linking to Team
Infinitesimal's published lifebar code in a new tab, and say it is unconfirmed against Phoenix and Phoenix 2.

#### Scenario: opening the provenance chip
- **GIVEN** a visitor has just opened `/LifeCalculator`
- **WHEN** they press "NX2 / Prime data-mine"
- **THEN** the page says the formulas were data-mined from NX2 and Prime by Team Infinitesimal
