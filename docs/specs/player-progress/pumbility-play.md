---
prefix: PMBPLAY
claims:
  routes: [/Pumbility]
---
# PUMBILITY Play - your peers, what they hold, and what to play next

## Purpose

The PUMBILITY section is a signed-in player's own PUMBILITY, over up to four tabs that share one header: the number,
the pool it is read for, the bar a new chart has to beat, and the tabs themselves. This spec owns that header and its
tabs, and the first tab, Play, at `/Pumbility`: who the player's peers are, the charts those peers keep in their top 50
read three ways - by Prevalence, by Rarity or by Projected gains - and the roster of the peers themselves. On a mix
that plays by Phoenix 2's PUMBILITY rules (Phoenix 2, Rise and Rise Arcade) a player's peers are their PUMBILITY peers;
on Phoenix they are the players around their competitive level. The other tabs - PUMBILITY Breakdown, Hardmode and
Phoenix 1 - have their own specs, as do which charts make up a pool and how its numbers are rounded (see RATING-003,
RATING-015), the score a player is projected to land on a chart (see PERSTL-009), the PUMBILITY tier list's tier names
(see PMBTL-004), the Download image dialog (see DLIMG-001) and the official board players who can be peers (see
RANKINGS-020). The official PIU site's chart rankings are read here only through the official
mirror; how the official site behaves is not described here.

## Requirements

### Requirement: PMBPLAY-001 The section is a signed-in player's, on a mix with PUMBILITY
Every tab of the PUMBILITY section MUST send a visitor who is not signed in to `/`. For a signed-in player the section
MUST show the mix in view when that mix has PUMBILITY, and Phoenix otherwise (see CURMIX-007).

| Mix in view | The section shows | Its PUMBILITY rules |
|---|---|---|
| Phoenix | Phoenix | Phoenix's: one pool, peers around the competitive level |
| Phoenix 2, Rise, Rise Arcade | that mix | Phoenix 2's: three pools, PUMBILITY peers |
| any other mix | Phoenix | Phoenix's |

#### Scenario: an older mix in view
- **GIVEN** PlayerOne is signed in and their mix in view is XX
- **WHEN** they open `/Pumbility`
- **THEN** the section shows their Phoenix PUMBILITY
- **AND** the eyebrow reads "Phoenix · PUMBILITY"

#### Scenario: not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Pumbility`
- **THEN** they are sent to `/`

### Requirement: PMBPLAY-002 The tabs and when each is offered
The section MUST offer the tabs in the table, in that order, as links to their own addresses, the open tab filled and
the others outlined, and MUST offer `Hardmode` and `Phoenix 1` only when the section shows Phoenix 2; an address of a
tab the section does not offer MUST send the player to `/Pumbility`. Each tab MUST carry the page title the table
gives.

| Tab | Address | Offered | Page title |
|---|---|---|---|
| `Play` | `/Pumbility` | always | "Play · PUMBILITY" |
| `PUMBILITY Breakdown` | `/Pumbility/Breakdown`, and `/Pumbility/Pool` too | always | "PUMBILITY Breakdown" |
| `Hardmode` | `/Pumbility/Hardmode` | on Phoenix 2 | "Hardmode · PUMBILITY" |
| `Phoenix 1` | `/Pumbility/Phoenix1` | on Phoenix 2 | "Phoenix 1 · PUMBILITY" |

#### Scenario: Rise has two tabs
- **GIVEN** PlayerOne's mix in view is Rise
- **WHEN** they open `/Pumbility`
- **THEN** the tabs read `Play` and `PUMBILITY Breakdown`

#### Scenario: the Phoenix 1 tab's address on Phoenix
- **GIVEN** PlayerOne's mix in view is Phoenix
- **WHEN** they open `/Pumbility/Phoenix1`
- **THEN** they are sent to `/Pumbility`

### Requirement: PMBPLAY-003 The eyebrow names the mix and leads to its calculator
Above the header every tab MUST print "{mix} · PUMBILITY" for the mix the section shows, and, once that mix is known
and where it has a PUMBILITY Calculator page (see PMBCALC-005), a "How it works →" link to that page,
`/PumbilityCalculator/{MixSlug}`.

