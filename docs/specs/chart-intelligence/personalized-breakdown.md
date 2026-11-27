---
prefix: PERSBRK
claims:
  routes: [/TierLists/{ChartTypeRoute}/{LevelRoute:int}/Breakdown]
---
# Personalized Breakdown - how your personalized list was built

## Purpose

A tier list folder's personalized Score Difficulty ranks the folder's charts by what players like you score on them,
and the Personalized Breakdown shows the working: which charts your list moves away from the community's and in which
direction, who your list was ranked against and how much of the folder they reached, where each chart sits on the
spread of projected scores the tiers were cut from, and how your own scores compare with what your peers score. It is
for a signed-in player on a mix with PUMBILITY; the tier list's Personalized view links to it (see PERSTL-006). How a
projected score is worked out belongs to the personalized tier list's own spec (see PERSTL-009), and the community's
tier lists to theirs (see CTIER-001); this spec says what the page does with them.

## Requirements

### Requirement: PERSBRK-001 Who the page answers, and for which folders
The page MUST answer only a signed-in player, for a Singles or Doubles folder on a mix in view with PUMBILITY, and MUST
handle every other request as the table says, checking the rows in order. The address's chart type MUST be read in any
letter case, a type the page does not know MUST read as Doubles, and a level outside 1 to 29 MUST read as 18.

| The request | What happens |
|---|---|
| the mix in view has no PUMBILITY | the visitor is sent to `/TierLists` (see CURMIX-007) |
| the address names the CoOp folder | the visitor is sent to that folder's tier list, `/TierLists/CoOp/{level}` |
| the visitor is not signed in | the page shows "Import your scores to light this folder up" with a `Login` button, which leads to sign-in, and an `Import Scores` button, which leads to `/UploadPhoenixScores`, and nothing else |
| a signed-in player, a Singles or Doubles folder | the breakdown for that folder on the mix in view |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in has Phoenix 2 as the mix in view
- **WHEN** they open `/TierLists/Double/22/Breakdown`
- **THEN** the page says "Import your scores to light this folder up"
- **AND** it offers `Login` and `Import Scores`

#### Scenario: a level the page does not read
- **GIVEN** PlayerOne is signed in with Phoenix as the mix in view
- **WHEN** they open `/TierLists/single/40/Breakdown`
- **THEN** the page shows the breakdown of the Singles 18 folder

### Requirement: PERSBRK-002 Only Score Difficulty is explained
The page MUST explain the personalized Score Difficulty list and no other. Its `Ranked by` control MUST offer
`Score Difficulty` alone, and any `Lens` value in the address, or none, MUST show the Score Difficulty breakdown.

#### Scenario: an old link to the Pass breakdown
- **GIVEN** PlayerOne is signed in with Phoenix as the mix in view
- **WHEN** they open `/TierLists/Double/20/Breakdown?Lens=Pass`
- **THEN** the page shows the Score Difficulty breakdown of the Doubles 20 folder
- **AND** `Ranked by` reads `Score Difficulty`

### Requirement: PERSBRK-003 The toolbar leads back and switches folders in place
The page MUST open with "← Back to Tier List", leading to the folder's tier list on Score Difficulty
(`/TierLists/{type}/{level}?TierListType=Score`), the `Personalized Breakdown` title, the tier lists' folder picker with
its ◄ and ► steps, and `Ranked by`. Choosing a Singles or Doubles folder MUST show that folder's breakdown without
leaving the page and set the address to `/TierLists/{type}/{level}/Breakdown?Lens=Score`, closing every expanded and
"show all" list; choosing a CoOp folder MUST open that folder's tier list instead. While a breakdown is being worked
out the folder picker and `Ranked by` MUST be disabled and the page MUST say "Compiling your personalized breakdown." in
place of the breakdown.

#### Scenario: the next folder
- **GIVEN** PlayerOne is reading the breakdown of the Doubles 20 folder
- **WHEN** they press ►
- **THEN** the page shows the Doubles 21 breakdown
- **AND** the address reads `/TierLists/Double/21/Breakdown?Lens=Score`

### Requirement: PERSBRK-004 A breakdown is kept for up to six hours
A player's breakdown of a folder on a mix MUST be worked out once and kept for up to six hours, and MUST be worked out
afresh on the next visit once an hour has passed in which nobody opened it; the page MUST say "Recalculated every few
hours" under its opening line (see PERSBRK-006).

#### Scenario: a breakdown opened often
- **GIVEN** PlayerOne's Doubles 20 breakdown was worked out two hours ago, they have opened it every half hour since, and a peer has since posted a score that would move a D20
- **WHEN** they open the Doubles 20 breakdown again
- **THEN** the tiers, the opening line and the figures are the ones worked out two hours ago

