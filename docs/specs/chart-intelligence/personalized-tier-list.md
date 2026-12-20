---
prefix: PERSTL
---
# Personalized - a folder ranked against players like you

## Purpose

On the tier list page a signed-in player can switch a folder from the community's list to their own: Personalized ranks
the folder by Score Difficulty from what players like them actually score on each chart, or by PUMBILITY from what those
players keep in their top 50. The community lists are read over everyone (see CTIER-001); the personalized list is read
over the player's peers alone, so a chart can sit easier or harder here than the community puts it, and for Score
Difficulty the Personalized Breakdown shows which charts moved and why (see PERSBRK-012). The page says how many players
the list was ranked against, greys Personalized out when too few of them have played the folder, and can print a
projected score on every card. This spec owns what a player is projected to score on a chart, which the PUMBILITY page
and the March of Murlocs Planner (see MOMPLAN-005) read too. The tier list page itself, its tier names, the PUMBILITY
tier list and who a player's PUMBILITY peers are have their own specs. Players from the official PIU site's PUMBILITY
rankings can be peers, read only through the official mirror's weekly import; how the official site behaves is not
described here.

## Requirements

### Requirement: PERSTL-001 Personalized is offered to a signed-in player on a folder it can rank
The tier list page MUST offer the Personalized view - a button beside Community, My Scores and Speed, and an entry in
the View select on a narrow screen - only to a signed-in player, on a folder that is not a CoOp folder, of a mix with
PUMBILITY: Phoenix, Phoenix 2, Rise and Rise Arcade; everywhere else it MUST NOT be shown, and a remembered
Personalized view MUST show the community's list instead.

| The viewer and folder | Personalized |
|---|---|
| signed in, a Singles or Doubles folder, a mix with PUMBILITY | offered |
| not signed in | not shown |
| a CoOp folder | not shown |
| a mix with legacy scoring | not shown |

#### Scenario: a CoOp folder
- **GIVEN** PlayerOne is signed in on Phoenix 2, with Personalized remembered as their view
- **WHEN** they open `/TierLists/CoOp/2`
- **THEN** no Personalized button is shown
- **AND** the folder is ranked as Community

### Requirement: PERSTL-002 Personalized ranks by PUMBILITY or Score Difficulty
Under Personalized, Ranked by MUST offer only PUMBILITY and Score Difficulty, in that order, and a list the view does
not offer - Pass Difficulty, Chabala or PG carried over from Community, remembered, or in the address - MUST give way to
PUMBILITY, as TIERS-005 says of a view's first option. Score Difficulty MUST rank the folder from the player's
projected scores (see PERSTL-003); PUMBILITY MUST rank it from how many of the player's peers keep each chart in their
top 50 (see PMBTL-010).

#### Scenario: Pass Difficulty carried into Personalized
- **GIVEN** PlayerOne is on Community ranked by Pass Difficulty, on Doubles 21 of Phoenix 2
- **WHEN** they press Personalized
- **THEN** Ranked by reads PUMBILITY
- **AND** the address reads `/TierLists/Double/21?TierListType=PUMBILITY`

### Requirement: PERSTL-003 Personalized Score Difficulty is the projection alone, banded across the folder
Personalized Score Difficulty MUST be built from the player's projected score on each chart of the folder (see
PERSTL-009) and from nothing else: no community list stands in for a chart. A projected score of 0 MUST count as no
projection. When fewer than 3 of the folder's charts have a projection, every chart MUST be Not Rated. Otherwise the
projected charts MUST be cut into tiers as TIERS-007 cuts a spread of values, a higher projection reading easier, and
every chart without one MUST be Not Rated.

#### Scenario: four projected charts
- **GIVEN** PlayerOne's projected scores on a D20 folder are 990,000, 970,000, 950,000 and 930,000, and a fifth D20 has none
- **WHEN** they open the folder as Personalized ranked by Score Difficulty
- **THEN** the tiers read:

