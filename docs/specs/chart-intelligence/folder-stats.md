---
prefix: FSTATS
---
# Folder Stats - where you stand in a tier list folder

## Purpose

Folder Stats is a signed-in player's drawer on a tier list. It says what the folder bar above the charts cannot: how
many of the folder's charts the player has at each grade, where their scores and their passes stand among similar
players, how well they score on each PIU Center badge the folder's charts carry, how many of the folder's To Do charts
they still have not passed, what the card borders mean and, on Phoenix, how far they are from the folder's titles. The
tier list itself, its folder level and its card borders belong to their own specs (see TIERS-001, FOLDER-007,
TIERS-015); a chart is put on or taken off the To Do list from its card or its details (see CHARTS-021, TIERS-016),
the To Do charts still to pass are listed on `/Charts` (see CHARTS-022), and the drawer only reads that list.

## Requirements

### Requirement: FSTATS-001 Folder Stats is a signed-in player's drawer on a tier list
Wherever a tier list shows a folder, a signed-in player MUST find a Folder Stats button, named "Folder Stats" by its
tooltip, in the bar directly above the charts at every width, and pressing it MUST open a drawer from the right
headed "Folder Stats" with a Close button, holding the sections below in this order, each shown only as the table
says. A visitor who is not signed in MUST NOT find the button, and MUST instead see the import card (see TIERS-019).

| Section | Shown |
|---|---|
| The lamp strip (FSTATS-002) | when the mix in view is scored the Phoenix way (see CATALOG-002) |
| Score in Folder (FSTATS-003) | as FSTATS-003 says |
| Passes in Folder (FSTATS-004) | as FSTATS-004 says |
| Your Skills in Folder (FSTATS-005) | when at least one badge has a row |
| The unpassed To Do line (FSTATS-006) | when at least one chart counts |
| The border legend (FSTATS-007) | always |
| Folder Levels (FSTATS-008) | on Phoenix |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open the D20 tier list
- **THEN** no Folder Stats button is shown
- **AND** the page says "Import your scores to light this folder up", with Login and Import Scores buttons

#### Scenario: a Phoenix 2 folder
- **GIVEN** PlayerOne is signed in and their mix in view is Phoenix 2
- **WHEN** they open Folder Stats on the S21 tier list
- **THEN** the drawer shows the lamp strip and the border legend
- **AND** it shows no Folder Levels section

### Requirement: FSTATS-002 The lamp strip counts the folder's charts at each lamp
The lamp strip MUST show Pass, a lamp for each letter grade the mix in view has from AA up (see PSCALC-002), and PG,
in the order the first table gives, each labelled in English in every language and reading its count over the number
of the folder's charts on the mix in view, as "count/total", with a meter filled to that share rounded to a whole
percent. A lamp whose count reaches the total MUST fill its meter in the success color. The counts MUST be read from
the player's records on the folder's charts as the table says; a broken record MUST count toward a grade lamp whose
grade its score reaches, so a grade lamp can read full on a folder that is not passed in full.

| Mix in view | Its lamps |
|---|---|
| Phoenix, Phoenix 2, Rise Arcade | Pass, AA, AA+, AAA, AAA+, S, S+, SS, SS+, SSS, SSS+, PG |
| Rise | Pass, AA, S, SS, SSS, PG |

| Lamp | Counts the folder's charts whose record |
|---|---|
| Pass | is not broken, with or without a score |
| a letter grade's | has a score at that letter grade or better on the mix in view, broken or not |
| PG | has a score of 1,000,000 |

#### Scenario: a broken AAA+ still lights the AA lamp
- **GIVEN** PlayerTwo's Phoenix D23 folder holds two charts, one passed at 985,000 and the other broken at 962,000
- **WHEN** they open Folder Stats on it
- **THEN** the Pass lamp reads 1/2
- **AND** the AA lamp reads 2/2, its meter full in the success color

#### Scenario: a Rise folder
- **GIVEN** PlayerTwo's Rise S18 folder holds two charts, passed at 972,000 and at 951,000
- **WHEN** they open Folder Stats on it
- **THEN** the lamps read Pass 2/2, AA 2/2, S 2/2, SS 1/2, SSS 0/2 and PG 0/2, and no others

