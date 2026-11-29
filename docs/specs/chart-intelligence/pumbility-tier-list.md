---
prefix: PMBTL
claims:
  jobs: [process-pumbility-tier-list]
---
# PUMBILITY tier lists - which charts players keep in their top 50

## Purpose

The PUMBILITY tier list is the PUMBILITY choice under Ranked by and Shown Difficulty on the tier list page (see
TIERS-005): it ranks a folder's charts by how many players keep each one in their top 50 of the folder's chart type, so
its tiers say what a chart is worth to a player's PUMBILITY rather than how hard it is. The other lists - Pass
Difficulty, Score Difficulty, PG and Chabala - rank how hard a chart is to pass or to score (see CTIER-001); the page,
its views and its folders are the Tier Lists spec's. This spec owns the PUMBILITY tier list's seven tier names, from
`Staple` to `Poor`, and the banding that puts a chart in one of them, which the PUMBILITY Play page's prevalence (see
PMBPLAY-016) and Suggested Charts (see SUGGEST-019, SUGGEST-020) read too. A nightly job, `process-pumbility-tier-list`,
counts every player's full pools for each mix with PUMBILITY; anyone may read the community list, and a signed-in player
may read it against their own peers. Which charts make up a player's pools, what a chart is worth, who a player's
PUMBILITY peers are and the colors the tiers wear are other specs' rules, cited where they are relied on.

## Requirements

### Requirement: PMBTL-001 Where PUMBILITY is offered
PUMBILITY MUST be offered in the selects of TIERS-005 - first under the Community view's Ranked by and under Shown
Difficulty, and first of the two under the Personalized view's - on every folder but a CoOp folder of every mix with
PUMBILITY: Phoenix, Phoenix 2, Rise and Rise Arcade. On a CoOp folder and on a mix without PUMBILITY it MUST NOT be
offered, and a page that would show it there falls to Pass Difficulty as TIERS-005 says.

#### Scenario: a CoOp folder
- **GIVEN** a visitor is reading the Phoenix 2 PUMBILITY tier list for S20
- **WHEN** they pick a CoOp folder
- **THEN** the folder opens on Pass Difficulty
- **AND** Ranked by does not list PUMBILITY

### Requirement: PMBTL-002 The pools a PUMBILITY tier list counts
A PUMBILITY tier list MUST count, for each player and for each of the mix's two pool types - Singles, and the type
that fills the mix's Doubles folder (Half-Double on Rise) - the player's pool of that type: their fifty
highest-valued bests of that type at any level, valued by the mix's own PUMBILITY formula (see PMBCALC-001) with a
best that has no plate valued as a Rough Game, and counting only bests worth more than 0 (see PMBCALC-004). A player
with fewer than fifty such bests of a type MUST have no pool of that type and MUST NOT be counted on that type's
lists. A list MUST be counted from its own mix's scores only, never from another mix's.

#### Scenario: a short pool is not counted
- **GIVEN** PlayerOne holds 49 Phoenix 2 doubles worth more than 0, and PlayerTwo holds 50
- **WHEN** `process-pumbility-tier-list` rebuilds Phoenix 2
- **THEN** PlayerTwo's doubles pool is counted on the doubles lists
- **AND** PlayerOne's is not

#### Scenario: only the fifty best count
- **GIVEN** PlayerThree holds 60 Phoenix singles at level 20, each worth more than 0
- **WHEN** the Phoenix lists are rebuilt
- **THEN** their fifty most valuable singles are each counted once in S20
- **AND** their other ten are counted nowhere

### Requirement: PMBTL-003 A chart's count is the pools that hold it
On a PUMBILITY tier list read for a group of players, each chart of the folder MUST be counted once for every pool of
the folder's type, among that group's, that holds it, with no denominator; the charts MUST then be put into tiers by
those counts (see PMBTL-004), one folder at a time.

#### Scenario: a chart everyone keeps
- **GIVEN** eight players hold full Phoenix singles pools, all eight keep one S20 in theirs, and one of them also keeps a second S20
- **WHEN** the community S20 list is built
- **THEN** the first S20 is counted 8 times and the second once
- **AND** the first sits in a better tier than the second

### Requirement: PMBTL-004 The seven PUMBILITY tiers and the banding that fills them
The PUMBILITY tier list's tiers MUST be the seven in the table, best first, plus "Not in anyone's PUMBILITY" for a
chart no counted pool holds; on the page they take the places of the tier scale's seven tiers, `Staple` that of
"1+ Level Easier" and `Poor` that of "1+ Level Harder" (see TIERS-006). Each chart held by at least one pool MUST be
placed by the natural log of one plus its count, against the mean (μ) and the population standard deviation (σ) of
that value over the folder's charts held by at least one pool; a chart no pool holds MUST NOT move the mean or the
deviation. Each tier MUST include its lower bound. When every held chart has the same count, every one of them MUST be
`Staple`.