| Projected score | Tier |
|---|---|
| 990,000 | Very Easy |
| 970,000 | Medium |
| 950,000 | Medium |
| 930,000 | Very Hard |
| none | Not Rated |

#### Scenario: too few projected charts
- **GIVEN** only two charts of PlayerTwo's S18 folder have a projected score
- **WHEN** they open the folder as Personalized ranked by Score Difficulty
- **THEN** every chart in the folder is Not Rated

### Requirement: PERSTL-004 Too few peers greys Personalized out
When the personalized Score Difficulty list is worked out for a folder and fewer than 3 players' scores stand behind
its projections - the count PERSTL-005 prints - the Personalized button MUST be disabled with the title "Not enough
players in range to provide results", and its View entry disabled, and a player on the Personalized view MUST be moved
to Community, which is remembered as their view. The button MUST stay disabled until the player changes the folder or
the list, or opens the page again. The personalized PUMBILITY list MUST NOT grey the button.

#### Scenario: a folder nobody near you has played
- **GIVEN** two players' scores stand behind PlayerThree's projections on the S26 folder
- **WHEN** PlayerThree opens the S26 folder as Personalized ranked by Score Difficulty
- **THEN** the folder is shown as Community
- **AND** Personalized is disabled with the title "Not enough players in range to provide results"

#### Scenario: a new folder lights it again
- **GIVEN** Personalized is disabled on PlayerThree's S26 folder
- **WHEN** they pick the S24 folder
- **THEN** Personalized can be pressed again

### Requirement: PERSTL-005 The line that says who the list was ranked against
While a personalized list is in view - the Personalized view, or a personalized reading on My Scores or Speed (see
PERSTL-007) - the page MUST print, under its controls, the line the table gives, with the count of players behind the
list, and MUST print no such line when that count is 0. Under Phoenix 2's PUMBILITY rules the window is printed as
500 and 250.

| Mix | List | The line | The count |
|---|---|---|---|
| a mix on Phoenix 2's PUMBILITY rules (Phoenix 2, Rise, Rise Arcade) | either | "Ranked against {0} PUMBILITY peers whose pool sits within {1} below and {2} above yours" | on Score Difficulty, the peers whose scores stand behind at least one projection in the folder; on PUMBILITY, the peers the PUMBILITY tier list counts (see PMBTL-011) |
| Phoenix | PUMBILITY | "Ranked against {0} players on your difficulty title level" | the players the PUMBILITY tier list counts (see PMBTL-012) |
| Phoenix | Score Difficulty | "Ranked against {0} players of similar competitive level" | the peers whose scores stand behind at least one projection in the folder |

#### Scenario: a Phoenix Score list
- **GIVEN** 41 players' scores stand behind PlayerFour's projections on the Phoenix D21 folder
- **WHEN** PlayerFour opens it as Personalized ranked by Score Difficulty
- **THEN** the page reads "Ranked against 41 players of similar competitive level"

### Requirement: PERSTL-006 How is this personalized? leads to the Personalized Breakdown
On the Personalized view ranked by Score Difficulty, beside the line PERSTL-005 prints, the page MUST show a help
button titled "How is this personalized?" that opens the Personalized Breakdown for the same folder (see
PERSBRK-001); it MUST NOT be shown under PUMBILITY, nor on a personalized reading on My Scores or Speed.

#### Scenario: no button under PUMBILITY
- **GIVEN** PlayerFour is on Personalized ranked by Score Difficulty, and the button is shown
- **WHEN** they change Ranked by to PUMBILITY
- **THEN** no "How is this personalized?" button is shown

### Requirement: PERSTL-007 My Scores and Speed can show a personalized reading
On My Scores and Speed, where the picked list marks each card instead of sectioning the folder, Shown Difficulty MUST
offer "Personalized PUMBILITY" and "Personalized Score" to a player PERSTL-001 offers Personalized to; picking one MUST
mark each card with its tier on that personalized list, and picking any other entry MUST mark it from the community's
list. Too few peers (PERSTL-004) MUST NOT change what the cards are marked with here.