### Requirement: FSTATS-003 Score in Folder is the player's average standing among their peers
Score in Folder MUST be the average of the standings of the player's scores on the folder's charts (see PEERS-007),
over the charts on which their score has a standing that at least one peer's pass makes measurable, printed as a
percentage with one decimal, its bar filled to the whole percent and both colored on the rarity scale (see THEME-006),
with the note "of {0} similar players in this folder" naming the number of the player's competitive peers for the
folder's chart type (see RATING-009). It MUST be shown only when the player has at least one competitive peer for that
type and at least one such standing.

#### Scenario: three measured passes
- **GIVEN** PlayerThree's standings on the three measured charts of their Phoenix S22 folder are 1, 0.5 and 0.75, and they have 40 competitive peers for singles
- **WHEN** they open Folder Stats on it
- **THEN** Score in Folder reads 75.0%, colored Gold
- **AND** its note reads "of 40 similar players in this folder"

### Requirement: FSTATS-004 Passes in Folder sets the player's pass count against similar players
Passes in Folder MUST compare the number of the folder's charts the player has a record on that is not broken with
the folder's pass counts, as the table says, printing the share of similar players at or below the player's count as
a whole percentage, its bar filled to the whole percent and both colored on the rarity scale (see THEME-006), with the
note "You: {0} · similar players average {1}", the average to one decimal. It MUST NOT be shown on a CoOp folder, or
when no similar player is counted.

| Part | What it is |
|---|---|
| The folder's pass counts | for each player with a record on a chart of the folder's chart type and level on the mix, the number of those records that are not broken, grouped by the player's competitive level for that type rounded to the nearest half level; a player with no record there, or with no ratings on the mix, is not counted |
| Where they come from | the last `process-scores-tier-list` run that found a record in the folder (see CTIER-008), which writes them for Phoenix, Phoenix 2 and Rise alone |
| The player's level | their Singles competitive level on a Singles folder, their Doubles competitive level otherwise (see RATING-008), as the page loaded it |
| Similar players | every counted player whose half-level group lies within 0.5 either way, inclusive, of the player's level |
| The share | the similar players whose count is at or below the player's, over all similar players; 100% when none passed more |
| The average | the similar players' counts, summed, over the number of similar players |

#### Scenario: a D20 folder
- **GIVEN** PlayerFour's Doubles competitive level is 20.3 and they have passed 10 of the Phoenix D20 folder's charts
- **AND** the counted players at the 20.0 group passed 5 each, two players, and at the 20.5 group one passed 10 and one 20, and three at the 22.0 group passed 57 each
- **WHEN** they open Folder Stats on it
- **THEN** Passes in Folder reads 75%
- **AND** its note reads "You: 10 · similar players average 10.0"

### Requirement: FSTATS-005 Your Skills in Folder rates the player on each badge
Under "Your Skills in Folder", the drawer MUST show one row for each PIU Center badge carried (see SKILLS-005) by at
least two of the folder's charts on the mix in view, each row naming the badge (see SKILLS-022), tinted by its family
(see SKILLS-023), with a bar and a whole percentage of the player's ability on it and "played/total" charts, as the
table says. The rows MUST be ordered weakest first, by ability × completion, then by the badge's display name,
ignoring letter case.

| Figure | How it is counted |
|---|---|
| A chart's weight | 1 for the whole-chart badges, otherwise the badge's coverage on the chart |
| Played | the badge's charts the player has a record with a score on, broken or not; a record without a score, as on a legacy mix (see CATALOG-002), is not played |
| Total | the folder's charts carrying the badge |
| Ability | over the played charts, the sum of weight × (score − 900,000, kept between 0 and 100,000), over the sum of weight × 100,000; 0 with nothing played |
| Completion | the played charts' weights over all the badge's charts' weights |

#### Scenario: two Twists charts
- **GIVEN** PlayerFive's Phoenix D22 folder holds two charts carrying Twists at the same coverage, which they scored 950,000 and 990,000, one of them broken
- **WHEN** they open Folder Stats on it
- **THEN** the Twists row reads 70% and 2/2

#### Scenario: a badge on one chart
- **GIVEN** only one of the D22 folder's charts carries Splits
- **WHEN** PlayerFive opens Folder Stats on it
- **THEN** no Splits row is shown