#### Scenario: Phoenix 2's eyebrow
- **GIVEN** PlayerOne's mix in view is Phoenix 2
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** the eyebrow reads "Phoenix 2 · PUMBILITY"
- **AND** "How it works →" leads to Phoenix 2's PUMBILITY Calculator page

#### Scenario: Rise's eyebrow
- **GIVEN** PlayerOne's mix in view is Rise
- **WHEN** they open `/Pumbility/Breakdown`
- **THEN** the eyebrow reads "Rise · PUMBILITY", with no "How it works →"

### Requirement: PMBPLAY-004 The header carries the number and the bar to beat
The `Play`, `PUMBILITY Breakdown` and `Phoenix 1` tabs MUST open on one header band for the pool in view (see
PMBPLAY-005): the pool's PUMBILITY total to two decimals over "The sum of your 50 best-rated charts.", the pool
selector, and a bar card as the table says; the `Hardmode` tab MUST draw its own band in its place (see HARDMODE-003).
Which charts make up the pool, and what a new score has to beat to raise it, are the ratings' rules (see RATING-003,
RATING-004).

| The pool holds | The bar card shows |
|---|---|
| 50 charts | "Your bar": the value of its 50th chart to two decimals, that chart's song, difficulty, letter grade and score, and "Nothing counts until it beats this. A chart worth more replaces it and you keep the difference." |
| fewer than 50 | "Your pool holds {n} of 50. Until it's full, every chart you play counts whole — there's no bar to beat yet." |

#### Scenario: a pool that is not full
- **GIVEN** PlayerTwo's Phoenix 2 pool holds 37 charts
- **WHEN** they open `/Pumbility`
- **THEN** the bar card reads "Your pool holds 37 of 50. Until it's full, every chart you play counts whole — there's no bar to beat yet."

### Requirement: PMBPLAY-005 Under Phoenix 2's rules the pool selector scopes the whole section
Where the section plays by Phoenix 2's PUMBILITY rules, the header MUST offer the pools `All`, `Singles` and `Doubles`,
each printing its own total to two decimals, the selected one pressed; choosing one MUST re-read every number on the
tab for that pool and MUST be remembered for the player in `Pumbility__Pool`, which every tab of the section reads. A
remembered `Singles` or `Doubles` MUST be read as that folder on the mix in view - the Doubles pool on Rise is its
half-doubles - and an empty or unreadable value as `All`. On Phoenix the section MUST show its one pool and no
selector.

#### Scenario: a choice made on Phoenix 2, read on Rise
- **GIVEN** PlayerOne chose `Doubles` on Phoenix 2
- **WHEN** they open `/Pumbility` with Rise in view
- **THEN** the section shows their Rise half-doubles pool, with `Doubles` pressed

#### Scenario: Phoenix keeps one pool
- **GIVEN** PlayerOne remembered `Singles` on Phoenix 2
- **WHEN** they open `/Pumbility` with Phoenix in view
- **THEN** no pool selector is shown
- **AND** the header shows their one Phoenix pool

### Requirement: PMBPLAY-006 The tabs arrive before the numbers
Each tab MUST show its eyebrow and tabs as soon as the mix is known, and until its numbers arrive MUST show one card
reading "Working out your projections. This reads a few hundred players at your level, so it takes a
moment." in place of the header and the page. A read of the numbers that fails MUST leave that card where it is and
bring up the error bar (see PAGE-008).

#### Scenario: a first visit
- **GIVEN** PlayerOne's peers have not been read today
- **WHEN** they open `/Pumbility`
- **THEN** the tabs are shown above "Working out your projections. This reads a few hundred players at your level, so it takes a moment."

### Requirement: PMBPLAY-007 Who a player's PUMBILITY peers are
Under Phoenix 2's PUMBILITY rules a player's PUMBILITY peers on a chart type MUST be, on the mix in view, every other
player whose PUMBILITY pool of that type sits from 500 below to 250 above the player's own, both ends included, and who
holds a full pool of the type - 50 charts of the type at level 10 or above with a passing best - together with the
official board players in the same window whom no PIU Scores account claims, read from the latest sealed week (see
SWEEP-011, RANKINGS-020). The player MUST never be one of their own peers, so
their own scores never count among what their peers hold or in what they are projected to score. A peer's pool is the
one their row of ratings holds for the type (see RATING-003), Singles for a single and Doubles for the mix's doubles
type.