| Tier | log(1 + count) |
|---|---|
| `Staple` | μ + 1.5σ or above |
| `Strong` | from μ + σ, below μ + 1.5σ |
| `Solid` | from μ + 0.5σ, below μ + σ |
| `Average` | from μ − 0.5σ, below μ + 0.5σ |
| `Modest` | from μ − σ, below μ − 0.5σ |
| `Slim` | from μ − 1.5σ, below μ − σ |
| `Poor` | below μ − 1.5σ |
| "Not in anyone's PUMBILITY" | a count of 0 |

#### Scenario: one chart far ahead
- **GIVEN** a folder's counts are 99, 1, 1 and 0
- **WHEN** the folder is banded
- **THEN** the chart counted 99 times is `Strong`
- **AND** the two held by one pool each are `Modest`
- **AND** the chart no pool holds is "Not in anyone's PUMBILITY"

#### Scenario: two equal charts
- **GIVEN** only two of an S22 folder's charts are held, once each
- **WHEN** the folder is banded
- **THEN** both are `Staple`

### Requirement: PMBTL-005 A PUMBILITY tier list prints no pool counts
A PUMBILITY tier list MUST name and color its sections and mark its cards as TIERS-006 and TIERS-014 say, and MUST NOT
print, on a card, a row or a section, how many pools hold a chart.

#### Scenario: marking cards on My Scores
- **GIVEN** PlayerFour views My Scores with Shown Difficulty on PUMBILITY, and a D20 of the folder is held by 31 pools
- **WHEN** the folder renders
- **THEN** that D20's card names its tier, such as `Solid`
- **AND** the card prints no count of the pools that hold it

### Requirement: PMBTL-006 The groups each mix's lists are written for
Each rebuild of a mix MUST write, for each folder of each pool type from level 10 up, a list for every group in the
table whose pools hold at least one of the folder's charts, and MUST write no list for a group whose pools hold none
of them. A group MUST be made only of players with a full pool of the type, and each list MUST keep how many players
its group holds.

| Mix | Groups written |
|---|---|
| every mix with PUMBILITY | the community: every player with a full pool of the type |
| Phoenix, as well | one group per level of highest difficulty title (see TITLE-015): the players with a full pool of the type whose highest difficulty title is recorded on that level |

#### Scenario: a group that cannot reach a folder
- **GIVEN** the only Phoenix player whose highest difficulty title sits on level 15 pools singles no higher than 16
- **WHEN** the Phoenix lists are rebuilt
- **THEN** S24 has no list for the level-15 group

### Requirement: PMBTL-007 The lists are rebuilt every night
Where recurring jobs are not parked (`PreventRecurringJobs`), `process-pumbility-tier-list` MUST run every day at
10:30 UTC and rebuild each mix with PUMBILITY - Phoenix, Phoenix 2, Rise and Rise Arcade - each on its own (see
JOBS-009). A rebuild MUST replace the lists of each folder that holds a chart of the type wholesale, so a group whose
pools hold none of that folder's charts loses its list there, and MUST rebuild that mix's average pool with them (see
PMBCALC-013). A saved score MUST NOT rebuild the lists: it counts from the next rebuild.

#### Scenario: a player's new pool
- **GIVEN** PlayerFive's 50th Phoenix 2 double is saved at 12:00 UTC on 2026-11-24
- **WHEN** `process-pumbility-tier-list` runs at 10:30 UTC on 2026-11-25
- **THEN** PlayerFive's doubles pool is counted on the Phoenix 2 doubles lists

### Requirement: PMBTL-008 The maintainer rebuilds one mix by hand
The maintainer's "Rebuild {mix} PUMBILITY tier lists" on `/Admin`, one button for each mix with PUMBILITY and
confirmed as NAV-019 says, MUST rebuild that mix's lists and average pool as the nightly run does, parked or not. Who
may open `/Admin` is stated with the page (see NAV-017).

#### Scenario: a parked rebuild
- **GIVEN** recurring jobs are parked, and Rise has never been rebuilt
- **WHEN** the maintainer presses Rebuild Rise PUMBILITY tier lists
- **THEN** Rise's lists are written
- **AND** the other mixes' lists are left as they were

### Requirement: PMBTL-009 The community list, and how thin it is
The community PUMBILITY list MUST read the same for every viewer, signed in or not. Wherever the community list is in
view and the folder's list was counted over 1 to 99 pools, the page MUST say "Players with a full top 50 behind this
list: {n}. It is early days, so expect it to move as more fill theirs."; at 100 pools or more, and when the folder has
no list, it MUST say nothing of the kind.

#### Scenario: an early mix
- **GIVEN** 42 players hold a full Rise singles pool, and some of them hold an S18
- **WHEN** a visitor opens the Rise PUMBILITY tier list for S18
- **THEN** the page says "Players with a full top 50 behind this list: 42. It is early days, so expect it to move as more fill theirs."