### Requirement: FSTATS-006 The unpassed To Do line counts To Do charts left broken
The drawer MUST say "You have {0} level {1} charts marked To Do that you haven't passed.", naming the folder's level,
when at least one of the folder's charts is on the player's To Do list (see CHARTS-021) and the player's record on it
is broken; a To Do chart the player has no record on MUST NOT be counted.

#### Scenario: three To Do charts
- **GIVEN** PlayerSix has three charts of their S24 folder on their To Do list: one broken, one passed and one never played
- **WHEN** they open Folder Stats on it
- **THEN** the drawer says "You have 1 level 24 charts marked To Do that you haven't passed."

### Requirement: FSTATS-007 The border legend names the card borders
The drawer MUST name the tier list's card borders (see TIERS-015) with a swatch each, "Passed" and "To Do", and
"Passed in other mixes" while the player's Show Passed in Other Mixes switch is on (see TIERS-012), as it is until
they turn it off.

#### Scenario: the switch turned off
- **GIVEN** PlayerSeven has turned Show Passed in Other Mixes off
- **WHEN** they open Folder Stats
- **THEN** the legend reads "Passed" and "To Do" alone

### Requirement: FSTATS-008 Folder Levels shows the folder's titles on Phoenix
On Phoenix, the drawer MUST end with a "Folder Levels" heading over a bar for each of the folder's titles, the titles
not yet earned first, as the table says: the folder titles of its level on a Singles or Doubles folder, and the CO-OP
titles on a CoOp folder. Every other mix MUST show no Folder Levels section.

| A title | Its bar |
|---|---|
| Not yet earned | its name, a bar filled to its progress (see TITLE-006) with the rating held over the rating it asks, and the charts it has left (see FSTATS-009) |
| Earned, with a paragon level (see TITLE-007) | its name and its paragon level, a bar toward the next paragon level reading the charts held there over the charts it asks, "to" and that level's name; "Completed" at PG |
| Earned, without a paragon level | no bar |

#### Scenario: a Phoenix 2 player
- **GIVEN** PlayerEight's mix in view is Phoenix 2
- **WHEN** they open Folder Stats on the D20 tier list
- **THEN** no Folder Levels heading is shown

### Requirement: FSTATS-009 How many charts a title has left
An unearned title's bar on Folder Levels MUST read "{0} (SSS+) - {1} (AA) Charts Remaining, {2} Charts Estimated for
You", each number the rating the title still asks divided by a rating per chart and rounded up, as the table says.

| Number | Rating per chart |
|---|---|
| SSS+ | the level's base rating (see TITLE-003) × 1.50; 2,000 × 1.50 on a CoOp folder |
| AA | the level's base rating; 2,000 on a CoOp folder |
| Estimated for You | the average of the base rating × the letter grade's modifier over the player's records on the folder that are passes with a score above 0, without its fraction; the base rating when there is none |

#### Scenario: three SSS+ passes on the 20s
- **GIVEN** PlayerNine's only Phoenix records on level-20 charts are three SSS+ passes, all on the D20 folder, so `Advanced Lv. 1` holds 2,925 of its 13,000
- **WHEN** they open Folder Stats on the D20 tier list
- **THEN** the `Advanced Lv. 1` bar reads "11 (SSS+) - 16 (AA) Charts Remaining, 11 Charts Estimated for You"

### Requirement: FSTATS-010 When the drawer's figures are worked out
The lamp strip, Score in Folder, Passes in Folder, Your Skills in Folder and the charts estimated for the player MUST
be worked out again from the player's records each time the tier list loads a folder - on opening the page, on a change
of folder, of what the list is ranked by or of its shown difficulty, and on a change of view that changes which list is
read, such as from the community list to the personalized one - and after the player records a score from a chart's
details on the page, which reads their records afresh, the peers' side of Score in Folder being as fresh as PEERS-010
and RATING-009 keep it; a change of view that only regroups the same list MUST NOT change them. The unpassed To Do
line MUST follow a chart put on or taken off the To Do list on the page at once. The Folder Levels bars and the
competitive levels FSTATS-004 reads MUST stay as the page loaded them until it is opened again.

#### Scenario: recording from a chart's details
- **GIVEN** PlayerTen's Pass lamp on their S20 folder reads 4/9
- **WHEN** they record a pass on a fifth chart from its details on the page
- **THEN** the Pass lamp reads 5/9