| The player's own pool of the type | It is placed at |
|---|---|
| 50 charts or more | the total of its 50 best |
| 20 to 49 charts | where it would finish: its total plus each empty slot at the value of its weakest chart |
| fewer than 20 | nowhere: the type has no peers yet (see PMBPLAY-010) |

#### Scenario: the window on the pool of the type
- **GIVEN** PlayerOne's singles pool totals 9,000.00, PlayerTwo's 8,600.00, PlayerThree's 9,300.00 and PlayerFour's 9,250.00, each holding 50 singles
- **WHEN** PlayerOne's singles peers are read
- **THEN** PlayerTwo and PlayerFour are peers
- **AND** PlayerThree is not, 300 above
- **AND** PlayerOne is not their own peer

#### Scenario: a peer needs a full pool
- **GIVEN** PlayerTwo's doubles pool sits 100 below PlayerOne's but holds 46 doubles
- **WHEN** PlayerOne's doubles peers are read
- **THEN** PlayerTwo is not a peer

#### Scenario: a short pool placed by its finish
- **GIVEN** PlayerFive holds 30 doubles totalling 6,000.00, the weakest worth 150.00
- **WHEN** their doubles peers are read
- **THEN** they are drawn around 9,000.00

### Requirement: PMBPLAY-008 On Phoenix the peers are the competitive band
Under Phoenix's PUMBILITY rules a player's peers on a chart type MUST be every other player whose competitive level for
that type, on Phoenix, sits within 1.0 of the player's own, both ends included, at any pool size; a player whose
competitive level for the type is 1 or less MUST have no peers on it. The player MUST never be one of their own peers.

#### Scenario: a band at any pool size
- **GIVEN** PlayerOne's singles competitive level is 21.40, PlayerTwo's is 20.50 with 12 charts in their pool, and PlayerThree's is 22.60
- **WHEN** PlayerOne's Phoenix singles peers are read
- **THEN** PlayerTwo is a peer
- **AND** PlayerThree is not

### Requirement: PMBPLAY-009 Who the peers are is kept for up to a day
Who a player's peers are and what they scored MUST be read once per player and mix and kept for up to 24 hours, and
MUST be read afresh on the next visit after a batch of that player's own scores on the mix is announced (see
BATCH-001), after their row of ratings there is worked out again for it (see RATING-002), and after a delete on Your
Data: Delete takes their best scores, rating history, highlights or milestones there (see BEST-013); a re-price of the
mix (see RATING-012) MUST leave it as it is, and a peer's own new scores MUST show only once the kept read ends. A read
that fails MUST NOT be kept.

#### Scenario: an import refreshes the peers
- **GIVEN** PlayerOne's peers were read an hour ago
- **WHEN** PlayerOne's import saves new Phoenix 2 scores
- **THEN** their next visit to `/Pumbility` reads their peers again

#### Scenario: a peer's play waits for the day
- **GIVEN** PlayerOne's peers were read an hour ago, and peer PlayerTwo then records a new best
- **WHEN** PlayerOne opens `/Pumbility` again
- **THEN** PlayerTwo's earlier best is the one that counts

### Requirement: PMBPLAY-010 A type without peers says how far its pool is
Under Phoenix 2's PUMBILITY rules, for each chart type in the pool in view whose own pool is too short to have peers,
`Play` MUST print a chip as the table says, with a title naming the pool the type needs; a type with peers, and every
type on Phoenix, MUST print no chip. Under `All` the chips MUST read singles first.

| The player's pool of the type | The chip | Its title |
|---|---|---|
| 1 to 19 charts | "Singles: {n}/20 charts" or "Doubles: {n}/20 charts" | "Peer projections show once your singles pool has 20 charts." (doubles alike) |
| no chart | "Singles: 0/50 charts" or "Doubles: 0/50 charts" | the same sentence, with 50 |