### Requirement: PMBTL-010 The personalized list is the same count over the player's peers
The personalized PUMBILITY tier list, read where PERSTL-001 and PERSTL-007 offer it, MUST rank the folder by the same
counts and tiers as the community list (see PMBTL-003 and PMBTL-004), over the player's peers instead of everyone, and
the player MUST never be one of their own peers. It MUST stay offered whatever the number of peers; with no peers,
every chart MUST read as "Not in anyone's PUMBILITY".

#### Scenario: a player with no peers
- **GIVEN** PlayerSix is signed in on Phoenix 2 with a full doubles pool, and no other pool sits in their window
- **WHEN** they view Personalized ranked by PUMBILITY on D20
- **THEN** every D20 reads as "Not in anyone's PUMBILITY"
- **AND** Personalized stays offered

### Requirement: PMBTL-011 Under Phoenix 2's rules the peers are PUMBILITY peers
On Phoenix 2, Rise and Rise Arcade, the personalized list MUST be counted over the player's PUMBILITY peers for the
folder's type (see PMBPLAY-007), official board players among them, and each chart's count MUST be how many of those
peers keep it in their top 50 of the type (see PMBPLAY-016). The player MUST hold 50 passes of the type at level 10 or
above to have peers here; a pool short of fifty MUST NOT be placed by where it would finish. Nothing is written for
it: the peers are read when the list is read. How many peers the page says the list was ranked against is PERSTL-005's.

#### Scenario: a player with peers
- **GIVEN** PlayerSix holds 50 Phoenix 2 doubles, and 23 players are their doubles peers
- **WHEN** they view Personalized ranked by PUMBILITY on D20
- **THEN** each D20 is counted once for every one of the 23 who keeps it in their top 50

#### Scenario: a pool still filling
- **GIVEN** PlayerSeven holds 35 Phoenix 2 doubles
- **WHEN** they view Personalized ranked by PUMBILITY on D20
- **THEN** every D20 reads as "Not in anyone's PUMBILITY"

### Requirement: PMBTL-012 On Phoenix the peers share a difficulty title level
On Phoenix, the personalized list MUST be the list written for the player's level of highest difficulty title (see
PMBTL-006), read as level 10 when they have none (see TITLE-015). When the player holds a full pool of the type, their
own pool MUST be taken back out at read time - one from the group's size and one from each chart their pool holds -
and the folder banded again (see PMBTL-004) over what is left. How many players the page says the list was ranked
against is PERSTL-005's.

#### Scenario: the reader is taken out
- **GIVEN** 30 players on PlayerEight's difficulty title level hold a full Phoenix singles pool, PlayerEight among them, and 12 of those pools hold Vector S22, PlayerEight's among them
- **WHEN** PlayerEight views Personalized ranked by PUMBILITY on S22
- **THEN** Vector S22 is counted 11 times
- **AND** the page says "Ranked against 29 players on your difficulty title level"

### Requirement: PMBTL-013 Folders PUMBILITY cannot answer for
While Ranked by is PUMBILITY, the folder picker MUST disable every folder that is not CoOp for which the list in view
- the community's, or the player's peers' - holds no chart, and a type whose folders are all disabled; and a page
opened on such a folder, or switched to PUMBILITY there, MUST move to the nearest folder of the same type that has an
answer, the lower one on a tie, replacing the address rather than adding to the history. When the list in view has an
answer for no folder at all, every folder MUST stay offered. Under Phoenix 2's rules, a personalized folder has an
answer when one of the player's peers keeps one of its charts in their top 50.

#### Scenario: a direct address out of range
- **GIVEN** PlayerSix's Phoenix 2 doubles peers keep charts from D18 to D22 in their top 50, and PlayerSix last left the tier list page on the Personalized view
- **WHEN** PlayerSix opens `/TierLists/Double/26?TierListType=PUMBILITY`
- **THEN** the page shows D22
- **AND** the address it was opened at is replaced by `/TierLists/Double/22?TierListType=PUMBILITY`, not kept in the history

### Requirement: PMBTL-014 How long the folders it answers for are kept
The set of folders a PUMBILITY tier list has an answer for, community or personalized, MUST be read once per mix, and
per player for a personalized one, and kept for up to six hours, or until an hour passes without it being read, and for
a minute only when it found no folder; the list itself is kept as TIERS-026 says. A rebuild can therefore take up to
six hours to show on a folder read since.

#### Scenario: the first rebuild of a mix
- **GIVEN** Rise has never been rebuilt, and a visitor's read of the Rise S18 list found nothing two minutes ago
- **WHEN** the maintainer's rebuild finishes and the visitor opens the Rise S18 list again
- **THEN** they read the rebuilt list