#### Scenario: a personalized reading on My Scores
- **GIVEN** PlayerOne's D20 projections place a D20 at Hard, where the community's Score Difficulty places it at Medium
- **WHEN** they pick Personalized Score under Shown Difficulty on My Scores
- **THEN** that D20's card is marked Hard

### Requirement: PERSTL-008 The view and the reading are remembered
The page MUST remember the Personalized view and a personalized reading on Shown Difficulty as TIERS-025 says, and
MUST work the folder's list out again whenever a change of view moves between a personalized list and the community's.

#### Scenario: Personalized survives a reload
- **GIVEN** PlayerOne picked Personalized on the D20 folder
- **WHEN** they open the tier list page again the next day
- **THEN** the folder opens as Personalized

### Requirement: PERSTL-009 What a player is projected to score on a chart
A player's projected score on a chart MUST be read from the scores their peers hold on it, on the mix in view only, as
the table says, and a chart too few peers have scored MUST have no projected score: no opinion, never a number. A
peer's score is their passing best on the chart; the player MUST never be one of their own peers, so their own scores
never count. Which rung of the peers' scores is read, and how wide the Phoenix band is, are the caller's (PERSTL-012).

| The mix plays by | Its peers | Each peer score counts | A chart needs |
|---|---|---|---|
| Phoenix's PUMBILITY rules (Phoenix) | the competitive band around the player (PERSTL-010) | less the more its owner has grown since setting it (PERSTL-010) | one peer's score |
| Phoenix 2's PUMBILITY rules (Phoenix 2, Rise, Rise Arcade) | the player's PUMBILITY peers on the chart type (PERSTL-011) | in full | five peers' scores |

#### Scenario: the player is not their own peer
- **GIVEN** PlayerOne holds 999,000 on a Phoenix S21, and three players in their band hold 940,000, 950,000 and 960,000 on it, none of whom has grown since
- **WHEN** PlayerOne's S21 projection is read at the median
- **THEN** it is 950,000

#### Scenario: four peers on a Phoenix 2 chart
- **GIVEN** four of PlayerOne's PUMBILITY peers hold a pass on a Phoenix 2 D22
- **WHEN** PlayerOne's D22 projection is read for the tier list
- **THEN** the D22 has no projected score

### Requirement: PERSTL-010 On Phoenix, the competitive band and the growth discount
Under Phoenix's PUMBILITY rules a player's peers on a chart type MUST be the other players with a row of ratings on the
mix whose competitive level for the type - Singles for a single, Doubles for a double (see RATING-008) - lies within the
caller's width either way of the player's own, both ends included and nothing rounded; a player whose own level for the
type is 1 or less MUST have no peers. Each peer score MUST count at a weight of e^(−growth), growth being how many
levels the peer's competitive level for the type now stands above the level they held when they set it, and never
below 0; the level they held MUST be read from their rating history as the table says, Singles for a single and Doubles
otherwise.

| The peer's score | The level they held when they set it |
|---|---|
| no date, or the peer has no rating history | their level now, so the score counts in full |
| dated on or after a history row | the level on the latest history row on or before its date |
| dated before every history row | the level on their earliest history row |
| the level found is 1 or less | their level now |

#### Scenario: a peer who has grown
- **GIVEN** PlayerOne's band holds three scores on a Phoenix D21 - 940,000 and 960,000 from peers who have not moved, and 980,000 from a peer two levels higher now than when they set it
- **WHEN** PlayerOne's D21 projection is read at the median
- **THEN** it is 951,353

### Requirement: PERSTL-011 On Phoenix 2's rules, PUMBILITY peers and the board players among them
Under Phoenix 2's PUMBILITY rules a player's peers on a chart type MUST be their PUMBILITY peers as PMBPLAY-007 defines
them, the official board players among them; a projection on the tier list MUST be drawn around the player's settled
pool of the type and MUST find no peers until that pool holds 50 charts - only the PUMBILITY page places a shorter pool
by its finish. A board player's scores MUST be read from the official mirror's latest sealed week as the table says.