#### Scenario: a short doubles pool
- **GIVEN** PlayerOne holds 50 singles and 12 doubles on Phoenix 2, with `All` in view
- **WHEN** they open `/Pumbility`
- **THEN** one chip reads "Doubles: 12/20 charts"

### Requirement: PMBPLAY-011 Notes for a short pool and a thin band
Under Phoenix 2's PUMBILITY rules, `Play` MUST print the notes in the table under its lede when every type in view
with peers meets the note's condition, naming the largest figure among those types; neither note MUST print on Phoenix.

| Condition | Note |
|---|---|
| the peers were drawn around a pool's finish (PMBPLAY-007), not its full total | "You have {n} of 50 charts, so your peers are drawn from where your pool of the type would finish — {finish, two decimals} — if you hold your current standard. This settles as your pool fills." |
| no chart had five peers' scores, so every projection was read off fewer | "Players at your level with a full pool: {peers}. Every row here is read off fewer than five scores, and will move as more peers fill their pools." |

#### Scenario: a thin band on Rise
- **GIVEN** PlayerOne has 3 PUMBILITY peers on Rise singles, and no Rise single was scored by five of them
- **WHEN** they open `/Pumbility` with `Singles` in view
- **THEN** the note reads "Players at your level with a full pool: 3. Every row here is read off fewer than five scores, and will move as more peers fill their pools."

### Requirement: PMBPLAY-012 The PUMBILITY Targets block and its lede
`Play` MUST hold one block titled "PUMBILITY Targets" whose lede MUST be the sentence the table gives for the grouping
and switch in use and for who the peers are, where {0} and {1} are 500 and 250.