### Requirement: PERSBRK-005 Each chart has a community tier and a personalized tier
The breakdown MUST cover each chart of the folder's chart type at the folder's level on the mix in view, and give each
the two tiers the table names, in the tier names the tier lists use. The personalized tier MUST come from the
projection alone: the community's lists MUST carry no share of it, so a chart with no projection MUST be Not Rated on
the personalized side rather than taking the community's tier. A projected score of 0 MUST count as no projection, and
a folder where fewer than 3 charts have a projection MUST have no chart rated on the personalized side.

| Tier | What it is |
|---|---|
| community | the chart's tier on the community's Score Difficulty list for the mix in view (see CTIER-001, CTIER-005), the same list a visitor who is not signed in reads |
| personalized | the tier the chart's projected score - what the player's peers score on it - falls in among the folder's projected scores, as the player's personalized Score Difficulty list rates it (see PERSTL-003) |

#### Scenario: a chart nobody near the player has played
- **GIVEN** the community rates a D21 Hard, and none of PlayerOne's peers has a score on it
- **WHEN** PlayerOne opens the Doubles 21 breakdown
- **THEN** the D21 is Not Rated on the personalized side
- **AND** it is not counted as a chart that moved

#### Scenario: two projections are not enough
- **GIVEN** PlayerTwo's peers have scores on only 2 of the Singles 19 folder's charts
- **WHEN** PlayerTwo opens the Singles 19 breakdown
- **THEN** no chart of the folder is rated on the personalized side
- **AND** the opening line says the list moves 0 charts away from the community's

### Requirement: PERSBRK-006 The opening line counts what moved
The page MUST open its breakdown with "Your personalized list moves {moved} of {charts} charts away from the
community's." and, under it, "{n} harder for you · {n} easier for you · {n} match the community tier", followed by
" · {n} not enough data" only when that count is above 0, counting the folder's charts as the table says.

| Count | The charts it counts |
|---|---|
| harder for you | rated on both sides, the personalized tier harder than the community's |
| easier for you | rated on both sides, the personalized tier easier than the community's |
| moved | harder and easier together |
| not enough data | the charts with no projection |
| match the community tier | every other chart of the folder |

#### Scenario: a folder of twenty
- **GIVEN** the Doubles 22 folder holds 20 charts; PlayerOne's personalized list rates 3 harder and 2 easier than the community's, and 1 chart has no projection
- **WHEN** PlayerOne opens the Doubles 22 breakdown
- **THEN** the opening line reads "Your personalized list moves 5 of 20 charts away from the community's."
- **AND** under it "3 harder for you · 2 easier for you · 14 match the community tier · 1 not enough data"

### Requirement: PERSBRK-007 What your list is built from
Where at least 3 of the folder's charts have a projection, the "What your list is built from" section MUST show the
figures the table gives for the kind of peers the mix in view reads - the competitive band under Phoenix's PUMBILITY
rules, PUMBILITY peers under Phoenix 2's - each figure with its label and the line beneath it. Its `?` MUST open, on a
tap or on focus, "Nothing else votes. The community score lists are built from the same scores this reads, so blending
them in would count the same evidence twice." PUMBILITY figures on this page MUST be whole numbers.

| Peers | Figure | Value | Label | Line beneath |
|---|---|---|---|---|
| competitive band | players | how many players' scores reached a projection | `Players` | "who played these charts" |
| competitive band | level band | the player's competitive level for the folder's chart type, 0.5 either way, the low end no lower than 1, one decimal | `Level band` | "you sit at {level}" |
| PUMBILITY peers | peers | how many PUMBILITY peers the player has on the chart type | `PUMBILITY peers` | "pools within 500 below and 250 above yours, each a full pool of the type" |
| PUMBILITY peers | pool window | the player's pool of the chart type, 500 below (no lower than 0) to 250 above | `Pool window` | "your singles pool is {pool}" in a Singles folder, "your doubles pool is {pool}" in a Doubles one |
| either | coverage | the charts with a projection out of the folder's charts | `Charts covered` | "{n} have no peer score" |
| competitive band | stale weight | ▾ and the share the peers' evidence is discounted for peers who have outgrown their score, as a whole percentage | `Stale weight` | "discount for peers who outgrew the score" |