| From the official mirror | In the projection |
|---|---|
| a board player PMBPLAY-007 counts among the peers, read inside the window (see RANKINGS-020) | one peer, also counted by PERSTL-005 when their scores stand behind a projection |
| the board player's highest official score on a chart, across every row they own (see RANKINGS-020) | one peer score at full weight |
| a mix with no sealed week, or no board for the type | no board players; account peers alone |

#### Scenario: a short pool on the tier list
- **GIVEN** PlayerFive holds passes on 30 doubles at level 10 or above on Phoenix 2
- **WHEN** they open the D20 folder as Personalized ranked by Score Difficulty
- **THEN** no chart has a projected score
- **AND** Personalized is disabled with the title "Not enough players in range to provide results"

### Requirement: PERSTL-012 The rung a projection is read at
A projected score MUST be the peers' scores read at a rung by a weighted quantile: the scores ordered from lowest, each
at its weight, each placed at (the weight up to and including it, less half its own) divided by the total weight; a rung
at or below the first place reads the lowest score, one at or above the last place the highest, and one between two
places the straight line between their scores; the result is rounded to a whole point, a half to the even point. Each
caller MUST read the rung and band the table gives.

| Caller | Rung | Phoenix band | Under Phoenix 2's rules |
|---|---|---|---|
| Personalized Score Difficulty and Show Projected Score | the median | 0.5 either way | five peers' scores per chart, always |
| the PUMBILITY page | the `Energy` rung (see PMBPLAY-014) | 1.0 either way (see PMBPLAY-008) | a short pool placed by its finish (see PMBPLAY-007), and the five-score floor dropped when it leaves nothing (see PMBPLAY-011) |
| the March of Murlocs Planner | the median for `Great`, the 25th percentile for `Good` | 1.0 either way | five peers' scores per chart, always |

#### Scenario: an odd number of peers at full weight
- **GIVEN** five peers hold 930,000, 945,000, 960,000, 975,000 and 990,000 on a Phoenix 2 S23, all at full weight
- **WHEN** a player's S23 projection is read for the tier list
- **THEN** it is 960,000

### Requirement: PERSTL-013 Show Projected Score prints a projected score on each card
A signed-in player MUST find "Show Projected Score" among the Display switches of the tier list page's Filters, off by
default, disabled in the Compact density, and not shown on a CoOp folder or a mix with legacy scoring; it MUST be kept
with the page's other Display settings under `ChartSkills__Settings`. While it is on, each card in the Comfortable
density MUST print the player's projected score (PERSTL-009), read as PERSTL-012 gives for Show Projected Score, as the
table says, whatever the view or list; turning it on MUST fill the folder in view at once.

| The card | It prints |
|---|---|
| a chart with a projected score | "projected: {0}", the score with thousands grouped, as in "projected: 962,400" |
| a chart with none | "projected: no data" |
| a CoOp folder or a mix with legacy scoring, the switch left on | "projected: no data" |
| the Compact or Table density | nothing |

#### Scenario: a chart nobody near you has played
- **GIVEN** PlayerOne has Show Projected Score on, and no peer of theirs holds a pass on a Phoenix D24
- **WHEN** they open the D24 folder in the Comfortable density
- **THEN** that D24's card reads "projected: no data"

### Requirement: PERSTL-014 A personalized list and its projected scores are kept for up to six hours
A player's personalized list for a folder and list, and their projected scores for a folder, MUST each be worked out
once per player, mix and folder and kept as TIERS-026 keeps a folder's list: for up to six hours, dropped sooner once
nobody has read it for an hour; a new score of the player's own or of a peer's MUST change them only once the kept
answer is dropped.

#### Scenario: a new score waits for the kept list
- **GIVEN** PlayerOne's personalized D20 list was worked out 20 minutes ago
- **WHEN** a peer of theirs records a first pass on a D20 and PlayerOne reopens the folder
- **THEN** the list is the one worked out 20 minutes ago