| Grouping | PUMBILITY peers (Phoenix 2's rules) | The competitive band (Phoenix) |
|---|---|---|
| Prevalence, gains only | "What players whose pool of the type sits within {0} below and {1} above yours build their PUMBILITY from, cut to the charts that would clear your bar — each priced against the bar as it stands now, and grouped by how many of your peers hold it." | "What players within one competitive level of you build their PUMBILITY from, cut to the charts that would clear your bar — each priced against the bar as it stands now, and grouped by how many of your peers hold it." |
| Prevalence, every chart | "What players whose pool of the type sits within {0} below and {1} above yours build their PUMBILITY from: every chart your peers hold in their top 50, ranked by how high it sits in their pools, with how they score on it and where you stand." | "What players within one competitive level of you build their PUMBILITY from: every chart your peers hold in their top 50, ranked by how high it sits in their pools, with how they score on it and where you stand." |
| Rarity | "Every chart in {levels}, the folders your peers build their PUMBILITY from, with the ones fewest of them keep first. These are likely to be the hardest charts to score in your level range. A folder counts when at least half your peers keep a chart from it.", the levels in bold (see PMBPLAY-018) | the same |
| Projected gains | "Ranked by what each chart would add if you played it to the standard your peers set — priced against your bar as it stands now, so every row means what the first one does. Everything here clears your bar." | the same |

#### Scenario: the Rarity lede names the levels
- **GIVEN** PlayerOne's singles peers keep charts from S20 to S23, with `Singles` in view
- **WHEN** they group by `Rarity`
- **THEN** the lede reads "Every chart in **S20–S23**, the folders your peers build their PUMBILITY from, …"

### Requirement: PMBPLAY-013 The controls, and what each remembers
The block MUST offer the controls in the table, each choice remembered for the player in its setting and read back on
the next visit, an empty or unreadable value reading as the default. `Project Phoenix 1 scores` MUST show only under
`Projected gains` when the list holds a carried Phoenix 1 row (see PMBPLAY-020), and `Only projected PUMBILITY gains`
only under `Prevalence`.

| Control | Choices | Default | Setting |
|---|---|---|---|
| `Grouped by` | `Prevalence`, `Rarity`, `Projected gains` | `Prevalence` | `Pumbility__GroupBy` |
| `Energy` | `Good`, `Great`, `Top of my game` | `Great` | `Pumbility__Energy` |
| `Project Phoenix 1 scores` | on, off | on | `Pumbility__ProjectPhoenix1` |
| `Only projected PUMBILITY gains` | on, off | on | `Pumbility__GainsOnly` |
| the density buttons | `Comfortable`, `Compact`, `Table` | `Comfortable` | `Density__Pumbility` |
| a section's fold, under `Prevalence` and `Projected gains` | folded, open | `Slim` and `Poor` folded | `Pumbility__CollapsedTiers` |
| a section's fold, under `Rarity` | folded, open | "Kept by 25–50%", "Kept by 50–75%", "Kept by over 75%" and "Held by more than shown" folded | `Pumbility__RarityCollapsed` |

#### Scenario: a returning player's grouping
- **GIVEN** PlayerOne last grouped by `Rarity`
- **WHEN** they open `/Pumbility`
- **THEN** the list is grouped by `Rarity`

#### Scenario: every fold opened
- **GIVEN** PlayerOne opened `Slim` and `Poor` under `Prevalence`, leaving no section folded
- **WHEN** they open `/Pumbility` again
- **THEN** `Slim` and `Poor` are folded

### Requirement: PMBPLAY-014 Energy picks the rung every projection reads
The `Energy` choice MUST set the rung of the peers' scores that every projected score and gain on `Play` is read at, as the table says, each option carrying its hint as a title and the control carrying
"How you're playing today. Every projected score and gain on this page reads your peers at this level."; changing it
MUST re-price the tab from the peers already read, never read them again.

| `Energy` | The peers' score it reads | Its hint |
|---|---|---|
| `Good` | the 25th percentile | "A score three in four of your peers reach." |
| `Great` | the median | "The middle of your peers." |
| `Top of my game` | the 75th percentile | "A score only one in four of your peers beat." |

#### Scenario: a higher rung
- **GIVEN** five of PlayerOne's peers scored 950,000, 960,000, 970,000, 980,000 and 990,000 on a D22 they have not played
- **WHEN** they choose `Top of my game`
- **THEN** that D22's projected score is read at the peers' 75th percentile instead of their median

### Requirement: PMBPLAY-015 A change holds the list's shape until it lands
The first time the block loads it MUST show one card, "Reading your peers' pools. This reads a few hundred players at
your level, so it takes a moment.", in place of its controls and list. After that, a change of pool or `Energy` MUST
keep the previous list on screen, blanked and with every control disabled, until both the peers and the section's
record for the new choice have arrived, then show them together; a second change made before the first lands MUST win. A change
of `Grouped by`, a switch, a density or a fold MUST re-sort the list in place without reading again.

#### Scenario: a change of energy
- **GIVEN** PlayerOne is on `/Pumbility` with its list shown
- **WHEN** they choose `Good`
- **THEN** the previous list stays on screen, blanked, with the controls disabled

### Requirement: PMBPLAY-016 What a chart's prevalence is
For each chart type in view with peers, `Play` MUST count, per chart, the peers who keep it in their top 50 of the type
- their 50 highest-valued passing bests, ties broken by chart - and its prevalence, which MUST give 50 points for the
first slot of a peer's top 50, 49 for the second and so on down to 1 for the fiftieth, summed over the peers who keep
it. A peer's broken best, and a chart worth nothing, MUST NOT hold a slot. The charts MUST be banded into the PUMBILITY
tier list's seven tiers, `Staple` to `Poor`, over their prevalence, one type at a time, by that tier list's own banding
(see PMBTL-004); under `All` the two types MUST be banded apart and then read as one list.

#### Scenario: a Borda count
- **GIVEN** PlayerTwo keeps a D23 in their first slot and PlayerThree in their fiftieth, both PlayerOne's peers
- **WHEN** PlayerOne opens `/Pumbility`
- **THEN** the D23 is kept by 2 of their peers with a prevalence of 51

### Requirement: PMBPLAY-017 Grouped by Prevalence
Under `Prevalence` the list MUST hold the charts the peers keep, in their tiers from `Staple` to `Poor`, a tier ordered
by its charts' share of their type's points - prevalence over 1,275 points per peer - then by prevalence; with
`Only projected PUMBILITY gains` on, the tiers MUST keep only the charts that would clear the bar (see PMBPLAY-020),
ordered by gain, and with it off a closing `Yours alone` section MUST list, in pool order, the charts in the player's
own pool of the type that no peer keeps, under "{n} in your pool that no peer holds". A tier with no chart MUST NOT
show.

#### Scenario: the gains cut hides Yours alone
- **GIVEN** PlayerOne's pool holds a D24 that none of their peers keeps
- **WHEN** they turn `Only projected PUMBILITY gains` on under `Prevalence`
- **THEN** no `Yours alone` section is shown

### Requirement: PMBPLAY-018 Grouped by Rarity
Under `Rarity` the list MUST hold every chart of the types in view at the levels in reach - a level at which at least
half of the peers who keep anything keep a chart - the charts no peer keeps included, and sectioned as the table says,
in its order; inside a band the charts MUST be ordered by the share of peers who keep them, fewest first, then by how
low they sit in the pools that keep them, then by how few peers played them, then the higher level first, then by song
name. A chart nobody keeps MUST count its players only once five peers have scored it, and otherwise read "played by
fewer than 5" on its card and "under 5" in the `Played` column. The lede's levels MUST be written per type as a run ("S20–S23") or, with a gap, level by level ("S20, S22"), two
types joined by "and".

| Section | Its charts |
|---|---|
| "Not in anyone's PUMBILITY" | kept by no peer, ordered by how few played them, then the higher level, then song name |
| "Kept by 1% or fewer" | kept by more than none and at most 1% of the peers |
| "Kept by 1–10%" | more than 1%, at most 10% |
| "Kept by 10–25%" | more than 10%, at most 25% |
| "Kept by 25–50%" | more than 25%, at most 50% |
| "Kept by 50–75%" | more than 50%, at most 75% |
| "Kept by over 75%" | more than 75% |
| "Held by more than shown" | see PMBPLAY-019 |

#### Scenario: a chart nobody keeps
- **GIVEN** S22 is in reach for PlayerOne's singles peers and none of them keeps Pumping Jumping S22
- **WHEN** PlayerOne groups by `Rarity`
- **THEN** Pumping Jumping S22 sits under "Not in anyone's PUMBILITY", ahead of "Kept by 1% or fewer"

### Requirement: PMBPLAY-019 Charts the official rankings undercount
Where the peers of a chart type include an official board player, a chart of that type whose official chart ranking,
from the latest sealed week (see SWEEP-011), is crowded, as the table reads it, MUST leave its tier or band for a "Held
by more than shown" section headed "{n} charts the official rankings undercount" ("1 chart the official rankings
undercount" for one): first under `Prevalence`, keeping that grouping's order, and last under `Rarity`, keeping
Rarity's. `Projected gains` MUST NOT show the section. A type whose peers are all PIU Scores accounts MUST NOT mark any
chart.

| The latest sealed weekly import's chart ranking | Read as |
|---|---|
| its places, the fullest of the chart's boards | crowded only at 300, the most the official site publishes |
| its lowest score | crowded only at or above the chart's bar: 975,000 through D21 and S20, 970,000 for D22, D23, S21 and S22, 960,000 from D24 and S23 up |
| a chart with no ranking | not crowded |
| the official site's other rows, and PIU Scores rows folded into a board | not read |

#### Scenario: a crowded D21
- **GIVEN** one of PlayerOne's doubles peers is an official board player, and a D21's ranking holds 300 places down to 976,000
- **WHEN** PlayerOne opens `/Pumbility` under `Prevalence`
- **THEN** the D21 sits under "Held by more than shown", above `Staple`

### Requirement: PMBPLAY-020 What a projected gain is
A chart's projected gain MUST be what it would add to the pool in view, priced as the best the player would hold after
scoring the projected score there, less the larger of what the chart is worth to the player now and the bar - the bar
being nothing while the pool holds fewer than 50 - and a chart MUST count as clearing the bar only when that gain
is above zero and among the 100 biggest, the carried Phoenix 1 rows counted with the rest. On Phoenix 2 the list MUST
also take the Phoenix 1 rows the PUMBILITY Phoenix 1 spec offers, as carried rows, one row a chart (see PMBP1-010,
PMBP1-011).

#### Scenario: a chart already in the pool
- **GIVEN** PlayerOne's bar is 300.00 and their D23 in the pool is worth 320.00
- **WHEN** their peers project a D23 score worth 335.00
- **THEN** the D23's projected gain is 15.00, not 35.00

### Requirement: PMBPLAY-021 Grouped by Projected gains
Under `Projected gains` the list MUST hold the charts the peers keep that clear the bar, and the carried Phoenix 1 rows
no peer keeps, biggest gain first, in the bands of the table, each band headed "{n} charts · {k} already in your pool",
or "{n} charts" when none is. With `Project Phoenix 1 scores` off, the carried rows MUST give way to the peers'
projection alone.

| Band | Gains |
|---|---|
| "+25 and up" | 25 or more |
| "+15 to +25" | 15 up to 25 |
| "+10 to +15" | 10 up to 15 |
| "+5 to +10" | 5 up to 10 |
| "+2 to +5" | 2 up to 5 |
| "Under +2" | above 0, under 2 |

#### Scenario: switching the carried rows off
- **GIVEN** PlayerOne's Phoenix 1 score on a D22 carries a gain of 12, and no peer keeps that D22
- **WHEN** they turn `Project Phoenix 1 scores` off under `Projected gains`
- **THEN** that D22 leaves "+10 to +15"

### Requirement: PMBPLAY-022 What a chart card shows
Every chart in the list MUST show, in each density, what the table gives, the gain printed as a PUMBILITY gain, the
projected grade as the peers' score at the chosen `Energy` (see PERSTL-012) - a carried row's its Phoenix 1 score
repriced - and the chart's skill chips always shown (see SKILLS-001). A projected grade MUST need five peers' scores on
the chart (see PERSTL-009); without them the card MUST read "Fewer than 5 peers scored it". Where a pool slot is shown
it MUST read "In your pool #{rank}", "Played, not in your pool" or "Not yet played".

| Density | What it shows |
|---|---|
| `Comfortable` | the gain in the jacket's corner when the chart clears the bar; a caption - "{n} of {m} peers" under Prevalence, "{tier} · {n} of {m} peers" under Projected gains, "Kept by {n} of {m} · played by {k}" under Rarity, "No peer holds it" in `Yours alone`; "Projected" and the grade; a carried row's "Phoenix 1:" line with its score, grade and "repriced here"; the pool slot |
| `Compact` | the gain in one corner and, when the chart clears the bar, the projected grade in the other, the rest in the jacket's tooltip; a legend naming `Passed`, `To Do`, "Carried from Phoenix 1" (only when carried rows show), `Not yet played` and "projected gain" |
| `Table` | Song Name, Chart, `Peers` (`Kept` and `Played` under Rarity) with the prevalence as "Weighted sum: {n}" in its title, `Projected`, `Gain`, `My Score` (see PEERS-021), `Better Than` (not under Rarity) as the share of the peers' scores strictly below the player's, `Your pool`, and the To Do and Details buttons |

#### Scenario: too few voices
- **GIVEN** four of PlayerOne's peers scored a D25 that two of them keep
- **WHEN** PlayerOne views it in `Comfortable`
- **THEN** its card reads "Fewer than 5 peers scored it" beside "Projected"

### Requirement: PMBPLAY-023 A card opens the chart, and keeps the To Do list
Choosing a card MUST open the chart details dialog (see DETAILS-010), and a card's To Do bookmark MUST add the chart to
or remove it from the player's To Do list (see CHARTS-021), saying "Added to ToDo List!" or "Removed from ToDo List!". A
card's border (see TIERS-015) MUST say passed, then To Do, then carried from Phoenix 1, the first that applies.

#### Scenario: bookmarking a target
- **GIVEN** PlayerOne has not bookmarked a D23 in the list
- **WHEN** they press its To Do bookmark
- **THEN** the D23 is on their To Do list and the message reads "Added to ToDo List!"

### Requirement: PMBPLAY-024 What an empty list says
A list with no chart in it MUST read the sentence the table gives.

| Grouping | Sentence |
|---|---|
| `Projected gains`, or `Prevalence` with `Only projected PUMBILITY gains` on | "Nothing your peers hold would clear your bar right now — play a few more charts and check back." |
| `Rarity`, or `Prevalence` with the switch off | "Your peers' pools have nothing in them yet." |

#### Scenario: nothing pays
- **GIVEN** none of the charts PlayerOne's peers keep would clear their bar
- **WHEN** they open `/Pumbility` with the default controls
- **THEN** the list reads "Nothing your peers hold would clear your bar right now — play a few more charts and check back."

### Requirement: PMBPLAY-025 Who your peers are
When the player has peers, `Play` MUST close with a "Who your peers are" table of the peers named as the table says,
strongest PUMBILITY first, with the player's own row placed where it would sit, unnumbered and marked `You`, under the
lede "Players whose pool of the type sits within 500 below and 250 above yours, each holding a full pool of it. You are
never one of your own peers; the highlighted row is where you would sit." on Phoenix 2's rules, or "Players within one
competitive level of you for the type. You are never one of your own peers; the highlighted row is where you would sit."
on Phoenix. Past 50 rows the table MUST show the 50 around the player's row and say "{n} more peers above" and "{n} more
peers below" ("1 more peer above" for one). A peer whose account is private MUST be counted and never named, under "{n}
private accounts are peers but are not shown." ("1 private account is a peer but is not shown."), and board players MUST
be counted under "{n} peers are from the official board, as of {date}." ("1 peer is from the official board, as of
{date}."). A row MUST be marked as the player's rival or community member the way a leaderboard row is (see
VISIBLE-005); a board player's row never is.

| Column | A PIU Scores player | An official board player |
|---|---|---|
| `#` | their place among the peers | the same |
| `Player` | the player | their board tag and a `Board` chip titled "Read from the official board, as of {date}. No account on PIU Scores." |
| `Level`, on Phoenix 2's rules only | the PUMBILITY level (see TITLE-005) their total reaches | the level their board pool reaches |
| `PUMBILITY` | their PUMBILITY total, two decimals | their pool of the type as the board publishes it, the largest across the types in view |
| `Singles`, `Doubles` | their competitive level, two decimals, or "—" at 1 or below | "—" |
| `Peer for`, under `All` only | "Singles", "Doubles" or "Singles and doubles" | the same |
| `Overlap with you` | per type, how many of the player's 50 they also keep | the same |

#### Scenario: a private peer
- **GIVEN** three of PlayerOne's peers are public and one is private
- **WHEN** PlayerOne opens `/Pumbility`
- **THEN** the roster names the three public peers and PlayerOne's own row
- **AND** it says "1 private account is a peer but is not shown."

#### Scenario: a band of hundreds
- **GIVEN** PlayerOne has 300 Phoenix peers on singles, 120 of them stronger
- **WHEN** they open `/Pumbility` with Phoenix in view
- **THEN** the roster shows 50 rows with PlayerOne's near the middle
- **AND** it says "95 more peers above" and "156 more peers below"

### Requirement: PMBPLAY-026 Download takes a picture of the list
The block's `Download` MUST open the Download image dialog (see DLIMG-015) on the list as it is grouped, folded sections
included, and deliver nothing when the list is empty. The picture MUST be titled "PUMBILITY Targets — {grouping}", with
a subtitle of "Energy: {energy}", the pool on Phoenix 2's rules ("All pools", "Singles pool" or "Doubles pool"), "Only
projected PUMBILITY gains" when that cut is on under `Prevalence`, "Phoenix 1 projected" when carried rows show under
`Projected gains`, the mix and the date, each joined by " · ", and "Personalized for {game tag, or name without one}".
The file MUST be named `PumbilityTargets_{mix}_{grouping}_{energy}_{pool}_{date}.png`.

#### Scenario: a Prevalence picture
- **GIVEN** PlayerOne's list is grouped by `Prevalence` at `Great` on Phoenix 2's `All` pool, gains only, on 2026-11-27
- **WHEN** they download it
- **THEN** the file is `PumbilityTargets_Phoenix2_Prevalence_Great_All_2026-11-27.png`
- **AND** the subtitle reads "Energy: Great · All pools · Only projected PUMBILITY gains · Phoenix 2 · 2026-11-27"