#### Scenario: a Phoenix 2 doubles folder
- **GIVEN** PlayerOne's Phoenix 2 doubles pool totals 17,609.59, they have 23 PUMBILITY peers on doubles, and 31 of the Doubles 23 folder's 40 charts have a projection
- **WHEN** PlayerOne opens the Doubles 23 breakdown
- **THEN** the figures read 23 `PUMBILITY peers`, a `Pool window` of "17,110 – 17,860" over "your doubles pool is 17,610", and `Charts covered` "31 / 40" over "9 have no peer score"
- **AND** no `Stale weight` is shown

#### Scenario: a Phoenix doubles folder
- **GIVEN** PlayerTwo's Phoenix doubles competitive level is 18.4, and the scores of 148 players reached a projection in the Doubles 18 folder
- **WHEN** PlayerTwo opens the Doubles 18 breakdown
- **THEN** the figures read 148 `Players` and a `Level band` of "17.9–18.9" over "you sit at 18.4"
- **AND** a `Stale weight` figure is shown

### Requirement: PERSBRK-008 A folder the projection cannot rank says why
Where fewer than 3 of the folder's charts have a projection, the "What your list is built from" section MUST show no
figures and say instead what the table gives.

| The case | What the section says |
|---|---|
| under Phoenix 2's PUMBILITY rules, the player's own pool of the chart type holds fewer than its 50 charts | "Singles: {held}/50 charts · Peer projections show once your singles pool has 50 charts." in a Singles folder, and the Doubles wording in a Doubles one |
| any other | "Silent — players at your level have only scored {n} of these charts. Your list currently matches the community's." |

#### Scenario: a short doubles pool
- **GIVEN** PlayerThree holds 29 Phoenix 2 doubles that count toward their pool
- **WHEN** they open a Phoenix 2 Doubles folder's breakdown
- **THEN** the section says "Doubles: 29/50 charts · Peer projections show once your doubles pool has 50 charts."

### Requirement: PERSBRK-009 The spread lists every projected chart, sorted as the player chose
Where at least one chart has a projection, the page MUST show "What players at your level score here", the spread: one row per
chart with a projection - its jacket and song name, the name dimmed when the player has no score on it - ordered by the
sort the menu beside the heading names, and MUST show no such section otherwise. The sort MUST be remembered for the
player under `Breakdown__SpreadSort` (see ACCOUNT-014), and a saved value that names neither sort MUST read as
`Projected`.

| Sort | Order, top first |
|---|---|
| `Projected`, the default | lowest projected score first |
| `My Scores` | the player's scored charts, lowest score first, then the charts they have no score on |

#### Scenario: sorting by your own scores
- **GIVEN** the spread holds Chart A, projected 900,000 with PlayerOne's 940,000, Chart B, projected 950,000 with PlayerOne's 930,000, and Chart C, projected 925,000 and not played
- **WHEN** PlayerOne picks `My Scores`
- **THEN** the rows read Chart B, Chart A, Chart C
- **AND** `My Scores` is still the sort on their next visit

### Requirement: PERSBRK-010 The spread draws the tiers behind the projected scores
The spread MUST lay every row on one axis of projected score with the tiers drawn behind it as labeled regions, cut
where the personalized list cuts them (see PERSTL-003): at the projections' mean and ½, 1 and 1½ standard deviations
either side, from "1+ Level Harder" at the low end to "1+ Level Easier" at the high, each region drawn only where it
falls on the axis. The axis MUST run as the table says, and a value past either end MUST be pinned to that end as an
arrow.

| The projections | The axis |
|---|---|
| all equal | one Medium region, every chart in its middle |
| otherwise, low end | the higher of: the lowest projection less 6% of the projections' range, and 2 standard deviations under the mean |
| otherwise, high end | the lower of: the highest projection plus 6% of the projections' range, and 2 standard deviations over the mean |

#### Scenario: one chart far under the rest
- **GIVEN** twenty of a folder's charts are projected between 930,000 and 985,000, and one more at 640,000
- **WHEN** PlayerOne opens the breakdown
- **THEN** the axis starts 2 standard deviations under the projections' mean, above 640,000
- **AND** the 640,000 chart's marker is pinned at the left end as an arrow

### Requirement: PERSBRK-011 The spread's markers and readouts
Each row MUST carry a projected-score marker colored by the tier region it falls in, hollow when the player has no score
on the chart, and, when they have one, a marker for their own score, in the Very Hard color when it is under the
projection and the Very Easy color otherwise (see THEME-009). Pointing at a marker MUST open its readout and moving away
MUST close it; a tap MUST hold it open until the next tap elsewhere. The first row, in the order shown, to reach each
letter grade (see PSCALC-002) MUST carry that grade's badge beside the marker of the field the rows are sorted by, an
unplayed chart starting no grade under `My Scores`. A legend under the spread MUST read "Projected Score", "You", "Not
played", "off the scale" and "hover or tap a marker", and a row's jacket or song name MUST open the chart details
dialog (see DETAILS-001).

| Readout | What it shows |
|---|---|
| projected | the song name, the projected score, its letter grade and its tier, and "off the scale" when it is pinned to an end |
| the player's own | the song name, "you {score}", its letter grade, and "off the scale" when it is pinned to an end |

#### Scenario: a tap holds a readout
- **GIVEN** PlayerOne's spread shows Chart A projected at 962,000 in the Medium region
- **WHEN** they tap Chart A's projected marker
- **THEN** a readout shows Chart A, 962,000, its letter grade and "Medium"
- **AND** it stays open until they tap somewhere else

### Requirement: PERSBRK-012 Charts that moved
"Charts that moved" MUST list the harder charts under "Harder for you" and the easier ones under "Easier for you", each
heading carrying its count and a group with no chart left out, each group ordered by how many tiers the chart moved,
most first, then by song name, and showing its first 8 with "Show all {n} charts" to show the rest and "Show fewer" to
go back. With nothing moved the section MUST say "Your list currently matches the community's on every rated chart."
Each row MUST show what the table says, and its jacket or song name MUST open the chart details dialog (see
DETAILS-001).

| Part of the row | What it shows |
|---|---|
| the chart | its jacket and song name |
| peers | "peers:" with the projected score and its letter grade |
| you | "you:" with the player's score and its letter grade, or "Not played" |
| the move | the community tier → the personalized tier, each in its difficulty color (see THEME-009) |

#### Scenario: a chart three tiers harder
- **GIVEN** the community rates a D24 Easy, PlayerOne's personalized list rates it Very Hard, peers score 921,500 on it and PlayerOne has 908,000
- **WHEN** PlayerOne opens the Doubles 24 breakdown
- **THEN** the D24 is listed under "Harder for you"
- **AND** its row reads "peers: 921,500", "you: 908,000" and "Easy → Very Hard"

### Requirement: PERSBRK-013 A moved chart opens to show what voted
Selecting a moved chart's row anywhere but its jacket or song name MUST open it to show what voted: "Players at your
level", "×1" and the projection's tier for the chart, then "=" and the personalized tier; the community MUST NOT be
listed among what voted. Selecting it again MUST close it.

#### Scenario: opening a moved row
- **GIVEN** the D24 is listed under "Harder for you", Easy → Very Hard
- **WHEN** PlayerOne selects the row
- **THEN** it reads "Players at your level ×1 Very Hard = Very Hard"

### Requirement: PERSBRK-014 The rest of the folder is accounted for
Under the moved charts the page MUST say "{n} charts match the community tier" and, when any chart has no projection,
"{n} have no projection — nobody near your level has scored them:" followed by their song names in alphabetical order,
the first 3 shown and "+{n} more" showing the rest, "Show fewer" hiding them again.

#### Scenario: five charts with no projection
- **GIVEN** five of the Singles 20 folder's charts have no projection
- **WHEN** PlayerOne opens the Singles 20 breakdown
- **THEN** the page names three of them, alphabetically first, and "+2 more"

### Requirement: PERSBRK-015 You against your level
"You against your level", marked "not an input", MUST compare the player's score on each chart that has a projection
with the projected score, the comparison changing no tier. Where the player has a score on at least one such chart it
MUST show a balance - how many charts they are above, under "above", and how many they are not, under "below" - the
sentence "Nobody is above the line on every chart — if you were, your level would climb and the line with it.", and a
`Chart` / `Behind / ahead` / `Gap` list, furthest behind first, each row the gap as a signed whole number drawn as a bar
from the middle, with the player's letter grade and the projection's.

#### Scenario: one ahead, two behind
- **GIVEN** PlayerOne scores 960,000 where peers score 950,000, 900,000 where peers score 930,000 and 880,000 where peers score 890,000
- **WHEN** PlayerOne opens the breakdown
- **THEN** the balance reads 1 above and 2 below
- **AND** the gap list's rows read −30,000, −10,000 and +10,000, in that order

### Requirement: PERSBRK-016 Not played yet
The page MUST list under "Not played yet", with the column `Projected Scores`, each chart that has a projection and no
score of the player's, highest projected score first, with the projected score and its letter grade; a chart's jacket or
song name, here and in the gap list, MUST open the chart details dialog (see DETAILS-001).

#### Scenario: two charts to try
- **GIVEN** PlayerTwo has no score on Chart A, projected 940,000, or Chart B, projected 965,000
- **WHEN** PlayerTwo opens the breakdown
- **THEN** "Not played yet" lists Chart B, then Chart A
